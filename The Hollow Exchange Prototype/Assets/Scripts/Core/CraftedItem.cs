using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// An item the player has crafted. Each stat is the sum of the ingredients' values for that stat
    /// (value x count), clamped to 0-100. Every StatType is listed, so new stats appear automatically.
    /// </summary>
    public sealed class CraftedItem
    {
        public const int MinStat = 0;
        public const int MaxStat = 100;

        readonly List<IngredientAmount> ingredients;
        readonly List<StatValue> stats;

        public CraftedItem(RecipeDefinition recipe, IEnumerable<IngredientAmount> ingredientsUsed)
        {
            Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
            Name = string.IsNullOrWhiteSpace(recipe.OutputItemName) ? recipe.DisplayName : recipe.OutputItemName;
            ingredients = (ingredientsUsed ?? Enumerable.Empty<IngredientAmount>())
                .Where(a => a.Ingredient != null && a.Count > 0)
                .ToList();
            stats = ComputeStats(ingredients);
        }

        public RecipeDefinition Recipe { get; }
        public string Name { get; }

        /// <summary>The ingredients that went into the item.</summary>
        public IReadOnlyList<IngredientAmount> Ingredients => ingredients;

        /// <summary>Every stat with its final 0-100 value, in StatType order.</summary>
        public IReadOnlyList<StatValue> Stats => stats;

        public int GetStat(StatType stat)
        {
            foreach (var s in stats)
                if (s.Stat == stat) return s.Value;
            return 0;
        }

        static List<StatValue> ComputeStats(List<IngredientAmount> used)
        {
            var result = new List<StatValue>();
            foreach (StatType type in Enum.GetValues(typeof(StatType)))
            {
                long total = 0;
                foreach (var amount in used) total += (long)amount.Ingredient.GetStat(type) * amount.Count;
                result.Add(new StatValue(type, (int)Math.Max(MinStat, Math.Min(MaxStat, total))));
            }
            return result;
        }
    }
}
