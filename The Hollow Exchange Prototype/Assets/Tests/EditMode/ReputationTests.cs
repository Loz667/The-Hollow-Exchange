using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class ReputationTests
    {
        [Test]
        public void StartsAtTheGivenValueAndChangesRaiseAnEvent()
        {
            var reputation = new Reputation(5);
            int seen = -99;
            reputation.OnReputationChanged += v => seen = v;

            int result = reputation.Change(-8);

            Assert.AreEqual(-3, result);
            Assert.AreEqual(-3, reputation.Value);
            Assert.AreEqual(-3, seen);
        }

        [Test]
        public void ZeroChangeDoesNothing()
        {
            var reputation = new Reputation();
            int events = 0;
            reputation.OnReputationChanged += v => events++;

            reputation.Change(0);

            Assert.AreEqual(0, reputation.Value);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void ValueStaysWithinTheIntRange()
        {
            var high = new Reputation(int.MaxValue);
            high.Change(1);
            Assert.AreEqual(int.MaxValue, high.Value);

            var low = new Reputation(int.MinValue);
            low.Change(-1);
            Assert.AreEqual(int.MinValue, low.Value);
        }
    }
}
