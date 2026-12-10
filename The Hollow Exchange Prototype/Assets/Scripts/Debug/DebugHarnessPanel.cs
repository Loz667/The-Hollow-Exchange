using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.DebugHarness
{
    /// <summary>
    /// Phase 11 debug harness: an IMGUI panel that plays a whole run with buttons and text only. It reads public
    /// state and calls GameManager and RunSession steps; it holds no game rules. Put it next to the GameManager.
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public sealed class DebugHarnessPanel : MonoBehaviour
    {
        const float Width = 640f;

        [SerializeField] bool visible = true;
        [Tooltip("Off in the shop scene, where only F1 shows the harness.")]
        [SerializeField] bool showButtonWhenHidden = true;

        GameManager game;
        Vector2 scroll;
        string seedText = "12345";
        string lastMessage = string.Empty;
        RavenReport lastReport;
        readonly HashSet<EvidenceDefinition> selected = new HashSet<EvidenceDefinition>();

        /// <summary>Whether the full panel is shown (otherwise a "Show harness" button, or nothing in the shop).</summary>
        public bool Visible
        {
            get => visible;
            set => visible = value;
        }

        void OnEnable()
        {
            game = GetComponent<GameManager>();
            game.OnRunStarted += HandleRunStarted;
        }

        void OnDisable()
        {
            if (game != null) game.OnRunStarted -= HandleRunStarted;
        }

        void HandleRunStarted(RunSession session)
        {
            selected.Clear();
            lastReport = null;
            session.Descent.OnRavenReportReady += report => lastReport = report;
        }

        void OnGUI()
        {
            if (!visible)
            {
                if (showButtonWhenHidden && GUI.Button(new Rect(8, 8, 120, 24), "Show harness")) visible = true;
                return;
            }

            GUILayout.BeginArea(new Rect(8, 8, Width, Screen.height - 16), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("<b>The Hollow Exchange - debug harness</b>", Rich());
            if (GUILayout.Button("Hide", GUILayout.Width(60))) visible = false;
            GUILayout.EndHorizontal();

            scroll = GUILayout.BeginScrollView(scroll);
            DrawCurrentScreen();
            GUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(lastMessage)) GUILayout.Label("> " + lastMessage, Wrap());
            GUILayout.EndArea();
        }

        void DrawCurrentScreen()
        {
            if (game == null || game.StateMachine == null)
            {
                GUILayout.Label("No GameManager.");
                return;
            }

            if (!string.IsNullOrEmpty(game.ConfigurationError))
            {
                GUILayout.Label("Cannot start a run: " + game.ConfigurationError, Wrap());
                return;
            }

            var session = game.Session;
            if (session != null && game.StateMachine.Current != GameState.MetaHub)
                GUILayout.Label(DebugHarnessText.StatusLine(session), Wrap());

            switch (game.StateMachine.Current)
            {
                case GameState.MetaHub: DrawHub(); break;
                case GameState.NightStart: DrawNightStart(session); break;
                case GameState.Investigating: DrawInvestigation(session, true); break;
                case GameState.Crafting: DrawCrafting(session); break;
                case GameState.RavenReport: DrawReport(session); break;
                case GameState.BoonPick: DrawBoons(session); break;
                case GameState.NightEnd: DrawNightEnd(session); break;
                case GameState.RunEnd: DrawRunEnd(session); break;
                default: GUILayout.Label("State: " + game.StateMachine.Current); break;
            }
        }

        // ---------- hub ----------

        void DrawHub()
        {
            var profile = game.Profiles.Profile;
            Header("Meta hub");
            GUILayout.Label("Renown " + profile.Renown + "   Runs " + profile.RunsPlayed + " (won " + profile.RunsWon +
                            ")   Best patrons served " + profile.BestPatronsServed +
                            "   Recognised insights " + profile.RecognisedInsightIds.Count);

            Header("Unlocks");
            foreach (var status in game.Unlocks.GetUnlocks())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(status.Unlock.DisplayName + " (" + status.Unlock.RenownCost + " Renown) - " +
                                status.Unlock.Description, Wrap(), GUILayout.Width(Width - 140));
                if (status.IsPurchased) GUILayout.Label("Owned");
                else
                {
                    GUI.enabled = status.CanAfford;
                    if (GUILayout.Button("Buy")) lastMessage = game.Unlocks.Buy(status.Unlock).Message;
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
            }

            Header("New run");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Start random seed")) lastMessage = game.StartRandomRun().Message;
            seedText = GUILayout.TextField(seedText, GUILayout.Width(120));
            if (GUILayout.Button("Start this seed"))
                lastMessage = int.TryParse(seedText, out int seed) ? game.StartRun(seed).Message : "The seed must be a whole number.";
            GUI.enabled = game.LastSeed.HasValue;
            if (GUILayout.Button("Replay last seed")) lastMessage = game.ReplayLastSeed().Message;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        // ---------- night ----------

        void DrawNightStart(RunSession session)
        {
            var encounter = session.Encounter;
            Header("A patron arrives");
            if (encounter != null)
            {
                var t = encounter.Patron.Template;
                GUILayout.Label(t.DisplayName + ", " + t.Archetype + " (" + t.GearName + "). Reward " + t.BaseReward +
                                " gold, Resolve " + t.StartingResolve + ".", Wrap());
                GUILayout.Label("\"" + t.ProblemText + "\"", Wrap());
            }
            if (GUILayout.Button("Begin investigating")) lastMessage = session.BeginInvestigation().Message;
        }

        void DrawInvestigation(RunSession session, bool canGoToBench)
        {
            var encounter = session.Encounter;
            if (encounter == null) return;

            Header("Tonight's evidence: " + encounter.Patron.Template.DisplayName);
            foreach (var item in encounter.Evidence)
            {
                GUILayout.BeginHorizontal();
                if (session.Ledger.HasEvidence(item.Evidence))
                    GUILayout.Label("  [" + item.Source + "] " + item.Evidence.DisplayName +
                                    (item.HasDialogueLine ? " - \"" + item.DialogueLine + "\"" : ""), Wrap());
                else if (GUILayout.Button("Reveal (" + item.Source + ")", GUILayout.Width(200)))
                    lastMessage = session.RevealEvidence(item.Evidence).Message;
                GUILayout.EndHorizontal();
            }

            DrawNotebook(session);

            if (encounter.TryGetDiagnosedCause(session.Ledger, out var cause))
                GUILayout.Label("Diagnosed cause: " + cause.DisplayName, Wrap());

            if (canGoToBench && GUILayout.Button("Go to the bench")) lastMessage = session.GoToCrafting().Message;
        }

        void DrawNotebook(RunSession session)
        {
            Header("Notebook (tick clues, then propose)");
            foreach (var evidence in session.Ledger.GetAllEvidence())
            {
                session.Ledger.TryGetEvidenceState(evidence, out var state);
                bool on = selected.Contains(evidence);
                bool now = GUILayout.Toggle(on, evidence.DisplayName + " (" + state + ")");
                if (now && !on) selected.Add(evidence);
                if (!now && on) selected.Remove(evidence);
            }

            GUI.enabled = selected.Count > 0;
            if (GUILayout.Button("Propose insight"))
            {
                var result = session.Ledger.ProposeInsight(selected);
                lastMessage = result.Message;
                if (result.IsUnlocked) selected.Clear();
            }
            GUI.enabled = true;

            var insights = session.Ledger.GetInsights();
            if (insights.Count > 0)
            {
                var names = new List<string>();
                foreach (var insight in insights) names.Add(insight.DisplayName);
                GUILayout.Label("Insights: " + string.Join(", ", names), Wrap());
            }
        }

        // ---------- bench ----------

        void DrawCrafting(RunSession session)
        {
            Header("Bench");
            GUILayout.Label("Inventory: " + DebugHarnessText.Amounts(session.Inventory.GetAll()), Wrap());

            Header("Supplier");
            foreach (var offer in session.Supplier.Offers)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(offer.Ingredient.DisplayName + " - " + offer.UnitPrice + " gold (" +
                                offer.PriceMultiplierPercent + "%)", GUILayout.Width(Width - 140));
                if (GUILayout.Button("Buy 1")) lastMessage = Describe(session.Supplier.Buy(offer.Ingredient, 1), offer.Ingredient);
                GUILayout.EndHorizontal();
            }

            Header("Recipes");
            foreach (var availability in session.Crafter.GetAvailableRecipes())
            {
                var recipe = availability.Recipe;
                var cost = session.Crafter.PreviewCost(recipe);
                GUILayout.BeginHorizontal();
                string line = recipe.DisplayName + " - " + availability.Status;
                if (availability.Status == RecipeStatus.Locked && availability.MissingInsight != null)
                    line += " (needs " + availability.MissingInsight.DisplayName + ")";
                if (availability.Missing.Count > 0)
                    line += " - missing " + DebugHarnessText.Amounts(availability.Missing) +
                            (cost.CanBuyMissing ? ", " + cost.CostToBuy + " gold to buy" : ", not all stocked tonight");
                GUILayout.Label(line, Wrap(), GUILayout.Width(Width - 140));
                GUI.enabled = availability.Status == RecipeStatus.Available && session.CraftedItem == null;
                if (GUILayout.Button("Craft")) lastMessage = session.Craft(recipe).Message;
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }

            var item = session.CraftedItem;
            if (item != null) GUILayout.Label("Ready: " + item.Recipe.DisplayName + " (" + DebugHarnessText.Stats(item) + ")", Wrap());

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Back to the clues")) lastMessage = session.BackToInvestigating().Message;
            GUI.enabled = item != null;
            if (GUILayout.Button("Send the patron")) lastMessage = session.Send().Message;
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            DrawNotebook(session);
        }

        // ---------- after the descent ----------

        void DrawReport(RunSession session)
        {
            Header("Raven Report");
            var report = lastReport;
            if (report != null)
            {
                GUILayout.Label(report.Patron.DisplayName + " took " + report.Item.Recipe.DisplayName +
                                (report.CauseDiagnosed ? " (cause diagnosed)" : "") + ". Resolve " + report.StartingResolve + ".", Wrap());
                for (int i = 0; i < report.Rooms.Count; i++)
                    GUILayout.Label(DebugHarnessText.Room(i, report.Rooms[i]), Wrap());
                GUILayout.Label("Outcome: " + report.Outcome + ". Gold +" + report.GoldEarned + ". Renown +" +
                                report.RenownContribution + (report.DiscoveryGranted ? ". Discovery!" : "."), Wrap());
                foreach (var clue in report.ClueEvidence) GUILayout.Label("New clue: " + clue.DisplayName);
            }
            if (GUILayout.Button("Continue")) lastMessage = session.GoToBoonPick().Message;
        }

        void DrawBoons(RunSession session)
        {
            Header("Boon");
            var boons = session.Boons;
            if (boons.CurrentOffer.Count == 0) GUILayout.Label("No boon is offered.");
            foreach (var boon in boons.CurrentOffer)
            {
                GUI.enabled = boons.HasOpenOffer;
                if (GUILayout.Button(boon.DisplayName + " - " + boon.Description)) lastMessage = boons.Pick(boon).Message;
                GUI.enabled = true;
            }
            if (GUILayout.Button(boons.HasOpenOffer ? "Skip and end the night" : "End the night"))
                lastMessage = session.EndNight().Message;
        }

        void DrawNightEnd(RunSession session)
        {
            Header("Night end");
            var end = session.NightEnd;
            GUILayout.Label("Rent paid: " + end.LastRentPaid + ". Outcome: " + end.Outcome + ".");
            if (end.IsRunOver)
            {
                if (GUILayout.Button("See the run's end")) lastMessage = session.FinishRun().Message;
            }
            else if (GUILayout.Button("Next night")) lastMessage = session.NextNight().Message;
        }

        void DrawRunEnd(RunSession session)
        {
            Header("Run over");
            var summary = session.NightEnd.Summary;
            if (summary != null) GUILayout.Label(DebugHarnessText.RunSummary(summary), Wrap());
            GUILayout.Label("Profile Renown now " + game.Profiles.Profile.Renown +
                            (game.Profiles.LastSaveSucceeded ? " (saved)" : " (SAVE FAILED)"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Back to the hub")) lastMessage = game.ReturnToHub().Message;
            if (GUILayout.Button("Replay same seed"))
            {
                var back = game.ReturnToHub();
                lastMessage = back.Success ? game.ReplayLastSeed().Message : back.Message;
            }
            GUILayout.EndHorizontal();
        }

        // ---------- helpers ----------

        static string Describe(TransactionResult result, IngredientDefinition ingredient)
        {
            return result.Success ? "Bought 1 " + ingredient.DisplayName + "." : result.Message;
        }

        static void Header(string text)
        {
            GUILayout.Space(6);
            GUILayout.Label("<b>" + text + "</b>", Rich());
        }

        static GUIStyle Rich() => new GUIStyle(GUI.skin.label) { richText = true };
        static GUIStyle Wrap() => new GUIStyle(GUI.skin.label) { wordWrap = true };
    }
}
