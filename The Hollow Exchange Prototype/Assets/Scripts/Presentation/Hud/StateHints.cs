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
                    return "Talk to the patron, inspect the glowing marks on their gear, then propose an insight at the notebook desk.";
                case GameState.Crafting: return "Crafting, buying and sending are in the harness for now (Esc).";
                case GameState.RavenReport: return "Read the raven's report in the harness (Esc).";
                case GameState.BoonPick: return "Choose a boon in the harness (Esc).";
                case GameState.NightEnd: return "The night is over. Continue in the harness (Esc).";
                case GameState.RunEnd: return "The run is over. Return to the hub in the harness (Esc).";
                default: return string.Empty;
            }
        }
    }
}
