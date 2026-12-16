using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// The outcome of a craft. On success Item holds the new gear, or (for an ingredient recipe) Ingredient and
    /// IngredientCount say what went into the inventory; on refusal both are empty, Failure says why and nothing was
    /// consumed. Missing lists the shortfalls when Failure is MissingIngredients.
    /// </summary>
    public readonly struct CraftResult
    {
        static readonly IngredientAmount[] NoneMissing = new IngredientAmount[0];

        readonly IReadOnlyList<IngredientAmount> missing;

        CraftResult(CraftedItem item, IngredientDefinition ingredient, int ingredientCount, CraftFailure failure,
            string message, IReadOnlyList<IngredientAmount> missing)
        {
            Item = item;
            Ingredient = ingredient;
            IngredientCount = ingredientCount;
            Failure = failure;
            Message = message ?? string.Empty;
            this.missing = missing;
        }

        public bool Success => Failure == CraftFailure.None;

        /// <summary>The gear made, or null (refusal or ingredient recipe).</summary>
        public CraftedItem Item { get; }

        /// <summary>The ingredient made by an ingredient recipe, or null.</summary>
        public IngredientDefinition Ingredient { get; }

        public int IngredientCount { get; }

        /// <summary>True when an ingredient recipe succeeded.</summary>
        public bool MadeIngredient => Success && Ingredient != null;

        public CraftFailure Failure { get; }

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        /// <summary>Each ingredient short and by how many. Empty unless Failure is MissingIngredients.</summary>
        public IReadOnlyList<IngredientAmount> Missing => missing ?? NoneMissing;

        internal static CraftResult Crafted(CraftedItem item)
        {
            return new CraftResult(item, null, 0, CraftFailure.None, "Crafted " + item.Recipe.DisplayName + ".", null);
        }

        internal static CraftResult Made(IngredientDefinition ingredient, int count)
        {
            return new CraftResult(null, ingredient, count, CraftFailure.None,
                "Made " + count + " " + ingredient.DisplayName + ".", null);
        }

        internal static CraftResult Fail(CraftFailure failure, string message, IReadOnlyList<IngredientAmount> missing = null)
        {
            return new CraftResult(null, null, 0, failure, message, missing);
        }
    }
}
