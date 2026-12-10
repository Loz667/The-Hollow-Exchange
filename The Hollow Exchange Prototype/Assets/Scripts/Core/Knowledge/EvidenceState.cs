namespace HollowExchange.Core
{
    /// <summary>How sure the shopkeeper is about a collected piece of evidence.</summary>
    public enum EvidenceState
    {
        /// <summary>Collected, but no unlocked or recognised insight uses any of its tags yet.</summary>
        Suspected,

        /// <summary>An unlocked insight (this run) or a recognised insight (from the profile) uses one of its tags.</summary>
        Confirmed
    }
}
