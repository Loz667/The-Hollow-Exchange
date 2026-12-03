using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    public enum InsightOutcome
    {
        /// <summary>The link produced nothing. Message says why, in player-friendly words.</summary>
        None = 0,

        /// <summary>The link unlocked at least one new insight.</summary>
        Unlocked = 1,

        /// <summary>The link matched an insight the player already has.</summary>
        AlreadyKnown = 2
    }

    /// <summary>The result of linking evidence together.</summary>
    public readonly struct InsightResult
    {
        static readonly InsightDefinition[] NoInsights = new InsightDefinition[0];

        readonly IReadOnlyList<InsightDefinition> newlyUnlocked;

        InsightResult(InsightOutcome outcome, InsightDefinition insight,
            IReadOnlyList<InsightDefinition> newlyUnlocked, string message)
        {
            Outcome = outcome;
            Insight = insight;
            this.newlyUnlocked = newlyUnlocked;
            Message = message ?? string.Empty;
        }

        public InsightOutcome Outcome { get; }

        /// <summary>The main insight: the first one unlocked, or the one already known. Null for None.</summary>
        public InsightDefinition Insight { get; }

        /// <summary>
        /// Everything unlocked by this link, including upgrades that followed automatically
        /// (e.g. Chemical Damage and then Reactive Mineral Source Nearby). Empty unless Outcome is Unlocked.
        /// </summary>
        public IReadOnlyList<InsightDefinition> NewlyUnlocked => newlyUnlocked ?? NoInsights;

        public string Message { get; }

        internal static InsightResult NoInsight(string message)
        {
            return new InsightResult(InsightOutcome.None, null, NoInsights, message);
        }

        internal static InsightResult Unlocked(IReadOnlyList<InsightDefinition> newly)
        {
            return new InsightResult(InsightOutcome.Unlocked, newly[0], newly, "You worked out: " + newly[0].DisplayName + ".");
        }

        internal static InsightResult AlreadyKnown(InsightDefinition insight)
        {
            return new InsightResult(InsightOutcome.AlreadyKnown, insight, NoInsights, "You already know this: " + insight.DisplayName + ".");
        }
    }
}
