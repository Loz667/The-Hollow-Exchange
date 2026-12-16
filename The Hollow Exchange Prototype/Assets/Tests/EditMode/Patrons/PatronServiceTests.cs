using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>
    /// One patron per night, triggered by NightStart, seeded and without immediate repeats; patrons who turned back
    /// return on a later night with the same problem.
    /// </summary>
    public sealed class PatronServiceTests : WorldTestBase
    {
        PatronTemplate Borin;

        [SetUp]
        public void AddSecondPatron()
        {
            Borin = MakePatron("borin", new[] { Corrosive }, new[] { new DialogueLine(StrapDecay, "My pick strap snapped.") });
            RunPatrons.Add(Borin);
            ApplyRosters();
            Run.SetNumbers(patronCount: 3, boonChoicesPerPick: 2);
        }

        /// <summary>Marks the patron as having turned back in the Hollow on the given night.</summary>
        static void TurnBack(PatronInstance patron, int night)
        {
            patron.Fate = PatronOutcome.Retreated;
            patron.RetreatedOnNight = night;
        }

        static void EnterFirstNight(GameStateMachine machine)
        {
            Assert.IsTrue(machine.TryTransition(GameState.MetaHub));
            Assert.IsTrue(machine.TryTransition(GameState.NightStart));
        }

        /// <summary>Plays from NightStart to the next NightStart, advancing the night in between when asked.</summary>
        static void NextNight(GameStateMachine machine, RunState state, bool advance = true)
        {
            foreach (var next in new[] { GameState.Investigating, GameState.Crafting, GameState.RavenReport,
                         GameState.BoonPick, GameState.NightEnd })
                Assert.IsTrue(machine.TryTransition(next));
            if (advance) state.AdvanceNight();
            Assert.IsTrue(machine.TryTransition(GameState.NightStart));
        }

        static List<string> PlayNights(int seed, RunDefinition run, int nights)
        {
            var state = RunState.Create(run, seed);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine);
            var signatures = new List<string>();
            service.OnPatronArrived += e =>
                signatures.Add(e.Patron.InstanceId + ":" + e.Cause.Id + ":" + string.Join(",", e.Evidence.Select(x => x.Evidence.Id)));

            EnterFirstNight(machine);
            for (int i = 1; i < nights; i++) NextNight(machine, state);
            return signatures;
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var state = RunState.Create(Run, 1);
            Assert.Throws<ArgumentNullException>(() => new PatronService(null, new GameStateMachine()));
            Assert.Throws<ArgumentNullException>(() => new PatronService(state, null));
        }

        [Test]
        public void BeforeTheFirstNight_ThereIsNoPatron()
        {
            var service = new PatronService(RunState.Create(Run, 1), new GameStateMachine());

            Assert.IsNull(service.Current);
            Assert.IsEmpty(service.Arrivals);
            CollectionAssert.AreEqual(new[] { Mara, Borin }, service.Pool);
        }

        [Test]
        public void EnteringNightStart_BringsTonightsPatron()
        {
            var state = RunState.Create(Run, 7);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine);
            var arrived = new List<Encounter>();
            service.OnPatronArrived += arrived.Add;

            EnterFirstNight(machine);

            Assert.IsNotNull(service.Current);
            CollectionAssert.AreEqual(new[] { service.Current }, arrived);
            Assert.AreEqual(0, service.Current.Patron.NightIndex);
            CollectionAssert.AreEqual(new[] { service.Current.Patron }, service.Arrivals);
            Assert.AreSame(Corrosive, service.Current.Cause);
        }

        [Test]
        public void ReenteringNightStartOnTheSameNight_KeepsThePatron()
        {
            var state = RunState.Create(Run, 7);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine);
            EnterFirstNight(machine);
            var first = service.Current;
            int raised = 0;
            service.OnPatronArrived += e => raised++;

            NextNight(machine, state, advance: false);

            Assert.AreSame(first, service.Current);
            Assert.AreEqual(0, raised);
            Assert.AreEqual(1, service.Arrivals.Count);
        }

        [Test]
        public void ThreeNights_NoPatronComesTwiceInARow()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var state = RunState.Create(Run, seed);
                var machine = new GameStateMachine();
                var service = new PatronService(state, machine);
                EnterFirstNight(machine);
                NextNight(machine, state);
                NextNight(machine, state);

                var arrivals = service.Arrivals;
                Assert.AreEqual(3, arrivals.Count);
                CollectionAssert.AreEqual(new[] { 0, 1, 2 }, arrivals.Select(p => p.NightIndex));
                CollectionAssert.AllItemsAreUnique(arrivals.Select(p => p.InstanceId));
                for (int i = 1; i < arrivals.Count; i++)
                    Assert.AreNotSame(arrivals[i - 1].Template, arrivals[i].Template, "seed " + seed + ", night " + i);
            }
        }

        [Test]
        public void SameSeed_ReplaysTheSamePatronsAndEvidence()
        {
            for (int seed = 0; seed < 10; seed++)
                CollectionAssert.AreEqual(PlayNights(seed, Run, 3), PlayNights(seed, Run, 3), "seed " + seed);
        }

        [Test]
        public void DifferentSeeds_GiveDifferentRuns()
        {
            var runs = new HashSet<string>();
            for (int seed = 0; seed < 20; seed++) runs.Add(string.Join("|", PlayNights(seed, Run, 3)));
            Assert.Greater(runs.Count, 1);
        }

        [Test]
        public void GivenPool_ReplacesTheInitialPool()
        {
            var state = RunState.Create(Run, 3);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine, new[] { Borin });

            EnterFirstNight(machine);

            Assert.AreSame(Borin, service.Current.Patron.Template);
        }

        [Test]
        public void OncePatronCountHaveArrived_NoNewPatronComes()
        {
            var state = RunState.Create(Run, 5);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine);
            EnterFirstNight(machine);
            NextNight(machine, state);
            NextNight(machine, state);
            NextNight(machine, state);

            Assert.AreEqual(3, service.Arrivals.Count);
            Assert.IsNull(service.Current, "Nobody is waiting to return, and every new patron has come.");
        }

        [Test]
        public void TurnedBackPatron_NeverReturnsTheNextNight()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var state = RunState.Create(Run, seed);
                var machine = new GameStateMachine();
                var service = new PatronService(state, machine);
                EnterFirstNight(machine);
                var first = service.Current.Patron;
                TurnBack(first, 0);

                NextNight(machine, state);

                Assert.AreNotSame(first, service.Current.Patron, "seed " + seed);
                Assert.AreNotSame(first.Template, service.Current.Patron.Template, "A waiting patron's template is not drawn again.");
                CollectionAssert.AreEqual(new[] { first }, service.Waiting);
            }
        }

        [Test]
        public void TurnedBackPatron_AlwaysReturnsByTheForcedNight_WithTheSameEvidence()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var state = RunState.Create(Run, seed);
                var machine = new GameStateMachine();
                var service = new PatronService(state, machine);
                Run.SetNumbers(patronCount: 6, boonChoicesPerPick: 2);
                EnterFirstNight(machine);
                var first = service.Current;
                TurnBack(first.Patron, 0);

                Encounter returned = null;
                for (int night = 1; night <= PatronService.ForcedReturnNights && returned == null; night++)
                {
                    NextNight(machine, state);
                    if (service.Current.Patron == first.Patron) returned = service.Current;
                    else Assert.IsFalse(service.Current.IsReturn);
                }

                Assert.IsNotNull(returned, "seed " + seed);
                Assert.GreaterOrEqual(state.NightIndex, PatronService.MinNightsAway);
                Assert.IsTrue(returned.IsReturn);
                Assert.AreEqual(2, returned.Visit);
                Assert.AreEqual(2, first.Patron.Visits);
                Assert.IsNull(first.Patron.Fate, "Back in the shop, not yet sent.");
                CollectionAssert.AreEqual(first.Evidence, returned.Evidence);
                Assert.AreSame(first.Cause, returned.Cause);
                Assert.IsEmpty(service.Waiting);
            }
        }

        [Test]
        public void AfterTheLastNewPatron_TheLongestWaitingReturnsAtOnce()
        {
            Run.SetNumbers(patronCount: 1, boonChoicesPerPick: 2);
            var state = RunState.Create(Run, 2);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine);
            EnterFirstNight(machine);
            var only = service.Current.Patron;
            TurnBack(only, 0);
            int raised = 0;
            service.OnPatronArrived += e => raised++;

            NextNight(machine, state);

            Assert.AreSame(only, service.Current.Patron);
            Assert.IsTrue(service.Current.IsReturn);
            Assert.AreEqual(1, raised);
            Assert.AreEqual(1, service.Arrivals.Count, "A return is not a new arrival.");
        }

        [Test]
        public void EmptyPool_BringsNoPatron()
        {
            var state = RunState.Create(Run, 3);
            var machine = new GameStateMachine();
            var service = new PatronService(state, machine, new PatronTemplate[0]);
            int raised = 0;
            service.OnPatronArrived += e => raised++;

            EnterFirstNight(machine);

            Assert.IsNull(service.Current);
            Assert.AreEqual(0, raised);
        }
    }
}
