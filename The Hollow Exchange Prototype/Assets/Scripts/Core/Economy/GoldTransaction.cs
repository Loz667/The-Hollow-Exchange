namespace HollowExchange.Core
{
    /// <summary>One completed change to the gold balance. Rejected requests are not logged.</summary>
    public readonly struct GoldTransaction
    {
        public GoldTransaction(int amount, int balanceAfter, string description)
        {
            Amount = amount;
            BalanceAfter = balanceAfter;
            Description = description ?? string.Empty;
        }

        /// <summary>Positive for income, negative for spending.</summary>
        public int Amount { get; }

        public int BalanceAfter { get; }
        public string Description { get; }
        public bool IsIncome => Amount > 0;
    }
}
