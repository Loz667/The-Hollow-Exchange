using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>The result of scoring an item against a commission. Pure data, no side effects.</summary>
    public readonly struct OutcomeEvaluation
    {
        static readonly ScoreContribution[] NoContributions = new ScoreContribution[0];

        readonly IReadOnlyList<ScoreContribution> breakdown;

        internal OutcomeEvaluation(int score, double rawScore, IReadOnlyList<ScoreContribution> breakdown, bool hasTier, OutcomeTier tier)
        {
            Score = score;
            RawScore = rawScore;
            this.breakdown = breakdown;
            HasTier = hasTier;
            Tier = tier;
        }

        /// <summary>The final 0-100 score: the weighted sum, rounded to the nearest whole number and clamped.</summary>
        public int Score { get; }

        /// <summary>The weighted sum before rounding and clamping (for debugging).</summary>
        public double RawScore { get; }

        /// <summary>One entry per commission stat weight, showing where the score came from.</summary>
        public IReadOnlyList<ScoreContribution> Breakdown => breakdown ?? NoContributions;

        /// <summary>False if no tier in the commission's table covers the score.</summary>
        public bool HasTier { get; }

        /// <summary>The matching tier. Only meaningful when HasTier is true.</summary>
        public OutcomeTier Tier { get; }
    }
}
