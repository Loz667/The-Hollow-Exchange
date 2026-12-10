using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The notebook: every clue collected this run with its state (Suspected or Confirmed) and a tick box, a Propose
    /// Insight button with the result message, and the insights found so far. It calls the ledger's public API only.
    /// </summary>
    public sealed class NotebookPanel : ShopPanel
    {
        readonly HashSet<EvidenceDefinition> ticked = new HashSet<EvidenceDefinition>();
        RunSession session;

        protected override string Title => "Notebook";

        protected override void Update()
        {
            if (Session != session)
            {
                session = Session;
                ticked.Clear();
                Message = string.Empty;
            }
            base.Update();
        }

        protected override void DrawContents()
        {
            var ledger = Session.Ledger;
            var evidence = ledger.GetAllEvidence();
            if (evidence.Count == 0) Text("No clues yet. Talk to the patron and inspect their gear.");
            foreach (var clue in evidence)
            {
                ledger.TryGetEvidenceState(clue, out var state);
                bool on = ticked.Contains(clue);
                bool now = GUILayout.Toggle(on, " " + clue.DisplayName + "  (" + state + ")");
                if (now && !on) ticked.Add(clue);
                if (!now && on) ticked.Remove(clue);
            }

            GUILayout.Space(6);
            GUI.enabled = ticked.Count > 0;
            if (GUILayout.Button("Propose insight")) Propose(ledger);
            GUI.enabled = true;

            var insights = ledger.GetInsights();
            if (insights.Count == 0) return;
            Heading("Insights");
            foreach (var insight in insights) Text("- " + insight.DisplayName + ": " + insight.Description);
        }

        void Propose(KnowledgeLedger ledger)
        {
            var proposal = ledger.ProposeInsight(ticked);
            Message = proposal.Message;
            if (!proposal.IsUnlocked) return;

            ticked.Clear();
            var names = new List<string>();
            foreach (var recipe in proposal.UnlockedRecipes) names.Add(recipe.DisplayName);
            if (names.Count > 0) Message += " New recipe: " + string.Join(", ", names) + ".";
        }
    }
}
