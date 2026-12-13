namespace HollowExchange.Core
{
    /// <summary>What happened when the player connected clues with KnowledgeLedger.ProposeInsight.</summary>
    public enum InsightProposalOutcome
    {
        /// <summary>The evidence satisfied an insight that was not known yet, and it is now unlocked.</summary>
        Unlocked,

        /// <summary>The evidence satisfied only insights that are already unlocked.</summary>
        AlreadyKnown,

        /// <summary>The evidence satisfied no insight in the run.</summary>
        NoConnection,

        /// <summary>The proposal held a missing entry or evidence the ledger has not collected; nothing was checked.</summary>
        InvalidEvidence
    }
}
