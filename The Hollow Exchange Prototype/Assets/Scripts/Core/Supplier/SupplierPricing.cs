using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>The supplier's price rules, as pure functions. All maths is whole numbers, so there is no float error.</summary>
    public static class SupplierPricing
    {
        static readonly int[] Multipliers = { 80, 100, 120 };

        /// <summary>The seeded price multipliers, as percentages (0.8, 1.0 and 1.2).</summary>
        public static IReadOnlyList<int> MultiplierPercents => Multipliers;

        /// <summary>
        /// BasePrice x multiplier, then the discount, rounded to the nearest whole number (halves round up).
        /// The discount is limited to 0-100 percent and the result is never negative.
        /// </summary>
        public static int ComputePrice(int basePrice, int multiplierPercent, int discountPercent)
        {
            long price = Math.Max(0, basePrice);
            long multiplier = Math.Max(0, multiplierPercent);
            long discount = Math.Min(100, Math.Max(0, discountPercent));

            long scaled = price * multiplier * (100 - discount);
            long rounded = (scaled + 5000) / 10000;
            return (int)Math.Min(rounded, int.MaxValue);
        }
    }
}
