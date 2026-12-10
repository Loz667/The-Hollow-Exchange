using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// One recipe's status for the crafting UI. MissingInsight names the insight to unlock when Status is Locked.
    /// Missing lists every ingredient shortfall whatever the status, so a locked recipe can still show what it needs.
    /// </summary>
    public sealed class RecipeAvailability
    {
        readonly IngredientAmount[] missing;

        internal RecipeAvailability(RecipeDefinition recipe, RecipeStatus status, InsightDefinition missingInsight,
            IngredientAmount[] missing)
        {
            Recipe = recipe;
            Status = status;
            MissingInsight = missingInsight;
            this.missing = missing;
        }

        public RecipeDefinition Recipe { get; }
        public RecipeStatus Status { get; }

        /// <summary>The insight that unlocks the recipe when Status is Locked; otherwise null.</summary>
        public InsightDefinition MissingInsight { get; }

        /// <summary>Each ingredient short and by how many. Empty when the inventory holds everything.</summary>
        public IReadOnlyList<IngredientAmount> Missing => missing;
    }
}
