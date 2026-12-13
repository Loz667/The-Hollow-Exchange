using System;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 6: crafted stat maths with the seed ingredients from the build prompt.</summary>
    public sealed class CraftedItemTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, durability: 40);
            leather = MakeIngredient("leather", 5, durability: 20, chemical: 10);
            extract = MakeIngredient("neutralising_extract", 15, durability: 10, chemical: 70);
            mineral = MakeIngredient("blue_mineral", 25, durability: 20, chemical: 30, stability: 50);
        }

        CraftedItem Make(params IngredientAmount[] ingredients)
        {
            var recipe = MakeRecipe("recipe", null, ingredients);
            return CraftedItem.Create(recipe, recipe.RequiredIngredients);
        }

        static void AssertStats(CraftedItem item, int durability, int chemical, int stability)
        {
            Assert.AreEqual(durability, item.GetStat(StatType.Durability), "Durability");
            Assert.AreEqual(chemical, item.GetStat(StatType.ChemicalResistance), "ChemicalResistance");
            Assert.AreEqual(stability, item.GetStat(StatType.Stability), "Stability");
        }

        [Test]
        public void SeedRecipes_HaveTheExpectedStats()
        {
            AssertStats(Make(Amt(iron, 1), Amt(leather, 1)), 60, 10, 0);                     // Reinforced
            AssertStats(Make(Amt(iron, 1), Amt(extract, 1)), 50, 70, 0);                     // Neutralised
            AssertStats(Make(Amt(iron, 1), Amt(mineral, 1)), 60, 30, 50);                    // Stabilised
            AssertStats(Make(Amt(iron, 1), Amt(mineral, 1), Amt(extract, 1)), 70, 100, 50);  // Reactive
        }

        [Test]
        public void Stats_AreMultipliedByCount()
        {
            AssertStats(Make(Amt(iron, 2)), 80, 0, 0);
        }

        [Test]
        public void Stats_AreCappedAt100()
        {
            AssertStats(Make(Amt(extract, 3)), 30, 100, 0);
        }

        [Test]
        public void Stats_NeverGoBelowZero()
        {
            var brittle = MakeIngredient("brittle", 1, durability: -50, stability: -5);
            AssertStats(Make(Amt(iron, 1), Amt(brittle, 1)), 0, 0, 0);
        }

        [Test]
        public void Stats_ListEveryStatTypeInEnumOrder()
        {
            var item = Make(Amt(iron, 1));
            var types = (StatType[])Enum.GetValues(typeof(StatType));

            Assert.AreEqual(types.Length, item.Stats.Count);
            for (int i = 0; i < types.Length; i++) Assert.AreEqual(types[i], item.Stats[i].Stat);
        }
    }
}
