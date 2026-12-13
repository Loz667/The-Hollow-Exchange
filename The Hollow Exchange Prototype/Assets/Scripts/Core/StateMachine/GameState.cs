namespace HollowExchange.Core
{
    /// <summary>
    /// The stages of the game. Values are explicit; do not reorder them.
    /// A night runs NightStart, Investigating, Crafting, RavenReport, BoonPick, NightEnd.
    /// </summary>
    public enum GameState
    {
        /// <summary>The game is starting up.</summary>
        Boot = 0,

        /// <summary>Between runs: Renown, unlocks and starting a run.</summary>
        MetaHub = 1,

        /// <summary>A night begins: the supplier restocks and the patron arrives.</summary>
        NightStart = 2,

        /// <summary>The player questions the patron, inspects gear and proposes insights.</summary>
        Investigating = 3,

        /// <summary>The player shops and crafts. Sending the patron into the Hollow leaves this state.</summary>
        Crafting = 4,

        /// <summary>The descent has been simulated and the report is shown.</summary>
        RavenReport = 5,

        /// <summary>The player picks one of the offered boons.</summary>
        BoonPick = 6,

        /// <summary>Rent is paid and the run's end conditions are checked.</summary>
        NightEnd = 7,

        /// <summary>The run is over: its result and Renown are shown.</summary>
        RunEnd = 8
    }
}
