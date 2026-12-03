using System;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class GameSessionTests
    {
        static GameSession NewSession(int totalNights = 1)
        {
            return new GameSession(totalNights, TestServices.Create());
        }

        static void Advance(GameSession session, params GameState[] states)
        {
            foreach (var state in states)
                Assert.IsTrue(session.StateMachine.TryTransition(state), "Could not enter " + state);
        }

        static void WalkToNightSummary(GameSession session)
        {
            Advance(session, GameState.ShopIdle, GameState.CustomerArrived, GameState.Investigating,
                GameState.Crafting, GameState.Delivery, GameState.RavenReport, GameState.NightSummary);
        }

        [Test]
        public void NightStartsAtOne()
        {
            Assert.AreEqual(1, NewSession().NightNumber);
        }

        [Test]
        public void NightAdvancesWhenNightSummaryReturnsToShopIdle()
        {
            var session = NewSession(3);
            int lastNightEvent = 0;
            session.OnNightChanged += n => lastNightEvent = n;

            WalkToNightSummary(session);
            Assert.AreEqual(1, session.NightNumber);

            Advance(session, GameState.ShopIdle);
            Assert.AreEqual(2, session.NightNumber);
            Assert.AreEqual(2, lastNightEvent);
        }

        [Test]
        public void NightDoesNotAdvanceOnOtherTransitions()
        {
            var session = NewSession(3);
            WalkToNightSummary(session);
            Assert.AreEqual(1, session.NightNumber);
        }

        [Test]
        public void CommissionIsClearedWhenReturningToShopIdle()
        {
            var session = NewSession();
            var commission = ScriptableObject.CreateInstance<CommissionDefinition>();
            try
            {
                int changes = 0;
                session.OnCommissionChanged += c => changes++;

                Advance(session, GameState.ShopIdle);
                session.SetCurrentCommission(commission);
                Assert.AreSame(commission, session.CurrentCommission);

                Advance(session, GameState.CustomerArrived, GameState.Investigating, GameState.Crafting,
                    GameState.Delivery, GameState.RavenReport, GameState.NightSummary, GameState.ShopIdle);

                Assert.IsNull(session.CurrentCommission);
                Assert.AreEqual(2, changes); // set, then cleared
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(commission);
            }
        }

        [Test]
        public void IsFinalNightFollowsTotalNights()
        {
            Assert.IsTrue(NewSession(1).IsFinalNight);
            Assert.IsFalse(NewSession(3).IsFinalNight);
        }

        [Test]
        public void ZeroNightsIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NewSession(0));
        }

        [Test]
        public void ExposesTheServicesItWasGiven()
        {
            var inventory = new Inventory();
            var economy = new Economy(80);
            var supplier = new Supplier(economy, inventory, null);
            var knowledge = new KnowledgeLedger(null, null);
            var crafting = new CraftingService(inventory, knowledge, null);
            var reputation = new Reputation();
            var ravenReports = new RavenReportService(economy, reputation, knowledge);
            var services = new GameServices(inventory, economy, supplier, knowledge, crafting, reputation, ravenReports);

            var session = new GameSession(1, services);

            Assert.AreSame(inventory, session.Inventory);
            Assert.AreSame(economy, session.Economy);
            Assert.AreSame(supplier, session.Supplier);
            Assert.AreSame(knowledge, session.Knowledge);
            Assert.AreSame(crafting, session.Crafting);
            Assert.AreSame(reputation, session.Reputation);
            Assert.AreSame(ravenReports, session.RavenReports);
        }

        [Test]
        public void MissingServicesAreRejected()
        {
            var inventory = new Inventory();
            var economy = new Economy();
            var supplier = new Supplier(economy, inventory, null);
            var knowledge = new KnowledgeLedger(null, null);
            var crafting = new CraftingService(inventory, knowledge, null);
            var reputation = new Reputation();
            var ravenReports = new RavenReportService(economy, reputation, knowledge);

            Assert.Throws<ArgumentNullException>(() => new GameSession(1, null));
            Assert.Throws<ArgumentNullException>(() => new GameServices(null, economy, supplier, knowledge, crafting, reputation, ravenReports));
            Assert.Throws<ArgumentNullException>(() => new GameServices(inventory, null, supplier, knowledge, crafting, reputation, ravenReports));
            Assert.Throws<ArgumentNullException>(() => new GameServices(inventory, economy, null, knowledge, crafting, reputation, ravenReports));
            Assert.Throws<ArgumentNullException>(() => new GameServices(inventory, economy, supplier, null, crafting, reputation, ravenReports));
            Assert.Throws<ArgumentNullException>(() => new GameServices(inventory, economy, supplier, knowledge, null, reputation, ravenReports));
            Assert.Throws<ArgumentNullException>(() => new GameServices(inventory, economy, supplier, knowledge, crafting, null, ravenReports));
            Assert.Throws<ArgumentNullException>(() => new GameServices(inventory, economy, supplier, knowledge, crafting, reputation, null));
        }

        [Test]
        public void KnowledgeSurvivesAFullNight()
        {
            var session = NewSession(2);
            var evidence = ScriptableObject.CreateInstance<EvidenceDefinition>();
            try
            {
                evidence.Setup("corrosion", "Corrosion", "Pitting on the shield.");
                session.Knowledge.CollectEvidence(evidence);

                WalkToNightSummary(session);
                Advance(session, GameState.ShopIdle);

                Assert.AreEqual(2, session.NightNumber);
                Assert.IsTrue(session.Knowledge.HasEvidence(evidence));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(evidence);
            }
        }
    }
}
