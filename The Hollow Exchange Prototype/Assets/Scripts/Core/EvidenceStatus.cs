namespace HollowExchange.Core
{
    /// <summary>How sure the player is of a piece of evidence. Order matters: status only moves upward.</summary>
    public enum EvidenceStatus
    {
        Unknown = 0,
        Suspected = 1,
        Confirmed = 2
    }
}
