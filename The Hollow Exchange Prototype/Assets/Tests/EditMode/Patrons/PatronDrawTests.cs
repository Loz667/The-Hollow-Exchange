using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 7: drawing a template with no immediate repeat.</summary>
    public sealed class PatronDrawTests : ContentTestBase
    {
        PatronTemplate mara, borin;

        [SetUp]
        public void SetUp()
        {
            mara = MakePatron("mara", new CauseDefinition[0]);
            borin = MakePatron("borin", new CauseDefinition[0]);
        }

        static PatronTemplate Draw(PatronTemplate[] pool, PatronTemplate previous, params int[] draws)
        {
            return PatronDraw.Draw(pool, previous, new FixedRandomSource(draws));
        }

        [Test]
        public void FirstNight_DrawsFromTheWholePool()
        {
            Assert.AreSame(mara, Draw(new[] { mara, borin }, null, 0));
            Assert.AreSame(borin, Draw(new[] { mara, borin }, null, 1));
        }

        [Test]
        public void LastNightsPatron_IsExcluded()
        {
            // Only one candidate remains, so the draw is NextInt(0, 1).
            Assert.AreSame(borin, Draw(new[] { mara, borin }, mara, 0));
            Assert.AreSame(mara, Draw(new[] { mara, borin }, borin, 0));
        }

        [Test]
        public void SingleTemplatePool_MayRepeat()
        {
            Assert.AreSame(mara, Draw(new[] { mara }, mara, 0));
        }

        [Test]
        public void DuplicatesAndNulls_AreIgnored()
        {
            // Candidates are [mara, borin], so the draw range is [0, 2).
            Assert.AreSame(borin, Draw(new[] { mara, null, mara, borin }, null, 1));
        }

        [Test]
        public void EmptyPool_ReturnsNull()
        {
            Assert.IsNull(Draw(new PatronTemplate[0], null));
            Assert.IsNull(Draw(new PatronTemplate[] { null }, null));
            Assert.IsNull(PatronDraw.Draw(null, null, new FixedRandomSource()));
        }
    }
}
