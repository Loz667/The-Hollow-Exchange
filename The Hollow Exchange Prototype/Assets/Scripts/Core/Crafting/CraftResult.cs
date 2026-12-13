using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// The outcome of a craft. On success Item holds the new gear; on refusal Item is null, Failure says why and
    /// nothing was consumed. Missing lists the shortfalls when Failure is MissingIngredients.
    /// </summary>
    public readonly struct CraftResult
    {
        static readonly IngredientAmount[] NoneMissing = new IngredientAmount[0];

        readonly IReadOnlyList<IngredientAmount> missing;

        CraftResult(CraftedItem item, CraftFailure failure, string message, IReadOnlyList<IngredientAmount> missing)
        {
            Item = item;
            Failure = failure;
            Message = message ?? string.Empty;
            this.missing = missing;
        }

        public bool Success => Failure == CraftFailure.None;
        public CraftedItem Item { get; }
        public CraftFailure Failure { get; }

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        /// <summary>Each ingredient short and by how many. Empty unless Failure is MissingIngredients.</summary>
        public IReadOnlyList<IngredientAmount> Missing => missing ?? NoneMissing;

        internal static CraftResult Crafted(CraftedItem item)
        {
            return new CraftResult(item, CraftFailure.None, "Crafted " + item.Recipe.DisplayName + ".", null);
        }

        internal static CraftResult Fail(CraftFailure failure, string message, IReadOnlyList<IngredientAmount> missing = null)
        {
            return new CraftResult(null, failure, message, missing);
        }
    }
}
