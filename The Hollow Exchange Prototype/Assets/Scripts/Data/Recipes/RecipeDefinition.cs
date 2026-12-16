using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// What the player can craft: gear to send with a patron, or (when OutputIngredient is set) a refined ingredient
    /// that goes into the inventory. UnlockInsight is the single source of truth for locking (null = always available).
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Recipe")]
    public sealed class RecipeDefinition : DefinitionBase
    {
        [SerializeField] private List<IngredientAmount> requiredIngredients = new List<IngredientAmount>();
        [SerializeField] private List<TagDefinition> outputTags = new List<TagDefinition>();
        [SerializeField] private InsightDefinition unlockInsight;
        [Tooltip("Set for an ingredient recipe: crafting adds OutputCount of this to the inventory instead of making gear.")]
        [SerializeField] private IngredientDefinition outputIngredient;
        [SerializeField] private int outputCount = 1;

        public IReadOnlyList<IngredientAmount> RequiredIngredients => requiredIngredients;

        /// <summary>Tags the crafted item carries (e.g. Reactive). Not used by ingredient recipes.</summary>
        public IReadOnlyList<TagDefinition> OutputTags => outputTags;

        public InsightDefinition UnlockInsight => unlockInsight;
        public bool IsAlwaysAvailable => unlockInsight == null;

        /// <summary>The ingredient this recipe makes, or null for gear.</summary>
        public IngredientDefinition OutputIngredient => outputIngredient;

        /// <summary>How many of OutputIngredient one craft makes.</summary>
        public int OutputCount => outputCount;

        /// <summary>True for an ingredient recipe, false for gear.</summary>
        public bool MakesIngredient => outputIngredient != null;

        internal void Setup(string id, string displayName, IEnumerable<IngredientAmount> ingredients,
            IEnumerable<TagDefinition> tags, InsightDefinition unlock = null, IngredientDefinition makes = null,
            int makesCount = 1)
        {
            SetIdentity(id, displayName);
            requiredIngredients = new List<IngredientAmount>(ingredients ?? new IngredientAmount[0]);
            outputTags = new List<TagDefinition>(tags ?? new TagDefinition[0]);
            unlockInsight = unlock;
            outputIngredient = makes;
            outputCount = makesCount;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (requiredIngredients.Count == 0) report.Error(this, "Recipe has no RequiredIngredients.");
            report.CheckReferences(this, "OutputTags", outputTags);
            if (outputIngredient != null && outputCount < 1)
                report.Error(this, "OutputCount is " + outputCount + "; an ingredient recipe must make at least 1.");
            if (outputIngredient != null && requiredIngredients.Exists(e => e.Ingredient == outputIngredient))
                report.Error(this, "An ingredient recipe cannot use the ingredient it makes.");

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
