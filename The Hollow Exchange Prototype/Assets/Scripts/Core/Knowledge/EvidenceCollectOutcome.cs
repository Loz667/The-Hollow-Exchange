namespace HollowExchange.Core
{
    /// <summary>What happened when evidence was handed to KnowledgeLedger.CollectEvidence.</summary>
    public enum EvidenceCollectOutcome
    {
        /// <summary>The evidence is new and is now in the ledger.</summary>
        Collected,

        /// <summary>The ledger already held it; nothing changed.</summary>
        AlreadyCollected,

        /// <summary>No evidence was given; nothing changed.</summary>
        InvalidEvidence
    }
}
