using System;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>Phase 13: which stations are enabled in which game state.</summary>
    public sealed class StationAvailabilityTests
    {
        [TestCase(StationKind.Counter, new[] { GameState.NightStart, GameState.Investigating, GameState.Crafting })]
        [TestCase(StationKind.SupplierShelf, new[] { GameState.Investigating, GameState.Crafting })]
        [TestCase(StationKind.CraftingBench, new[] { GameState.Investigating, GameState.Crafting })]
        [TestCase(StationKind.Door, new[] { GameState.Crafting })]
        [TestCase(StationKind.RavenWindow, new[] { GameState.RavenReport, GameState.BoonPick })]
        [TestCase(StationKind.LedgerDesk, new[] { GameState.MetaHub, GameState.NightEnd, GameState.RunEnd })]
        public void Station_IsAvailableExactlyInItsStates(StationKind station, GameState[] states)
        {
            foreach (GameState state in Enum.GetValues(typeof(GameState)))
                Assert.AreEqual(states.Contains(state), StationAvailability.IsAvailable(station, state), station + " in " + state);
            CollectionAssert.AreEqual(states, StationAvailability.StatesFor(station));
        }

        [Test]
        public void EveryStateExceptBoot_HasAtLeastOneStation()
        {
            foreach (GameState state in Enum.GetValues(typeof(GameState)))
            {
                if (state == GameState.Boot) continue;
                bool any = Enum.GetValues(typeof(StationKind)).Cast<StationKind>().Any(s => StationAvailability.IsAvailable(s, state));
                Assert.IsTrue(any, "Nothing to use in " + state + ".");
            }
        }

        [Test]
        public void TheNotebook_IsNotAStation()
        {
            foreach (StationKind station in Enum.GetValues(typeof(StationKind)))
                StringAssert.DoesNotContain("Notebook", station.ToString());
        }

        [Test]
        public void Boot_HasNoStation()
        {
            foreach (StationKind station in Enum.GetValues(typeof(StationKind)))
                Assert.IsFalse(StationAvailability.IsAvailable(station, GameState.Boot));
        }

        [Test]
        public void UnknownStation_IsNeverAvailable()
        {
            Assert.IsEmpty(StationAvailability.StatesFor((StationKind)99));
            Assert.IsFalse(StationAvailability.IsAvailable((StationKind)99, GameState.Crafting));
        }
    }
}
