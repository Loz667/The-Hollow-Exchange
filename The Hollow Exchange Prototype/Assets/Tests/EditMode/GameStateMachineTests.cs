using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class GameStateMachineTests
    {
        static readonly GameState[] FullLoop =
        {
            GameState.ShopIdle, GameState.CustomerArrived, GameState.Investigating, GameState.Crafting,
            GameState.Delivery, GameState.RavenReport, GameState.NightSummary
        };

        [Test]
        public void StartsInBoot()
        {
            Assert.AreEqual(GameState.Boot, new GameStateMachine().Current);
        }

        [Test]
        public void WalksTheWholeLoopAndStartsTheNextNight()
        {
            var machine = new GameStateMachine();
            foreach (var state in FullLoop) Assert.IsTrue(machine.TryTransition(state), "Could not enter " + state);
            Assert.IsTrue(machine.TryTransition(GameState.ShopIdle));
            Assert.AreEqual(GameState.ShopIdle, machine.Current);
        }

        [Test]
        public void InvalidTransitionIsRejectedAndStateIsUnchanged()
        {
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.ShopIdle);

            Assert.IsFalse(machine.TryTransition(GameState.Crafting));
            Assert.AreEqual(GameState.ShopIdle, machine.Current);
        }

        [Test]
        public void TransitionToTheSameStateIsRejected()
        {
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.ShopIdle);
            Assert.IsFalse(machine.TryTransition(GameState.ShopIdle));
        }

        [Test]
        public void CanReturnFromCraftingToInvestigating()
        {
            var machine = new GameStateMachine();
            for (int i = 0; i < 4; i++) machine.TryTransition(FullLoop[i]); // ... Crafting
            Assert.AreEqual(GameState.Crafting, machine.Current);
            Assert.IsTrue(machine.TryTransition(GameState.Investigating));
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
        public void EventFiresWithFromAndToOnlyForSuccessfulTransitions()
        {
            var machine = new GameStateMachine();
            var seen = new List<string>();
            machine.OnStateChanged += (from, to) => seen.Add(from + ">" + to);

            machine.TryTransition(GameState.ShopIdle);
            machine.TryTransition(GameState.Delivery); // rejected

            CollectionAssert.AreEqual(new[] { "Boot>ShopIdle" }, seen);
        }

        [Test]
        public void RequestingATransitionInsideAHandlerThrowsAndTheMachineRecovers()
        {
            var machine = new GameStateMachine();
            Action<GameState, GameState> badHandler = (from, to) => machine.TryTransition(GameState.CustomerArrived);
            machine.OnStateChanged += badHandler;

            Assert.Throws<InvalidOperationException>(() => machine.TryTransition(GameState.ShopIdle));
            Assert.AreEqual(GameState.ShopIdle, machine.Current);

            machine.OnStateChanged -= badHandler;
            Assert.IsTrue(machine.TryTransition(GameState.CustomerArrived));
        }
    }
}
