namespace HollowExchange.Core
{
    /// <summary>Where the run stands after a night ends.</summary>
    public enum RunOutcome
    {
        /// <summary>The run goes on to the next night.</summary>
        Ongoing,

        /// <summary>Every patron was served with fewer deaths than MaxPatronDeaths, and the rent was paid.</summary>
        Victory,

        /// <summary>Deaths reached MaxPatronDeaths.</summary>
        DefeatByDeaths,

        /// <summary>The gold could not cover the night's rent.</summary>
        Bankruptcy,

        /// <summary>No unlocked recipe can be crafted or bought at the cheapest possible prices.</summary>
        DefeatSoftLocked
    }
}
