namespace HollowExchange.Core
{
    /// <summary>Why UnlockService refused a purchase.</summary>
    public enum UnlockPurchaseFailure
    {
        None = 0,

        /// <summary>No unlock was given, or it is not in the run's Unlocks roster.</summary>
        NotInRun = 1,

        /// <summary>The profile already owns it.</summary>
        AlreadyOwned = 2,

        /// <summary>The profile does not have enough Renown.</summary>
        NotEnoughRenown = 3
    }
}
