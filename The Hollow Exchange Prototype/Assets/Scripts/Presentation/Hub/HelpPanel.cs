using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>How to play: the nightly loop and the controls. Opens by itself once on launch while no run has been played.</summary>
    public sealed class HelpPanel : ShopPanel
    {
        bool shownOnLaunch;

        protected override string Title => "How to play";

        public override bool CanOpen => true;

        protected override void Update()
        {
            base.Update();
            if (shownOnLaunch || Game == null || Game.Profiles == null) return;
            shownOnLaunch = true;
            if (Game.Profiles.Profile.RunsPlayed == 0) Open();
        }

        protected override void DrawContents()
        {
            Text("You keep a shop at the edge of the Hollow. Each night a patron brings gear that keeps failing them. " +
                 "Work out why, craft them better gear and send them back down. A raven brings word of how it went.");

            Heading("A night");
            Text("1. Talk to the patron at the counter. Talk again to hear what they noticed.");
            Text("2. Inspect the glowing marks on their gear. Some are clues, some are just wear.");
            Text("3. At the notebook desk, tick the clues that belong together and propose an insight. " +
                 "A correct insight unlocks a recipe and makes the patron safer where the danger is.");
            Text("4. Buy ingredients at the supplier shelf and craft at the bench (one item per night).");
            Text("5. Send the patron out through the door. In the morning, read the raven's report at the window and choose a boon.");
            Text("6. Pay the rent. Serve every patron to win. Too many deaths, or no gold for rent, ends the run.");

            Heading("Between runs");
            Text("Renown earned in every run buys unlocks at the ledger desk. Insights you found before are recognised next time.");

            Heading("Controls");
            Text("Move: WASD or the left stick.   Use: E or the south button.   Pause and close panels: Esc or Start.");
        }
    }
}
