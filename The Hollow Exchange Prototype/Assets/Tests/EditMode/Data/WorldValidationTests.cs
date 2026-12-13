using NUnit.Framework;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class WorldValidationTests : WorldTestBase
    {
        // ---------- the baseline ----------

        [Test]
        public void TheMiniWorldIsValidWithNoWarnings()
        {
            var report = Validate();

            foreach (var issue in report.Issues) Assert.Fail(issue.Severity + ": " + issue.Message);
            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(0, report.WarningCount);
        }

        // ---------- ids and single definitions ----------

        [Test]
        public void DuplicateIdsOfTheSameTypeAreErrors()
        {
            MakeTag("chemical");

            var report = Validate();

            Assert.IsFalse(report.IsValid);
            Assert.AreEqual(2, report.ErrorCount); // both copies are flagged
        }

        [Test]
        public void TheSameIdOnDifferentTypesIsAllowed()
        {
            MakeEvidence("chemical");

            Assert.IsTrue(Validate().IsValid);
        }

        [Test]
        public void NoiseWithTagsIsAnError()
        {
            MakeEvidence("bad_noise", EvidenceSource.Inspection, new[] { Chemical }, noise: true);

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void AnInsightWithoutRulesIsAnError()
        {
            MakeInsight("empty", new InsightRule[0]);

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void AnInsightRuleNeedsTagsAndAPositiveCount()
        {
            MakeInsight("no_count", new[] { new InsightRule(Chemical, 0) });
            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void AnInsightRuleWithNoTagsIsAnError()
        {
            MakeInsight("no_tags", new[] { new InsightRule(new TagDefinition[0], 1) });

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void ABoonThatGrantsAnIngredientNeedsOne()
        {
            MakeBoon("bad_grant", BoonEffectType.GrantIngredient, 2);

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void UnlocksThatAddThingsNeedWhatTheyAdd()
        {
            MakeUnlock("no_boon", UnlockEffectType.AddBoonToPool);
            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void AnUnlockThatAddsAPatronNeedsOne()
        {
            MakeUnlock("no_patron", UnlockEffectType.AddPatronToPool);

            Assert.IsFalse(Validate().IsValid);
        }

        // ---------- causes, patrons and links ----------

        [Test]
        public void ACauseWhoseCoreEvidenceCannotUnlockItsDiagnosisIsAnError()
        {
            MakeCause("weak", new[] { Pitting }, null, ChemicalDamage, AcidSeep, CorrodedDepths, PaleClue);

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void AnInsightAndCauseThatDisagreeAboutTheDiagnosisIsAnError()
        {
            var other = MakeCause("other", new[] { Pitting, StrapDecay }, null, MineralAffinity, AcidSeep, CorrodedDepths, PaleClue);
            ChemicalDamage.SetDiagnosesCause(other);

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void ADiscoveryTagWithoutDiscoveryEvidenceIsAnError()
        {
            MakeCause("half", new[] { Pitting, StrapDecay }, null, ChemicalDamage, AcidSeep, CorrodedDepths, PaleClue, Reactive, null);

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void CoreDialogueEvidenceWithoutALineIsAnError()
        {
            var cause = MakeCause("talky_core", new[] { Pitting, StrapDecay }, null, ChemicalDamage, AcidSeep, CorrodedDepths, PaleClue);
            MakePatron("mute", new[] { cause }); // no dialogue lines

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void OptionalDialogueEvidenceWithoutALineIsOnlyAWarning()
        {
            var talkative = MakeEvidence("talkative", EvidenceSource.Dialogue, new[] { Chemical });
            var cause = MakeCause("talky_optional", new[] { Pitting, Residue }, new[] { talkative }, ChemicalDamage,
                AcidSeep, CorrodedDepths, PaleClue);
            MakePatron("mute", new[] { cause });

            var report = Validate();

            Assert.IsTrue(report.IsValid);
            Assert.GreaterOrEqual(report.WarningCount, 1);
        }

        [Test]
        public void AnInsightThatListsARecipeWithADifferentUnlockInsightIsAnError()
        {
            ChemicalDamage.SetUnlockedRecipes(new[] { Neutralised, Reinforced }); // Reinforced is always available

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void ARecipeMissingFromItsInsightsListIsOnlyAWarning()
        {
            ChemicalDamage.SetUnlockedRecipes(new RecipeDefinition[0]);

            var report = Validate();

            Assert.IsTrue(report.IsValid);
            Assert.GreaterOrEqual(report.WarningCount, 1);
        }

        // ---------- the run and its roster ----------

        [Test]
        public void ARecipeWhoseInsightIsNotInTheRunIsAnError()
        {
            var orphan = MakeInsight("orphan", new[] { new InsightRule(Chemical, 2) });
            RunRecipes.Add(MakeRecipe("needs_orphan", orphan, new[] { Amt(Iron, 1) }));
            ApplyRosters();

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void AnInsightNoCauseCanSupplyEvidenceForIsAWarning()
        {
            RunInsights.Add(MakeInsight("impossible", new[] { new InsightRule(Reactive, 1) }));
            ApplyRosters();

            var report = Validate();

            Assert.IsTrue(report.IsValid);
            Assert.GreaterOrEqual(report.WarningCount, 1);
        }

        [Test]
        public void ARecipeIngredientThePlayerCanNeverGetIsAWarning()
        {
            var unobtainium = MakeIngredient("unobtainium", 99, durability: 90);
            RunRecipes.Add(MakeRecipe("unobtainable", null, new[] { Amt(unobtainium, 1) }));
            ApplyRosters();

            var report = Validate();

            Assert.IsTrue(report.IsValid);
            Assert.GreaterOrEqual(report.WarningCount, 1);
        }

        [Test]
        public void ACauseWhoseDiagnosisIsNotInTheRunInsightsIsAnError()
        {
            RunInsights.Remove(ChemicalDamage);
            ApplyRosters();

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void RunNumbersOutOfRangeAreErrors()
        {
            Run.SetNumbers(patronCount: 0, survivedRewardFraction: 1.5f);

            var report = Validate();

            Assert.IsFalse(report.IsValid);
            Assert.GreaterOrEqual(report.ErrorCount, 2);
        }

        [Test]
        public void ASmallPatronPoolIsAWarning()
        {
            Run.SetNumbers(patronCount: 3, boonChoicesPerPick: 2);

            var report = Validate();

            Assert.IsTrue(report.IsValid);
            Assert.GreaterOrEqual(report.WarningCount, 1);
        }

        [Test]
        public void NoiseEvidencePoolMustOnlyContainNoise()
        {
            RunNoise.Add(Pitting);
            ApplyRosters();

            Assert.IsFalse(Validate().IsValid);
        }

        [Test]
        public void ARunNeedsABaseIngredient()
        {
            Run.SetRosters(RunHazards, RunNoise, RunBoons, RunPatrons, RunInventory, RunInsights, RunRecipes,
                RunSupplier, null, RunUnlocks);

            Assert.IsFalse(Validate().IsValid);
        }
    }
}
