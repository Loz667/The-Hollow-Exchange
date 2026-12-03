using System;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Everything about the current run: the state machine, the night counter, the commission
    /// being worked on and the services. Plain C#. GameManager builds the services and passes them in.
    /// </summary>
    public sealed class GameSession
    {
        readonly GameServices services;

        /// <param name="totalNights">How many nights the run lasts (1 for the vertical slice).</param>
        public GameSession(int totalNights, GameServices services)
        {
            if (totalNights < 1) throw new ArgumentOutOfRangeException(nameof(totalNights), "A run needs at least one night.");
            this.services = services ?? throw new ArgumentNullException(nameof(services));

            TotalNights = totalNights;
            NightNumber = 1;
            StateMachine = new GameStateMachine();
            StateMachine.OnStateChanged += HandleStateChanged;
        }

        public GameStateMachine StateMachine { get; }

        public Inventory Inventory => services.Inventory;
        public Economy Economy => services.Economy;
        public Supplier Supplier => services.Supplier;

        /// <summary>What the player knows. Lives for the whole run and is never reset between commissions.</summary>
        public KnowledgeLedger Knowledge => services.Knowledge;

        public CraftingService Crafting => services.Crafting;
        public Reputation Reputation => services.Reputation;
        public RavenReportService RavenReports => services.RavenReports;

        /// <summary>The current night, starting at 1. It advances when NightSummary returns to ShopIdle.</summary>
        public int NightNumber { get; private set; }

        public int TotalNights { get; }

        /// <summary>True on the last night of the run. Callers decide whether to start another.</summary>
        public bool IsFinalNight => NightNumber >= TotalNights;

        /// <summary>The commission being worked on, or null between customers.</summary>
        public CommissionDefinition CurrentCommission { get; private set; }

        public event Action<int> OnNightChanged;
        public event Action<CommissionDefinition> OnCommissionChanged;

        /// <summary>Sets the active commission. Passing null clears it.</summary>
        public void SetCurrentCommission(CommissionDefinition commission)
        {
            if (CurrentCommission == commission) return;
            CurrentCommission = commission;
            OnCommissionChanged?.Invoke(commission);
        }

        public void ClearCurrentCommission()
        {
            SetCurrentCommission(null);
        }

        void HandleStateChanged(GameState from, GameState to)
        {
            if (to != GameState.ShopIdle) return;

            if (from == GameState.NightSummary)
            {
                NightNumber++;
                OnNightChanged?.Invoke(NightNumber);
            }

            // Back in the shop with no customer: the previous commission is finished.
            ClearCurrentCommission();
        }
    }
}
