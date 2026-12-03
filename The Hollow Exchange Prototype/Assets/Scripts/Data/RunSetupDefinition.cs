using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// How a run starts and what content it contains: gold, starting ingredients, what the supplier
    /// sells, and the roster of commissions, insights and recipes. Run-level (not per commission) so gold,
    /// stock and knowledge carry across commissions.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Run Setup")]
    public sealed class RunSetupDefinition : DefinitionBase
    {
        [SerializeField, Min(0)] private int startingGold;
        [SerializeField] private List<IngredientAmount> startingInventory = new List<IngredientAmount>();
        [SerializeField] private List<IngredientDefinition> supplierCatalogue = new List<IngredientDefinition>();
        [SerializeField] private List<InsightDefinition> insights = new List<InsightDefinition>();
        [SerializeField] private List<RecipeDefinition> recipes = new List<RecipeDefinition>();
        [SerializeField] private List<CommissionDefinition> commissions = new List<CommissionDefinition>();

        public int StartingGold => startingGold;
        public IReadOnlyList<IngredientAmount> StartingInventory => startingInventory;

        /// <summary>The ingredients the supplier sells, each at its BasePrice.</summary>
        public IReadOnlyList<IngredientDefinition> SupplierCatalogue => supplierCatalogue;

        /// <summary>Every insight that can be unlocked in this run, including upgrade insights.</summary>
        public IReadOnlyList<InsightDefinition> Insights => insights;

        /// <summary>Every recipe in this run.</summary>
        public IReadOnlyList<RecipeDefinition> Recipes => recipes;

        /// <summary>The commissions of this run, offered to the player in this order.</summary>
        public IReadOnlyList<CommissionDefinition> Commissions => commissions;

        internal void Setup(string id, string displayName, int gold,
            IEnumerable<IngredientAmount> inventory, IEnumerable<IngredientDefinition> catalogue,
            IEnumerable<InsightDefinition> insightRoster = null, IEnumerable<RecipeDefinition> recipeRoster = null,
            IEnumerable<CommissionDefinition> commissionRoster = null)
        {
            SetIdentity(id, displayName);
            startingGold = gold;
            startingInventory = new List<IngredientAmount>(inventory ?? new IngredientAmount[0]);
            supplierCatalogue = new List<IngredientDefinition>(catalogue ?? new IngredientDefinition[0]);
            insights = new List<InsightDefinition>(insightRoster ?? new InsightDefinition[0]);
            recipes = new List<RecipeDefinition>(recipeRoster ?? new RecipeDefinition[0]);
            commissions = new List<CommissionDefinition>(commissionRoster ?? new CommissionDefinition[0]);
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (startingGold < 0) report.Error(this, "StartingGold is negative.");

            var seenStart = new HashSet<IngredientDefinition>();
            for (int i = 0; i < startingInventory.Count; i++)
            {
                var entry = startingInventory[i];
                report.CheckReference(this, "StartingInventory[" + i + "].Ingredient", entry.Ingredient);
                if (entry.Count < 1) report.Error(this, "StartingInventory[" + i + "] has Count " + entry.Count + "; it must be at least 1.");
                if (entry.Ingredient != null && !seenStart.Add(entry.Ingredient))
                    report.Warning(this, "Starting ingredient '" + entry.Ingredient.Id + "' is listed more than once; the counts are added together.");
            }

            report.CheckReferences(this, "SupplierCatalogue", supplierCatalogue);
            if (supplierCatalogue.Count == 0) report.Warning(this, "SupplierCatalogue is empty, so the player cannot buy anything.");

            var seenCatalogue = new HashSet<IngredientDefinition>();
            foreach (var item in supplierCatalogue)
                if (item != null && !seenCatalogue.Add(item))
                    report.Warning(this, "Ingredient '" + item.Id + "' appears more than once in SupplierCatalogue.");

            report.CheckReferences(this, "Insights", insights);
            report.CheckReferences(this, "Recipes", recipes);
            report.CheckReferences(this, "Commissions", commissions);
            ValidateRoster(report);
        }

        void ValidateRoster(ValidationReport report)
        {
            foreach (var recipe in recipes)
            {
                if (recipe == null || recipe.UnlockInsight == null) continue;
                if (!insights.Contains(recipe.UnlockInsight))
                    report.Error(this, "Recipe '" + recipe.Id + "' needs insight '" + recipe.UnlockInsight.Id + "', which is not in Insights, so it can never unlock.");
            }

            foreach (var insight in insights)
            {
                if (insight == null || insight.UpgradeInsight == null) continue;
                if (!insights.Contains(insight.UpgradeInsight))
                    report.Error(this, "Insight '" + insight.Id + "' upgrades into '" + insight.UpgradeInsight.Id + "', which is not in Insights.");
            }
        }
    }
}
