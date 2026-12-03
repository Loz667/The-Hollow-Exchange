using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>The seed content matches the design, and the core rules hold on it.</summary>
    public class SeedContentTests : SeedTestBase
    {
        // ---------- the content itself ----------

        [Test]
        public void SeedContentPassesValidationWithNoIssues()
        {
            var report = ContentValidator.Validate(Seed.All);

            foreach (var issue in report.Issues) Assert.Fail(issue.Severity + ": " + issue.Message);
            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(0, report.WarningCount);
        }

        [Test]
        public void SeedContentMatchesTheDesignNumbers()
        {
            Assert.AreEqual(10, Seed.Iron.BasePrice);
            Assert.AreEqual(40, Seed.Iron.GetStat(StatType.Durability));
            Assert.AreEqual(0, Seed.Iron.GetStat(StatType.ChemicalResistance));

            Assert.AreEqual(5, Seed.Leather.BasePrice);
            Assert.AreEqual(20, Seed.Leather.GetStat(StatType.Durability));
            Assert.AreEqual(10, Seed.Leather.GetStat(StatType.ChemicalResistance));

            Assert.AreEqual(15, Seed.NeutralisingExtract.BasePrice);
            Assert.AreEqual(10, Seed.NeutralisingExtract.GetStat(StatType.Durability));
            Assert.AreEqual(70, Seed.NeutralisingExtract.GetStat(StatType.ChemicalResistance));

            Assert.AreEqual(25, Seed.BlueMineral.BasePrice);
            Assert.AreEqual(20, Seed.BlueMineral.GetStat(StatType.Durability));
            Assert.AreEqual(30, Seed.BlueMineral.GetStat(StatType.ChemicalResistance));

            var commission = Seed.CorrodedShield;
            Assert.AreEqual("Mara", commission.CustomerName);
            Assert.AreEqual(60, commission.BaseReward);
            Assert.AreEqual(2, commission.StatWeights.Count);
            Assert.AreEqual(StatType.Durability, commission.StatWeights[0].Stat);
            Assert.AreEqual(0.4f, commission.StatWeights[0].Weight, 0.0001f);
            Assert.AreEqual(StatType.ChemicalResistance, commission.StatWeights[1].Stat);
            Assert.AreEqual(0.6f, commission.StatWeights[1].Weight, 0.0001f);

            Assert.AreEqual(3, commission.OutcomeTable.Count);
            Assert.AreEqual(0, commission.OutcomeTable[0].MinScore);
            Assert.AreEqual(40, commission.OutcomeTable[1].MinScore);
            Assert.AreEqual(80, commission.OutcomeTable[2].MinScore);
            Assert.AreEqual(-1, commission.OutcomeTable[0].ReputationDelta);
            Assert.AreEqual(1, commission.OutcomeTable[1].ReputationDelta);
            Assert.AreEqual(2, commission.OutcomeTable[2].ReputationDelta);
            Assert.AreEqual(20, commission.OutcomeTable[2].GoldBonus);

            Assert.AreEqual(80, Seed.RunSetup.StartingGold);
            Assert.AreEqual(2, Seed.RunSetup.StartingInventory.Count);
            Assert.AreSame(Seed.Iron, Seed.RunSetup.StartingInventory[0].Ingredient);
            Assert.AreEqual(1, Seed.RunSetup.StartingInventory[0].Count);
            Assert.AreSame(Seed.Leather, Seed.RunSetup.StartingInventory[1].Ingredient);
            Assert.AreEqual(1, Seed.RunSetup.StartingInventory[1].Count);
        }

        [Test]
        public void BuildingAgainUpdatesTheSameAssetsInPlace()
        {
            var second = SeedContentBuilder.Build(Source);

            Assert.AreSame(Seed.Iron, second.Iron);
            Assert.AreSame(Seed.CorrodedShield, second.CorrodedShield);
            Assert.AreSame(Seed.RunSetup, second.RunSetup);
            Assert.AreSame(second.CorrodedShield, second.RunSetup.Commissions[0]);
            Assert.IsTrue(ContentValidator.Validate(second.All).IsValid);
        }

        // ---------- insight unlock rules ----------

        [Test]
        public void ChemicalDamageNeedsBothConfirmedClues()
        {
            var knowledge = StartRun().Session.Knowledge;

            knowledge.CollectEvidence(Seed.Corrosion);
            Assert.AreEqual(InsightOutcome.None, knowledge.LinkEvidence(Seed.Corrosion, Seed.StrapDecay).Outcome); // strap not found

            knowledge.CollectEvidence(Seed.StrapDecay, EvidenceStatus.Suspected);
            Assert.AreEqual(InsightOutcome.None, knowledge.LinkEvidence(Seed.Corrosion, Seed.StrapDecay).Outcome); // only suspected

            knowledge.CollectEvidence(Seed.StrapDecay);
            var result = knowledge.LinkEvidence(Seed.Corrosion, Seed.StrapDecay);
            Assert.AreEqual(InsightOutcome.Unlocked, result.Outcome);
            Assert.AreSame(Seed.ChemicalDamage, result.Insight);
        }

        [Test]
        public void BlueResidueUpgradesChemicalDamageWhicheverOrderItIsFound()
        {
            var linkedFirst = StartRun().Session.Knowledge;
            linkedFirst.CollectEvidence(Seed.Corrosion);
            linkedFirst.CollectEvidence(Seed.StrapDecay);
            linkedFirst.LinkEvidence(Seed.Corrosion, Seed.StrapDecay);
            Assert.IsFalse(linkedFirst.HasInsight(Seed.ReactiveMineralSource));
            linkedFirst.CollectEvidence(Seed.BlueResidue);
            Assert.IsTrue(linkedFirst.HasInsight(Seed.ReactiveMineralSource));

            var residueFirst = StartRun().Session.Knowledge;
            residueFirst.CollectEvidence(Seed.BlueResidue);
            Assert.IsFalse(residueFirst.HasInsight(Seed.ReactiveMineralSource)); // not without Chemical Damage
            residueFirst.CollectEvidence(Seed.Corrosion);
            residueFirst.CollectEvidence(Seed.StrapDecay);
            residueFirst.LinkEvidence(Seed.Corrosion, Seed.StrapDecay);
            Assert.IsTrue(residueFirst.HasInsight(Seed.ChemicalDamage));
            Assert.IsTrue(residueFirst.HasInsight(Seed.ReactiveMineralSource));
        }

        // ---------- recipe locking ----------

        [Test]
        public void OnlyTheReinforcedShieldIsUnlockedAtTheStart()
        {
            var session = StartRun().Session;

            CollectionAssert.AreEqual(new[] { Seed.ReinforcedShield }, session.Knowledge.GetUnlockedRecipes());

            var availability = session.Crafting.GetAvailableRecipes();
            Assert.AreEqual(RecipeStatus.Available, availability[0].Status); // starting stock covers it
            Assert.AreEqual(RecipeStatus.Locked, availability[1].Status);
            Assert.AreSame(Seed.ChemicalDamage, availability[1].MissingInsight);
            Assert.AreEqual(RecipeStatus.Locked, availability[2].Status);
            Assert.AreSame(Seed.ReactiveMineralSource, availability[2].MissingInsight);
        }

        [Test]
        public void RecipesUnlockWithTheirInsights()
        {
            var run = StartRun();
            var knowledge = run.Session.Knowledge;

            UnlockChemicalDamage(run);
            Assert.IsTrue(knowledge.IsRecipeUnlocked(Seed.NeutralisingShield));
            Assert.IsFalse(knowledge.IsRecipeUnlocked(Seed.ReactiveShield));

            knowledge.CollectEvidence(Seed.BlueResidue);
            Assert.IsTrue(knowledge.IsRecipeUnlocked(Seed.ReactiveShield));
            Assert.IsTrue(knowledge.IsRecipeUnlocked(Seed.NeutralisingShield)); // the upgrade keeps the base recipe
        }

        [Test]
        public void ALockedRecipeCannotBeCraftedEvenWithItsIngredients()
        {
            var session = StartRun().Session;
            Assert.IsTrue(session.Supplier.Buy(Seed.NeutralisingExtract, 1).Success);

            var result = session.Crafting.Craft(Seed.NeutralisingShield);

            Assert.AreEqual(CraftFailure.RecipeLocked, result.Reason);
            Assert.AreEqual(1, session.Inventory.Count(Seed.NeutralisingExtract));
            Assert.AreEqual(1, session.Inventory.Count(Seed.Iron));
        }

        // ---------- crafting stat maths ----------

        [Test]
        public void SeedRecipesProduceTheDesignStats()
        {
            var reinforced = new CraftedItem(Seed.ReinforcedShield, Seed.ReinforcedShield.RequiredIngredients);
            var neutralising = new CraftedItem(Seed.NeutralisingShield, Seed.NeutralisingShield.RequiredIngredients);
            var reactive = new CraftedItem(Seed.ReactiveShield, Seed.ReactiveShield.RequiredIngredients);

            Assert.AreEqual(60, reinforced.GetStat(StatType.Durability));
            Assert.AreEqual(10, reinforced.GetStat(StatType.ChemicalResistance));
            Assert.AreEqual(50, neutralising.GetStat(StatType.Durability));
            Assert.AreEqual(70, neutralising.GetStat(StatType.ChemicalResistance));
            Assert.AreEqual(70, reactive.GetStat(StatType.Durability));
            Assert.AreEqual(100, reactive.GetStat(StatType.ChemicalResistance));
        }

        [Test]
        public void CraftingTheReinforcedShieldUsesUpTheStartingStock()
        {
            var session = StartRun().Session;

            var result = session.Crafting.Craft(Seed.ReinforcedShield);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(0, session.Inventory.Count(Seed.Iron));
            Assert.AreEqual(0, session.Inventory.Count(Seed.Leather));
            Assert.AreEqual(80, session.Economy.Gold); // crafting costs no gold
        }

        // ---------- economy ----------

        [Test]
        public void StartingStateAndSupplierMatchTheDesign()
        {
            var session = StartRun().Session;

            Assert.AreEqual(80, session.Economy.Gold);
            Assert.AreEqual(1, session.Inventory.Count(Seed.Iron));
            Assert.AreEqual(1, session.Inventory.Count(Seed.Leather));
            Assert.AreEqual(0, session.Inventory.Count(Seed.NeutralisingExtract));
            Assert.AreEqual(4, session.Supplier.Catalogue.Count);
            Assert.AreEqual(10, session.Supplier.GetUnitPrice(Seed.Iron));
            Assert.AreEqual(5, session.Supplier.GetUnitPrice(Seed.Leather));
            Assert.AreEqual(15, session.Supplier.GetUnitPrice(Seed.NeutralisingExtract));
            Assert.AreEqual(25, session.Supplier.GetUnitPrice(Seed.BlueMineral));
        }

        [Test]
        public void PurchasesAndSpendingBeyondTheBalanceAreRejected()
        {
            var session = StartRun().Session;

            var purchase = session.Supplier.Buy(Seed.Iron, 9); // 90 gold, have 80
            Assert.AreEqual(TransactionFailure.InsufficientGold, purchase.Reason);

            Assert.AreEqual(TransactionFailure.InsufficientGold, session.Economy.Spend(81, "Too much").Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, session.Economy.Spend(0, "Nothing").Reason);

            Assert.AreEqual(80, session.Economy.Gold);
            Assert.AreEqual(0, session.Economy.Log.Count);
            Assert.AreEqual(1, session.Inventory.Count(Seed.Iron));
        }
    }
}
