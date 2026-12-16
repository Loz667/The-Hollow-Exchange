namespace HollowExchange.Core
{
    /// <summary>
    /// How a patron's descent ended. A failed room always stops the descent: the patron either turns back
    /// (Retreated, and returns on a later night) or, if that cost their last Resolve, dies.
    /// </summary>
    public enum PatronOutcome
    {
        /// <summary>Every room passed on the first visit.</summary>
        Triumph = 0,

        /// <summary>Every room passed, after turning back at least once on an earlier visit.</summary>
        Survived = 1,

        /// <summary>A failed room cost the patron their last Resolve.</summary>
        Died = 2,

        /// <summary>A failed room turned the patron back with Resolve to spare. They return on a later night.</summary>
        Retreated = 3
    }
}
