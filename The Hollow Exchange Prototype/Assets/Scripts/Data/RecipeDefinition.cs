using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>What the player can craft. UnlockInsight is the single source of truth for locking (null = always available).</summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Recipe")]
    public sealed class RecipeDefinition : DefinitionBase
    {
        [SerializeField] private List<IngredientAmount> requiredIngredients = new List<IngredientAmount>();
        [SerializeField] private List<TagDefinition> outputTags = new List<TagDefinition>();
        [SerializeField] private InsightDefinition unlockInsight;

        public IReadOnlyList<IngredientAmount> RequiredIngredients => requiredIngredients;

        /// <summary>Tags the crafted item carries (e.g. Reactive).</summary>
        public IReadOnlyList<TagDefinition> OutputTags => outputTags;

        public InsightDefinition UnlockInsight => unlockInsight;
        public bool IsAlwaysAvailable => unlockInsight == null;

        internal void Setup(string id, string displayName, IEnumerable<IngredientAmount> ingredients,
            IEnumerable<TagDefinition> tags, InsightDefinition unlock = null)
        {
            SetIdentity(id, displayName);
            requiredIngredients = new List<IngredientAmount>(ingredients ?? new IngredientAmount[0]);
            outputTags = new List<TagDefinition>(tags ?? new TagDefinition[0]);
            unlockInsight = unlock;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (requiredIngredients.Count == 0) report.Error(this, "Recipe has no RequiredIngredients.");
            report.CheckReferences(this, "OutputTags", outputTags);

            var seen = new HashSet<IngredientDefinition>();
            for (int i = 0; i < requiredIngredients.Count; i++)
            {
                var entry = requiredIngredients[i];
                report.CheckReference(this, "RequiredIngredients[" + i + "].Ingredient", entry.Ingredient);
                if (entry.Count < 1) report.Error(this, "RequiredIngredients[" + i + "] has Count " + entry.Count + "; it must be at least 1.");
                if (entry.Ingredient != null && !seen.Add(entry.Ingredient))
                    report.Warning(this, "Ingredient '" + entry.Ingredient.Id + "' is listed more than once; use one entry with a higher Count.");
            }
        }
    }
}
