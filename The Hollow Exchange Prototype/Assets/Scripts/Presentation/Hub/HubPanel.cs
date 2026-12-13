using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The ledger desk at the hub: the profile (Renown, runs, best), the unlocks with Buy, a seed field with Start
    /// Run, a random start and How to play. Calls GameManager and UnlockService only.
    /// </summary>
    public sealed class HubPanel : ShopPanel
    {
        [SerializeField] HelpPanel help;

        string seedText = string.Empty;

        protected override string Title => "Ledger";

        protected override void Awake()
        {
            base.Awake();
            if (help == null) help = FindFirstObjectByType<HelpPanel>();
        }

        public override bool CanOpen => Game != null && Game.StateMachine != null && Game.StateMachine.Current == GameState.MetaHub;

        protected override void DrawContents()
        {
            var game = Game;
            if (!string.IsNullOrEmpty(game.ConfigurationError))
            {
                Text("This shop is not set up: " + game.ConfigurationError);
                return;
            }

            var profile = game.Profiles.Profile;
            Text("Renown: " + profile.Renown + "    Runs played: " + profile.RunsPlayed + "    Runs won: " + profile.RunsWon +
                 "    Best patrons served: " + profile.BestPatronsServed);

            Heading("Unlocks (spend Renown)");
            foreach (var status in game.Unlocks.GetUnlocks())
            {
                GUILayout.BeginHorizontal();
                Text(status.Unlock.DisplayName + " (" + status.Unlock.RenownCost + " Renown): " + status.Unlock.Description);
                if (status.IsPurchased) GUILayout.Label("Owned", GUILayout.Width(70f));
                else
                {
                    GUI.enabled = status.CanAfford;
                    if (GUILayout.Button("Buy", GUILayout.Width(70f))) Message = game.Unlocks.Buy(status.Unlock).Message;
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }

            Heading("Start a run");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed:", GUILayout.Width(40f));
            seedText = SeedInput.Filter(GUILayout.TextField(seedText, GUILayout.Width(120f)));
            GUI.enabled = SeedInput.TryParse(seedText, out _);
            if (GUILayout.Button("Start run")) BeginRun(true);
            GUI.enabled = true;
            if (GUILayout.Button("Random seed")) BeginRun(false);
            GUILayout.EndHorizontal();
            Text("The same seed gives the same patrons, stock and descents, so a run can be replayed.");
        }

        void BeginRun(bool typed)
        {
            var result = typed && SeedInput.TryParse(seedText, out int seed) ? Game.StartRun(seed) : Game.StartRandomRun();
            Message = result.Message;
        }

        protected override void DrawButtons()
        {
            if (help != null && GUILayout.Button("How to play")) help.Open();
        }
    }
}
