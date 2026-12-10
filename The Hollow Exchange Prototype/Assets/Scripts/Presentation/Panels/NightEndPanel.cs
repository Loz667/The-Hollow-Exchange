using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The night's end: rent paid, gold left and the outcome, with Next night (or See the run's end). Opens by itself
    /// on entering NightEnd; the ledger desk reopens it if it was closed.
    /// </summary>
    public sealed class NightEndPanel : ShopPanel
    {
        ShopFlow flow;
        bool wasNightOver;

        protected override string Title => "End of the night";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
        }

        public override bool CanOpen => flow != null && flow.IsNightOver;

        protected override void Update()
        {
            bool nightOver = CanOpen;
            if (nightOver && !wasNightOver) Open();
            wasNightOver = nightOver;
            base.Update();
        }

        protected override void DrawContents()
        {
            var session = Session;
            var end = session.NightEnd;
            Text("Rent paid: " + end.LastRentPaid + " gold. Gold left: " + session.Economy.Gold + ".");
            Text("Patrons served: " + session.State.PatronsServed + " of " + session.Run.PatronCount +
                 ". Deaths: " + session.State.Deaths + " of " + session.Run.MaxPatronDeaths + ".");

            if (!end.IsRunOver)
            {
                Text("The shop stays open. Night " + session.State.NightNumber + " is next.");
                return;
            }
            Heading("The run is over: " + end.Outcome);
            if (end.Summary != null) Text(ShopText.RunSummary(end.Summary));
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
