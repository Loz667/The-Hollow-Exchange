using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>Ingredient counts the player owns. Plain C#.</summary>
    public sealed class Inventory
    {
        readonly Dictionary<IngredientDefinition, int> counts = new Dictionary<IngredientDefinition, int>();

        /// <summary>Raised after a count changes, with the ingredient and its new count (0 if used up).</summary>
        public event Action<IngredientDefinition, int> OnCountChanged;

        /// <param name="initialContents">Starting stock. Entries with no ingredient or a count below 1 are ignored.</param>
        public Inventory(IEnumerable<IngredientAmount> initialContents = null)
        {
            if (initialContents == null) return;
            foreach (var entry in initialContents)
            {
                if (entry.Ingredient == null || entry.Count <= 0) continue;
                counts.TryGetValue(entry.Ingredient, out int existing);
                counts[entry.Ingredient] = (int)Math.Min((long)existing + entry.Count, int.MaxValue);
            }
        }

        public int Count(IngredientDefinition ingredient)
        {
            if (ingredient == null) return 0;
            return counts.TryGetValue(ingredient, out int count) ? count : 0;
        }

        /// <summary>True if at least <paramref name="amount"/> (which must be 1 or more) are owned.</summary>
        public bool Has(IngredientDefinition ingredient, int amount = 1)
        {
            return ingredient != null && amount >= 1 && Count(ingredient) >= amount;
        }

        /// <summary>Everything owned, sorted by ingredient Id so the order is stable.</summary>
        public IReadOnlyList<IngredientAmount> GetAll()
        {
            return counts
                .OrderBy(pair => pair.Key.Id, StringComparer.Ordinal)
                .Select(pair => new IngredientAmount(pair.Key, pair.Value))
                .ToList();
        }

        /// <summary>Checks whether Add would succeed, without changing anything.</summary>
        public TransactionResult CanAdd(IngredientDefinition ingredient, int amount)
        {
            if (ingredient == null)
                return TransactionResult.Fail(TransactionFailure.InvalidItem, "No ingredient given.");
            if (amount <= 0)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Amount must be at least 1 (got " + amount + ").");
            if ((long)Count(ingredient) + amount > int.MaxValue)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Too many " + ingredient.DisplayName + ".");
            return TransactionResult.Ok();
        }

        public TransactionResult Add(IngredientDefinition ingredient, int amount)
        {
            var check = CanAdd(ingredient, amount);
            if (!check.Success) return check;

            int newCount = Count(ingredient) + amount;
            counts[ingredient] = newCount;
            OnCountChanged?.Invoke(ingredient, newCount);
            return TransactionResult.Ok();
        }

        public TransactionResult Remove(IngredientDefinition ingredient, int amount)
        {
            if (ingredient == null)
                return TransactionResult.Fail(TransactionFailure.InvalidItem, "No ingredient given.");
            if (amount <= 0)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Amount must be at least 1 (got " + amount + ").");

            int current = Count(ingredient);
            if (current < amount)
                return TransactionResult.Fail(TransactionFailure.InsufficientItems,
                    "Need " + amount + " " + ingredient.DisplayName + " but only have " + current + ".");

            int newCount = current - amount;
            if (newCount == 0) counts.Remove(ingredient);
            else counts[ingredient] = newCount;
            OnCountChanged?.Invoke(ingredient, newCount);
            return TransactionResult.Ok();
        }
    }
}
