using System;
using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>The test stubs behave as later phases will rely on.</summary>
    public class FixedRandomStubTests
    {
        [Test]
        public void ReturnsQueuedValuesInOrder()
        {
            var source = new FixedRandomSource(new[] { 3, 1, 4 }, new[] { 0.25f, 0.5f });

            Assert.AreEqual(3, source.NextInt(0, 10));
            Assert.AreEqual(1, source.NextInt(0, 10));
            Assert.AreEqual(4, source.NextInt(0, 10));
            Assert.AreEqual(0.25f, source.NextFloat());
            Assert.AreEqual(0.5f, source.NextFloat());
        }

        [Test]
        public void ThrowsWhenItRunsOutOrAValueIsOutOfRange()
        {
            var source = new FixedRandomSource(new[] { 9 }, new[] { 1.5f });

            Assert.Throws<ArgumentOutOfRangeException>(() => source.NextInt(0, 5)); // 9 is not below 5
            Assert.Throws<InvalidOperationException>(() => source.NextInt(0, 5));   // now empty
            Assert.Throws<ArgumentOutOfRangeException>(() => source.NextFloat());   // 1.5 is not below 1
        }

        [Test]
        public void FixedStreamsHandOutTheSourceSetForEachPurpose()
        {
            var supplier = new FixedRandomSource(new[] { 2 });
            var streams = new FixedRandomStreams().With(RandomPurpose.Supplier, supplier);

            Assert.AreSame(supplier, streams.Get(RandomPurpose.Supplier));
            Assert.Throws<InvalidOperationException>(() => streams.Get(RandomPurpose.Boons));
        }
    }
}
