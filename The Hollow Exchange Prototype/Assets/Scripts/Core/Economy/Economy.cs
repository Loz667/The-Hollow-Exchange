using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>
    /// Spends and earns the run's gold and keeps a log of every completed change. The balance lives in
    /// RunState.Gold, which this class is the only writer of, so there is one source of truth. Plain C#.
    /// </summary>
    public sealed class Economy
    {
        readonly RunState state;
        readonly List<GoldTransaction> log = new List<GoldTransaction>();

        public Economy(RunState state)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
        }

        public int Gold => state.Gold;

        /// <summary>Every completed transaction, oldest first. Rejected requests are not recorded.</summary>
        public IReadOnlyList<GoldTransaction> Log => log;

        /// <summary>Raised with the new balance after any change.</summary>
        public event Action<int> OnGoldChanged;

        public event Action<GoldTransaction> OnTransactionRecorded;

        /// <summary>True if the amount is zero or more and does not exceed the balance. (Spend itself requires 1 or more.)</summary>
        public bool CanAfford(int amount)
        {
            return amount >= 0 && amount <= Gold;
        }

        public TransactionResult Spend(int amount, string description)
        {
            if (amount <= 0)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Amount must be at least 1 (got " + amount + ").");
            if (amount > Gold)
                return TransactionResult.Fail(TransactionFailure.InsufficientGold, "Need " + amount + " gold but only have " + Gold + ".");

            Apply(-amount, description);
            return TransactionResult.Ok();
        }

        public TransactionResult Earn(int amount, string description)
        {
            if (amount <= 0)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Amount must be at least 1 (got " + amount + ").");
            if ((long)Gold + amount > int.MaxValue)
                return TransactionResult.Fail(TransactionFailure.InvalidAmount, "Balance would overflow.");

            Apply(amount, description);
            return TransactionResult.Ok();
        }

        void Apply(int signedAmount, string description)
        {
            state.Gold += signedAmount;
            var transaction = new GoldTransaction(signedAmount, state.Gold, description);
            log.Add(transaction);
            OnGoldChanged?.Invoke(state.Gold);
            OnTransactionRecorded?.Invoke(transaction);
        }
    }
}
