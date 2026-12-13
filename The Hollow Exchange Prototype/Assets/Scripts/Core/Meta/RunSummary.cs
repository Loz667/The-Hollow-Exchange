using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>The end-of-run numbers for the run-end screen and the profile. Immutable.</summary>
    public sealed class RunSummary
    {
        readonly string[] insightIds;

        internal RunSummary(RunOutcome outcome, int seed, int nightsPlayed, int patronsServed, int patronsSurvived,
            int triumphs, int discoveries, int deaths, int goldAtEnd, int renownEarned, string[] insightIds)
        {
            Outcome = outcome;
            Seed = seed;
            NightsPlayed = nightsPlayed;
            PatronsServed = patronsServed;
            PatronsSurvived = patronsSurvived;
            Triumphs = triumphs;
            Discoveries = discoveries;
            Deaths = deaths;
            GoldAtEnd = goldAtEnd;
            RenownEarned = renownEarned;
            this.insightIds = insightIds;
        }

        public RunOutcome Outcome { get; }
        public bool Won => Outcome == RunOutcome.Victory;
        public int Seed { get; }
        public int NightsPlayed { get; }
        public int PatronsServed { get; }
        public int PatronsSurvived { get; }
        public int Triumphs { get; }
        public int Discoveries { get; }
        public int Deaths { get; }
        public int GoldAtEnd { get; }

        /// <summary>The patrons' Renown contributions, plus the Victory bonus on a Victory.</summary>
        public int RenownEarned { get; }

        /// <summary>Ids of the insights unlocked this run; the profile recognises them from now on.</summary>
        public IReadOnlyList<string> InsightIdsUnlocked => insightIds;
    }
}
