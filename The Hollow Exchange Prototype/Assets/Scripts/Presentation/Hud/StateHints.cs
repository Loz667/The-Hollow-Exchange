using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The HUD's one-line hint for each game state. Steps that are not in the shop yet point to the harness. Plain C#.</summary>
    public static class StateHints
    {
        public static string For(GameState state)
        {
            switch (state)
            {
                case GameState.Boot: return "Opening the shop...";
                case GameState.MetaHub: return "Press Esc and start a run from the harness (the ledger desk comes later).";
                case GameState.NightStart: return "A patron is waiting at the counter. Talk to them.";
                case GameState.Investigating:
                    return "Talk to the patron, inspect the glowing marks on their gear and propose an insight at the notebook desk. Then craft at the bench.";
                case GameState.Crafting:
                    return "Buy ingredients at the supplier shelf and craft at the bench. Then send the patron out through the door.";
                case GameState.RavenReport: return "Morning. The raven is at the window with its report.";
                case GameState.BoonPick: return "Choose a boon at the raven window.";
                case GameState.NightEnd: return "The night is over. The ledger desk shows the rent paid.";
                case GameState.RunEnd: return "The run is over. Return to the hub in the harness (Esc).";
                default: return string.Empty;
            }
        }
    }
}
