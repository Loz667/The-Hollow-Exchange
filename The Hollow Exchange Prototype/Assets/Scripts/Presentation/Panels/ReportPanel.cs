using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>The Raven Report: who went with what, each room's roll and result, the outcome and the explanation. Continue opens the boon cards.</summary>
    public sealed class ReportPanel : ShopPanel
    {
        [SerializeField] BoonPanel boonPanel;

        ShopFlow flow;

        protected override string Title => "Raven Report";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
            if (boonPanel == null) boonPanel = FindFirstObjectByType<BoonPanel>();
        }

        public override bool CanOpen => flow != null && flow.IsReadingReport && flow.Report != null;

        protected override void DrawContents()
        {
            var report = flow.Report;
            Text(ShopText.ReportHeader(report));
            Heading("The descent");
            for (int i = 0; i < report.Rooms.Count; i++) Text(ShopText.Room(i, report.Rooms[i]));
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
