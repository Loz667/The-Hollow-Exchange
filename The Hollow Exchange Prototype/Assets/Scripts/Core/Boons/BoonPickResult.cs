using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>The outcome of picking a boon. On refusal nothing changed and the offer is still open (unless AlreadyPicked).</summary>
    public readonly struct BoonPickResult
    {
        BoonPickResult(BoonDefinition boon, BoonPickFailure failure, string message)
        {
            Boon = boon;
            Failure = failure;
            Message = message ?? string.Empty;
        }

        public bool Success => Failure == BoonPickFailure.None;

        /// <summary>The boon that was requested.</summary>
        public BoonDefinition Boon { get; }

        public BoonPickFailure Failure { get; }

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        internal static BoonPickResult Picked(BoonDefinition boon)
        {
            return new BoonPickResult(boon, BoonPickFailure.None, "Took " + boon.DisplayName + ".");
        }

        internal static BoonPickResult Fail(BoonDefinition boon, BoonPickFailure failure, string message)
        {
            return new BoonPickResult(boon, failure, message);
        }
    }
}
