using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The night's end, written in the ledger: rent paid, gold left, patrons finished and waiting to return, and the
    /// outcome, with Next night (or See the run's end). Opens by itself on entering NightEnd; the ledger desk reopens
    /// it if it was closed.
    /// </summary>
    public sealed class NightEndPanel : ShopPanel
    {
        ShopFlow flow;

        protected override string Title => "End of the night";

        protected override BookLook? Book => BookLook.Ledger;

        protected override string RightPageTitle => "Patrons";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
        }

        public override bool CanOpen => flow != null && flow.IsNightOver;

        protected override bool OpensItself => true;

        protected override void DrawContents()
        {
            var session = Session;
            var end = session.NightEnd;
            Text("Rent paid: " + end.LastRentPaid + " gold.");
            Text("Gold left: " + session.Economy.Gold + ".");

            if (!end.IsRunOver)
            {
                Note("The shop stays open. Night " + session.State.NightNumber + " is next.");
                return;
            }
            Heading("The run is over: " + end.Outcome);
        }

        protected override void DrawRightPage()
        {
            var session = Session;
            Text("Finished: " + session.State.PatronsServed + " of " + session.Run.PatronCount + ".");
            Text("Deaths: " + session.State.Deaths + " of " + session.Run.MaxPatronDeaths + ".");
            var waiting = session.Patrons.Waiting;
            if (waiting.Count == 0) return;
            Heading("Turned back, will return");
            foreach (var patron in waiting)
            {
                var progress = patron.Progress;
                Text(patron.Template.DisplayName + ": " + progress.RoomsCleared + " of " + progress.TotalRooms +
                     " rooms passed, " + progress.Resolve + " Resolve left.");
            }
        }

        protected override void DrawButtons()
        {
            bool over = Session.IsRunOver;
            if (!GUILayout.Button(over ? "See the run's end" : "Next night")) return;
            Message = flow.Continue();
            if (Session != null && Session.CurrentState != GameState.NightEnd) Close();
        }
    }
}
