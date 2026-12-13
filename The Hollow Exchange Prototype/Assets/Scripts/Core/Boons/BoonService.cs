using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Offers boons after each Raven Report and applies the one the player picks. On entering BoonPick it draws an
    /// offer from the run's Boons stream; if the run is already lost (no lives remaining) the offer is empty and no
    /// draws are made. Effects are applied by a switch on EffectType only. Plain C#.
    ///
    /// Eligible boons: the pool's distinct, non-null boons in pool order, minus non-stackable boons already taken.
    /// Draws: a partial Fisher-Yates shuffle, NextInt(i, eligible) for i = 0 .. offered - 1, where offered is
    /// min(BoonChoicesPerPick, eligible). The offer is then listed in pool order.
    /// </summary>
    public sealed class BoonService : IDisposable
    {
        static readonly BoonDefinition[] NoBoons = new BoonDefinition[0];

        readonly RunState state;
        readonly GameStateMachine stateMachine;
        readonly Economy economy;
        readonly Inventory inventory;
        readonly List<BoonDefinition> pool;
        readonly List<BoonDefinition> taken = new List<BoonDefinition>();
        BoonDefinition[] offer = NoBoons;
        bool offerPicked;

        /// <summary>Raised after an offer is drawn on entering BoonPick, also when it is empty.</summary>
        public event Action<IReadOnlyList<BoonDefinition>> OnBoonsOffered;

        /// <summary>Raised after a picked boon's effect has been applied.</summary>
        public event Action<BoonDefinition> OnBoonPicked;

        /// <param name="pool">The boons that can be offered. Null uses the run's InitialBoonPool; Phase 10 unlocks pass a larger pool.</param>
        public BoonService(RunState state, Economy economy, Inventory inventory, GameStateMachine stateMachine,
            IEnumerable<BoonDefinition> pool = null)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));

            this.pool = new List<BoonDefinition>(pool ?? state.Definition.InitialBoonPool);
            stateMachine.OnStateChanged += HandleStateChanged;
        }

        /// <summary>Stops listening to the state machine, so a finished run makes no more offers.</summary>
        public void Dispose()
        {
            stateMachine.OnStateChanged -= HandleStateChanged;
        }

        /// <summary>The boons that can be offered.</summary>
        public IReadOnlyList<BoonDefinition> Pool => pool;

        /// <summary>The latest offer, in pool order. Empty before the first BoonPick or when nothing could be offered.</summary>
        public IReadOnlyList<BoonDefinition> CurrentOffer => offer;

        /// <summary>True if there is an offer the player has not picked from yet.</summary>
        public bool HasOpenOffer => offer.Length > 0 && !offerPicked;

        /// <summary>Every boon taken this run, in order.</summary>
        public IReadOnlyList<BoonDefinition> Taken => taken;

        /// <summary>Applies the boon's effect if it is in the open offer. A refusal changes nothing.</summary>
        public BoonPickResult Pick(BoonDefinition boon)
        {
            if (offer.Length == 0) return BoonPickResult.Fail(boon, BoonPickFailure.NoOffer, "There are no boons on offer.");
            if (offerPicked) return BoonPickResult.Fail(boon, BoonPickFailure.AlreadyPicked, "A boon has already been taken tonight.");
            if (boon == null || Array.IndexOf(offer, boon) < 0)
                return BoonPickResult.Fail(boon, BoonPickFailure.NotOffered, "That boon is not on offer.");

            var applied = ApplyEffect(boon);
            if (!applied.Success) return BoonPickResult.Fail(boon, BoonPickFailure.EffectFailed, applied.Message);

            offerPicked = true;
            taken.Add(boon);
            OnBoonPicked?.Invoke(boon);
            return BoonPickResult.Picked(boon);
        }

        /// <summary>Draws a new offer. Normally triggered by entering BoonPick.</summary>
        internal void Offer()
        {
            offerPicked = false;
            offer = state.LivesRemaining > 0 ? Draw() : NoBoons;
            OnBoonsOffered?.Invoke(offer);
        }

        BoonDefinition[] Draw()
        {
            var eligible = new List<BoonDefinition>();
            foreach (var boon in pool)
                if (boon != null && !eligible.Contains(boon) && (boon.IsStackable || !taken.Contains(boon)))
                    eligible.Add(boon);

            int count = Math.Min(Math.Max(0, state.Definition.BoonChoicesPerPick), eligible.Count);
            if (count == 0) return NoBoons;

            var random = state.Streams.Get(RandomPurpose.Boons);
            var order = new List<int>();
            for (int i = 0; i < eligible.Count; i++) order.Add(i);
            for (int i = 0; i < count; i++)
            {
                int j = random.NextInt(i, eligible.Count);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }

            var picked = order.GetRange(0, count);
            picked.Sort();
            var result = new BoonDefinition[count];
            for (int i = 0; i < count; i++) result[i] = eligible[picked[i]];
            return result;
        }

        TransactionResult ApplyEffect(BoonDefinition boon)
        {
            switch (boon.EffectType)
            {
                case BoonEffectType.SupplierDiscountPercent:
                    state.Modifiers.AddSupplierDiscountPercent(boon.Magnitude);
                    return TransactionResult.Ok();
                case BoonEffectType.KnowledgeBonus:
                    state.Modifiers.AddKnowledgeBonus(boon.Magnitude);
                    return TransactionResult.Ok();
                case BoonEffectType.PatronResolve:
                    state.Modifiers.AddPatronResolve(boon.Magnitude);
                    return TransactionResult.Ok();
                case BoonEffectType.GoldNow:
                    return economy.Earn(boon.Magnitude, "Boon: " + boon.DisplayName);
                case BoonEffectType.GrantIngredient:
                    return inventory.Add(boon.Ingredient, boon.Magnitude);
                default:
                    return TransactionResult.Fail(TransactionFailure.InvalidItem, "Unknown boon effect " + boon.EffectType + ".");
            }
        }

        void HandleStateChanged(GameState from, GameState to)
        {
            if (to == GameState.BoonPick) Offer();
        }
    }
}
