namespace HollowExchange.Core
{
    /// <summary>
    /// The outcome of a request that can be refused. Refusals never throw; check Success,
    /// then use Reason in code and Message for display or logs.
    /// </summary>
    public readonly struct TransactionResult
    {
        TransactionResult(bool success, TransactionFailure reason, string message)
        {
            Success = success;
            Reason = reason;
            Message = message ?? string.Empty;
        }

        public bool Success { get; }
        public TransactionFailure Reason { get; }
        public string Message { get; }

        public static TransactionResult Ok()
        {
            return new TransactionResult(true, TransactionFailure.None, string.Empty);
        }

        public static TransactionResult Fail(TransactionFailure reason, string message)
        {
            return new TransactionResult(false, reason, message);
        }
    }
}
