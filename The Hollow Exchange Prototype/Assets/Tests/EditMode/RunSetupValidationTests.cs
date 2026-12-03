using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class RunSetupValidationTests : ContentTestBase
    {
        RunSetupDefinition MakeSetup(int gold, IEnumerable<IngredientAmount> inventory, IEnumerable<IngredientDefinition> catalogue,
            IEnumerable<InsightDefinition> insights = null, IEnumerable<RecipeDefinition> recipes = null)
        {
            var o = ScriptableObject.CreateInstance<RunSetupDefinition>();
            o.Setup("run_setup", "Run Setup", gold, inventory, catalogue, insights, recipes);
            Created.Add(o);
            return o;
        }

        ValidationReport Run()
        {
            return ContentValidator.Validate(Created.OfType<DefinitionBase>().ToList());
        }

        [Test]
        public void CompleteSetupHasNoIssues()
        {
            var iron = MakeIngredient("iron", 10);
            var leather = MakeIngredient("leather", 5);
            MakeSetup(80, new[] { new IngredientAmount(iron, 1), new IngredientAmount(leather, 1) }, new[] { iron, leather });

            var report = Run();

            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(0, report.WarningCount);
        }

        [Test]
        public void NegativeStartingGoldIsAnError()
        {
            var iron = MakeIngredient("iron", 10);
            MakeSetup(-1, null, new[] { iron });

            Assert.AreEqual(1, Run().ErrorCount);
        }

        [Test]
        public void MissingStartingIngredientIsAnError()
        {
            var iron = MakeIngredient("iron", 10);
            MakeSetup(10, new[] { new IngredientAmount(null, 1) }, new[] { iron });

            Assert.AreEqual(1, Run().ErrorCount);
        }

        [Test]
        public void EmptyCatalogueIsAWarning()
        {
            MakeSetup(10, null, null);

            var report = Run();

            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(1, report.WarningCount);
        }

        [Test]
        public void DuplicateCatalogueEntryIsAWarning()
        {
            var iron = MakeIngredient("iron", 10);
            MakeSetup(10, null, new[] { iron, iron });

            var report = Run();

            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(1, report.WarningCount);
        }

        [Test]
        public void RecipeWhoseInsightIsNotInTheRosterIsAnError()
        {
            var a = MakeEvidence("a");
            var b = MakeEvidence("b");
            var insight = MakeInsight("deduction", new[] { a, b });
            var recipe = MakeRecipe("special", insight);
            var iron = MakeIngredient("iron", 10);
            MakeSetup(10, null, new[] { iron }, null, new[] { recipe });

            Assert.AreEqual(1, Run().ErrorCount);
        }

        [Test]
        public void UpgradeInsightMissingFromTheRosterIsAnError()
        {
            var a = MakeEvidence("a");
            var b = MakeEvidence("b");
            var extra = MakeEvidence("extra");
            var upgrade = MakeInsight("upgrade", new EvidenceDefinition[0]);
            var baseInsight = MakeInsight("base", new[] { a, b }, new[] { extra }, upgrade);
            var iron = MakeIngredient("iron", 10);
            MakeSetup(10, null, new[] { iron }, new[] { baseInsight }, null);

            Assert.AreEqual(1, Run().ErrorCount);
        }

        [Test]
        public void FullyWiredRosterIsValid()
        {
            var a = MakeEvidence("a");
            var b = MakeEvidence("b");
            var extra = MakeEvidence("extra");
            var upgrade = MakeInsight("upgrade", new EvidenceDefinition[0]);
            var baseInsight = MakeInsight("base", new[] { a, b }, new[] { extra }, upgrade);
            var baseRecipe = MakeRecipe("base_recipe", baseInsight);
            var upgradeRecipe = MakeRecipe("upgrade_recipe", upgrade);
            baseInsight.SetUnlockedRecipes(new[] { baseRecipe });
            upgrade.SetUnlockedRecipes(new[] { upgradeRecipe });
            var iron = MakeIngredient("iron", 10);
            MakeSetup(10, null, new[] { iron }, new[] { baseInsight, upgrade }, new[] { baseRecipe, upgradeRecipe });

            var report = Run();

            Assert.IsTrue(report.IsValid);
            Assert.AreEqual(0, report.WarningCount);
        }
    }
}
