namespace HollowExchange.Core
{
    public enum FlowFailure
    {
        None = 0,
        WrongState = 1,
        NoCommissionAvailable = 2,
        NoItem = 3,
        RunComplete = 4,
        ReportFailed = 5
    }

    /// <summary>The outcome of a commission-flow step. Refusals never throw and leave the game state unchanged.</summary>
    public readonly struct FlowResult
    {
        FlowResult(bool success, FlowFailure reason, string message, RavenReport report)
        {
            Success = success;
            Reason = reason;
            Message = message ?? string.Empty;
            Report = report;
        }

        public bool Success { get; }
        public FlowFailure Reason { get; }

        /// <summary>Player-friendly explanation when the step was refused.</summary>
        public string Message { get; }

        /// <summary>Set only by a successful ReceiveRavenReport.</summary>
        public RavenReport Report { get; }

        internal static FlowResult Succeeded(RavenReport report = null)
        {
            return new FlowResult(true, FlowFailure.None, string.Empty, report);
        }

        internal static FlowResult Failed(FlowFailure reason, string message)
        {
            return new FlowResult(false, reason, message, null);
        }
    }
}
