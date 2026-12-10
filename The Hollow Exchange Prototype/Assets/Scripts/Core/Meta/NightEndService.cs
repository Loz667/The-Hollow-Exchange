using System;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Closes each night on entering NightEnd and decides whether the run goes on. Checks, in order:
    /// 1) deaths reached MaxPatronDeaths: DefeatByDeaths (no rent);
    /// 2) pay RentPerNight; if the gold cannot cover it: Bankruptcy (nothing is paid);
    /// 3) every patron served: Victory;
    /// 4) no unlocked recipe can be made even at the cheapest prices: DefeatSoftLocked.
    /// Otherwise the night index advances for the next NightStart. When the run ends, the summary (with Renown) is
    /// recorded in the profile, which is saved, and OnRunEnded is raised. The flow then moves to NightStart or RunEnd.
    /// Plain C#.
    /// </summary>
    public sealed class NightEndService : IDisposable
    {
        readonly RunState state;
        readonly GameStateMachine stateMachine;
        readonly Economy economy;
        readonly Inventory inventory;
        readonly KnowledgeLedger ledger;
        readonly ProfileService profiles;

        /// <summary>Raised after every night end with the outcome (Ongoing included).</summary>
        public event Action<RunOutcome> OnNightEnded;

        /// <summary>Raised once, when the run ends, after the profile has been updated and saved.</summary>
        public event Action<RunSummary> OnRunEnded;

        public NightEndService(RunState state, Economy economy, Inventory inventory, KnowledgeLedger ledger,
            ProfileService profiles, GameStateMachine stateMachine)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            this.stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));

            stateMachine.OnStateChanged += HandleStateChanged;
        }

        /// <summary>Stops listening to the state machine, so a finished run's night end no longer runs.</summary>
        public void Dispose()
        {
            stateMachine.OnStateChanged -= HandleStateChanged;
        }

        /// <summary>The outcome of the latest night end. Ongoing before the first one.</summary>
        public RunOutcome Outcome { get; private set; } = RunOutcome.Ongoing;

        public bool IsRunOver => Outcome != RunOutcome.Ongoing;

        /// <summary>Rent paid at the latest night end (0 if none was due or it could not be paid).</summary>
        public int LastRentPaid { get; private set; }

        /// <summary>The run's summary once it has ended; otherwise null.</summary>
        public RunSummary Summary { get; private set; }

        /// <summary>Ends the current night. Does nothing once the run is over. Normally triggered by NightEnd.</summary>
        internal void EndNight()
        {
            if (IsRunOver) return;

            LastRentPaid = 0;
            Outcome = Decide();
            OnNightEnded?.Invoke(Outcome);

            if (Outcome == RunOutcome.Ongoing)
            {
                state.AdvanceNight();
                return;
            }

            Summary = BuildSummary();
            profiles.RecordRun(Summary);
            OnRunEnded?.Invoke(Summary);
        }

        RunOutcome Decide()
        {
            var run = state.Definition;
            if (state.Deaths >= run.MaxPatronDeaths) return RunOutcome.DefeatByDeaths;

            int rent = Math.Max(0, run.RentPerNight);
            if (rent > 0)
            {
                if (!economy.CanAfford(rent)) return RunOutcome.Bankruptcy;
                economy.Spend(rent, "Rent for night " + state.NightNumber);
                LastRentPaid = rent;
            }

            if (state.AllPatronsServed) return RunOutcome.Victory;

            if (RunEndRules.IsSoftLocked(run, ledger, inventory, economy.Gold, state.Modifiers.SupplierDiscountPercent))
                return RunOutcome.DefeatSoftLocked;

            return RunOutcome.Ongoing;
        }

        RunSummary BuildSummary()
        {
            var insights = ledger.GetInsights();
            var ids = new string[insights.Count];
            for (int i = 0; i < insights.Count; i++) ids[i] = insights[i].Id;

            return new RunSummary(Outcome, state.Seed, state.NightNumber, state.PatronsServed, state.PatronsSurvived,
                state.Triumphs, state.Discoveries, state.Deaths, economy.Gold,
                RunEndRules.Renown(state.Definition, state.History, Outcome), ids);
        }

        void HandleStateChanged(GameState from, GameState to)
        {
            if (to == GameState.NightEnd) EndNight();
        }
    }
}
