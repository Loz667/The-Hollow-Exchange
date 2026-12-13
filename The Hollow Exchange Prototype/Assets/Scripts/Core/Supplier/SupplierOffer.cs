using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>One item the supplier has in stock tonight, with its current price.</summary>
    public readonly struct SupplierOffer
    {
        public SupplierOffer(IngredientDefinition ingredient, int priceMultiplierPercent, int unitPrice)
        {
            Ingredient = ingredient;
            PriceMultiplierPercent = priceMultiplierPercent;
            UnitPrice = unitPrice;
        }

        public IngredientDefinition Ingredient { get; }

        /// <summary>Tonight's random multiplier: 80, 100 or 120.</summary>
        public int PriceMultiplierPercent { get; }

        /// <summary>The price right now, including tonight's multiplier and any discount.</summary>
        public int UnitPrice { get; }
    }
}
