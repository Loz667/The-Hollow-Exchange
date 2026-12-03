using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class EconomyTests
    {
        [Test]
        public void StartsWithTheGivenGoldAndClampsNegativeToZero()
        {
            Assert.AreEqual(80, new Economy(80).Gold);
            Assert.AreEqual(0, new Economy(-5).Gold);
        }

        [Test]
        public void EarnIncreasesGoldLogsAndRaisesEvents()
        {
            var economy = new Economy(10);
            int balance = -1;
            GoldTransaction recorded = default;
            economy.OnGoldChanged += g => balance = g;
            economy.OnTransactionRecorded += t => recorded = t;

            var result = economy.Earn(20, "Reward");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(30, economy.Gold);
            Assert.AreEqual(30, balance);
            Assert.AreEqual(20, recorded.Amount);
            Assert.AreEqual(30, recorded.BalanceAfter);
            Assert.AreEqual("Reward", recorded.Description);
            Assert.IsTrue(recorded.IsIncome);
        }

        [Test]
        public void SpendDecreasesGoldAndLogsANegativeAmount()
        {
            var economy = new Economy(50);

            var result = economy.Spend(15, "Iron");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(35, economy.Gold);
            Assert.AreEqual(1, economy.Log.Count);
            Assert.AreEqual(-15, economy.Log[0].Amount);
            Assert.AreEqual(35, economy.Log[0].BalanceAfter);
            Assert.IsFalse(economy.Log[0].IsIncome);
        }

        [Test]
        public void SpendingMoreThanTheBalanceIsRejectedWithoutSideEffects()
        {
            var economy = new Economy(10);
            int events = 0;
            economy.OnGoldChanged += g => events++;

            var result = economy.Spend(11, "Too much");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(TransactionFailure.InsufficientGold, result.Reason);
            Assert.AreEqual(10, economy.Gold);
            Assert.AreEqual(0, economy.Log.Count);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void ZeroAndNegativeAmountsAreRejected()
        {
            var economy = new Economy(10);

            Assert.AreEqual(TransactionFailure.InvalidAmount, economy.Spend(0, "x").Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, economy.Spend(-5, "x").Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, economy.Earn(0, "x").Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, economy.Earn(-5, "x").Reason);
            Assert.AreEqual(10, economy.Gold);
            Assert.AreEqual(0, economy.Log.Count);
        }

        [Test]
        public void CanAffordCoversTheBoundaries()
        {
            var economy = new Economy(10);

            Assert.IsTrue(economy.CanAfford(10));
            Assert.IsTrue(economy.CanAfford(0));
            Assert.IsFalse(economy.CanAfford(11));
            Assert.IsFalse(economy.CanAfford(-1));
        }

        [Test]
        public void EarningCannotOverflowTheBalance()
        {
            var economy = new Economy(int.MaxValue);

            var result = economy.Earn(1, "Too much");

            Assert.AreEqual(TransactionFailure.InvalidAmount, result.Reason);
            Assert.AreEqual(int.MaxValue, economy.Gold);
        }

        [Test]
        public void LogKeepsOrderAndRunningBalances()
        {
            var economy = new Economy(10);
            economy.Earn(20, "a");
            economy.Spend(5, "b");

            Assert.AreEqual(2, economy.Log.Count);
            Assert.AreEqual(30, economy.Log[0].BalanceAfter);
            Assert.AreEqual(25, economy.Log[1].BalanceAfter);
            Assert.AreEqual(10, economy.StartingGold);
        }
    }
}
