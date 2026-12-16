using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The Raven Report: who went with what, each room's roll and result, the outcome and the explanation. Continue opens the boon cards.</summary>
    public sealed class ReportPanel : ShopPanel
    {
        [SerializeField] BoonPanel boonPanel;
        [SerializeField] FeedbackFlash flash;

        ShopFlow flow;
        RavenReport flashed;

        protected override string Title => "Raven Report";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
            if (boonPanel == null) boonPanel = FindFirstObjectByType<BoonPanel>();
            if (flash == null) flash = FindFirstObjectByType<FeedbackFlash>();
        }

        public override bool CanOpen => flow != null && flow.IsReadingReport && flow.Report != null;

        /// <summary>The first time a report is opened, the screen flashes its outcome's colour.</summary>
        protected override void OnOpened()
        {
            var report = flow.Report;
            if (report == flashed || flash == null) return;
            flashed = report;
            flash.Flash(FeedbackColours.ForOutcome(report.Outcome));
        }

        protected override void DrawContents()
        {
            var report = flow.Report;
            Text(ShopText.ReportHeader(report));
            Heading("The descent");
            for (int i = 0; i < report.Rooms.Count; i++) Text(ShopText.Room(report.RoomsClearedBefore + i, report.Rooms[i]));
            Heading("Result");
            Text(ShopText.ReportResult(report));
            foreach (var clue in report.ClueEvidence) Text("New clue for the notebook: " + clue.DisplayName + ".");
            Heading("What happened");
            Text(report.Summary);
        }

        protected override void DrawButtons()
        {
            if (!GUILayout.Button("Continue")) return;
            Message = flow.ContinueFromReport();
            Close();
            if (boonPanel != null) boonPanel.Open();
        }
    }
}
