using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class CommissionServiceTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral;
        EvidenceDefinition corrosion, strap, blue, lowerHollowClue, mineralSample;
        InsightDefinition chemical, reactive;
        RecipeDefinition reinforced, neutralising, reactiveShield;
        CommissionDefinition mara;
        RecipeDefinition[] recipes;
        GameSession session;
        CommissionService commissions;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, 40, 0);
            leather = MakeIngredient("leather", 5, 20, 10);
            extract = MakeIngredient("neutralising_extract", 15, 10, 70);
            mineral = MakeIngredient("blue_mineral", 25, 20, 30);

            corrosion = MakeEvidence("corrosion");
            strap = MakeEvidence("strap_decay");
            blue = MakeEvidence("blue_residue", true);
            lowerHollowClue = MakeEvidence("lower_hollow_clue");
            mineralSample = MakeEvidence("blue_mineral_sample");

            reactive = MakeInsight("reactive_mineral_source", new EvidenceDefinition[0]);
            chemical = MakeInsight("chemical_damage", new[] { corrosion, strap }, new[] { blue }, reactive);

            reinforced = MakeRecipeWith("reinforced_shield", null, Amt(iron, 1), Amt(leather, 1));
            neutralising = MakeRecipeWith("neutralising_shield", chemical, Amt(iron, 1), Amt(extract, 1));
            reactiveShield = MakeRecipeWith("reactive_shield", reactive, Amt(iron, 1), Amt(mineral, 1), Amt(extract, 1));
            recipes = new[] { reinforced, neutralising, reactiveShield };

            mara = ScriptableObject.CreateInstance<CommissionDefinition>();
            mara.Setup("corroded_shield", "The Corroded Shield", "Mara", "Her shield is corroding.",
                MaraWeights(), MaraTiers(), 60, 2, null, new[] { corrosion, strap, blue });
            Created.Add(mara);

            NewWorld(1, mara);
        }

        // ---------- world building ----------

        static IngredientAmount Amt(IngredientDefinition ingredient, int count)
        {
            return new IngredientAmount(ingredient, count);
        }

        static StatWeight[] MaraWeights()
        {
            return new[] { new StatWeight(StatType.Durability, 0.4f), new StatWeight(StatType.ChemicalResistance, 0.6f) };
        }

        OutcomeTier[] MaraTiers()
        {
            return new[]
            {
                new OutcomeTier("Partial Failure", 0, "Shield corroded again; Mara retreated.", -1, 0, new[] { lowerHollowClue }),
                new OutcomeTier("Success", 40, "The coating worked.", 1, 0, null),
                new OutcomeTier("Strong Success", 80, "The shield reacted to the mineral.", 2, 20, new[] { mineralSample })
            };
        }

        void NewWorld(int nights, params CommissionDefinition[] roster)
        {
            var inventory = new Inventory(new[] { Amt(iron, 1), Amt(leather, 1) });
            var economy = new Economy(80);
            var supplier = new Supplier(economy, inventory, new[] { iron, leather, extract, mineral });
            var knowledge = new KnowledgeLedger(new[] { chemical, reactive }, recipes);
            var crafting = new CraftingService(inventory, knowledge, recipes);
            var reputation = new Reputation();
            var ravenReports = new RavenReportService(economy, reputation, knowledge);
            var services = new GameServices(inventory, economy, supplier, knowledge, crafting, reputation, ravenReports);

            session = new GameSession(nights, services);
            session.StateMachine.TryTransition(GameState.ShopIdle);
            commissions = new CommissionService(session, roster);
        }

        GameState State => session.StateMachine.Current;

        void ToCrafting()
        {
            Assert.IsTrue(commissions.CallNextCustomer().Success);
            Assert.IsTrue(commissions.Accept().Success);
            Assert.IsTrue(commissions.BeginCrafting().Success);
        }

        void FinishWithReinforcedShield()
        {
            session.Inventory.Add(iron, 1);
            session.Inventory.Add(leather, 1);
            ToCrafting();
            Assert.IsTrue(session.Crafting.Craft(reinforced).Success);
            Assert.IsTrue(commissions.Deliver().Success);
            Assert.IsTrue(commissions.ReceiveRavenReport().Success);
            Assert.IsTrue(commissions.Complete().Success);
        }

        // ---------- the whole loop ----------

        [Test]
        public void FullLoopWithTheReactiveShieldEndsInAStrongSuccess()
        {
            Assert.IsTrue(commissions.CallNextCustomer().Success);
            Assert.AreEqual(GameState.CustomerArrived, State);
            Assert.AreSame(mara, session.CurrentCommission);

            Assert.IsTrue(commissions.Accept().Success);
            Assert.AreEqual(GameState.Investigating, State);

            session.Knowledge.CollectEvidence(corrosion);
            session.Knowledge.CollectEvidence(strap);
            Assert.AreEqual(InsightOutcome.Unlocked, session.Knowledge.LinkEvidence(corrosion, strap).Outcome);
            session.Knowledge.CollectEvidence(blue);
            Assert.IsTrue(session.Knowledge.HasInsight(reactive));

            Assert.IsTrue(session.Supplier.Buy(extract, 1).Success);
            Assert.IsTrue(session.Supplier.Buy(mineral, 1).Success);
            Assert.AreEqual(40, session.Economy.Gold);

            Assert.IsTrue(commissions.BeginCrafting().Success);
            var craft = session.Crafting.Craft(reactiveShield);
            Assert.IsTrue(craft.Success);
            Assert.AreSame(craft.Item, commissions.CurrentItem);

            Assert.IsTrue(commissions.Deliver().Success);
            Assert.AreEqual(GameState.Delivery, State);

            var received = commissions.ReceiveRavenReport();
            Assert.IsTrue(received.Success);
            Assert.AreEqual(GameState.RavenReport, State);
            Assert.AreEqual("Strong Success", received.Report.TierName);
            Assert.AreSame(received.Report, commissions.LastReport);
            Assert.AreEqual(120, session.Economy.Gold); // 40 left + 60 base + 20 bonus
            Assert.AreEqual(2, session.Reputation.Value);

            Assert.IsTrue(commissions.Complete().Success);
            Assert.AreEqual(GameState.NightSummary, State);
            CollectionAssert.AreEqual(new[] { mara }, commissions.Completed);
            Assert.IsNull(commissions.CurrentItem);
            Assert.IsTrue(commissions.IsRunComplete);
        }

        [Test]
        public void FullLoopWithoutInvestigatingIsAPartialFailureThatGrantsTheClue()
        {
            ToCrafting();
            Assert.IsTrue(session.Crafting.Craft(reinforced).Success); // starting stock covers it
            Assert.IsTrue(commissions.Deliver().Success);

            var report = commissions.ReceiveRavenReport().Report;

            Assert.AreEqual("Partial Failure", report.TierName);
            Assert.AreEqual(140, session.Economy.Gold);
            Assert.AreEqual(-1, session.Reputation.Value);
            Assert.IsTrue(session.Knowledge.HasEvidence(lowerHollowClue));
        }

        // ---------- refusals ----------

        [Test]
        public void StepsInTheWrongStateAreRefusedAndTheStateDoesNotChange()
        {
            var fromShopIdle = new Func<FlowResult>[]
            {
                commissions.Accept, commissions.BeginCrafting, commissions.ReturnToInvestigation,
                commissions.Deliver, commissions.ReceiveRavenReport, commissions.Complete, commissions.StartNextNight
            };
            foreach (var step in fromShopIdle)
            {
                var result = step();
                Assert.AreEqual(FlowFailure.WrongState, result.Reason);
                Assert.IsNotEmpty(result.Message);
            }
            Assert.AreEqual(GameState.ShopIdle, State);

            commissions.CallNextCustomer();
            commissions.Accept();
            Assert.AreEqual(FlowFailure.WrongState, commissions.CallNextCustomer().Reason);
            Assert.AreEqual(FlowFailure.WrongState, commissions.Accept().Reason);
            Assert.AreEqual(GameState.Investigating, State);
        }

        [Test]
        public void CannotDeliverWithoutACraftedItem()
        {
            ToCrafting();

            var result = commissions.Deliver();

            Assert.AreEqual(FlowFailure.NoItem, result.Reason);
            Assert.AreEqual(GameState.Crafting, State);
        }

        [Test]
        public void ReportFailureKeepsTheStateAtDeliveryAndChangesNothing()
        {
            var highBar = MakeCommission("high_bar", MaraWeights(),
                new[] { new OutcomeTier("Success", 50, "It worked.", 1, 0, null) });
            NewWorld(1, highBar);
            ToCrafting();
            session.Crafting.Craft(reinforced); // scores 30, below the only tier
            commissions.Deliver();

            var result = commissions.ReceiveRavenReport();

            Assert.AreEqual(FlowFailure.ReportFailed, result.Reason);
            Assert.AreEqual(GameState.Delivery, State);
            Assert.AreEqual(80, session.Economy.Gold);
            Assert.IsNull(commissions.LastReport);
        }

        // ---------- queries ----------

        [Test]
        public void CanQueriesFollowTheState()
        {
            Assert.IsTrue(commissions.CanCallNextCustomer);
            Assert.IsFalse(commissions.CanAccept);

            commissions.CallNextCustomer();
            Assert.IsFalse(commissions.CanCallNextCustomer);
            Assert.IsTrue(commissions.CanAccept);

            commissions.Accept();
            Assert.IsTrue(commissions.CanBeginCrafting);

            commissions.BeginCrafting();
            Assert.IsTrue(commissions.CanReturnToInvestigation);
            Assert.IsFalse(commissions.CanDeliver);

            session.Crafting.Craft(reinforced);
            Assert.IsTrue(commissions.CanDeliver);

            commissions.Deliver();
            Assert.IsTrue(commissions.CanReceiveRavenReport);

            commissions.ReceiveRavenReport();
            Assert.IsTrue(commissions.CanComplete);

            commissions.Complete();
            Assert.IsFalse(commissions.CanStartNextNight); // one-night run
            Assert.IsTrue(commissions.IsRunComplete);
        }

        [Test]
        public void CanReturnToInvestigationAndGoBackToCrafting()
        {
            ToCrafting();

            Assert.IsTrue(commissions.ReturnToInvestigation().Success);
            Assert.AreEqual(GameState.Investigating, State);
            Assert.IsTrue(commissions.BeginCrafting().Success);
        }

        // ---------- item and report tracking ----------

        [Test]
        public void TheLatestCraftedItemIsTheOneDelivered()
        {
            ToCrafting();
            session.Inventory.Add(iron, 1);
            session.Inventory.Add(leather, 1);

            var first = session.Crafting.Craft(reinforced);
            var second = session.Crafting.Craft(reinforced);

            Assert.IsTrue(first.Success);
            Assert.IsTrue(second.Success);
            Assert.AreSame(second.Item, commissions.CurrentItem);
            Assert.AreNotSame(first.Item, commissions.CurrentItem);
        }

        [Test]
        public void CraftingWithNoActiveCommissionIsNotTracked()
        {
            Assert.IsTrue(session.Crafting.Craft(reinforced).Success); // still in ShopIdle

            Assert.IsNull(commissions.CurrentItem);
        }

        [Test]
        public void TheCommissionIsSetBeforeCustomerArrivedHandlersRun()
        {
            CommissionDefinition seen = null;
            session.StateMachine.OnStateChanged += (from, to) =>
            {
                if (to == GameState.CustomerArrived) seen = session.CurrentCommission;
            };

            commissions.CallNextCustomer();

            Assert.AreSame(mara, seen);
        }

        [Test]
        public void TheReportIsAvailableWhenTheRavenReportStateIsEntered()
        {
            RavenReport seen = null;
            session.StateMachine.OnStateChanged += (from, to) =>
            {
                if (to == GameState.RavenReport) seen = commissions.LastReport;
            };
            ToCrafting();
            session.Crafting.Craft(reinforced);
            commissions.Deliver();

            commissions.ReceiveRavenReport();

            Assert.IsNotNull(seen);
            Assert.AreEqual("Partial Failure", seen.TierName);
        }

        [Test]
        public void CompletionRaisesAnEventAfterTheStateHasMoved()
        {
            CommissionDefinition completedCommission = null;
            RavenReport completedReport = null;
            GameState stateAtEvent = GameState.Boot;
            commissions.OnCommissionCompleted += (c, r) =>
            {
                completedCommission = c;
                completedReport = r;
                stateAtEvent = State;
            };

            FinishWithReinforcedShield();

            Assert.AreSame(mara, completedCommission);
            Assert.AreSame(commissions.LastReport, completedReport);
            Assert.AreEqual(GameState.NightSummary, stateAtEvent);
        }

        // ---------- nights and the roster ----------

        [Test]
        public void TwoNightRunOffersEachCommissionOnceThenEnds()
        {
            var second = MakeCommission("second", MaraWeights(), MaraTiers());
            NewWorld(2, mara, second);

            Assert.AreSame(mara, commissions.NextCommission);
            FinishWithReinforcedShield();
            Assert.IsFalse(commissions.IsRunComplete);

            Assert.IsTrue(commissions.StartNextNight().Success);
            Assert.AreEqual(GameState.ShopIdle, State);
            Assert.AreEqual(2, session.NightNumber);
            Assert.IsNull(session.CurrentCommission);
            Assert.AreSame(second, commissions.NextCommission);

            FinishWithReinforcedShield();
            Assert.AreSame(second, commissions.Completed[1]);
            Assert.IsNull(commissions.NextCommission);
            Assert.IsTrue(commissions.IsRunComplete);
            Assert.AreEqual(FlowFailure.RunComplete, commissions.StartNextNight().Reason);
        }

        [Test]
        public void NoCustomerIsOfferedWhenEveryCommissionIsDone()
        {
            NewWorld(2, mara);
            FinishWithReinforcedShield();
            commissions.StartNextNight();

            var result = commissions.CallNextCustomer();

            Assert.AreEqual(FlowFailure.NoCommissionAvailable, result.Reason);
            Assert.AreEqual(GameState.ShopIdle, State);
            Assert.IsFalse(commissions.CanCallNextCustomer);
        }

        [Test]
        public void RosterIgnoresNullsAndDuplicates()
        {
            NewWorld(2, mara, null, mara);
            FinishWithReinforcedShield();
            commissions.StartNextNight();

            Assert.IsNull(commissions.NextCommission);
            Assert.AreEqual(1, commissions.Completed.Count);
        }

        [Test]
        public void ConstructorRejectsAMissingSession()
        {
            Assert.Throws<ArgumentNullException>(() => new CommissionService(null, null));
        }
    }
}
