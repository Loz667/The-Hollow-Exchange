using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>Why a craft request was refused.</summary>
    public enum CraftFailure
    {
        None = 0,
        InvalidRecipe = 1,
        RecipeLocked = 2,
        IngredientMismatch = 3,
        MissingIngredients = 4
    }

    /// <summary>The outcome of a craft request. Refusals never throw and never consume anything.</summary>
    public readonly struct CraftResult
    {
        static readonly IngredientAmount[] NoAmounts = new IngredientAmount[0];

        readonly IReadOnlyList<IngredientAmount> missing;

        CraftResult(bool success, CraftFailure reason, string message, CraftedItem item, IReadOnlyList<IngredientAmount> missing)
        {
            Success = success;
            Reason = reason;
            Message = message ?? string.Empty;
            Item = item;
            this.missing = missing;
        }

        public bool Success { get; }
        public CraftFailure Reason { get; }

        /// <summary>Player-friendly explanation, suitable for display.</summary>
        public string Message { get; }

        /// <summary>The crafted item. Null unless Success is true.</summary>
        public CraftedItem Item { get; }

        /// <summary>For MissingIngredients: how many more of each ingredient the player needs. Otherwise empty.</summary>
        public IReadOnlyList<IngredientAmount> Missing => missing ?? NoAmounts;

        internal static CraftResult Succeeded(CraftedItem item)
        {
            return new CraftResult(true, CraftFailure.None, "Crafted " + item.Name + ".", item, null);
        }

        internal static CraftResult Failed(CraftFailure reason, string message, IReadOnlyList<IngredientAmount> missing = null)
        {
            return new CraftResult(false, reason, message, null, missing);
        }
    }
}
