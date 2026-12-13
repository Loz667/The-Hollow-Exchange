namespace HollowExchange.Core
{
    /// <summary>Why BoonService refused a pick.</summary>
    public enum BoonPickFailure
    {
        None = 0,

        /// <summary>There is no offer (before the first BoonPick, or the offer was empty).</summary>
        NoOffer = 1,

        /// <summary>The boon is not in the current offer.</summary>
        NotOffered = 2,

        /// <summary>A boon has already been picked from this offer.</summary>
        AlreadyPicked = 3,

        /// <summary>The effect could not be applied (e.g. no ingredient set, or gold would overflow).</summary>
        EffectFailed = 4
    }
}
