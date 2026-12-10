using System;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class RunStateTests : ContentTestBase
    {
        RunDefinition definition;

        [SetUp]
        public void SetUp()
        {
            definition = MakeRun("test_run"); // starting gold 80, 3 patrons, 2 deaths allowed
        }

        static PatronResult Result(int index, PatronOutcome outcome, bool discovery = false, int gold = 0, int renown = 0)
        {
            return new PatronResult(index, null, null, outcome, gold, renown, discovery);
        }

        // ---------- creation ----------

        [Test]
        public void ANewRunStartsAtNightOneWithTheDefinitionsGold()
        {
            var state = RunState.Create(definition, 77);

            Assert.AreEqual(77, state.Seed);
            Assert.AreEqual(80, state.Gold);
            Assert.AreEqual(0, state.NightIndex);
            Assert.AreEqual(1, state.NightNumber);
            Assert.AreEqual(0, state.PatronsServed);
            Assert.AreEqual(0, state.History.Count);
            Assert.AreSame(definition, state.Definition);
            Assert.IsNotNull(state.Modifiers);
        }

        [Test]
        public void StartingGoldCanBeOverridden()
        {
            Assert.AreEqual(100, RunState.Create(definition, 1, 100).Gold);
        }

        [Test]
        public void TheConstructorRejectsAMissingDefinitionOrStreams()
        {
            Assert.Throws<ArgumentNullException>(() => new RunState(null, 1, new SeededRandomStreams(1)));
            Assert.Throws<ArgumentNullException>(() => new RunState(definition, 1, null));
        }

        // ---------- randomness ----------

        [Test]
        public void TheStreamsComeFromTheSeed()
        {
            var state = RunState.Create(definition, 99);
            var expected = new SeededRandomStreams(99).Get(RandomPurpose.Supplier).NextInt(0, 1000000);

            Assert.AreEqual(expected, state.Streams.Get(RandomPurpose.Supplier).NextInt(0, 1000000));
        }

        [Test]
        public void TwoRunsWithTheSameSeedDrawTheSameNumbers()
        {
            var first = RunState.Create(definition, 2024);
            var second = RunState.Create(definition, 2024);

            foreach (RandomPurpose purpose in Enum.GetValues(typeof(RandomPurpose)))
                for (int i = 0; i < 5; i++)
                    Assert.AreEqual(first.Streams.Get(purpose).NextInt(0, 1000), second.Streams.Get(purpose).NextInt(0, 1000), purpose.ToString());
        }

        [Test]
        public void ARunCanBeGivenStubStreams()
        {
            var stub = new FixedRandomSource(new[] { 2 });
            var state = new RunState(definition, 1, new FixedRandomStreams().With(RandomPurpose.Boons, stub));

            Assert.AreEqual(2, state.Streams.Get(RandomPurpose.Boons).NextInt(0, 5));
        }

        // ---------- nights ----------

        [Test]
        public void AdvancingTheNightCountsUpAndRaisesAnEvent()
        {
            var state = RunState.Create(definition, 1);
            int lastNight = -1;
            state.OnNightChanged += n => lastNight = n;

            state.AdvanceNight();
            state.AdvanceNight();

            Assert.AreEqual(2, state.NightIndex);
            Assert.AreEqual(3, state.NightNumber);
            Assert.AreEqual(2, lastNight);
        }

        // ---------- history ----------

        [Test]
        public void ResultsAreKeptInOrderAndDriveTheCounters()
        {
            var state = RunState.Create(definition, 1);
            int events = 0;
            state.OnPatronResultRecorded += r => events++;

            state.RecordPatronResult(Result(0, PatronOutcome.Triumph, discovery: true));
            state.RecordPatronResult(Result(1, PatronOutcome.Survived));
            state.RecordPatronResult(Result(2, PatronOutcome.Died));

            Assert.AreEqual(3, state.PatronsServed);
            Assert.AreEqual(2, state.PatronsSurvived);
            Assert.AreEqual(1, state.Triumphs);
            Assert.AreEqual(1, state.Discoveries);
            Assert.AreEqual(1, state.Deaths);
            Assert.AreEqual(PatronOutcome.Triumph, state.History[0].Outcome);
            Assert.AreEqual(PatronOutcome.Died, state.History[2].Outcome);
            Assert.AreEqual(3, events);
        }

        [Test]
        public void LivesAndPatronsRemainingFollowTheDefinition()
        {
            var state = RunState.Create(definition, 1);
            Assert.AreEqual(2, state.LivesRemaining);
            Assert.AreEqual(3, state.PatronsRemaining);
            Assert.IsFalse(state.AllPatronsServed);

            state.RecordPatronResult(Result(0, PatronOutcome.Died));
            Assert.AreEqual(1, state.LivesRemaining);
            Assert.AreEqual(2, state.PatronsRemaining);

            state.RecordPatronResult(Result(1, PatronOutcome.Survived));
            state.RecordPatronResult(Result(2, PatronOutcome.Survived));
            Assert.AreEqual(0, state.PatronsRemaining);
            Assert.IsTrue(state.AllPatronsServed);
        }

        [Test]
        public void LivesRemainingNeverGoesBelowZero()
        {
            var state = RunState.Create(definition, 1);
            for (int i = 0; i < 3; i++) state.RecordPatronResult(Result(i, PatronOutcome.Died));

            Assert.AreEqual(3, state.Deaths);
            Assert.AreEqual(0, state.LivesRemaining);
        }

        [Test]
        public void ANullResultIsIgnored()
        {
            var state = RunState.Create(definition, 1);
            int events = 0;
            state.OnPatronResultRecorded += r => events++;

            state.RecordPatronResult(null);

            Assert.AreEqual(0, state.PatronsServed);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void ResultsKeepWhatWasRecorded()
        {
            var result = new PatronResult(1, null, null, PatronOutcome.Survived, 30, 2, false);

            Assert.AreEqual(1, result.PatronIndex);
            Assert.AreEqual(30, result.GoldEarned);
            Assert.AreEqual(2, result.RenownContribution);
            Assert.IsFalse(result.DiscoveryGranted);
        }
    }
}
