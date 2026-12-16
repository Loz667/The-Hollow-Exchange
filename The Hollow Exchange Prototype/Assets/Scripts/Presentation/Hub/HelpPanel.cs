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
            Text("1. Talk to the patron at the counter. They leave their gear on the bench. Talk again to hear what they noticed.");
            Text("2. Inspect the glowing marks on the gear at the bench. Each clue shows signs of what marked it, or nothing at all.");
            Text("3. Open the notebook (Tab). Mark clues that show the same sign and connect them. A sound deduction unlocks a recipe " +
                 "and makes the patron safer where the danger is.");
            Text("4. Buy ingredients at the supplier shelf and craft at the bench (one item per night).");
            Text("5. Send the patron out through the door. In the morning, read the raven's report at the window and choose a boon.");
            Text("6. A failed room turns the patron back and costs them Resolve. They return on a later night, and you can craft " +
                 "them new gear for the rooms still ahead. At 0 Resolve they die.");
            Text("7. Pay the rent each night. Win when every patron has finished. Too many deaths, or no gold for rent, ends the run.");

            Heading("Between runs");
            Text("Renown earned in every run buys improvements in the ledger. Insights you found before are recognised next time.");

            Heading("Controls");
            Text("Move: WASD or the left stick.   Use: E or the south button.   Notebook: Tab or the north button.   " +
                 "Pause and close panels: Esc or Start.");
        }
    }
}
