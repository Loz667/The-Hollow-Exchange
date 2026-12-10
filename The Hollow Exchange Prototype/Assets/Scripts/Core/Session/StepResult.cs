namespace HollowExchange.Core
{
    /// <summary>The outcome of a RunSession step. On refusal nothing changed; Message says why.</summary>
    public readonly struct StepResult
    {
        StepResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }

        public bool Success { get; }

        /// <summary>A short sentence for display or logs.</summary>
        public string Message { get; }

        internal static StepResult Ok(string message = null) => new StepResult(true, message);
        internal static StepResult Fail(string message) => new StepResult(false, message);
    }
}
