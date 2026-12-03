using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Drives one commission through the nightly loop and keeps the game state in step with it.
    /// Each step is allowed only in one state and moves the state machine on:
    ///
    ///   CallNextCustomer      ShopIdle        -> CustomerArrived   (picks the next commission)
    ///   Accept                CustomerArrived -> Investigating
    ///   BeginCrafting         Investigating   -> Crafting
    ///   ReturnToInvestigation Crafting        -> Investigating
    ///   Deliver               Crafting        -> Delivery          (needs a crafted item)
    ///   ReceiveRavenReport    Delivery        -> RavenReport       (scores the item, applies the report)
    ///   Complete              RavenReport     -> NightSummary      (marks the commission done)
    ///   StartNextNight        NightSummary    -> ShopIdle          (refused on the final night)
    ///
    /// Evidence, shopping and crafting happen through the session's services while in the matching state.
    /// Do not call these steps from inside a state-change handler; see GameStateMachine.TryTransition.
    /// </summary>
    public sealed class CommissionService
    {
        readonly GameSession session;
        readonly List<CommissionDefinition> roster = new List<CommissionDefinition>();
        readonly List<CommissionDefinition> completed = new List<CommissionDefinition>();

        /// <summary>Raised after a commission is completed, once the state is NightSummary.</summary>
        public event Action<CommissionDefinition, RavenReport> OnCommissionCompleted;

        /// <param name="commissions">The run's commissions in the order they are offered. Nulls and duplicates are ignored.</param>
        public CommissionService(GameSession session, IEnumerable<CommissionDefinition> commissions)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));

            if (commissions != null)
                foreach (var commission in commissions)
                    if (commission != null && !roster.Contains(commission)) roster.Add(commission);

            session.Crafting.OnItemCrafted += HandleItemCrafted;
        }

        GameState State => session.StateMachine.Current;

        /// <summary>The commission being worked on, or null between customers.</summary>
        public CommissionDefinition CurrentCommission => session.CurrentCommission;

        /// <summary>The most recently crafted item for the current commission. This is what Deliver hands over.</summary>
        public CraftedItem CurrentItem { get; private set; }

        /// <summary>The report from the last delivery. Valid once the RavenReport state is entered.</summary>
        public RavenReport LastReport { get; private set; }

        public IReadOnlyList<CommissionDefinition> Completed => completed;

        /// <summary>The first commission in the roster that has not been completed, or null.</summary>
        public CommissionDefinition NextCommission => roster.FirstOrDefault(c => !completed.Contains(c));

        /// <summary>True when the final night's summary has been reached.</summary>
        public bool IsRunComplete => State == GameState.NightSummary && session.IsFinalNight;

        public bool CanCallNextCustomer => State == GameState.ShopIdle && NextCommission != null;
        public bool CanAccept => State == GameState.CustomerArrived;
        public bool CanBeginCrafting => State == GameState.Investigating;
        public bool CanReturnToInvestigation => State == GameState.Crafting;
        public bool CanDeliver => State == GameState.Crafting && CurrentItem != null;
        public bool CanReceiveRavenReport => State == GameState.Delivery;
        public bool CanComplete => State == GameState.RavenReport;
        public bool CanStartNextNight => State == GameState.NightSummary && !session.IsFinalNight;

        public FlowResult CallNextCustomer()
        {
            if (State != GameState.ShopIdle) return WrongState("call the next customer");

            var next = NextCommission;
            if (next == null) return FlowResult.Failed(FlowFailure.NoCommissionAvailable, "No customers are waiting.");

            CurrentItem = null;
            LastReport = null;

            // Set before the transition so CustomerArrived handlers can already read the commission.
            session.SetCurrentCommission(next);
            session.StateMachine.TryTransition(GameState.CustomerArrived);
            return FlowResult.Succeeded();
        }

        public FlowResult Accept()
        {
            return Move(GameState.CustomerArrived, GameState.Investigating, "accept the commission");
        }

        public FlowResult BeginCrafting()
        {
            return Move(GameState.Investigating, GameState.Crafting, "start crafting");
        }

        public FlowResult ReturnToInvestigation()
        {
            return Move(GameState.Crafting, GameState.Investigating, "go back to investigating");
        }

        public FlowResult Deliver()
        {
            if (State != GameState.Crafting) return WrongState("deliver an item");
            if (CurrentItem == null) return FlowResult.Failed(FlowFailure.NoItem, "Craft something to deliver first.");

            session.StateMachine.TryTransition(GameState.Delivery);
            return FlowResult.Succeeded();
        }

        /// <summary>
        /// Scores the delivered item and applies the Raven Report (gold, reputation, evidence).
        /// If the report cannot be produced the state stays at Delivery and nothing changes.
        /// </summary>
        public FlowResult ReceiveRavenReport()
        {
            if (State != GameState.Delivery) return WrongState("receive the raven's report");

            var result = session.RavenReports.Deliver(session.CurrentCommission, CurrentItem);
            if (!result.Success) return FlowResult.Failed(FlowFailure.ReportFailed, result.Message);

            LastReport = result.Report;
            session.StateMachine.TryTransition(GameState.RavenReport);
            return FlowResult.Succeeded(result.Report);
        }

        public FlowResult Complete()
        {
            if (State != GameState.RavenReport) return WrongState("complete the commission");

            var commission = session.CurrentCommission;
            if (!completed.Contains(commission)) completed.Add(commission);
            CurrentItem = null;

            session.StateMachine.TryTransition(GameState.NightSummary);
            OnCommissionCompleted?.Invoke(commission, LastReport);
            return FlowResult.Succeeded();
        }

        /// <summary>Starts the next night. Refused on the final night: the run is complete.</summary>
        public FlowResult StartNextNight()
        {
            if (State != GameState.NightSummary) return WrongState("start the next night");
            if (session.IsFinalNight)
                return FlowResult.Failed(FlowFailure.RunComplete, "That was the final night. The run is complete.");

            session.StateMachine.TryTransition(GameState.ShopIdle);
            return FlowResult.Succeeded();
        }

        FlowResult Move(GameState required, GameState next, string action)
        {
            if (State != required) return WrongState(action);
            session.StateMachine.TryTransition(next);
            return FlowResult.Succeeded();
        }

        FlowResult WrongState(string action)
        {
            return FlowResult.Failed(FlowFailure.WrongState,
                "You can't " + action + " right now (the shop is in the " + State + " state).");
        }

        void HandleItemCrafted(CraftedItem item)
        {
            // Track crafts made while a commission is active, whichever state the caller was in.
            if (session.CurrentCommission != null) CurrentItem = item;
        }
    }
}
