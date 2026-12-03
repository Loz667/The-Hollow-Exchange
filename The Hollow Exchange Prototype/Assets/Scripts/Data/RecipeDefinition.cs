using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>What the player can craft. UnlockInsight is the single source of truth for locking.</summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Recipe")]
    public sealed class RecipeDefinition : DefinitionBase
    {
        [SerializeField] private List<IngredientAmount> requiredIngredients = new List<IngredientAmount>();
        [SerializeField] private string outputItemName = string.Empty;
        [SerializeField] private InsightDefinition unlockInsight;

        public IReadOnlyList<IngredientAmount> RequiredIngredients => requiredIngredients;
        public string OutputItemName => outputItemName;

        /// <summary>The insight that unlocks this recipe. Null means always available.</summary>
        public InsightDefinition UnlockInsight => unlockInsight;

        public bool IsAlwaysAvailable => unlockInsight == null;

        internal void Setup(string id, string displayName, IEnumerable<IngredientAmount> ingredients,
            string outputName, InsightDefinition unlock = null)
        {
            SetIdentity(id, displayName);
            requiredIngredients = new List<IngredientAmount>(ingredients ?? new IngredientAmount[0]);
            outputItemName = outputName;
            unlockInsight = unlock;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(outputItemName)) report.Warning(this, "OutputItemName is empty.");
            if (requiredIngredients.Count == 0) report.Error(this, "Recipe has no RequiredIngredients.");

            var seen = new HashSet<IngredientDefinition>();
            for (int i = 0; i < requiredIngredients.Count; i++)
            {
                var entry = requiredIngredients[i];
                report.CheckReference(this, "RequiredIngredients[" + i + "].Ingredient", entry.Ingredient);
                if (entry.Count < 1) report.Error(this, "RequiredIngredients[" + i + "] has Count " + entry.Count + "; it must be at least 1.");
                if (entry.Ingredient != null && !seen.Add(entry.Ingredient))
                    report.Warning(this, "Ingredient '" + entry.Ingredient.Id + "' is listed more than once; use a single entry with a higher Count.");
            }
        }
    }
}
