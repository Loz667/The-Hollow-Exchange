using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 7: encounter generation (cause pick, optional evidence, noise, shuffle) and diagnosis.</summary>
    public sealed class EncounterGeneratorTests : WorldTestBase
    {
        // World: Corrosive has core [Pitting, StrapDecay] and optional [Residue]; noise pool [Scuffed].
        // Draw order: cause, one per optional, noise, then the shuffle from the last position down to 1.

        Encounter Generate(PatronTemplate template, params int[] draws)
        {
            return EncounterGenerator.Generate(template, 0, Run.NoiseEvidence, new FixedRandomSource(draws));
        }

        static EvidenceDefinition[] Items(Encounter encounter)
        {
            return encounter.Evidence.Select(e => e.Evidence).ToArray();
        }

        [Test]
        public void Generate_OptionalDrawn_HoldsCoreOptionalAndNoise()
        {
            // cause 0, include Residue, noise 0, shuffle j = i each time (no change)
            var encounter = Generate(Mara, 0, 0, 0, 3, 2, 1);

            Assert.AreSame(Corrosive, encounter.Cause);
            CollectionAssert.AreEqual(new[] { Pitting, StrapDecay, Residue, Scuffed }, Items(encounter));
        }

        [Test]
        public void Generate_OptionalNotDrawn_LeavesItOut()
        {
            var encounter = Generate(Mara, 0, 1, 0, 2, 1);
            CollectionAssert.AreEqual(new[] { Pitting, StrapDecay, Scuffed }, Items(encounter));
        }

        [Test]
        public void Generate_ShufflesWithTheDraws()
        {
            // [P, S, Sc] -> swap(2,0) -> [Sc, S, P] -> swap(1,0) -> [S, Sc, P]
            var encounter = Generate(Mara, 0, 1, 0, 0, 0);
            CollectionAssert.AreEqual(new[] { StrapDecay, Scuffed, Pitting }, Items(encounter));
        }

        [Test]
        public void Generate_PicksTheCauseFromAllowedCauses()
        {
            var cracks = MakeEvidence("hairline_cracks");
            var hum = MakeEvidence("vibration_hum", EvidenceSource.Dialogue);
            var resonant = MakeCause("resonant_cavern", new[] { cracks, hum }, null, null, null, null, null);
            var borin = MakePatron("borin", new[] { Corrosive, resonant });

            var encounter = Generate(borin, 1, 0, 2, 1);

            Assert.AreSame(resonant, encounter.Cause);
            CollectionAssert.AreEquivalent(new[] { cracks, hum, Scuffed }, Items(encounter));
        }

        [Test]
        public void Generate_EmptyNoisePool_AddsNoNoise()
        {
            var encounter = EncounterGenerator.Generate(Mara, 0, new EvidenceDefinition[0], new FixedRandomSource(new[] { 0, 1, 1 }));
            CollectionAssert.AreEqual(new[] { Pitting, StrapDecay }, Items(encounter));
        }

        [Test]
        public void Generate_EvidenceCarriesSourceAndDialogueLine()
        {
            var encounter = Generate(Mara, 0, 0, 0, 3, 2, 1);
            var strap = encounter.Evidence.Single(e => e.Evidence == StrapDecay);
            var pitting = encounter.Evidence.Single(e => e.Evidence == Pitting);

            Assert.AreEqual(EvidenceSource.Dialogue, strap.Source);
            Assert.IsTrue(strap.HasDialogueLine);
            Assert.AreEqual("The straps rotted overnight.", strap.DialogueLine);
            Assert.AreEqual(EvidenceSource.Inspection, pitting.Source);
            Assert.IsFalse(pitting.HasDialogueLine);
            CollectionAssert.AreEqual(new[] { StrapDecay }, encounter.GetEvidenceFrom(EvidenceSource.Dialogue).Select(e => e.Evidence));
            Assert.AreEqual(3, encounter.GetEvidenceFrom(EvidenceSource.Inspection).Count);
            Assert.IsTrue(encounter.Contains(Residue));
            Assert.IsFalse(encounter.Contains(Sample));
            Assert.IsFalse(encounter.Contains(null));
        }

        [Test]
        public void Generate_CreatesAPatronInstance()
        {
            var encounter = EncounterGenerator.Generate(Mara, 2, Run.NoiseEvidence, new FixedRandomSource(new[] { 0, 1, 0, 2, 1 }));

            Assert.AreSame(Mara, encounter.Patron.Template);
            Assert.AreEqual(2, encounter.Patron.NightIndex);
            Assert.AreEqual("mara-2", encounter.Patron.InstanceId);
            Assert.IsNull(encounter.Patron.Fate);
        }

        [Test]
        public void Generate_NoTemplateOrNoCause_ReturnsNull()
        {
            var causeless = MakePatron("causeless", new CauseDefinition[0]);

            Assert.IsNull(EncounterGenerator.Generate(null, 0, Run.NoiseEvidence, new FixedRandomSource()));
            Assert.IsNull(EncounterGenerator.Generate(causeless, 0, Run.NoiseEvidence, new FixedRandomSource()));
        }

        [Test]
        public void Generate_SameSeed_GivesTheSameEncounter()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var a = EncounterGenerator.Generate(Mara, 0, Run.NoiseEvidence, new SeededRandomStreams(seed).Get(RandomPurpose.EvidenceGeneration));
                var b = EncounterGenerator.Generate(Mara, 0, Run.NoiseEvidence, new SeededRandomStreams(seed).Get(RandomPurpose.EvidenceGeneration));
                CollectionAssert.AreEqual(Items(a), Items(b), "seed " + seed);
                Assert.AreSame(a.Cause, b.Cause);
            }
        }

        [Test]
        public void Generate_AcrossSeeds_FollowsTheRules()
        {
            bool sawOptional = false, sawWithoutOptional = false;
            var firstItems = new HashSet<EvidenceDefinition>();

            for (int seed = 0; seed < 200; seed++)
            {
                var items = Items(EncounterGenerator.Generate(Mara, 0, Run.NoiseEvidence,
                    new SeededRandomStreams(seed).Get(RandomPurpose.EvidenceGeneration)));

                CollectionAssert.IsSubsetOf(new[] { Pitting, StrapDecay }, items, "Core evidence is always present.");
                Assert.AreEqual(1, items.Count(e => e.IsNoise), "Exactly one noise evidence.");
                CollectionAssert.AllItemsAreUnique(items);
                if (items.Contains(Residue)) sawOptional = true; else sawWithoutOptional = true;
                firstItems.Add(items[0]);
            }

            Assert.IsTrue(sawOptional && sawWithoutOptional, "The optional evidence should sometimes appear and sometimes not.");
            Assert.Greater(firstItems.Count, 1, "The order should vary between seeds.");
        }

        // ---------- diagnosis ----------

        [Test]
        public void Cause_IsHiddenUntilTheDiagnosisInsightIsUnlocked()
        {
            var encounter = Generate(Mara, 0, 1, 0, 2, 1);
            var ledger = new KnowledgeLedger(Run);

            Assert.IsFalse(encounter.IsDiagnosed(ledger));
            Assert.IsFalse(encounter.TryGetDiagnosedCause(ledger, out var hidden));
            Assert.IsNull(hidden);

            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            Assert.IsTrue(encounter.IsDiagnosed(ledger));
            Assert.IsTrue(encounter.TryGetDiagnosedCause(ledger, out var cause));
            Assert.AreSame(Corrosive, cause);
        }

        [Test]
        public void Cause_DiagnosedForAnEarlierPatron_IsKnownForALaterOne()
        {
            var ledger = new KnowledgeLedger(Run);
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            var later = EncounterGenerator.Generate(Mara, 1, Run.NoiseEvidence, new FixedRandomSource(new[] { 0, 1, 0, 2, 1 }));

            Assert.IsTrue(later.IsDiagnosed(ledger));
        }

        [Test]
        public void IsDiagnosed_NullLedger_IsFalse()
        {
            Assert.IsFalse(Generate(Mara, 0, 1, 0, 2, 1).IsDiagnosed(null));
        }
    }
}
