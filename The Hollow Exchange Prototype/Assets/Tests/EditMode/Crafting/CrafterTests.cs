using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 6: crafting, recipe statuses and cost previews against the test world.</summary>
    public sealed class CrafterTests : WorldTestBase
    {
        // Vendor roster [Leather, Extract] with base Iron, all always stocked. These draws give multipliers 100% for
        // Iron (price 10), 80% for Leather (price 4) and 120% for Extract (price 18).
        static readonly int[] SupplierDraws = { 1, 0, 2 };

        RunState state;
        Inventory inventory;
        KnowledgeLedger ledger;
        Supplier supplier;
        Crafter crafter;

        [SetUp]
        public void BuildCrafter()
        {
            var streams = new FixedRandomStreams().With(RandomPurpose.Supplier, new FixedRandomSource(SupplierDraws));
            state = new RunState(Run, 1, streams);
            inventory = new Inventory(Run.StartingInventory);
            ledger = new KnowledgeLedger(Run);
            supplier = new Supplier(state, new Economy(state), inventory, new GameStateMachine());
            crafter = new Crafter(Run, inventory, ledger, supplier);
        }

        void UnlockChemicalDamage()
        {
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            Assert.IsTrue(ledger.ProposeInsight(new[] { Pitting, StrapDecay }).IsUnlocked);
        }

        void AssertStartingInventoryUntouched()
        {
            Assert.AreEqual(1, inventory.Count(Iron));
            Assert.AreEqual(1, inventory.Count(Leather));
        }

        // ---------- construction ----------

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new Crafter(null, inventory, ledger, supplier));
            Assert.Throws<ArgumentNullException>(() => new Crafter(Run, null, ledger, supplier));
            Assert.Throws<ArgumentNullException>(() => new Crafter(Run, inventory, null, supplier));
            Assert.Throws<ArgumentNullException>(() => new Crafter(Run, inventory, ledger, null));
        }

        // ---------- crafting ----------

        [Test]
        public void Craft_AlwaysAvailableRecipe_ConsumesIngredientsAndReturnsItem()
        {
            var crafted = new List<CraftedItem>();
            crafter.OnItemCrafted += crafted.Add;

            var result = crafter.Craft(Reinforced);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(CraftFailure.None, result.Failure);
            Assert.AreSame(Reinforced, result.Item.Recipe);
            Assert.AreEqual(60, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(10, result.Item.GetStat(StatType.ChemicalResistance));
            Assert.AreEqual(0, result.Item.GetStat(StatType.Stability));
            Assert.IsEmpty(result.Item.OutputTags);
            CollectionAssert.AreEquivalent(new[] { Iron, Leather }, result.Item.Ingredients.Select(i => i.Ingredient));
            Assert.AreEqual(0, inventory.Count(Iron));
            Assert.AreEqual(0, inventory.Count(Leather));
            CollectionAssert.AreEqual(new[] { result.Item }, crafted);
        }

        [Test]
        public void Craft_SelectionInAnyOrder_Succeeds()
        {
            var result = crafter.Craft(Reinforced, new[] { Amt(Leather, 1), Amt(Iron, 1) });
            Assert.IsTrue(result.Success, result.Message);
        }

        [Test]
        public void Craft_SelectionSplitIntoEntries_IsAddedTogether()
        {
            var doubleIron = MakeRecipe("double_iron", null, new[] { Amt(Iron, 2) });
            RunRecipes.Add(doubleIron);
            ApplyRosters();
            inventory.Add(Iron, 1);

            var result = crafter.Craft(doubleIron, new[] { Amt(Iron, 1), Amt(Iron, 1) });

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(80, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(0, inventory.Count(Iron));
        }

        static IEnumerable<TestCaseData> WrongSelections()
        {
            yield return new TestCaseData("missing leather");
            yield return new TestCaseData("extra extract");
            yield return new TestCaseData("two iron");
            yield return new TestCaseData("null list");
            yield return new TestCaseData("null ingredient");
            yield return new TestCaseData("zero count");
        }

        IngredientAmount[] Selection(string name)
        {
            switch (name)
            {
                case "missing leather": return new[] { Amt(Iron, 1) };
                case "extra extract": return new[] { Amt(Iron, 1), Amt(Leather, 1), Amt(Extract, 1) };
                case "two iron": return new[] { Amt(Iron, 2), Amt(Leather, 1) };
                case "null list": return null;
                case "null ingredient": return new[] { Amt(Iron, 1), Amt(Leather, 1), Amt(null, 1) };
                case "zero count": return new[] { Amt(Iron, 1), Amt(Leather, 1), Amt(Extract, 0) };
                default: throw new ArgumentException(name);
            }
        }

        [TestCaseSource(nameof(WrongSelections))]
        public void Craft_WrongSelection_IsRefusedAndConsumesNothing(string selection)
        {
            int raised = 0;
            crafter.OnItemCrafted += item => raised++;

            var result = crafter.Craft(Reinforced, Selection(selection));

            Assert.IsFalse(result.Success);
            Assert.AreEqual(CraftFailure.WrongIngredients, result.Failure);
            Assert.IsNull(result.Item);
            Assert.AreEqual(0, raised);
            AssertStartingInventoryUntouched();
        }

        [Test]
        public void Craft_LockedRecipe_IsRefusedAndNamesTheInsight()
        {
            inventory.Add(Extract, 1);

            var result = crafter.Craft(Neutralised);

            Assert.AreEqual(CraftFailure.Locked, result.Failure);
            StringAssert.Contains(ChemicalDamage.DisplayName, result.Message);
            Assert.AreEqual(1, inventory.Count(Extract));
            Assert.AreEqual(1, inventory.Count(Iron));
        }

        [Test]
        public void Craft_LockedAndMissing_ReportsLockedFirst()
        {
            Assert.AreEqual(CraftFailure.Locked, crafter.Craft(Neutralised).Failure);
        }

        [Test]
        public void Craft_UnlockedRecipe_Succeeds()
        {
            UnlockChemicalDamage();
            inventory.Add(Extract, 1);

            var result = crafter.Craft(Neutralised);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(50, result.Item.GetStat(StatType.Durability));
            Assert.AreEqual(70, result.Item.GetStat(StatType.ChemicalResistance));
            Assert.AreEqual(0, inventory.Count(Extract));
            Assert.AreEqual(1, inventory.Count(Leather), "Leather is not part of the recipe.");
        }

        [Test]
        public void Craft_MissingIngredients_ListsShortfallsAndConsumesNothing()
        {
            UnlockChemicalDamage();

            var result = crafter.Craft(Neutralised);

            Assert.AreEqual(CraftFailure.MissingIngredients, result.Failure);
            Assert.AreEqual(1, result.Missing.Count);
            Assert.AreSame(Extract, result.Missing[0].Ingredient);
            Assert.AreEqual(1, result.Missing[0].Count);
            StringAssert.Contains(Extract.DisplayName, result.Message);
            AssertStartingInventoryUntouched();
        }

        [Test]
        public void Craft_Twice_SecondFailsOnceIngredientsAreUsed()
        {
            Assert.IsTrue(crafter.Craft(Reinforced).Success);

            var second = crafter.Craft(Reinforced);

            Assert.AreEqual(CraftFailure.MissingIngredients, second.Failure);
            Assert.AreEqual(2, second.Missing.Count);
        }

        [Test]
        public void Craft_NullRecipe_IsInvalid()
        {
            Assert.AreEqual(CraftFailure.InvalidRecipe, crafter.Craft(null).Failure);
            Assert.AreEqual(CraftFailure.InvalidRecipe, crafter.Craft(null, new[] { Amt(Iron, 1) }).Failure);
        }

        [Test]
        public void Craft_RecipeOutsideRun_IsInvalid()
        {
            var stranger = MakeRecipe("stranger", null, new[] { Amt(Iron, 1) });

            var result = crafter.Craft(stranger);

            Assert.AreEqual(CraftFailure.InvalidRecipe, result.Failure);
            Assert.AreEqual(1, inventory.Count(Iron));
        }

        [Test]
        public void Craft_RecipeWithOutputTags_ItemCarriesThem()
        {
            ledger.CollectEvidence(Residue);
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });
            Assert.AreSame(MineralAffinity, ledger.ProposeInsight(new[] { Residue, Pitting }).Insight);
            inventory.Add(Extract, 1);

            var result = crafter.Craft(ReactiveGear);

            Assert.IsTrue(result.Success, result.Message);
            Assert.IsTrue(result.Item.HasTag(Reactive));
            Assert.IsFalse(result.Item.HasTag(Chemical));
            Assert.IsFalse(result.Item.HasTag(null));
        }

        // ---------- recipe statuses ----------

        [Test]
        public void GetAvailableRecipes_AtStart_ReportsEachRecipeInRosterOrder()
        {
            var list = crafter.GetAvailableRecipes();

            CollectionAssert.AreEqual(new[] { Reinforced, Neutralised, ReactiveGear }, list.Select(a => a.Recipe));

            Assert.AreEqual(RecipeStatus.Available, list[0].Status);
            Assert.IsNull(list[0].MissingInsight);
            Assert.IsEmpty(list[0].Missing);

            Assert.AreEqual(RecipeStatus.Locked, list[1].Status);
            Assert.AreSame(ChemicalDamage, list[1].MissingInsight);
            Assert.AreSame(Extract, list[1].Missing.Single().Ingredient, "A locked recipe still lists what it needs.");

            Assert.AreEqual(RecipeStatus.Locked, list[2].Status);
            Assert.AreSame(MineralAffinity, list[2].MissingInsight);
        }

        [Test]
        public void GetAvailableRecipes_UnlockedButShort_IsMissingIngredients()
        {
            UnlockChemicalDamage();

            var neutralised = crafter.GetAvailability(Neutralised);

            Assert.AreEqual(RecipeStatus.MissingIngredients, neutralised.Status);
            Assert.IsNull(neutralised.MissingInsight);
            Assert.AreSame(Extract, neutralised.Missing.Single().Ingredient);
        }

        [Test]
        public void GetAvailableRecipes_UnlockedWithIngredients_IsAvailable()
        {
            UnlockChemicalDamage();
            inventory.Add(Extract, 1);

            Assert.AreEqual(RecipeStatus.Available, crafter.GetAvailability(Neutralised).Status);
        }

        [Test]
        public void GetAvailableRecipes_AfterCrafting_ReflectsTheEmptyInventory()
        {
            crafter.Craft(Reinforced);

            var reinforced = crafter.GetAvailableRecipes()[0];

            Assert.AreEqual(RecipeStatus.MissingIngredients, reinforced.Status);
            Assert.AreEqual(2, reinforced.Missing.Count);
        }

        [Test]
        public void GetAvailability_RecipeOutsideRun_IsLockedWithNoInsight()
        {
            var stranger = MakeRecipe("stranger", null, new[] { Amt(Iron, 1) });

            var availability = crafter.GetAvailability(stranger);

            Assert.AreEqual(RecipeStatus.Locked, availability.Status);
            Assert.IsNull(availability.MissingInsight);
        }

        // ---------- cost preview ----------

        [Test]
        public void PreviewCost_PricesTheRecipeAndWhatIsMissing()
        {
            supplier.Restock();

            var preview = crafter.PreviewCost(Neutralised);

            Assert.AreEqual(2, preview.Lines.Count);
            Assert.AreEqual(10, preview.Lines[0].UnitPrice);
            Assert.AreEqual(18, preview.Lines[1].UnitPrice);
            Assert.AreEqual(28, preview.TotalCost);
            Assert.AreEqual(18, preview.CostToBuy, "One Iron is already owned.");
            Assert.AreEqual(1, preview.Lines[0].Owned);
            Assert.AreEqual(0, preview.Lines[0].ToBuy);
            Assert.IsTrue(preview.IsFullyPriced);
            Assert.IsTrue(preview.CanBuyMissing);
        }

        [Test]
        public void PreviewCost_IngredientNotSold_IsFlaggedAndPricedAtZero()
        {
            RunSupplier.Remove(Leather);
            ApplyRosters();
            supplier.Restock();

            var preview = crafter.PreviewCost(Reinforced);
            var leatherLine = preview.Lines.Single(l => l.Ingredient == Leather);

            Assert.IsFalse(leatherLine.IsStocked);
            Assert.AreEqual(0, leatherLine.UnitPrice);
            Assert.AreEqual(10, preview.TotalCost);
            Assert.IsFalse(preview.IsFullyPriced);
            Assert.IsTrue(preview.CanBuyMissing, "Leather is owned, so nothing unstocked has to be bought.");

            inventory.Remove(Leather, 1);
            Assert.IsFalse(crafter.PreviewCost(Reinforced).CanBuyMissing);
        }

        [Test]
        public void PreviewCost_IncludesTheSupplierDiscount()
        {
            supplier.Restock();
            state.Modifiers.AddSupplierDiscountPercent(20);

            var preview = crafter.PreviewCost(Neutralised);

            int iron = SupplierPricing.ComputePrice(10, 100, 20);
            int extract = SupplierPricing.ComputePrice(15, 120, 20);
            Assert.AreEqual(iron, preview.Lines[0].UnitPrice);
            Assert.AreEqual(extract, preview.Lines[1].UnitPrice);
            Assert.AreEqual(iron + extract, preview.TotalCost);
            Assert.Less(preview.TotalCost, 28);
        }

        [Test]
        public void PreviewCost_BeforeFirstRestock_NothingIsPriced()
        {
            var preview = crafter.PreviewCost(Neutralised);

            Assert.AreEqual(0, preview.TotalCost);
            Assert.IsFalse(preview.IsFullyPriced);
            Assert.IsFalse(preview.CanBuyMissing);
        }

        [Test]
        public void PreviewCost_NullRecipe_IsEmpty()
        {
            var preview = crafter.PreviewCost(null);

            Assert.IsEmpty(preview.Lines);
            Assert.AreEqual(0, preview.TotalCost);
        }

        // ---------- ingredient recipes ----------

        RecipeDefinition AddExtractRecipe()
        {
            var makeExtract = MakeRecipe("make_extract", ChemicalDamage, new[] { Amt(Leather, 2) }, makes: Extract);
            RunRecipes.Add(makeExtract);
            ApplyRosters();
            return makeExtract;
        }

        [Test]
        public void Craft_IngredientRecipe_AddsTheIngredientAndMakesNoGear()
        {
            var makeExtract = AddExtractRecipe();
            UnlockChemicalDamage();
            inventory.Add(Leather, 1);
            var crafted = new List<CraftedItem>();
            crafter.OnItemCrafted += crafted.Add;
            IngredientDefinition made = null;
            crafter.OnIngredientMade += (ingredient, count) => made = ingredient;

            var result = crafter.Craft(makeExtract);

            Assert.IsTrue(result.Success, result.Message);
            Assert.IsTrue(result.MadeIngredient);
            Assert.IsNull(result.Item);
            Assert.AreSame(Extract, result.Ingredient);
            Assert.AreEqual(1, result.IngredientCount);
            Assert.AreEqual(1, inventory.Count(Extract));
            Assert.AreEqual(0, inventory.Count(Leather));
            Assert.AreSame(Extract, made);
            Assert.IsEmpty(crafted);
        }

        [Test]
        public void Craft_IngredientRecipe_IsLockedUntilItsInsightIsKnown()
        {
            var makeExtract = AddExtractRecipe();
            inventory.Add(Leather, 1);

            var result = crafter.Craft(makeExtract);

            Assert.AreEqual(CraftFailure.Locked, result.Failure);
            Assert.AreEqual(0, inventory.Count(Extract));
            Assert.AreEqual(2, inventory.Count(Leather));
        }

        [Test]
        public void FindRecipeMaking_ReturnsTheUnlockedIngredientRecipe()
        {
            var makeExtract = AddExtractRecipe();
            Assert.IsNull(crafter.FindRecipeMaking(Extract), "Locked recipes are not offered.");

            UnlockChemicalDamage();

            Assert.AreSame(makeExtract, crafter.FindRecipeMaking(Extract));
            Assert.IsNull(crafter.FindRecipeMaking(Leather));
        }
    }
}
