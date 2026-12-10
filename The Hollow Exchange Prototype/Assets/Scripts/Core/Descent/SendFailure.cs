namespace HollowExchange.Core
{
    /// <summary>Why DescentService refused to send a patron.</summary>
    public enum SendFailure
    {
        None = 0,

        /// <summary>No encounter was given.</summary>
        NoEncounter = 1,

        /// <summary>No crafted item was given.</summary>
        NoItem = 2,

        /// <summary>This patron has already been sent (its Fate is set).</summary>
        AlreadySent = 3,

        /// <summary>This crafted item has already gone into the Hollow with another patron.</summary>
        ItemAlreadyUsed = 4
    }
}
