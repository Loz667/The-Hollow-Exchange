using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>
    /// Plain C# state machine with an explicit table of allowed transitions.
    /// It knows nothing about nights or commissions; GameSession layers those rules on top.
    /// </summary>
    public sealed class GameStateMachine
    {
        static readonly GameState[] NoStates = new GameState[0];

        static readonly Dictionary<GameState, GameState[]> Allowed = new Dictionary<GameState, GameState[]>
        {
            { GameState.Boot, new[] { GameState.ShopIdle } },
            { GameState.ShopIdle, new[] { GameState.CustomerArrived } },
            { GameState.CustomerArrived, new[] { GameState.Investigating } },
            { GameState.Investigating, new[] { GameState.Crafting } },
            { GameState.Crafting, new[] { GameState.Investigating, GameState.Delivery } },
            { GameState.Delivery, new[] { GameState.RavenReport } },
            { GameState.RavenReport, new[] { GameState.NightSummary } },
            { GameState.NightSummary, new[] { GameState.ShopIdle } }
        };

        bool isTransitioning;

        /// <summary>The state the machine is in. It starts in Boot.</summary>
        public GameState Current { get; private set; } = GameState.Boot;

        /// <summary>Raised after every successful transition with (from, to).</summary>
        public event Action<GameState, GameState> OnStateChanged;

        /// <summary>The states that can be reached from the given state.</summary>
        public static IReadOnlyList<GameState> AllowedFrom(GameState state)
        {
            return Allowed.TryGetValue(state, out var targets) ? targets : NoStates;
        }

        /// <summary>The states reachable from the current state (e.g. to build debug buttons).</summary>
        public IReadOnlyList<GameState> AllowedTransitions => AllowedFrom(Current);

        public bool CanTransitionTo(GameState next)
        {
            foreach (var target in AllowedFrom(Current))
                if (target == next) return true;
            return false;
        }

        /// <summary>
        /// Moves to the next state if the transition is allowed. Returns false (and changes nothing)
        /// if it is not allowed. Throws InvalidOperationException if called from inside an
        /// OnStateChanged handler: that is a programming mistake, so defer the request instead.
        /// </summary>
        public bool TryTransition(GameState next)
        {
            if (isTransitioning)
                throw new InvalidOperationException("TryTransition was called from inside an OnStateChanged handler. Defer the request until the handler returns.");

            if (!CanTransitionTo(next)) return false;

            var from = Current;
            Current = next;

            isTransitioning = true;
            try
            {
                OnStateChanged?.Invoke(from, next);
            }
            finally
            {
                isTransitioning = false;
            }
            return true;
        }
    }
}
