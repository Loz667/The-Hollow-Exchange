using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class RavenReportServiceTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral;
        RecipeDefinition reinforced, neutralising, reactiveShield;
        EvidenceDefinition lowerHollowClue, mineralSample;
        CommissionDefinition mara;
        Economy economy;
        Reputation reputation;
        KnowledgeLedger ledger;
        RavenReportService service;
        List<RavenReport> reports;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, 40, 0);
            leather = MakeIngredient("leather", 5, 20, 10);
            extract = MakeIngredient("neutralising_extract", 15, 10, 70);
            mineral = MakeIngredient("blue_mineral", 25, 20, 30);

            reinforced = MakeRecipeWith("reinforced_shield", null, Amt(iron, 1), Amt(leather, 1));
            neutralising = MakeRecipeWith("neutralising_shield", null, Amt(iron, 1), Amt(extract, 1));
            reactiveShield = MakeRecipeWith("reactive_shield", null, Amt(iron, 1), Amt(mineral, 1), Amt(extract, 1));

            lowerHollowClue = MakeEvidence("lower_hollow_clue");
            mineralSample = MakeEvidence("blue_mineral_sample");

            mara = MakeCommission("corroded_shield", MaraWeights(), MaraTiers(), 60);

            economy = new Economy(80);
            reputation = new Reputation();
            ledger = new KnowledgeLedger(null, null);
            service = new RavenReportService(economy, reputation, ledger);

            reports = new List<RavenReport>();
            service.OnRavenReportReady += reports.Add;
        }

        static IngredientAmount Amt(IngredientDefinition ingredient, int count)
        {
            return new IngredientAmount(ingredient, count);
        }

        static StatWeight[] MaraWeights()
        {
            return new[] { new StatWeight(StatType.Durability, 0.4f), new StatWeight(StatType.ChemicalResistance, 0.6f) };
        }

        OutcomeTier[] MaraTiers()
        {
            return new[]
            {
                new OutcomeTier("Partial Failure", 0, "Shield corroded again; Mara retreated.", -1, 0, new[] { lowerHollowClue }),
                new OutcomeTier("Success", 40, "The coating worked.", 1, 0, null),
                new OutcomeTier("Strong Success", 80, "The shield reacted to the mineral.", 2, 20, new[] { mineralSample })
            };
        }

        static CraftedItem ItemOf(RecipeDefinition recipe)
        {
            return new CraftedItem(recipe, recipe.RequiredIngredients);
        }

        // ---------- applying the report ----------

        [Test]
        public void StrongSuccessPaysRewardPlusBonusRaisesReputationAndGrantsTheSample()
        {
            var result = service.Deliver(mara, ItemOf(reactiveShield));

            Assert.IsTrue(result.Success);
            var report = result.Report;
            Assert.AreEqual("Strong Success", report.TierName);
            Assert.AreEqual(88, report.Score);
            Assert.AreEqual(80, report.GoldReward); // 60 base + 20 bonus
            Assert.AreEqual(160, economy.Gold);
            Assert.AreEqual(2, reputation.Value);
            Assert.AreEqual(EvidenceStatus.Confirmed, ledger.GetStatus(mineralSample));
            CollectionAssert.AreEqual(new[] { mineralSample }, report.NewEvidence);
            Assert.AreEqual(1, reports.Count);
            Assert.AreSame(report, reports[0]);
        }

        [Test]
        public void PartialFailureStillPaysTheBaseRewardLowersReputationAndGrantsTheClue()
        {
            var report = service.Deliver(mara, ItemOf(reinforced)).Report;

            Assert.AreEqual("Partial Failure", report.TierName);
            Assert.AreEqual(60, report.GoldReward);
            Assert.AreEqual(140, economy.Gold);
            Assert.AreEqual(-1, reputation.Value);
            Assert.IsTrue(ledger.HasEvidence(lowerHollowClue));
        }

        [Test]
        public void SuccessGrantsNoEvidence()
        {
            var report = service.Deliver(mara, ItemOf(neutralising)).Report;

            Assert.AreEqual("Success", report.TierName);
            Assert.AreEqual(140, economy.Gold);
            Assert.AreEqual(1, reputation.Value);
            Assert.AreEqual(0, report.NewEvidence.Count);
            Assert.AreEqual(0, ledger.GetEvidence().Count);
        }

        [Test]
        public void NegativeGoldBonusReducesPaymentButNeverBelowZero()
        {
            var harsh = MakeCommission("harsh", MaraWeights(), new[] { new OutcomeTier("Fail", 0, "No pay.", 0, -100, null) }, 60);
            var mild = MakeCommission("mild", MaraWeights(), new[] { new OutcomeTier("Fail", 0, "Less pay.", 0, -20, null) }, 60);

            var harshReport = service.Deliver(harsh, ItemOf(reinforced)).Report;
            Assert.AreEqual(0, harshReport.GoldReward);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, economy.Log.Count);

            var mildReport = service.Deliver(mild, ItemOf(reinforced)).Report;
            Assert.AreEqual(40, mildReport.GoldReward);
            Assert.AreEqual(120, economy.Gold);
        }

        [Test]
        public void CommissionEvidenceIsGrantedForEveryTierWithoutDuplicates()
        {
            var withCommissionClue = MakeCommission("with_clue", MaraWeights(), MaraTiers(), 60, new[] { lowerHollowClue });

            var partial = service.Deliver(withCommissionClue, ItemOf(reinforced)).Report; // tier also grants it
            Assert.AreEqual(1, partial.NewEvidence.Count);

            var success = service.Deliver(withCommissionClue, ItemOf(neutralising)).Report; // only the commission grants it
            CollectionAssert.AreEqual(new[] { lowerHollowClue }, success.NewEvidence);
        }

        [Test]
        public void ReportExposesTheItemSummaryAndScoreBreakdown()
        {
            var report = service.Deliver(mara, ItemOf(reactiveShield)).Report;

            Assert.AreEqual("reactive_shield item", report.Item.Name);
            Assert.AreEqual(Enum.GetValues(typeof(StatType)).Length, report.Item.Stats.Count);
            Assert.AreEqual(3, report.Item.Ingredients.Count);
            Assert.AreEqual(2, report.Breakdown.Count);
            Assert.AreEqual(28.0, report.Breakdown[0].Contribution, 0.001);
            Assert.AreEqual("Mara", report.CustomerName);
            Assert.AreEqual("The shield reacted to the mineral.", report.ReportText);
        }

        [Test]
        public void HandlersSeeGoldReputationAndKnowledgeAlreadyUpdated()
        {
            int goldSeen = -1, reputationSeen = -99;
            bool evidenceSeen = false;
            service.OnRavenReportReady += r =>
            {
                goldSeen = economy.Gold;
                reputationSeen = reputation.Value;
                evidenceSeen = ledger.HasEvidence(mineralSample);
            };

            service.Deliver(mara, ItemOf(reactiveShield));

            Assert.AreEqual(160, goldSeen);
            Assert.AreEqual(2, reputationSeen);
            Assert.IsTrue(evidenceSeen);
        }

        // ---------- preview and refusals ----------

        [Test]
        public void PreviewChangesNothing()
        {
            var preview = service.Preview(mara, ItemOf(reactiveShield));

            Assert.IsTrue(preview.Success);
            Assert.AreEqual(80, preview.Report.GoldReward);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, reputation.Value);
            Assert.AreEqual(0, ledger.GetEvidence().Count);
            Assert.AreEqual(0, reports.Count);

            service.Deliver(mara, ItemOf(reactiveShield));
            Assert.AreEqual(160, economy.Gold);
        }

        [Test]
        public void InvalidInputsAreRefusedWithoutChangingAnything()
        {
            var noCommission = service.Deliver(null, ItemOf(reinforced));
            var noItem = service.Deliver(mara, null);

            Assert.AreEqual(ReportFailure.InvalidCommission, noCommission.Reason);
            Assert.AreEqual(ReportFailure.InvalidItem, noItem.Reason);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, reputation.Value);
            Assert.AreEqual(0, reports.Count);
        }

        [Test]
        public void ScoreWithNoCoveringTierIsRefusedWithoutChangingAnything()
        {
            var highBar = MakeCommission("high_bar", MaraWeights(), new[] { new OutcomeTier("Success", 50, "It worked.", 1, 0, null) });

            var result = service.Deliver(highBar, ItemOf(reinforced)); // scores 30

            Assert.AreEqual(ReportFailure.NoMatchingTier, result.Reason);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, reports.Count);
        }

        [Test]
        public void PaymentFailureLeavesEverythingUnchanged()
        {
            var richEconomy = new Economy(int.MaxValue);
            var richService = new RavenReportService(richEconomy, reputation, ledger);
            int events = 0;
            richService.OnRavenReportReady += r => events++;

            var result = richService.Deliver(mara, ItemOf(reactiveShield));

            Assert.AreEqual(ReportFailure.PaymentFailed, result.Reason);
            Assert.AreEqual(int.MaxValue, richEconomy.Gold);
            Assert.AreEqual(0, reputation.Value);
            Assert.AreEqual(0, ledger.GetEvidence().Count);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void ConstructorRejectsMissingServices()
        {
            Assert.Throws<ArgumentNullException>(() => new RavenReportService(null, reputation, ledger));
            Assert.Throws<ArgumentNullException>(() => new RavenReportService(economy, null, ledger));
            Assert.Throws<ArgumentNullException>(() => new RavenReportService(economy, reputation, null));
        }
    }
}
