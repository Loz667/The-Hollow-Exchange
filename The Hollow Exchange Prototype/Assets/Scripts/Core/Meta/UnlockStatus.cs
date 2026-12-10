using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>One unlock as the meta hub shows it.</summary>
    public readonly struct UnlockStatus
    {
        internal UnlockStatus(UnlockDefinition unlock, bool isPurchased, bool canAfford)
        {
            Unlock = unlock;
            IsPurchased = isPurchased;
            CanAfford = canAfford;
        }

        public UnlockDefinition Unlock { get; }
        public bool IsPurchased { get; }

        /// <summary>True if not owned yet and the profile has enough Renown.</summary>
        public bool CanAfford { get; }
    }
}
