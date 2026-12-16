using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 5: evidence collection, insight proposals, confirmation, recipe unlocking and recognition.</summary>
    public sealed class KnowledgeLedgerTests : WorldTestBase
    {
        KnowledgeLedger NewLedger(params InsightDefinition[] recognised)
        {
            return new KnowledgeLedger(Run, recognised);
        }

        static void CollectAll(KnowledgeLedger ledger, params EvidenceDefinition[] evidence)
        {
            foreach (var e in evidence) ledger.CollectEvidence(e);
        }

        static EvidenceState StateOf(KnowledgeLedger ledger, EvidenceDefinition evidence)
        {
            Assert.IsTrue(ledger.TryGetEvidenceState(evidence, out var state), evidence.Id + " was not collected.");
            return state;
        }

        [Test]
        public void Constructor_NullRun_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new KnowledgeLedger(null));
        }

        [Test]
        public void NewLedger_IsEmpty()
        {
            var ledger = NewLedger();
            Assert.IsEmpty(ledger.GetAllEvidence());
            Assert.IsEmpty(ledger.GetInsights());
            Assert.IsFalse(ledger.HasEvidence(Pitting));
            Assert.IsFalse(ledger.TryGetEvidenceState(Pitting, out _));
        }

        [Test]
        public void CollectEvidence_New_AddsAsSuspectedAndRaisesEvent()
        {
            var ledger = NewLedger();
            var raised = new List<(EvidenceDefinition, EvidenceState)>();
            ledger.OnEvidenceCollected += (e, s) => raised.Add((e, s));

            Assert.AreEqual(EvidenceCollectOutcome.Collected, ledger.CollectEvidence(Pitting));

            Assert.IsTrue(ledger.HasEvidence(Pitting));
            Assert.AreEqual(EvidenceState.Suspected, StateOf(ledger, Pitting));
            CollectionAssert.AreEqual(new[] { (Pitting, EvidenceState.Suspected) }, raised);
        }

        [Test]
        public void CollectEvidence_Twice_ReportsAlreadyCollectedWithoutEvent()
        {
            var ledger = NewLedger();
            ledger.CollectEvidence(Pitting);
            int raised = 0;
            ledger.OnEvidenceCollected += (e, s) => raised++;

            Assert.AreEqual(EvidenceCollectOutcome.AlreadyCollected, ledger.CollectEvidence(Pitting));
            Assert.AreEqual(0, raised);
            Assert.AreEqual(1, ledger.GetAllEvidence().Count);
        }

        [Test]
        public void CollectEvidence_Null_IsInvalid()
        {
            var ledger = NewLedger();
            Assert.AreEqual(EvidenceCollectOutcome.InvalidEvidence, ledger.CollectEvidence(null));
            Assert.IsEmpty(ledger.GetAllEvidence());
        }

        [Test]
        public void GetEvidence_FiltersByStateInCollectionOrder()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Scuffed, StrapDecay, Pitting);

            CollectionAssert.AreEqual(new[] { Scuffed, StrapDecay, Pitting }, ledger.GetEvidence(EvidenceState.Suspected));
            Assert.IsEmpty(ledger.GetEvidence(EvidenceState.Confirmed));
            CollectionAssert.AreEqual(new[] { Scuffed, StrapDecay, Pitting }, ledger.GetAllEvidence());
        }

        [Test]
        public void IsRecipeUnlocked_BeforeAnyInsight_OnlyAlwaysAvailable()
        {
            var ledger = NewLedger();
            Assert.IsTrue(ledger.IsRecipeUnlocked(Reinforced));
            Assert.IsFalse(ledger.IsRecipeUnlocked(Neutralised));
            Assert.IsFalse(ledger.IsRecipeUnlocked(ReactiveGear));
            Assert.IsFalse(ledger.IsRecipeUnlocked(null));
        }

        [Test]
        public void ProposeInsight_Satisfied_UnlocksInsightAndItsRecipes()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);

            var result = ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            Assert.AreEqual(InsightProposalOutcome.Unlocked, result.Outcome);
            Assert.IsTrue(result.IsUnlocked);
            Assert.AreSame(ChemicalDamage, result.Insight);
            CollectionAssert.AreEqual(new[] { Neutralised }, result.UnlockedRecipes);
            Assert.IsTrue(ledger.HasInsight(ChemicalDamage));
            CollectionAssert.AreEqual(new[] { ChemicalDamage }, ledger.GetInsights());
            Assert.IsTrue(ledger.IsRecipeUnlocked(Neutralised));
            Assert.IsFalse(ledger.IsRecipeUnlocked(ReactiveGear));
        }

        [Test]
        public void ProposeInsight_Unlock_RaisesEventsAfterLedgerIsUpdated()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);
            var order = new List<string>();
            bool recipeReadyDuringInsightEvent = false;
            bool evidenceConfirmedDuringInsightEvent = false;

            ledger.OnInsightUnlocked += insight =>
            {
                order.Add("insight:" + insight.Id);
                recipeReadyDuringInsightEvent = ledger.IsRecipeUnlocked(Neutralised);
                evidenceConfirmedDuringInsightEvent = StateOf(ledger, Pitting) == EvidenceState.Confirmed;
            };
            ledger.OnRecipeUnlocked += recipe => order.Add("recipe:" + recipe.Id);

            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            CollectionAssert.AreEqual(new[] { "insight:chemical_damage", "recipe:neutralised_gear" }, order);
            Assert.IsTrue(recipeReadyDuringInsightEvent);
            Assert.IsTrue(evidenceConfirmedDuringInsightEvent);
        }

        [Test]
        public void ProposeInsight_AlwaysAvailableRecipe_RaisesNoRecipeEvent()
        {
            Assert.IsTrue(Reinforced.IsAlwaysAvailable);
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);
            var recipes = new List<RecipeDefinition>();
            ledger.OnRecipeUnlocked += recipes.Add;

            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            CollectionAssert.DoesNotContain(recipes, Reinforced);
        }

        [Test]
        public void ProposeInsight_Again_IsAlreadyKnownWithoutEvents()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });
            int raised = 0;
            ledger.OnInsightUnlocked += i => raised++;
            ledger.OnRecipeUnlocked += r => raised++;

            var result = ledger.ProposeInsight(new[] { StrapDecay, Pitting });

            Assert.AreEqual(InsightProposalOutcome.AlreadyKnown, result.Outcome);
            Assert.AreSame(ChemicalDamage, result.Insight);
            Assert.IsEmpty(result.UnlockedRecipes);
            Assert.AreEqual(0, raised);
            Assert.AreEqual(1, ledger.GetInsights().Count);
        }

        [Test]
        public void ProposeInsight_NotEnoughEvidence_IsNoConnectionAndChangesNothing()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, Scuffed);

            var result = ledger.ProposeInsight(new[] { Pitting, Scuffed });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
            Assert.IsNull(result.Insight);
            Assert.IsEmpty(ledger.GetInsights());
            Assert.AreEqual(EvidenceState.Suspected, StateOf(ledger, Pitting));
        }

        [Test]
        public void ProposeInsight_EmptyOrNull_IsNoConnection()
        {
            var ledger = NewLedger();
            Assert.AreEqual(InsightProposalOutcome.NoConnection, ledger.ProposeInsight(new EvidenceDefinition[0]).Outcome);
            Assert.AreEqual(InsightProposalOutcome.NoConnection, ledger.ProposeInsight(null).Outcome);
        }

        [Test]
        public void ProposeInsight_UncollectedEvidence_IsInvalidEvenIfItWouldMatch()
        {
            var ledger = NewLedger();
            ledger.CollectEvidence(Pitting);

            var result = ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            Assert.AreEqual(InsightProposalOutcome.InvalidEvidence, result.Outcome);
            Assert.IsFalse(ledger.HasInsight(ChemicalDamage));
            Assert.IsFalse(ledger.IsRecipeUnlocked(Neutralised));
        }

        [Test]
        public void ProposeInsight_NullEntry_IsInvalid()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);

            var result = ledger.ProposeInsight(new[] { Pitting, null, StrapDecay });

            Assert.AreEqual(InsightProposalOutcome.InvalidEvidence, result.Outcome);
            Assert.IsEmpty(ledger.GetInsights());
        }

        [Test]
        public void ProposeInsight_AClueWithNoSign_IsNotConnected_AndSaysWhy()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay, Scuffed);

            var result = ledger.ProposeInsight(new[] { Pitting, Scuffed, StrapDecay });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
            StringAssert.Contains(Scuffed.DisplayName, result.Message);
            StringAssert.Contains("no sign", result.Message);
            Assert.IsFalse(ledger.HasInsight(ChemicalDamage));
        }

        [Test]
        public void ProposeInsight_AClueThatPointsElsewhere_IsNotConnected()
        {
            // Pitting + Strap Decay complete Chemical Damage, but a Frost clue belongs to no rule of it.
            var frost = MakeEvidence("rime", EvidenceSource.Inspection, new[] { MakeTag("frost") });
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay, frost);

            var result = ledger.ProposeInsight(new[] { Pitting, StrapDecay, frost });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
            StringAssert.Contains("do not point the same way", result.Message);
            Assert.IsEmpty(ledger.GetInsights());
        }

        [Test]
        public void ProposeInsight_OneClue_ProvesNothingOnItsOwn()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting);

            var result = ledger.ProposeInsight(new[] { Pitting });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
            StringAssert.Contains("on its own", result.Message);
        }

        [Test]
        public void ProposeInsight_SharedSignButNotEnough_SaysSomethingIsMissing()
        {
            var frostTag = MakeTag("frost");
            var rime = MakeEvidence("rime", EvidenceSource.Inspection, new[] { frostTag });
            var numb = MakeEvidence("numb_fingers", EvidenceSource.Dialogue, new[] { frostTag });
            var ledger = NewLedger();
            CollectAll(ledger, rime, numb);

            var result = ledger.ProposeInsight(new[] { rime, numb });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
            StringAssert.Contains("Something is missing", result.Message);
        }

        [Test]
        public void GetSigns_GroupsCollectedCluesByTag_InFirstSeenOrder()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, Scuffed, Residue);

            var signs = ledger.GetSigns();

            CollectionAssert.AreEqual(new[] { Chemical, Blue }, signs.Select(s => s.Key));
            CollectionAssert.AreEqual(new[] { Pitting, Residue }, signs[0].Value);
            CollectionAssert.AreEqual(new[] { Residue }, signs[1].Value);
        }

        [Test]
        public void ProposeInsight_DuplicateEntries_CountOnce()
        {
            var ledger = NewLedger();
            ledger.CollectEvidence(Pitting);

            var result = ledger.ProposeInsight(new[] { Pitting, Pitting });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
        }

        [Test]
        public void ProposeInsight_SatisfiesTwo_UnlocksFirstUnknownInRosterOrder()
        {
            // Pitting (Chemical) + Residue (Chemical, Blue) satisfies both Chemical Damage and Mineral Affinity.
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, Residue);
            var proposal = new[] { Pitting, Residue };

            var first = ledger.ProposeInsight(proposal);
            var second = ledger.ProposeInsight(proposal);
            var third = ledger.ProposeInsight(proposal);

            Assert.AreEqual(InsightProposalOutcome.Unlocked, first.Outcome);
            Assert.AreSame(ChemicalDamage, first.Insight);
            Assert.AreEqual(InsightProposalOutcome.Unlocked, second.Outcome);
            Assert.AreSame(MineralAffinity, second.Insight);
            CollectionAssert.AreEqual(new[] { ReactiveGear }, second.UnlockedRecipes);
            Assert.AreEqual(InsightProposalOutcome.AlreadyKnown, third.Outcome);
            Assert.AreSame(ChemicalDamage, third.Insight);
        }

        [Test]
        public void ProposeInsight_RosterOrderDecides()
        {
            RunInsights.Clear();
            RunInsights.AddRange(new[] { MineralAffinity, ChemicalDamage });
            ApplyRosters();
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, Residue);

            Assert.AreSame(MineralAffinity, ledger.ProposeInsight(new[] { Pitting, Residue }).Insight);
        }

        [Test]
        public void ProposeInsight_InsightOutsideRunRoster_NeverUnlocks()
        {
            RunInsights.Remove(ChemicalDamage);
            ApplyRosters();
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);

            var result = ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            Assert.AreEqual(InsightProposalOutcome.NoConnection, result.Outcome);
            Assert.IsFalse(ledger.IsRecipeUnlocked(Neutralised));
        }

        [Test]
        public void Unlock_ConfirmsAllCollectedEvidenceWithTheInsightsTags()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay, Residue, Scuffed);

            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            Assert.AreEqual(EvidenceState.Confirmed, StateOf(ledger, Pitting));
            Assert.AreEqual(EvidenceState.Confirmed, StateOf(ledger, StrapDecay));
            Assert.AreEqual(EvidenceState.Confirmed, StateOf(ledger, Residue), "Not proposed, but it carries Chemical.");
            Assert.AreEqual(EvidenceState.Suspected, StateOf(ledger, Scuffed), "Noise has no tags.");
            CollectionAssert.AreEqual(new[] { Scuffed }, ledger.GetEvidence(EvidenceState.Suspected));
        }

        [Test]
        public void CollectEvidence_AfterUnlock_WithItsTag_IsConfirmedImmediately()
        {
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });
            var raised = new List<EvidenceState>();
            ledger.OnEvidenceCollected += (e, s) => raised.Add(s);

            ledger.CollectEvidence(Residue);
            ledger.CollectEvidence(Sample);

            Assert.AreEqual(EvidenceState.Confirmed, StateOf(ledger, Residue));
            Assert.AreEqual(EvidenceState.Suspected, StateOf(ledger, Sample), "Blue is not used by Chemical Damage.");
            CollectionAssert.AreEqual(new[] { EvidenceState.Confirmed, EvidenceState.Suspected }, raised);
        }

        [Test]
        public void Recognised_ConfirmsOnCollection_ButUnlocksNothing()
        {
            var ledger = NewLedger(ChemicalDamage);

            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(Sample);

            Assert.AreEqual(EvidenceState.Confirmed, StateOf(ledger, Pitting));
            Assert.AreEqual(EvidenceState.Suspected, StateOf(ledger, Sample));
            Assert.IsFalse(ledger.HasInsight(ChemicalDamage));
            Assert.IsEmpty(ledger.GetInsights());
            Assert.IsFalse(ledger.IsRecipeUnlocked(Neutralised));
        }

        [Test]
        public void Recognised_InsightCanStillBeUnlockedThisRun()
        {
            var ledger = NewLedger(ChemicalDamage, null);
            CollectAll(ledger, Pitting, StrapDecay);

            var result = ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            Assert.AreEqual(InsightProposalOutcome.Unlocked, result.Outcome);
            Assert.IsTrue(ledger.IsRecipeUnlocked(Neutralised));
        }

        [Test]
        public void Knowledge_PersistsAcrossLaterCollections()
        {
            // A later patron's evidence adds to the same ledger; earlier insights and recipes stay unlocked.
            var ledger = NewLedger();
            CollectAll(ledger, Pitting, StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            ledger.CollectEvidence(Sample);
            var result = ledger.ProposeInsight(new[] { Sample, Pitting });

            Assert.AreSame(MineralAffinity, result.Insight);
            CollectionAssert.AreEqual(new[] { ChemicalDamage, MineralAffinity }, ledger.GetInsights());
            Assert.IsTrue(ledger.IsRecipeUnlocked(Neutralised));
            Assert.IsTrue(ledger.IsRecipeUnlocked(ReactiveGear));
        }
    }
}
