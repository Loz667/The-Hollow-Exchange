using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    public enum RecipeStatus
    {
        /// <summary>Unlocked and every ingredient is in stock.</summary>
        Available = 0,

        /// <summary>The player has not unlocked the insight this recipe needs.</summary>
        Locked = 1,

        /// <summary>Unlocked, but some ingredients are not in stock.</summary>
        MissingIngredients = 2
    }

    /// <summary>A recipe with its current status, for building a crafting menu.</summary>
    public readonly struct RecipeAvailability
    {
        static readonly IngredientAmount[] NoAmounts = new IngredientAmount[0];

        readonly IReadOnlyList<IngredientAmount> missingIngredients;

        internal RecipeAvailability(RecipeDefinition recipe, RecipeStatus status, int cost,
            InsightDefinition missingInsight, IReadOnlyList<IngredientAmount> missingIngredients)
        {
            Recipe = recipe;
            Status = status;
            Cost = cost;
            MissingInsight = missingInsight;
            this.missingIngredients = missingIngredients;
        }

        public RecipeDefinition Recipe { get; }
        public RecipeStatus Status { get; }

        /// <summary>Total BasePrice of the recipe's ingredients.</summary>
        public int Cost { get; }

        /// <summary>For Locked: the insight the player still needs. Otherwise null.</summary>
        public InsightDefinition MissingInsight { get; }

        /// <summary>For MissingIngredients: how many more of each the player needs. Otherwise empty.</summary>
        public IReadOnlyList<IngredientAmount> MissingIngredients => missingIngredients ?? NoAmounts;
    }
}
