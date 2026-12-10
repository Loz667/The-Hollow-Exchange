using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class GameStateMachineTests
    {
        static GameStateMachine InMetaHub()
        {
            var machine = new GameStateMachine();
            Assert.IsTrue(machine.TryTransition(GameState.MetaHub));
            return machine;
        }

        static void Advance(GameStateMachine machine, params GameState[] states)
        {
            foreach (var state in states)
                Assert.IsTrue(machine.TryTransition(state), "Could not enter " + state + " from " + machine.Current);
        }

        static readonly GameState[] OneNight =
        {
            GameState.NightStart, GameState.Investigating, GameState.Crafting,
            GameState.RavenReport, GameState.BoonPick, GameState.NightEnd
        };

        // ---------- walking the loops ----------

        [Test]
        public void StartsInBoot()
        {
            Assert.AreEqual(GameState.Boot, new GameStateMachine().Current);
        }

        [Test]
        public void ANightCanBeFollowedByAnotherNight()
        {
            var machine = InMetaHub();
            Advance(machine, OneNight);
            Assert.AreEqual(GameState.NightEnd, machine.Current);

            Advance(machine, GameState.NightStart, GameState.Investigating);
            Assert.AreEqual(GameState.Investigating, machine.Current);
        }

        [Test]
        public void ARunEndsAtNightEndAndReturnsToTheMetaHub()
        {
            var machine = InMetaHub();
            Advance(machine, OneNight);

            Advance(machine, GameState.RunEnd, GameState.MetaHub);

            Assert.AreEqual(GameState.MetaHub, machine.Current);
        }

        [Test]
        public void TheCrafterCanGoBackToInvestigating()
        {
            var machine = InMetaHub();
            Advance(machine, GameState.NightStart, GameState.Investigating, GameState.Crafting);

            Assert.IsTrue(machine.TryTransition(GameState.Investigating));
            Assert.IsTrue(machine.TryTransition(GameState.Crafting));
        }

        // ---------- refusals ----------

        [Test]
        public void AnInvalidTransitionIsRejectedAndTheStateIsUnchanged()
        {
            var machine = InMetaHub();

            Assert.IsFalse(machine.TryTransition(GameState.Crafting));
            Assert.AreEqual(GameState.MetaHub, machine.Current);
        }

        [Test]
        public void TransitioningToTheCurrentStateIsRejected()
        {
            var machine = InMetaHub();
            Assert.IsFalse(machine.TryTransition(GameState.MetaHub));
        }

        [Test]
        public void ThePatronCannotBeSentWithoutPassingThroughCrafting()
        {
            var machine = InMetaHub();
            Advance(machine, GameState.NightStart, GameState.Investigating);

            Assert.IsFalse(machine.TryTransition(GameState.RavenReport));
            Assert.AreEqual(GameState.Investigating, machine.Current);
        }

        [Test]
        public void TheBoonPickCannotBeSkipped()
        {
            var machine = InMetaHub();
            Advance(machine, GameState.NightStart, GameState.Investigating, GameState.Crafting, GameState.RavenReport);

            Assert.IsFalse(machine.TryTransition(GameState.NightEnd));
            Assert.IsFalse(machine.TryTransition(GameState.RunEnd));
        }

        // ---------- the table itself ----------

        [Test]
        public void TheAllowedTransitionsMatchTheDesign()
        {
            AssertAllowed(GameState.Boot, GameState.MetaHub);
            AssertAllowed(GameState.MetaHub, GameState.NightStart);
            AssertAllowed(GameState.NightStart, GameState.Investigating);
            AssertAllowed(GameState.Investigating, GameState.Crafting);
            AssertAllowed(GameState.Crafting, GameState.Investigating, GameState.RavenReport);
            AssertAllowed(GameState.RavenReport, GameState.BoonPick);
            AssertAllowed(GameState.BoonPick, GameState.NightEnd);
            AssertAllowed(GameState.NightEnd, GameState.NightStart, GameState.RunEnd);
            AssertAllowed(GameState.RunEnd, GameState.MetaHub);
        }

        static void AssertAllowed(GameState from, params GameState[] expected)
        {
            CollectionAssert.AreEquivalent(expected, GameStateMachine.AllowedFrom(from), "Transitions from " + from);
        }

        [Test]
        public void EveryStateHasAtLeastOneExit()
        {
            foreach (GameState state in Enum.GetValues(typeof(GameState)))
                Assert.Greater(GameStateMachine.AllowedFrom(state).Count, 0, state + " has no allowed transitions.");
        }

        [Test]
        public void EveryStateIsReachableFromBoot()
        {
            var visited = new HashSet<GameState> { GameState.Boot };
            var queue = new Queue<GameState>();
            queue.Enqueue(GameState.Boot);

            while (queue.Count > 0)
                foreach (var next in GameStateMachine.AllowedFrom(queue.Dequeue()))
                    if (visited.Add(next)) queue.Enqueue(next);

            Assert.AreEqual(Enum.GetValues(typeof(GameState)).Length, visited.Count);
        }

        [Test]
        public void NothingLeadsBackToBootAndOnlyNightEndLeadsToRunEnd()
        {
            foreach (GameState state in Enum.GetValues(typeof(GameState)))
            {
                CollectionAssert.DoesNotContain(GameStateMachine.AllowedFrom(state), GameState.Boot, state + " leads back to Boot.");

                bool leadsToRunEnd = new List<GameState>(GameStateMachine.AllowedFrom(state)).Contains(GameState.RunEnd);
                Assert.AreEqual(state == GameState.NightEnd, leadsToRunEnd, state + " and RunEnd");
            }
        }

        [Test]
        public void AllowedTransitionsReflectTheCurrentState()
        {
            var machine = InMetaHub();

            CollectionAssert.AreEqual(new[] { GameState.NightStart }, machine.AllowedTransitions);
            Assert.IsTrue(machine.CanTransitionTo(GameState.NightStart));
            Assert.IsFalse(machine.CanTransitionTo(GameState.RunEnd));
        }

        // ---------- events ----------

        [Test]
        public void TheEventFiresWithFromAndToOnlyForSuccessfulTransitions()
        {
            var machine = new GameStateMachine();
            var seen = new List<string>();
            machine.OnStateChanged += (from, to) => seen.Add(from + ">" + to);

            machine.TryTransition(GameState.MetaHub);
            machine.TryTransition(GameState.RunEnd); // rejected

            CollectionAssert.AreEqual(new[] { "Boot>MetaHub" }, seen);
        }

        [Test]
        public void RequestingATransitionInsideAHandlerThrowsAndTheMachineRecovers()
        {
            var machine = new GameStateMachine();
            Action<GameState, GameState> badHandler = (from, to) => machine.TryTransition(GameState.NightStart);
            machine.OnStateChanged += badHandler;

            Assert.Throws<InvalidOperationException>(() => machine.TryTransition(GameState.MetaHub));
            Assert.AreEqual(GameState.MetaHub, machine.Current);

            machine.OnStateChanged -= badHandler;
            Assert.IsTrue(machine.TryTransition(GameState.NightStart));
        }
    }
}
