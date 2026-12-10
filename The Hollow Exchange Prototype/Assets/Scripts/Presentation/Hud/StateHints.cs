using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The HUD's one-line hint for each game state, pointing at the station to use next. Plain C#.</summary>
    public static class StateHints
    {
        public static string For(GameState state)
        {
            switch (state)
            {
                case GameState.Boot: return "Opening the shop...";
                case GameState.MetaHub: return "Walk to the gold ledger desk and press E to start a run.";
                case GameState.NightStart: return "A patron is waiting at the counter. Talk to them.";
                case GameState.Investigating:
                    return "Talk to the patron, inspect the glowing marks on their gear and propose an insight at the notebook desk. Then craft at the bench.";
                case GameState.Crafting:
                    return "Buy ingredients at the supplier shelf and craft at the bench. Then send the patron out through the door.";
                case GameState.RavenReport: return "Morning. The raven is at the window with its report.";
                case GameState.BoonPick: return "Choose a boon at the raven window.";
                case GameState.NightEnd: return "The night is over. The ledger desk shows the rent paid.";
                case GameState.RunEnd: return "The run is over. The ledger desk shows how it went and starts the next one.";
                default: return string.Empty;
            }
        }
    }
}
