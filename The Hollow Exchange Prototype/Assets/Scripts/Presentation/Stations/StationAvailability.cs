using System.Collections.Generic;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Which stations can be used in which game state (decided for Phase 13). Plain C#.
    /// Counter: NightStart, Investigating, Crafting. Notebook desk, supplier shelf, crafting bench: Investigating,
    /// Crafting. Door: Crafting. Raven window: RavenReport, BoonPick. Ledger desk: MetaHub, NightEnd, RunEnd.
    /// </summary>
    public static class StationAvailability
    {
        static readonly Dictionary<StationKind, GameState[]> Table = new Dictionary<StationKind, GameState[]>
        {
            { StationKind.Counter, new[] { GameState.NightStart, GameState.Investigating, GameState.Crafting } },
            { StationKind.NotebookDesk, new[] { GameState.Investigating, GameState.Crafting } },
            { StationKind.SupplierShelf, new[] { GameState.Investigating, GameState.Crafting } },
            { StationKind.CraftingBench, new[] { GameState.Investigating, GameState.Crafting } },
            { StationKind.Door, new[] { GameState.Crafting } },
            { StationKind.RavenWindow, new[] { GameState.RavenReport, GameState.BoonPick } },
            { StationKind.LedgerDesk, new[] { GameState.MetaHub, GameState.NightEnd, GameState.RunEnd } }
        };

        static readonly GameState[] None = new GameState[0];

        public static bool IsAvailable(StationKind station, GameState state)
        {
            return Table.TryGetValue(station, out var states) && System.Array.IndexOf(states, state) >= 0;
        }

        /// <summary>The states in which the station can be used.</summary>
        public static IReadOnlyList<GameState> StatesFor(StationKind station)
        {
            return Table.TryGetValue(station, out var states) ? states : None;
        }
    }
}
