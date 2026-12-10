using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>The outcome of buying an unlock. On refusal nothing changed.</summary>
    public readonly struct UnlockPurchaseResult
    {
        UnlockPurchaseResult(UnlockDefinition unlock, UnlockPurchaseFailure failure, string message)
        {
            Unlock = unlock;
            Failure = failure;
            Message = message ?? string.Empty;
        }

        public bool Success => Failure == UnlockPurchaseFailure.None;
        public UnlockDefinition Unlock { get; }
        public UnlockPurchaseFailure Failure { get; }

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        internal static UnlockPurchaseResult Bought(UnlockDefinition unlock)
        {
            return new UnlockPurchaseResult(unlock, UnlockPurchaseFailure.None, "Unlocked " + unlock.DisplayName + ".");
        }

        internal static UnlockPurchaseResult Fail(UnlockDefinition unlock, UnlockPurchaseFailure failure, string message)
        {
            return new UnlockPurchaseResult(unlock, failure, message);
        }
    }
}
