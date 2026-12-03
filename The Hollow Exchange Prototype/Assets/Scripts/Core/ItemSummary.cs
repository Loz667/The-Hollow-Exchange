using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>A snapshot of the delivered item, kept in the Raven Report for display and debugging.</summary>
    public sealed class ItemSummary
    {
        ItemSummary(string name, string recipeName, IEnumerable<StatValue> stats, IEnumerable<IngredientAmount> ingredients)
        {
            Name = name;
            RecipeName = recipeName;
            Stats = stats.ToList();
            Ingredients = ingredients.ToList();
        }

        public string Name { get; }
        public string RecipeName { get; }
        public IReadOnlyList<StatValue> Stats { get; }
        public IReadOnlyList<IngredientAmount> Ingredients { get; }

        public static ItemSummary From(CraftedItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return new ItemSummary(item.Name, item.Recipe.DisplayName, item.Stats, item.Ingredients);
        }
    }
}
