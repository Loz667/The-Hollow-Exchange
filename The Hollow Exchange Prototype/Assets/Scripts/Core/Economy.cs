using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>The gold balance and a log of every completed change. Plain C#.</summary>
    public sealed class Economy
    {
        readonly List<GoldTransaction> log = new List<GoldTransaction>();

        /// <param name="startingGold">Opening balance. Negative values are treated as 0.</param>
        public Economy(int startingGold = 0)
        {
            StartingGold = Math.Max(0, startingGold);
            Gold = StartingGold;
        }

        public int StartingGold { get; }
        public int Gold { get; private set; }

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
            Gold += signedAmount;
            var transaction = new GoldTransaction(signedAmount, Gold, description);
            log.Add(transaction);
            OnGoldChanged?.Invoke(Gold);
            OnTransactionRecorded?.Invoke(transaction);
        }
    }
}
