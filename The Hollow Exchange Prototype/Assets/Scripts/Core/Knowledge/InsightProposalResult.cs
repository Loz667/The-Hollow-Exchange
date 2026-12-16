using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// The answer to a proposal. Insight is the insight that was unlocked (Unlocked) or matched (AlreadyKnown),
    /// otherwise null. UnlockedRecipes lists the recipes this proposal unlocked (empty unless Unlocked).
    /// </summary>
    public readonly struct InsightProposalResult
    {
        static readonly RecipeDefinition[] NoRecipes = new RecipeDefinition[0];

        readonly IReadOnlyList<RecipeDefinition> unlockedRecipes;

        InsightProposalResult(InsightProposalOutcome outcome, InsightDefinition insight,
            IReadOnlyList<RecipeDefinition> recipes, string message)
        {
            Outcome = outcome;
            Insight = insight;
            unlockedRecipes = recipes;
            Message = message ?? string.Empty;
        }

        public InsightProposalOutcome Outcome { get; }
        public InsightDefinition Insight { get; }
        public IReadOnlyList<RecipeDefinition> UnlockedRecipes => unlockedRecipes ?? NoRecipes;

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        /// <summary>True only when a new insight was unlocked.</summary>
        public bool IsUnlocked => Outcome == InsightProposalOutcome.Unlocked;

        internal static InsightProposalResult Unlocked(InsightDefinition insight, IReadOnlyList<RecipeDefinition> recipes)
        {
            return new InsightProposalResult(InsightProposalOutcome.Unlocked, insight, recipes,
                "New insight: " + insight.DisplayName + ".");
        }

        internal static InsightProposalResult AlreadyKnown(InsightDefinition insight)
        {
            return new InsightProposalResult(InsightProposalOutcome.AlreadyKnown, insight, null,
                "You already know this: " + insight.DisplayName + ".");
        }

        internal static InsightProposalResult NoConnection(string why = null)
        {
            return new InsightProposalResult(InsightProposalOutcome.NoConnection, null, null,
                string.IsNullOrEmpty(why) ? "These clues do not connect." : why);
        }

        internal static InsightProposalResult InvalidEvidence(string message)
        {
            return new InsightProposalResult(InsightProposalOutcome.InvalidEvidence, null, null, message);
        }
    }
}
