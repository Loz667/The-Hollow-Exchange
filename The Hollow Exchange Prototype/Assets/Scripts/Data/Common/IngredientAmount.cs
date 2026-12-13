using System;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>An ingredient and a count.</summary>
    [Serializable]
    public struct IngredientAmount
    {
        [SerializeField] private IngredientDefinition ingredient;
        [SerializeField] private int count;

        public IngredientAmount(IngredientDefinition ingredient, int count)
        {
            this.ingredient = ingredient;
            this.count = count;
        }

        public IngredientDefinition Ingredient => ingredient;
        public int Count => count;
    }
}
