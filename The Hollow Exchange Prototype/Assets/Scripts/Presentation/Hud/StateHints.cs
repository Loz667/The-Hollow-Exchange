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
                case GameState.MetaHub: return "Open the ledger on the desk (E) to start a run.";
                case GameState.NightStart: return "A patron is waiting quietly at the counter. Talk to them.";
                case GameState.Investigating:
                    return "Talk to the patron, then inspect their gear at the bench. Connect clues in the notebook (Tab).";
                case GameState.Crafting:
                    return "Buy ingredients at the shelf and craft at the bench. Then send the patron out through the door.";
                case GameState.RavenReport: return "Morning. The raven is at the window with its report.";
                case GameState.BoonPick: return "Choose a boon at the raven window.";
                case GameState.NightEnd: return "The night is over. The ledger shows the rent paid.";
                case GameState.RunEnd: return "The run is over. The ledger shows how it went.";
                default: return string.Empty;
            }
        }
    }
}
