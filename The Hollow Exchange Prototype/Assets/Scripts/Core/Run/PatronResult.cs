using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>One patron's finished descent, kept in the run's history. Immutable.</summary>
    public sealed class PatronResult
    {
        /// <param name="patronIndex">0 for the first patron of the run.</param>
        /// <param name="patron">The patron's template. May be null in tests.</param>
        /// <param name="cause">The hidden cause the patron had. May be null in tests.</param>
        public PatronResult(int patronIndex, PatronTemplate patron, CauseDefinition cause, PatronOutcome outcome,
            int goldEarned, int renownContribution, bool discoveryGranted)
        {
            PatronIndex = patronIndex;
            Patron = patron;
            Cause = cause;
            Outcome = outcome;
            GoldEarned = goldEarned;
            RenownContribution = renownContribution;
            DiscoveryGranted = discoveryGranted;
        }

        public int PatronIndex { get; }
        public PatronTemplate Patron { get; }
        public CauseDefinition Cause { get; }
        public PatronOutcome Outcome { get; }
        public int GoldEarned { get; }

        /// <summary>Renown this patron adds at run end.</summary>
        public int RenownContribution { get; }

        /// <summary>True if the descent produced a Discovery (a Triumph with the right item tag).</summary>
        public bool DiscoveryGranted { get; }
    }
}
