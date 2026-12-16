using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The ledger at the hub, drawn as the shop's account book: the profile (Renown, runs, best) on the left page, the
    /// unlocks with Buy on the right, Open the shop (every run gets a new random seed) and How to play. Calls
    /// GameManager and UnlockService only.
    /// </summary>
    public sealed class HubPanel : ShopPanel
    {
        [SerializeField] HelpPanel help;

        protected override string Title => "The Shop Ledger";

        protected override BookLook? Book => BookLook.Ledger;

        protected override string RightPageTitle => "Improvements (paid in Renown)";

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
            Heading("Accounts");
            Text("Renown: " + profile.Renown);
            Text("Runs played: " + profile.RunsPlayed + "    Runs won: " + profile.RunsWon);
            Text("Most patrons served in a run: " + profile.BestPatronsServed);

            Heading("Tonight");
            Text("Every run brings different patrons, troubles and stock.");
            GUILayout.Space(8);
            if (GUILayout.Button("Open the shop for a new run")) Message = game.StartRandomRun().Message;
        }

        protected override void DrawRightPage()
        {
            var game = Game;
            if (!string.IsNullOrEmpty(game.ConfigurationError)) return;

            foreach (var status in game.Unlocks.GetUnlocks())
            {
                Text("<b>" + status.Unlock.DisplayName + "</b> (" + status.Unlock.RenownCost + " Renown)");
                Note(status.Unlock.Description);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (status.IsPurchased) Note("Owned");
                else
                {
                    GUI.enabled = status.CanAfford;
                    if (GUILayout.Button("Buy", GUILayout.Width(120f))) Message = game.Unlocks.Buy(status.Unlock).Message;
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(6);
            }
        }

        protected override void DrawButtons()
        {
            if (help != null && GUILayout.Button("How to play")) help.Open();
        }
    }
}
