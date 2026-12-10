using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The notebook (IMGUI): every clue collected this run with its state (Suspected or Confirmed) and a tick box,
    /// a Propose Insight button with the result message, and the insights and recipes found so far. It calls the
    /// ledger's public API only. While open the player cannot move and Esc closes it.
    /// </summary>
    public sealed class NotebookPanel : MonoBehaviour
    {
        const float Width = 460f;

        [SerializeField] GameManager game;
        [SerializeField] PlayerMover mover;
        [SerializeField] ShopInput input;

        readonly HashSet<EvidenceDefinition> ticked = new HashSet<EvidenceDefinition>();
        RunSession session;
        string result = string.Empty;
        Vector2 scroll;

        public bool IsOpen { get; private set; }

        /// <summary>True while a run is in progress, so there is a notebook to read.</summary>
        public bool HasRun => game != null && game.Session != null;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (mover == null) mover = FindFirstObjectByType<PlayerMover>();
            if (input == null) input = FindFirstObjectByType<ShopInput>();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (!HasRun) return;
            IsOpen = true;
            if (mover != null) mover.enabled = false;
            if (input != null) input.SetModal(this, Close);
        }

        public void Close()
        {
            IsOpen = false;
            if (mover != null) mover.enabled = true;
            if (input != null) input.ClearModal(this);
        }

        void Update()
        {
            if (game == null || game.Session == session) return;
            session = game.Session;
            ticked.Clear();
            result = string.Empty;
            if (IsOpen && session == null) Close();
        }

        void OnGUI()
        {
            if (!IsOpen || session == null) return;

            var area = new Rect(Screen.width - Width - 16f, 70f, Width, Mathf.Min(560f, Screen.height - 160f));
            GUILayout.BeginArea(area, GUI.skin.box);
            var title = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
            var wrap = new GUIStyle(GUI.skin.label) { wordWrap = true };
            GUILayout.Label("Notebook", title);

            scroll = GUILayout.BeginScrollView(scroll);
            var ledger = session.Ledger;
            var evidence = ledger.GetAllEvidence();
            if (evidence.Count == 0) GUILayout.Label("No clues yet. Talk to the patron and inspect their gear.", wrap);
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
            if (!string.IsNullOrEmpty(result)) GUILayout.Label(result, wrap);

            var insights = ledger.GetInsights();
            if (insights.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label("Insights", title);
                foreach (var insight in insights) GUILayout.Label("- " + insight.DisplayName + ": " + insight.Description, wrap);
            }
            GUILayout.EndScrollView();

            if (GUILayout.Button("Close (E or Esc)")) Close();
            GUILayout.EndArea();
        }

        void Propose(KnowledgeLedger ledger)
        {
            var proposal = ledger.ProposeInsight(ticked);
            result = proposal.Message;
            if (!proposal.IsUnlocked) return;

            ticked.Clear();
            var names = new List<string>();
            foreach (var recipe in proposal.UnlockedRecipes) names.Add(recipe.DisplayName);
            if (names.Count > 0) result += " New recipe: " + string.Join(", ", names) + ".";
        }
    }
}
