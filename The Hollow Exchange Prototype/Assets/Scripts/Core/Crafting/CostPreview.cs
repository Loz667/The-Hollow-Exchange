using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// What a recipe costs at tonight's supplier prices. TotalCost prices every ingredient; CostToBuy prices only
    /// what the inventory is short of. Ingredients the supplier does not sell tonight add 0 to both, so check
    /// IsFullyPriced (every ingredient stocked) and CanBuyMissing (every shortfall stocked).
    /// </summary>
    public sealed class CostPreview
    {
        readonly CostPreviewLine[] lines;

        internal CostPreview(RecipeDefinition recipe, CostPreviewLine[] lines)
        {
            Recipe = recipe;
            this.lines = lines;

            IsFullyPriced = true;
            CanBuyMissing = true;
            foreach (var line in lines)
            {
                TotalCost += line.FullCost;
                CostToBuy += line.CostToBuy;
                if (!line.IsStocked)
                {
                    IsFullyPriced = false;
                    if (line.ToBuy > 0) CanBuyMissing = false;
                }
            }
        }

        public RecipeDefinition Recipe { get; }

        /// <summary>One line per distinct ingredient, in recipe order.</summary>
        public IReadOnlyList<CostPreviewLine> Lines => lines;

        /// <summary>The whole recipe at tonight's prices.</summary>
        public int TotalCost { get; }

        /// <summary>Only what still has to be bought.</summary>
        public int CostToBuy { get; }

        /// <summary>True if the supplier sells every ingredient tonight.</summary>
        public bool IsFullyPriced { get; }

        /// <summary>True if the supplier sells every ingredient the inventory is short of.</summary>
        public bool CanBuyMissing { get; }
    }
}
