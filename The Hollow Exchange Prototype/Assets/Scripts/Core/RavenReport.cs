using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// What the raven brings back the morning after a delivery: how the expedition went and why.
    /// Immutable. The breakdown and item summary support a later "why did this happen" display.
    /// </summary>
    public sealed class RavenReport
    {
        internal RavenReport(CommissionDefinition commission, ItemSummary item, int score, double rawScore,
            IReadOnlyList<ScoreContribution> breakdown, OutcomeTier tier, int goldReward,
            IReadOnlyList<EvidenceDefinition> newEvidence)
        {
            Commission = commission;
            Item = item;
            Score = score;
            RawScore = rawScore;
            Breakdown = breakdown;
            Tier = tier;
            GoldReward = goldReward;
            NewEvidence = newEvidence;
        }

        public CommissionDefinition Commission { get; }
        public string CustomerName => Commission.CustomerName;
        public ItemSummary Item { get; }

        public int Score { get; }
        public double RawScore { get; }
        public IReadOnlyList<ScoreContribution> Breakdown { get; }

        public OutcomeTier Tier { get; }
        public string TierName => Tier.Name;
        public string ReportText => Tier.ReportText;
        public int ReputationDelta => Tier.ReputationDelta;
        public int GoldBonus => Tier.GoldBonus;

        /// <summary>Gold actually paid: BaseReward plus the tier's GoldBonus, never below 0.</summary>
        public int GoldReward { get; }

        /// <summary>Evidence this report grants (tier evidence plus the commission's own), without duplicates.</summary>
        public IReadOnlyList<EvidenceDefinition> NewEvidence { get; }
    }
}
