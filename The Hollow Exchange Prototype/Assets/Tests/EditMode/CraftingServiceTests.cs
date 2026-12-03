using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class CraftingServiceTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral;
        EvidenceDefinition corrosion, strap, blue;
        InsightDefinition chemical, reactive;
        RecipeDefinition reinforced, neutralising, reactiveShield;
        Inventory inventory;
        KnowledgeLedger ledger;
        CraftingService crafting;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, 40, 0);
            leather = MakeIngredient("leather", 5, 20, 10);
            extract = MakeIngredient("neutralising_extract", 15, 10, 70);
            mineral = MakeIngredient("blue_mineral", 25, 20, 30);

            corrosion = MakeEvidence("corrosion");
            strap = MakeEvidence("strap_decay");
            blue = MakeEvidence("blue_residue", true);

            reactive = MakeInsight("reactive_mineral_source", new EvidenceDefinition[0]);
            chemical = MakeInsight("chemical_damage", new[] { corrosion, strap }, new[] { blue }, reactive);

            reinforced = MakeRecipeWith("reinforced_shield", null, Amt(iron, 1), Amt(leather, 1));
            neutralising = MakeRecipeWith("neutralising_shield", chemical, Amt(iron, 1), Amt(extract, 1));
            reactiveShield = MakeRecipeWith("reactive_shield", reactive, Amt(iron, 1), Amt(mineral, 1), Amt(extract, 1));

            inventory = new Inventory();
            var all = new[] { reinforced, neutralising, reactiveShield };
            ledger = new KnowledgeLedger(new[] { chemical, reactive }, all);
            crafting = new CraftingService(inventory, ledger, all);
        }

        static IngredientAmount Amt(IngredientDefinition ingredient, int count)
        {
            return new IngredientAmount(ingredient, count);
        }

        void Stock(IngredientDefinition ingredient, int count)
        {
            inventory.Add(ingredient, count);
        }

        void UnlockChemicalDamage()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);
        }

        void UnlockReactiveSource()
        {
            UnlockChemicalDamage();
            ledger.CollectEvidence(blue);
        }

        // ---------- crafting the seed recipes ----------

        [Test]
        public void ReinforcedShieldConsumesIngredientsAndHasSeedStats()
        {
            Stock(iron, 1);
            Stock(leather, 1);

            var result = crafting.Craft(reinforced);

            Assert.IsTrue(result.Success);
            Assert.AreSame(reinforced, result.Item.Recipe);
            Assert.AreEqual(60, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(10, result.Item.GetStat(StatType.ChemicalResistance));
            Assert.AreEqual(0, inventory.Count(iron));
            Assert.AreEqual(0, inventory.Count(leather));
        }

        [Test]
        public void NeutralisingShieldHasSeedStats()
        {
            UnlockChemicalDamage();
            Stock(iron, 1);
            Stock(extract, 1);

            var result = crafting.Craft(neutralising);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(50, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(70, result.Item.GetStat(StatType.ChemicalResistance));
        }

        [Test]
        public void ReactiveShieldHasSeedStats()
        {
            UnlockReactiveSource();
            Stock(iron, 1);
            Stock(mineral, 1);
            Stock(extract, 1);

            var result = crafting.Craft(reactiveShield);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(70, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(100, result.Item.GetStat(StatType.ChemicalResistance));
        }

        // ---------- refusals ----------

        [Test]
        public void LockedRecipeIsRefusedAndNothingIsConsumed()
        {
            Stock(iron, 1);
            Stock(extract, 1);

            var result = crafting.Craft(neutralising);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(CraftFailure.RecipeLocked, result.Reason);
            Assert.IsNull(result.Item);
            Assert.AreEqual(1, inventory.Count(iron));
            Assert.AreEqual(1, inventory.Count(extract));
        }

        [Test]
        public void MissingIngredientsAreRefusedListedAndNothingIsConsumed()
        {
            Stock(iron, 1);

            var result = crafting.Craft(reinforced);

            Assert.AreEqual(CraftFailure.MissingIngredients, result.Reason);
            Assert.AreEqual(1, result.Missing.Count);
            Assert.AreSame(leather, result.Missing[0].Ingredient);
            Assert.AreEqual(1, result.Missing[0].Count);
            Assert.AreEqual(1, inventory.Count(iron));
        }

        [Test]
        public void MissingCountsAreReportedAsTheShortfall()
        {
            var twoIron = MakeRecipeWith("two_iron", null, Amt(iron, 2));
            Stock(iron, 1);

            var result = crafting.Craft(twoIron);

            Assert.AreEqual(CraftFailure.MissingIngredients, result.Reason);
            Assert.AreEqual(1, result.Missing[0].Count);
            Assert.AreEqual(1, inventory.Count(iron));
        }

        [Test]
        public void SelectionThatDoesNotMatchTheRecipeIsRefused()
        {
            Stock(iron, 2);
            Stock(leather, 1);
            Stock(extract, 1);

            var wrongIngredient = crafting.Craft(reinforced, new[] { Amt(iron, 1), Amt(extract, 1) });
            var wrongCount = crafting.Craft(reinforced, new[] { Amt(iron, 2), Amt(leather, 1) });
            var extraItem = crafting.Craft(reinforced, new[] { Amt(iron, 1), Amt(leather, 1), Amt(extract, 1) });
            var tooFew = crafting.Craft(reinforced, new[] { Amt(iron, 1) });
            var empty = crafting.Craft(reinforced, new IngredientAmount[0]);
            var none = crafting.Craft(reinforced, null);
            var nullEntry = crafting.Craft(reinforced, new[] { Amt(null, 1), Amt(leather, 1) });
            var zeroCount = crafting.Craft(reinforced, new[] { Amt(iron, 0), Amt(leather, 1) });

            foreach (var result in new[] { wrongIngredient, wrongCount, extraItem, tooFew, empty, none, nullEntry, zeroCount })
                Assert.AreEqual(CraftFailure.IngredientMismatch, result.Reason);

            Assert.AreEqual(2, inventory.Count(iron));
            Assert.AreEqual(1, inventory.Count(leather));
            Assert.AreEqual(1, inventory.Count(extract));
        }

        [Test]
        public void NullRecipeIsRefused()
        {
            Assert.AreEqual(CraftFailure.InvalidRecipe, crafting.Craft(null).Reason);
            Assert.AreEqual(CraftFailure.InvalidRecipe, crafting.Craft(null, new[] { Amt(iron, 1) }).Reason);
        }

        // ---------- selection details ----------

        [Test]
        public void SelectionOrderAndSplitEntriesDoNotMatter()
        {
            var twoIron = MakeRecipeWith("two_iron", null, Amt(iron, 2));
            Stock(iron, 3);
            Stock(leather, 1);

            Assert.IsTrue(crafting.Craft(reinforced, new[] { Amt(leather, 1), Amt(iron, 1) }).Success);
            Assert.IsTrue(crafting.Craft(twoIron, new[] { Amt(iron, 1), Amt(iron, 1) }).Success);
            Assert.AreEqual(0, inventory.Count(iron));
        }

        // ---------- stat maths ----------

        [Test]
        public void StatsAreCappedAtOneHundred()
        {
            var heavy = MakeRecipeWith("heavy", null, Amt(iron, 3)); // 3 x 40 = 120
            Stock(iron, 3);

            var result = crafting.Craft(heavy);

            Assert.AreEqual(100, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(0, result.Item.GetStat(StatType.ChemicalResistance));
        }

        [Test]
        public void NegativeStatsAreClampedToZero()
        {
            var rust = MakeIngredient("rust", 1, -30, 0);
            var rusty = MakeRecipeWith("rusty", null, Amt(rust, 1));
            Stock(rust, 1);

            Assert.AreEqual(0, crafting.Craft(rusty).Item.GetStat(StatType.Durability));
        }

        [Test]
        public void CraftedItemListsEveryStatAndTheIngredientsUsed()
        {
            var item = new CraftedItem(reinforced, new[] { Amt(iron, 1), Amt(leather, 1) });

            Assert.AreEqual(Enum.GetValues(typeof(StatType)).Length, item.Stats.Count);
            Assert.AreEqual(2, item.Ingredients.Count);
            Assert.AreEqual("reinforced_shield item", item.Name);
            Assert.AreEqual(60, item.GetStat(StatType.Durability));
        }

        [Test]
        public void CraftedItemRequiresARecipe()
        {
            Assert.Throws<ArgumentNullException>(() => new CraftedItem(null, new[] { Amt(iron, 1) }));
        }

        // ---------- events ----------

        [Test]
        public void SuccessfulCraftRaisesAnEventAndRefusalDoesNot()
        {
            var crafted = new List<CraftedItem>();
            crafting.OnItemCrafted += crafted.Add;

            crafting.Craft(reinforced); // nothing in stock
            Assert.AreEqual(0, crafted.Count);

            Stock(iron, 1);
            Stock(leather, 1);
            var result = crafting.Craft(reinforced);

            Assert.AreEqual(1, crafted.Count);
            Assert.AreSame(result.Item, crafted[0]);
        }

        // ---------- cost and availability ----------

        [Test]
        public void CostIsTheSumOfIngredientBasePrices()
        {
            Assert.AreEqual(15, crafting.GetCost(reinforced));
            Assert.AreEqual(25, crafting.GetCost(neutralising));
            Assert.AreEqual(50, crafting.GetCost(reactiveShield));
            Assert.AreEqual(0, crafting.GetCost(null));
        }

        [Test]
        public void AvailabilityListsEveryRecipeInCatalogueOrder()
        {
            var list = crafting.GetAvailableRecipes();

            Assert.AreEqual(3, list.Count);
            Assert.AreSame(reinforced, list[0].Recipe);
            Assert.AreSame(neutralising, list[1].Recipe);
            Assert.AreSame(reactiveShield, list[2].Recipe);
            Assert.AreEqual(15, list[0].Cost);
        }

        [Test]
        public void LockedTakesPriorityAndNamesTheMissingInsight()
        {
            Stock(iron, 1);
            Stock(extract, 1); // owns everything neutralising needs, but has not unlocked it

            var list = crafting.GetAvailableRecipes();

            Assert.AreEqual(RecipeStatus.Locked, list[1].Status);
            Assert.AreSame(chemical, list[1].MissingInsight);
            Assert.AreEqual(RecipeStatus.Locked, list[2].Status);
            Assert.AreSame(reactive, list[2].MissingInsight);
        }

        [Test]
        public void StatusMovesFromMissingIngredientsToAvailableAsStockArrives()
        {
            UnlockChemicalDamage();
            Stock(iron, 1);

            var before = crafting.GetAvailableRecipes();
            Assert.AreEqual(RecipeStatus.MissingIngredients, before[0].Status); // reinforced: no leather
            Assert.AreEqual(RecipeStatus.MissingIngredients, before[1].Status); // neutralising: no extract
            Assert.AreSame(extract, before[1].MissingIngredients[0].Ingredient);
            Assert.IsNull(before[1].MissingInsight);

            Stock(extract, 1);
            Stock(leather, 1);

            var after = crafting.GetAvailableRecipes();
            Assert.AreEqual(RecipeStatus.Available, after[0].Status);
            Assert.AreEqual(RecipeStatus.Available, after[1].Status);
            Assert.AreEqual(0, after[1].MissingIngredients.Count);
        }

        [Test]
        public void CatalogueIgnoresNullsAndDuplicates()
        {
            var tidy = new CraftingService(inventory, ledger, new[] { reinforced, null, reinforced });
            Assert.AreEqual(1, tidy.GetAvailableRecipes().Count);
        }

        [Test]
        public void ConstructorRejectsMissingServices()
        {
            Assert.Throws<ArgumentNullException>(() => new CraftingService(null, ledger, null));
            Assert.Throws<ArgumentNullException>(() => new CraftingService(inventory, null, null));
        }
    }
}
