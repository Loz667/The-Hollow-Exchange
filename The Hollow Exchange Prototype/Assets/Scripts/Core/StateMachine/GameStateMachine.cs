using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>
    /// Plain C# state machine with an explicit table of allowed transitions. It knows nothing about nights,
    /// gold or patrons; the run flow decides when to request each transition.
    ///
    /// All run-ending checks (rent, deaths, victory) happen at NightEnd, so the only way to RunEnd is from there.
    /// </summary>
    public sealed class GameStateMachine
    {
        static readonly GameState[] NoStates = new GameState[0];

        static readonly Dictionary<GameState, GameState[]> Allowed = new Dictionary<GameState, GameState[]>
        {
            { GameState.Boot, new[] { GameState.MetaHub } },
            { GameState.MetaHub, new[] { GameState.NightStart } },
            { GameState.NightStart, new[] { GameState.Investigating } },
            { GameState.Investigating, new[] { GameState.Crafting } },
            { GameState.Crafting, new[] { GameState.Investigating, GameState.RavenReport } },
            { GameState.RavenReport, new[] { GameState.BoonPick } },
            { GameState.BoonPick, new[] { GameState.NightEnd } },
            { GameState.NightEnd, new[] { GameState.NightStart, GameState.RunEnd } },
            { GameState.RunEnd, new[] { GameState.MetaHub } }
        };

        bool isTransitioning;

        /// <summary>The current state. The machine starts in Boot.</summary>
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
        /// Moves to the next state if the transition is allowed. Returns false (and changes nothing) if it is not.
        /// Throws InvalidOperationException if called from inside an OnStateChanged handler: that is a
        /// programming mistake, so defer the request until the handler returns.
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
