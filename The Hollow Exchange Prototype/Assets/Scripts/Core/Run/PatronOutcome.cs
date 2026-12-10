namespace HollowExchange.Core
{
    /// <summary>How a patron's descent ended.</summary>
    public enum PatronOutcome
    {
        /// <summary>No rooms failed.</summary>
        Triumph = 0,

        /// <summary>At least one room failed but the patron came back alive.</summary>
        Survived = 1,

        /// <summary>The patron ran out of Resolve and died.</summary>
        Died = 2
    }
}
