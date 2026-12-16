using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The notebook, drawn as a worn tome. Opened from anywhere with Tab (or the HUD button), not from a station.
    /// Left page: every clue found this run with the signs it shows, to mark and connect. Right page: the signs
    /// grouped with the clues that show them, and the deductions made so far with the recipes they revealed.
    /// Connecting calls the ledger's public API only; a wrong link costs nothing and says why it failed.
    /// </summary>
    public sealed class NotebookPanel : ShopPanel
    {
        readonly HashSet<EvidenceDefinition> marked = new HashSet<EvidenceDefinition>();
        RunSession session;

        protected override string Title => "The Shopkeeper's Notebook";

        protected override BookLook? Book => BookLook.Tome;

        protected override string RightPageTitle => "Signs and deductions";

        public override bool CanOpen => Session != null && Session.CurrentState != GameState.RunEnd;

        protected override void Update()
        {
            if (Session != session)
            {
                session = Session;
                marked.Clear();
                Message = string.Empty;
            }
            base.Update();
        }

        protected override void DrawContents()
        {
            var ledger = Session.Ledger;
            var evidence = ledger.GetAllEvidence();
            if (evidence.Count == 0)
            {
                Note("Nothing written yet. Talk to the patron, then look over their gear at the bench.");
                return;
            }

            Note("Mark clues that show the same sign, then connect them.");
            foreach (var clue in evidence)
            {
                ledger.TryGetEvidenceState(clue, out var state);
                bool on = marked.Contains(clue);
                string name = "<b>" + clue.DisplayName + "</b>" + (state == EvidenceState.Confirmed ? "  (understood)" : string.Empty);
                bool now = GUILayout.Toggle(on, " " + name);
                if (now && !on) marked.Add(clue);
                if (!now && on) marked.Remove(clue);
                Note("    " + clue.Description + " " + ShopText.SignsOf(clue, Style) + ".");
            }

            GUILayout.Space(10);
            GUI.enabled = marked.Count > 0;
            if (GUILayout.Button("Connect the marked clues")) Connect(ledger);
            GUI.enabled = true;
        }

        protected override void DrawRightPage()
        {
            var ledger = Session.Ledger;
            var signs = ledger.GetSigns();
            if (signs.Count == 0) Note("No signs yet. Every clue you find shows what marked it, if anything did.");
            foreach (var sign in signs)
            {
                var names = new List<string>();
                foreach (var clue in sign.Value) names.Add(clue.DisplayName);
                Text("<color=" + BookStyle.InkHex(sign.Key.Color) + "><b>" + sign.Key.DisplayName + "</b></color>: " +
                     string.Join(", ", names));
            }

            Heading("Deductions");
            var insights = ledger.GetInsights();
            if (insights.Count == 0) Note("None yet. Clues that share a sign may belong together.");
            foreach (var insight in insights)
            {
                Text("<b>" + insight.DisplayName + ".</b> " + insight.Description);
                foreach (var recipe in insight.UnlockedRecipes)
                    if (recipe != null) Note("    You can now craft " + recipe.DisplayName + ".");
            }
        }

        void Connect(KnowledgeLedger ledger)
        {
            var proposal = ledger.ProposeInsight(marked);
            if (!proposal.IsUnlocked)
            {
                Message = proposal.Message;
                return;
            }

            marked.Clear();
            Message = "You write it down: " + proposal.Insight.DisplayName + ". " + proposal.Insight.Description;
            var names = new List<string>();
            foreach (var recipe in proposal.UnlockedRecipes) names.Add(recipe.DisplayName);
            if (names.Count > 0) Message += " New recipe: " + string.Join(", ", names) + ".";
        }
    }
}
