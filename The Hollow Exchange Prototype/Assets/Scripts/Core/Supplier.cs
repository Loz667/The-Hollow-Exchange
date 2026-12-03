using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Sells ingredients from a fixed catalogue at their BasePrice, with unlimited stock.
    /// A purchase either completes fully (gold spent, items added) or changes nothing.
    /// </summary>
    public sealed class Supplier
    {
        readonly Economy economy;
        readonly Inventory inventory;
        readonly List<IngredientDefinition> catalogue = new List<IngredientDefinition>();

        /// <param name="catalogue">What is for sale. Null entries and duplicates are ignored.</param>
        public Supplier(Economy economy, Inventory inventory, IEnumerable<IngredientDefinition> catalogue)
        {
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

            if (catalogue == null) return;
            foreach (var item in catalogue)
                if (item != null && !this.catalogue.Contains(item)) this.catalogue.Add(item);
        }

        public IReadOnlyList<IngredientDefinition> Catalogue => catalogue;

        public bool Sells(IngredientDefinition ingredient)
        {
            return ingredient != null && catalogue.Contains(ingredient);
        }

        /// <summary>The price of one unit (its BasePrice), or 0 for null.</summary>
        public int GetUnitPrice(IngredientDefinition ingredient)
        {
            return ingredient == null ? 0 : ingredient.BasePrice;
        }

        public TransactionResult Buy(IngredientDefinition ingredient, int quantity)
        {
            if (ingredient == null)
                return TransactionResult.Fail(TransactionFailure.InvalidItem, "No ingredient given.");
            if (quantity <= 0)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Quantity must be at least 1 (got " + quantity + ").");
            if (!Sells(ingredient))
                return TransactionResult.Fail(TransactionFailure.NotForSale, ingredient.DisplayName + " is not sold here.");

            var canAdd = inventory.CanAdd(ingredient, quantity);
            if (!canAdd.Success) return canAdd;

            long total = (long)ingredient.BasePrice * quantity;
            if (total > economy.Gold)
                return TransactionResult.Fail(TransactionFailure.InsufficientGold,
                    "Need " + total + " gold but only have " + economy.Gold + ".");

            if (total > 0)
            {
                var spend = economy.Spend((int)total, "Bought " + quantity + "x " + ingredient.DisplayName);
                if (!spend.Success) return spend;
            }

            return inventory.Add(ingredient, quantity);
        }
    }
}
