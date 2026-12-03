namespace HollowExchange.Core
{
    public enum ReportFailure
    {
        None = 0,
        InvalidCommission = 1,
        InvalidItem = 2,
        NoMatchingTier = 3,
        PaymentFailed = 4
    }

    /// <summary>The outcome of previewing or delivering an item. Refusals never throw and change nothing.</summary>
    public readonly struct RavenReportResult
    {
        RavenReportResult(bool success, ReportFailure reason, string message, RavenReport report)
        {
            Success = success;
            Reason = reason;
            Message = message ?? string.Empty;
            Report = report;
        }

        public bool Success { get; }
        public ReportFailure Reason { get; }
        public string Message { get; }

        /// <summary>The report. Null unless Success is true.</summary>
        public RavenReport Report { get; }

        internal static RavenReportResult Succeeded(RavenReport report)
        {
            return new RavenReportResult(true, ReportFailure.None, string.Empty, report);
        }

        internal static RavenReportResult Failed(ReportFailure reason, string message)
        {
            return new RavenReportResult(false, reason, message, null);
        }
    }
}
