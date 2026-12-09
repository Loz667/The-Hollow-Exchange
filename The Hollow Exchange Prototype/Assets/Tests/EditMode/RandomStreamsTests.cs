using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class RandomStreamsTests
    {
        static List<int> Draw(IRandomSource source, int count)
        {
            var values = new List<int>();
            for (int i = 0; i < count; i++) values.Add(source.NextInt(0, 1000000));
            return values;
        }

        // ---------- the source ----------

        [Test]
        public void TheSameSeedGivesTheSameSequence()
        {
            CollectionAssert.AreEqual(Draw(new SystemRandomSource(42), 20), Draw(new SystemRandomSource(42), 20));
        }

        [Test]
        public void DifferentSeedsGiveDifferentSequences()
        {
            CollectionAssert.AreNotEqual(Draw(new SystemRandomSource(1), 20), Draw(new SystemRandomSource(2), 20));
        }

        [Test]
        public void NextIntStaysWithinTheRange()
        {
            var source = new SystemRandomSource(7);
            for (int i = 0; i < 1000; i++) Assert.That(source.NextInt(-3, 5), Is.InRange(-3, 4));
        }

        [Test]
        public void NextIntWithAMaximumBelowTheMinimumThrows()
        {
            var source = new SystemRandomSource(7);
            Assert.Throws<ArgumentOutOfRangeException>(() => source.NextInt(5, 3));
        }

        [Test]
        public void NextFloatIsAtLeastZeroAndBelowOne()
        {
            var source = new SystemRandomSource(7);
            for (int i = 0; i < 1000; i++)
            {
                float value = source.NextFloat();
                Assert.GreaterOrEqual(value, 0f);
                Assert.Less(value, 1f);
            }
        }

        // ---------- the streams ----------

        [Test]
        public void TheSameSeedGivesTheSameStreams()
        {
            var a = new SeededRandomStreams(123);
            var b = new SeededRandomStreams(123);

            foreach (RandomPurpose purpose in Enum.GetValues(typeof(RandomPurpose)))
                CollectionAssert.AreEqual(Draw(a.Get(purpose), 10), Draw(b.Get(purpose), 10), purpose.ToString());
        }

        [Test]
        public void DrawingFromOneStreamDoesNotChangeAnother()
        {
            var busy = new SeededRandomStreams(123);
            Draw(busy.Get(RandomPurpose.PatronDraw), 10);
            Draw(busy.Get(RandomPurpose.DescentVariance), 7);
            var afterOtherUse = Draw(busy.Get(RandomPurpose.Supplier), 5);

            var untouched = Draw(new SeededRandomStreams(123).Get(RandomPurpose.Supplier), 5);

            CollectionAssert.AreEqual(untouched, afterOtherUse);
        }

        [Test]
        public void EachPurposeHasItsOwnStreamWithItsOwnSeed()
        {
            var seeds = new HashSet<int>();
            foreach (RandomPurpose purpose in Enum.GetValues(typeof(RandomPurpose)))
                Assert.IsTrue(seeds.Add(SeededRandomStreams.DeriveSeed(123, purpose)), purpose + " shares a seed with another purpose.");
        }

        [Test]
        public void AskingForAStreamAgainContinuesItInsteadOfRestarting()
        {
            var streams = new SeededRandomStreams(5);

            Assert.AreSame(streams.Get(RandomPurpose.Boons), streams.Get(RandomPurpose.Boons));
        }

        [Test]
        public void DerivedSeedsNeverChange()
        {
            // These values are fixed on purpose: changing the derivation would change every existing seed's runs.
            Assert.AreEqual(701567392, SeededRandomStreams.DeriveSeed(12345, RandomPurpose.PatronDraw));
            Assert.AreEqual(1997797613, SeededRandomStreams.DeriveSeed(12345, RandomPurpose.EvidenceGeneration));
            Assert.AreEqual(15102493, SeededRandomStreams.DeriveSeed(12345, RandomPurpose.Supplier));
            Assert.AreEqual(1547649738, SeededRandomStreams.DeriveSeed(12345, RandomPurpose.Boons));
            Assert.AreEqual(403536107, SeededRandomStreams.DeriveSeed(12345, RandomPurpose.DescentVariance));

            Assert.AreEqual(2065550767, SeededRandomStreams.DeriveSeed(0, RandomPurpose.PatronDraw));
            Assert.AreEqual(607567, SeededRandomStreams.DeriveSeed(0, RandomPurpose.Supplier));
        }

        [Test]
        public void NegativeSeedsWork()
        {
            var streams = new SeededRandomStreams(-5);

            Assert.DoesNotThrow(() => streams.Get(RandomPurpose.Supplier).NextInt(0, 10));
            Assert.GreaterOrEqual(SeededRandomStreams.DeriveSeed(-5, RandomPurpose.Supplier), 0);
        }

        [Test]
        public void UnknownPurposesAreRejected()
        {
            var streams = new SeededRandomStreams(1);

            Assert.Throws<ArgumentOutOfRangeException>(() => streams.Get((RandomPurpose)99));
        }
    }
}
