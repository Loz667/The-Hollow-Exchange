using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The run's end: outcome, the run summary and Renown, with Replay same seed and Back to the hub. Opens by itself
    /// on entering RunEnd; the ledger desk reopens it.
    /// </summary>
    public sealed class RunEndPanel : ShopPanel
    {
        protected override string Title => "The run is over";

        public override bool CanOpen =>
            Session != null && Session.CurrentState == GameState.RunEnd && Session.NightEnd.Summary != null;

        protected override bool OpensItself => true;

        protected override void DrawContents()
        {
            var summary = Session.NightEnd.Summary;
            Heading(Headline(summary.Outcome));
            Text(ShopText.RunSummary(summary));
            Text("Seed " + summary.Seed + ". Renown now " + Game.Profiles.Profile.Renown +
                 (Game.Profiles.LastSaveSucceeded ? " (saved)." : " (the save failed)."));
            Text("Spend Renown on unlocks at the ledger desk, or replay the same seed to try other choices.");
        }

        static string Headline(RunOutcome outcome)
        {
            switch (outcome)
            {
                case RunOutcome.Victory: return "Victory: every patron was served.";
                case RunOutcome.DefeatByDeaths: return "Defeat: too many patrons died in the Hollow.";
                case RunOutcome.Bankruptcy: return "Bankrupt: the rent could not be paid.";
                case RunOutcome.DefeatSoftLocked: return "Defeat: the shop could no longer craft anything.";
                default: return outcome.ToString();
            }
        }

        protected override void DrawButtons()
        {
            if (GUILayout.Button("Replay same seed"))
            {
                var back = Game.ReturnToHub();
                Message = back.Success ? Game.ReplayLastSeed().Message : back.Message;
            }
            if (GUILayout.Button("Back to the hub")) Message = Game.ReturnToHub().Message;
        }
    }
}
