using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Data;
using Object = UnityEngine.Object;

namespace HollowExchange.Tests
{
    public class ContentValidationTests
    {
        readonly List<Object> created = new List<Object>();

        IngredientDefinition iron, leather, extract, mineral;
        EvidenceDefinition corrosion, strap, blue;
        InsightDefinition chemical, reactive;
        RecipeDefinition reinforced, neutralising, reactiveShield;
        CommissionDefinition commission;

        [SetUp]
        public void SetUp()
        {
            created.Clear();

            iron = Ingredient("iron", 10, new StatValue(StatType.Durability, 40));
            leather = Ingredient("leather", 5, new StatValue(StatType.Durability, 20), new StatValue(StatType.ChemicalResistance, 10));
            extract = Ingredient("neutralising_extract", 15, new StatValue(StatType.Durability, 10), new StatValue(StatType.ChemicalResistance, 70));
            mineral = Ingredient("blue_mineral", 25, new StatValue(StatType.Durability, 20), new StatValue(StatType.ChemicalResistance, 30));

            corrosion = Evidence("corrosion");
            strap = Evidence("strap_decay");
            blue = Evidence("blue_residue", true);

            reactive = Insight("reactive_mineral_source", new EvidenceDefinition[0]);
            chemical = Insight("chemical_damage", new[] { corrosion, strap }, new[] { blue }, reactive);

            reinforced = Recipe("reinforced_shield", null, iron, leather);
            neutralising = Recipe("neutralising_shield", chemical, iron, extract);
            reactiveShield = Recipe("reactive_shield", reactive, iron, mineral, extract);

            chemical.SetUnlockedRecipes(new[] { neutralising });
            reactive.SetUnlockedRecipes(new[] { reactiveShield });

            commission = Commission("corroded_shield", Weights(0.4f, 0.6f), ThreeTiers());
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        // ---------- factories ----------

        T Track<T>(T o) where T : Object
        {
            created.Add(o);
            return o;
        }

        IngredientDefinition Ingredient(string id, int price, params StatValue[] stats)
        {
            var o = ScriptableObject.CreateInstance<IngredientDefinition>();
            o.Setup(id, id, price, stats);
            return Track(o);
        }

        EvidenceDefinition Evidence(string id, bool optional = false)
        {
            var o = ScriptableObject.CreateInstance<EvidenceDefinition>();
            o.Setup(id, id, id + " description", optional);
            return Track(o);
        }

        InsightDefinition Insight(string id, IEnumerable<EvidenceDefinition> required,
            IEnumerable<EvidenceDefinition> additional = null, InsightDefinition upgrade = null)
        {
            var o = ScriptableObject.CreateInstance<InsightDefinition>();
            o.Setup(id, id, id + " description", required, additional, upgrade);
            return Track(o);
        }

        RecipeDefinition Recipe(string id, InsightDefinition unlock, params IngredientDefinition[] ingredients)
        {
            var o = ScriptableObject.CreateInstance<RecipeDefinition>();
            o.Setup(id, id, ingredients.Select(i => new IngredientAmount(i, 1)), id + " item", unlock);
            return Track(o);
        }

        CommissionDefinition Commission(string id, StatWeight[] weights, OutcomeTier[] tiers)
        {
            var o = ScriptableObject.CreateInstance<CommissionDefinition>();
            o.Setup(id, "Title " + id, "Mara", "Problem text", weights, tiers, 60, 2,
                null, new[] { corrosion, strap, blue });
            return Track(o);
        }

        static StatWeight[] Weights(float durability, float chemical)
        {
            return new[] { new StatWeight(StatType.Durability, durability), new StatWeight(StatType.ChemicalResistance, chemical) };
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

        ValidationReport Run()
        {
            return ContentValidator.Validate(created.OfType<DefinitionBase>().ToList());
        }

        // ---------- tests ----------

        [Test]
        public void CompleteValidSetHasNoIssues()
        {
            var report = Run();
            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(0, report.WarningCount);
        }

        [Test]
        public void DuplicateIdsOfTheSameTypeAreErrors()
        {
            Ingredient("iron", 99, new StatValue(StatType.Durability, 1));
            var report = Run();
            Assert.IsFalse(report.IsValid);
            Assert.AreEqual(2, report.ErrorCount); // both copies are flagged
        }

        [Test]
        public void SameIdOnDifferentTypesIsAllowed()
        {
            Evidence("iron");
            Assert.IsTrue(Run().IsValid);
        }

        [Test]
        public void EmptyIdIsAnError()
        {
            Ingredient("", 5, new StatValue(StatType.Durability, 1));
            var report = Run();
            Assert.AreEqual(1, report.ErrorCount);
        }

        [Test]
        public void MissingIngredientReferenceInRecipeIsAnError()
        {
            var bad = ScriptableObject.CreateInstance<RecipeDefinition>();
            bad.Setup("bad_recipe", "Bad", new[] { new IngredientAmount(null, 1) }, "Bad item", null);
            Track(bad);

            var report = Run();
            Assert.IsFalse(report.IsValid);
            Assert.AreEqual(1, report.ErrorCount);
        }

        [Test]
        public void RecipeWithZeroCountIsAnError()
        {
            var bad = ScriptableObject.CreateInstance<RecipeDefinition>();
            bad.Setup("zero_count", "Zero", new[] { new IngredientAmount(iron, 0) }, "Zero item", null);
            Track(bad);

            Assert.IsFalse(Run().IsValid);
        }

        [Test]
        public void InsightMissingFromItsRecipesUnlockListIsAWarning()
        {
            chemical.SetUnlockedRecipes(new RecipeDefinition[0]);
            var report = Run();
            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(1, report.WarningCount);
        }

        [Test]
        public void InsightListingARecipeWithADifferentUnlockInsightIsAnError()
        {
            chemical.SetUnlockedRecipes(new[] { neutralising, reinforced }); // reinforced is always available
            var report = Run();
            Assert.IsFalse(report.IsValid);
            Assert.AreEqual(1, report.ErrorCount);
        }

        [Test]
        public void InsightWithNoEvidenceThatIsNotAnUpgradeTargetIsAnError()
        {
            Insight("orphan", new EvidenceDefinition[0]);
            var report = Run();
            Assert.AreEqual(1, report.ErrorCount);
        }

        [Test]
        public void UpgradeLoopIsAnError()
        {
            reactive.SetUpgradeInsight(chemical); // chemical -> reactive -> chemical
            Assert.IsFalse(Run().IsValid);
        }

        [Test]
        public void CommissionWithoutATierAtZeroIsAnError()
        {
            Commission("no_zero_tier", Weights(0.4f, 0.6f),
                new[] { new OutcomeTier("Success", 10, "It worked.", 1, 0, null) });
            var report = Run();
            Assert.AreEqual(1, report.ErrorCount);
        }

        [Test]
        public void NegativeStatWeightIsAnError()
        {
            Commission("negative_weight", Weights(-0.2f, 1.2f), ThreeTiers());
            var report = Run();
            Assert.AreEqual(1, report.ErrorCount);
        }

        [Test]
        public void IngredientGetStatSumsMatchingEntries()
        {
            var multi = Ingredient("multi", 1,
                new StatValue(StatType.Durability, 20), new StatValue(StatType.Durability, 20), new StatValue(StatType.ChemicalResistance, 5));
            Assert.AreEqual(40, multi.GetStat(StatType.Durability));
            Assert.AreEqual(5, multi.GetStat(StatType.ChemicalResistance));
        }

        [Test]
        public void DefaultOutcomeTierHasNoEvidenceAndDoesNotThrow()
        {
            var tier = default(OutcomeTier);
            Assert.AreEqual(0, tier.NewEvidenceGranted.Count);
        }
    }
}
