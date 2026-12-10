namespace HollowExchange.Core
{
    /// <summary>The outcome of sending a patron. On success Report holds the applied Raven Report; on refusal it is null and nothing changed.</summary>
    public readonly struct SendResult
    {
        SendResult(RavenReport report, SendFailure failure, string message)
        {
            Report = report;
            Failure = failure;
            Message = message ?? string.Empty;
        }

        public bool Success => Failure == SendFailure.None;
        public RavenReport Report { get; }
        public SendFailure Failure { get; }

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        internal static SendResult Sent(RavenReport report)
        {
            return new SendResult(report, SendFailure.None, report.Patron.DisplayName + " went into the Hollow.");
        }

        internal static SendResult Fail(SendFailure failure, string message)
        {
            return new SendResult(null, failure, message);
        }
    }
}
