using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// The rotating supplier. Each time a night starts it restocks from the run's seeded Supplier stream: it
    /// always stocks the base ingredient plus a random selection of the rest, and gives each item a random price
    /// multiplier (80, 100 or 120 percent). The supplier discount modifier is applied whenever a price is read.
    /// Stock quantity is unlimited. A purchase either completes fully or changes nothing.
    ///
    /// Random draws, in order: how many extras (1 to all of them), a partial shuffle to pick which, then one
    /// multiplier per stocked item (base first, then extras in roster order).
    /// </summary>
    public sealed class Supplier : IDisposable
    {
        readonly struct Entry
        {
            public Entry(IngredientDefinition ingredient, int multiplierPercent)
            {
                Ingredient = ingredient;
                MultiplierPercent = multiplierPercent;
            }

            public IngredientDefinition Ingredient { get; }
            public int MultiplierPercent { get; }
        }

        readonly RunState state;
        readonly Economy economy;
        readonly Inventory inventory;
        readonly GameStateMachine stateMachine;
        readonly List<Entry> stock = new List<Entry>();

        /// <summary>Raised after the stock changes.</summary>
        public event Action OnRestocked;

        public Supplier(RunState state, Economy economy, Inventory inventory, GameStateMachine stateMachine)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));

            stateMachine.OnStateChanged += HandleStateChanged;
        }

        /// <summary>Stops listening to the state machine, so a finished run's supplier no longer restocks.</summary>
        public void Dispose()
        {
            stateMachine.OnStateChanged -= HandleStateChanged;
        }

        /// <summary>Tonight's stock with current prices: the base ingredient first, then the extras in roster order. Empty before the first night.</summary>
        public IReadOnlyList<SupplierOffer> Offers
        {
            get
            {
                var offers = new List<SupplierOffer>();
                foreach (var entry in stock)
                    offers.Add(new SupplierOffer(entry.Ingredient, entry.MultiplierPercent, PriceOf(entry)));
                return offers;
            }
        }

        public bool Sells(IngredientDefinition ingredient)
        {
            return FindEntry(ingredient, out _);
        }

        /// <summary>The current price of one unit, or false if the supplier does not stock it tonight.</summary>
        public bool TryGetPrice(IngredientDefinition ingredient, out int unitPrice)
        {
            if (FindEntry(ingredient, out var entry))
            {
                unitPrice = PriceOf(entry);
                return true;
            }
            unitPrice = 0;
            return false;
        }

        public TransactionResult Buy(IngredientDefinition ingredient, int quantity)
        {
            if (ingredient == null)
                return TransactionResult.Fail(TransactionFailure.InvalidItem, "No ingredient given.");
            if (quantity <= 0)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Quantity must be at least 1 (got " + quantity + ").");
            if (!FindEntry(ingredient, out var entry))
                return TransactionResult.Fail(TransactionFailure.NotForSale, ingredient.DisplayName + " is not in stock tonight.");

            var canAdd = inventory.CanAdd(ingredient, quantity);
            if (!canAdd.Success) return canAdd;

            long total = (long)PriceOf(entry) * quantity;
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

        /// <summary>Replaces the stock using the run's Supplier random stream. Normally triggered by NightStart.</summary>
        internal void Restock()
        {
            var random = state.Streams.Get(RandomPurpose.Supplier);
            var baseIngredient = state.Definition.BaseIngredient;

            var rest = new List<IngredientDefinition>();
            foreach (var ingredient in state.Definition.SupplierIngredients)
                if (ingredient != null && ingredient != baseIngredient && !rest.Contains(ingredient)) rest.Add(ingredient);

            var stocked = new List<IngredientDefinition>();
            if (baseIngredient != null) stocked.Add(baseIngredient);
            stocked.AddRange(PickExtras(rest, random));

            stock.Clear();
            var multipliers = SupplierPricing.MultiplierPercents;
            foreach (var ingredient in stocked)
                stock.Add(new Entry(ingredient, multipliers[random.NextInt(0, multipliers.Count)]));

            OnRestocked?.Invoke();
        }

        static List<IngredientDefinition> PickExtras(List<IngredientDefinition> rest, IRandomSource random)
        {
            var extras = new List<IngredientDefinition>();
            if (rest.Count == 0) return extras;

            int count = random.NextInt(1, rest.Count + 1);

            // Partial Fisher-Yates shuffle of the indices, then back into roster order.
            var order = Enumerable.Range(0, rest.Count).ToList();
            for (int i = 0; i < count; i++)
            {
                int j = random.NextInt(i, rest.Count);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }

            var picked = order.GetRange(0, count);
            picked.Sort();
            foreach (int index in picked) extras.Add(rest[index]);
            return extras;
        }

        void HandleStateChanged(GameState from, GameState to)
        {
            if (to == GameState.NightStart) Restock();
        }

        bool FindEntry(IngredientDefinition ingredient, out Entry entry)
        {
            foreach (var candidate in stock)
            {
                if (candidate.Ingredient == ingredient && ingredient != null)
                {
                    entry = candidate;
                    return true;
                }
            }
            entry = default;
            return false;
        }

        int PriceOf(Entry entry)
        {
            return SupplierPricing.ComputePrice(entry.Ingredient.BasePrice, entry.MultiplierPercent,
                state.Modifiers.SupplierDiscountPercent);
        }
    }
}
