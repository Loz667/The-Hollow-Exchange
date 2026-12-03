using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Scores a crafted item against a commission. A pure function: same inputs, same result,
    /// nothing changes. Score = sum(weight x item stat), rounded to the nearest whole number
    /// (halves round up) and clamped to 0-100. The tier is the one with the highest MinScore
    /// that is at or below the score.
    /// </summary>
    public static class OutcomeCalculator
    {
        public const int MinScore = 0;
        public const int MaxScore = 100;

        public static OutcomeEvaluation Evaluate(CommissionDefinition commission, CraftedItem item)
        {
            if (commission == null) throw new ArgumentNullException(nameof(commission));
            if (item == null) throw new ArgumentNullException(nameof(item));

            var breakdown = new List<ScoreContribution>();
            double raw = 0;
            foreach (var weight in commission.StatWeights)
            {
                var contribution = new ScoreContribution(weight.Stat, item.GetStat(weight.Stat), weight.Weight);
                breakdown.Add(contribution);
                raw += contribution.Contribution;
            }

            // Rounding first means float noise (e.g. 39.9999999 for an intended 40) cannot drop a tier.
            double rounded = Math.Round(raw, MidpointRounding.AwayFromZero);
            int score = (int)Math.Max(MinScore, Math.Min(MaxScore, rounded));

            bool found = false;
            OutcomeTier best = default;
            foreach (var tier in commission.OutcomeTable)
            {
                if (tier.MinScore > score) continue;
                if (!found || tier.MinScore > best.MinScore)
                {
                    best = tier;
                    found = true;
                }
            }

            return new OutcomeEvaluation(score, raw, breakdown, found, best);
        }
    }
}
