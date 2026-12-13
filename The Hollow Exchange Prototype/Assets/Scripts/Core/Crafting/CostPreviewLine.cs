using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>One ingredient of a cost preview, priced at tonight's supplier price (discount included).</summary>
    public readonly struct CostPreviewLine
    {
        internal CostPreviewLine(IngredientDefinition ingredient, int required, int owned, bool isStocked, int unitPrice)
        {
            Ingredient = ingredient;
            Required = required;
            Owned = owned;
            IsStocked = isStocked;
            UnitPrice = isStocked ? unitPrice : 0;
        }

        public IngredientDefinition Ingredient { get; }

        /// <summary>How many the recipe needs.</summary>
        public int Required { get; }

        /// <summary>How many the inventory holds now.</summary>
        public int Owned { get; }

        /// <summary>How many still have to be bought (never below 0).</summary>
        public int ToBuy => Required > Owned ? Required - Owned : 0;

        /// <summary>False if the supplier does not sell it tonight; the prices are then 0.</summary>
        public bool IsStocked { get; }

        public int UnitPrice { get; }

        /// <summary>UnitPrice times Required.</summary>
        public int FullCost => UnitPrice * Required;

        /// <summary>UnitPrice times ToBuy.</summary>
        public int CostToBuy => UnitPrice * ToBuy;
    }
}
