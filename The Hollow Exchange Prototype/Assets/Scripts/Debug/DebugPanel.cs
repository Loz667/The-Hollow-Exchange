using System;
using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.DebugHarness
{
    /// <summary>
    /// Plain-button debug panel (IMGUI) that plays the whole loop, standing in for the real inspection
    /// and UI. It only calls the public APIs of the session and commission service. Drop it in the same
    /// scene as the GameManager (Hollow Exchange > Phase 7 > Add Debug Harness To Bootstrap Scene).
    /// The state-specific sections are in DebugPanel.Sections.cs.
    /// </summary>
    public partial class DebugPanel : MonoBehaviour
    {
        const int MaxLogLines = 14;

        [SerializeField] private GameManager gameManager;
        [SerializeField, Range(1f, 3f)] private float uiScale = 1.5f;

        readonly List<string> eventLog = new List<string>();
        readonly List<EvidenceDefinition> selectedForLink = new List<EvidenceDefinition>();

        GameSession session;
        CommissionService commissions;
        Action pendingAction;
        string lastMessage = string.Empty;
        Vector2 scroll;

        void Start()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager == null || gameManager.Session == null) return;

            session = gameManager.Session;
            commissions = gameManager.Commissions;
            Subscribe();
        }

        void OnDestroy()
        {
            Unsubscribe();
        }

        void OnGUI()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            GUILayout.BeginArea(new Rect(10, 10, Screen.width / uiScale - 20, Screen.height / uiScale - 20));

            if (session == null)
            {
                GUILayout.Label("No GameSession found. Add a GameManager to the scene and press Play.");
                GUILayout.EndArea();
                return;
            }

            // Run button actions at the start of the layout pass so the controls drawn
            // during layout and repaint always match.
            if (Event.current.type == EventType.Layout && pendingAction != null)
            {
                var action = pendingAction;
                pendingAction = null;
                action();
            }

            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(DebugSummary.Build(session, commissions));
            GUILayout.Space(8);
            DrawStatePanel();
            GUILayout.Space(8);

            if (!string.IsNullOrEmpty(lastMessage)) GUILayout.Label("> " + lastMessage);
            DrawEventLog();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void Queue(Action action)
        {
            pendingAction = action;
        }

        void Run(Func<FlowResult> step)
        {
            Queue(() =>
            {
                var result = step();
                lastMessage = result.Success ? string.Empty : result.Message;
                if (!result.Success) Log("Refused: " + result.Message);
            });
        }

        void DrawEventLog()
        {
            if (eventLog.Count == 0) return;
            GUILayout.Space(8);
            GUILayout.Label("Events:");
            foreach (var line in eventLog) GUILayout.Label("  " + line);
        }

        void Log(string text)
        {
            eventLog.Add(text);
            if (eventLog.Count > MaxLogLines) eventLog.RemoveAt(0);
            Debug.Log("[Harness] " + text);
        }

        void Subscribe()
        {
            session.StateMachine.OnStateChanged += HandleStateChanged;
            session.Knowledge.OnEvidenceCollected += HandleEvidence;
            session.Knowledge.OnInsightUnlocked += HandleInsight;
            session.Knowledge.OnRecipeUnlocked += HandleRecipe;
            session.Economy.OnTransactionRecorded += HandleTransaction;
            session.Reputation.OnReputationChanged += HandleReputation;
            session.RavenReports.OnRavenReportReady += HandleReport;
            if (commissions != null) commissions.OnCommissionCompleted += HandleCompleted;
        }

        void Unsubscribe()
        {
            if (session == null) return;
            session.StateMachine.OnStateChanged -= HandleStateChanged;
            session.Knowledge.OnEvidenceCollected -= HandleEvidence;
            session.Knowledge.OnInsightUnlocked -= HandleInsight;
            session.Knowledge.OnRecipeUnlocked -= HandleRecipe;
            session.Economy.OnTransactionRecorded -= HandleTransaction;
            session.Reputation.OnReputationChanged -= HandleReputation;
            session.RavenReports.OnRavenReportReady -= HandleReport;
            if (commissions != null) commissions.OnCommissionCompleted -= HandleCompleted;
        }

        void HandleStateChanged(GameState from, GameState to) { Log("State: " + from + " -> " + to); }
        void HandleEvidence(EvidenceDefinition evidence, EvidenceStatus status) { Log("Evidence: " + evidence.DisplayName + " is " + status); }
        void HandleInsight(InsightDefinition insight) { Log("Insight unlocked: " + insight.DisplayName); }
        void HandleRecipe(RecipeDefinition recipe) { Log("Recipe unlocked: " + recipe.DisplayName); }
        void HandleTransaction(GoldTransaction t) { Log("Gold " + t.Amount.ToString("+#;-#;0") + " (" + t.Description + "), balance " + t.BalanceAfter); }
        void HandleReputation(int value) { Log("Reputation is now " + value); }
        void HandleReport(RavenReport report) { Log("Raven report ready: " + report.TierName); }
        void HandleCompleted(CommissionDefinition commission, RavenReport report) { Log("Commission completed: " + commission.DisplayName); }
    }
}
