using System;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class OutcomeCalculatorTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral;
        RecipeDefinition reinforced, neutralising, reactiveShield;
        CommissionDefinition mara;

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

            mara = MakeCommission("corroded_shield", MaraWeights(), ThreeTiers());
        }

        static IngredientAmount Amt(IngredientDefinition ingredient, int count)
        {
            return new IngredientAmount(ingredient, count);
        }

        static StatWeight[] MaraWeights()
        {
            return new[] { new StatWeight(StatType.Durability, 0.4f), new StatWeight(StatType.ChemicalResistance, 0.6f) };
        }

        static OutcomeTier[] ThreeTiers()
        {
            return new[]
            {
                new OutcomeTier("Partial Failure", 0, "Corroded again.", -1, 0, null),
                new OutcomeTier("Success", 40, "It worked.", 1, 0, null),
                new OutcomeTier("Strong Success", 80, "It reacted.", 2, 20, null)
            };
        }

        static CraftedItem ItemOf(RecipeDefinition recipe)
        {
            return new CraftedItem(recipe, recipe.RequiredIngredients);
        }

        CraftedItem ItemWithDurability(int durability)
        {
            var ingredient = MakeIngredient("durability_" + durability, 1, durability, 0);
            var recipe = MakeRecipeWith("recipe_" + durability, null, Amt(ingredient, 1));
            return new CraftedItem(recipe, recipe.RequiredIngredients);
        }

        CommissionDefinition DurabilityOnly(float weight)
        {
            return MakeCommission("durability_only_" + weight, new[] { new StatWeight(StatType.Durability, weight) }, ThreeTiers());
        }

        // ---------- the three seed outcomes ----------

        [Test]
        public void ReinforcedShieldScoresThirtyAndIsAPartialFailure()
        {
            var result = OutcomeCalculator.Evaluate(mara, ItemOf(reinforced));

            Assert.AreEqual(30, result.Score);
            Assert.IsTrue(result.HasTier);
            Assert.AreEqual("Partial Failure", result.Tier.Name);
        }

        [Test]
        public void NeutralisingShieldScoresSixtyTwoAndIsASuccess()
        {
            var result = OutcomeCalculator.Evaluate(mara, ItemOf(neutralising));

            Assert.AreEqual(62, result.Score);
            Assert.AreEqual("Success", result.Tier.Name);
        }

        [Test]
        public void ReactiveShieldScoresEightyEightAndIsAStrongSuccess()
        {
            var result = OutcomeCalculator.Evaluate(mara, ItemOf(reactiveShield));

            Assert.AreEqual(88, result.Score);
            Assert.AreEqual("Strong Success", result.Tier.Name);
        }

        [Test]
        public void BreakdownShowsWhereTheScoreCameFrom()
        {
            var result = OutcomeCalculator.Evaluate(mara, ItemOf(reactiveShield));

            Assert.AreEqual(2, result.Breakdown.Count);
            Assert.AreEqual(StatType.Durability, result.Breakdown[0].Stat);
            Assert.AreEqual(70, result.Breakdown[0].ItemValue);
            Assert.AreEqual(28.0, result.Breakdown[0].Contribution, 0.001);
            Assert.AreEqual(60.0, result.Breakdown[1].Contribution, 0.001);
            Assert.AreEqual(88.0, result.RawScore, 0.001);
        }

        // ---------- tiers, rounding and clamping ----------

        [Test]
        public void TierBoundariesAreInclusive()
        {
            var commission = DurabilityOnly(1f);

            Assert.AreEqual("Partial Failure", OutcomeCalculator.Evaluate(commission, ItemWithDurability(39)).Tier.Name);
            Assert.AreEqual("Success", OutcomeCalculator.Evaluate(commission, ItemWithDurability(40)).Tier.Name);
            Assert.AreEqual("Success", OutcomeCalculator.Evaluate(commission, ItemWithDurability(79)).Tier.Name);
            Assert.AreEqual("Strong Success", OutcomeCalculator.Evaluate(commission, ItemWithDurability(80)).Tier.Name);
        }

        [Test]
        public void ScoreIsRoundedToTheNearestWholeNumberBeforeTheTierLookup()
        {
            var commission = DurabilityOnly(0.5f);

            var result = OutcomeCalculator.Evaluate(commission, ItemWithDurability(79)); // 39.5 rounds up to 40

            Assert.AreEqual(40, result.Score);
            Assert.AreEqual("Success", result.Tier.Name);
            Assert.AreEqual(39.5, result.RawScore, 0.0001);
        }

        [Test]
        public void ScoreIsClampedToZeroAndOneHundred()
        {
            var over = OutcomeCalculator.Evaluate(DurabilityOnly(2f), ItemWithDurability(80)); // raw 160
            var under = OutcomeCalculator.Evaluate(DurabilityOnly(-1f), ItemWithDurability(50)); // raw -50

            Assert.AreEqual(100, over.Score);
            Assert.AreEqual(0, under.Score);
        }

        [Test]
        public void ScoreWithNoCoveringTierIsReported()
        {
            var commission = MakeCommission("high_bar", MaraWeights(),
                new[] { new OutcomeTier("Success", 50, "It worked.", 1, 0, null) });

            var result = OutcomeCalculator.Evaluate(commission, ItemOf(reinforced)); // scores 30

            Assert.AreEqual(30, result.Score);
            Assert.IsFalse(result.HasTier);
        }

        [Test]
        public void NullInputsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => OutcomeCalculator.Evaluate(null, ItemOf(reinforced)));
            Assert.Throws<ArgumentNullException>(() => OutcomeCalculator.Evaluate(mara, null));
        }
    }
}
