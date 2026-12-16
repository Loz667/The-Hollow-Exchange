using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Sending a patron applies the Raven Report (gold, history or retreat, clues, fate, progress, event).</summary>
    public sealed class DescentServiceTests : WorldTestBase
    {
        // The world's generic pool is [Rockfall], so both generic draws are NextInt(0, 1); variance draws are 0.
        static readonly int[] DescentDraws = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

        RunState state;
        Economy economy;
        KnowledgeLedger ledger;
        DescentService service;
        CraftedItem reinforced;

        [SetUp]
        public void BuildService()
        {
            var streams = new FixedRandomStreams().With(RandomPurpose.DescentVariance, new FixedRandomSource(DescentDraws));
            state = new RunState(Run, 1, streams);
            economy = new Economy(state);
            ledger = new KnowledgeLedger(Run);
            service = new DescentService(state, economy, ledger);
            reinforced = CraftedItem.Create(Reinforced, Reinforced.RequiredIngredients);
        }

        Encounter NewEncounter(int night = 0)
        {
            return EncounterGenerator.Generate(Mara, night, Run.NoiseEvidence, new FixedRandomSource(new[] { 0, 1, 0, 2, 1 }));
        }

        CraftedItem Dud()
        {
            var dudRecipe = MakeRecipe("dud_gear", null, new[] { Amt(MakeIngredient("dud", 1), 1) });
            return CraftedItem.Create(dudRecipe, dudRecipe.RequiredIngredients);
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new DescentService(null, economy, ledger));
            Assert.Throws<ArgumentNullException>(() => new DescentService(state, null, ledger));
            Assert.Throws<ArgumentNullException>(() => new DescentService(state, economy, null));
        }

        [Test]
        public void Send_FailedRoom_PatronRetreats_NothingPaid_ProgressKept()
        {
            var encounter = NewEncounter();
            var reports = new List<RavenReport>();
            service.OnRavenReportReady += reports.Add;
            int goldBefore = economy.Gold;

            var result = service.Send(encounter, reinforced);

            // Rockfall 60 vs 35 pass, Acid Seep 10 vs 55 fail (not diagnosed): turned back.
            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(PatronOutcome.Retreated, result.Report.Outcome);
            Assert.AreEqual(goldBefore, economy.Gold);
            Assert.IsEmpty(state.History, "The patron is not finished yet.");
            Assert.AreEqual(1, state.Retreats);
            Assert.AreEqual(0, state.Deaths);
            Assert.IsTrue(ledger.HasEvidence(PaleClue));
            Assert.AreEqual(PatronOutcome.Retreated, encounter.Patron.Fate);
            Assert.IsTrue(encounter.Patron.IsWaitingToReturn);
            Assert.AreEqual(state.NightIndex, encounter.Patron.RetreatedOnNight);
            Assert.AreEqual(1, encounter.Patron.Progress.RoomsCleared);
            CollectionAssert.AreEqual(new[] { result.Report }, reports);
            Assert.AreSame(result.Report, service.LastReport);
        }

        [Test]
        public void Send_ReturnVisit_WithTheRightGear_FinishesThePatron()
        {
            var first = NewEncounter();
            service.Send(first, reinforced);
            var neutralised = CraftedItem.Create(Neutralised, Neutralised.RequiredIngredients);
            int goldBefore = economy.Gold;

            var result = service.Send(first.ForReturnVisit(2), neutralised);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(PatronOutcome.Survived, result.Report.Outcome);
            Assert.AreEqual(1, result.Report.RoomsClearedBefore);
            Assert.AreEqual(goldBefore + 30, economy.Gold);
            Assert.AreEqual(1, state.History.Count);
            Assert.AreEqual(PatronOutcome.Survived, state.History[0].Outcome);
            Assert.AreSame(Corrosive, state.History[0].Cause);
            Assert.IsTrue(first.Patron.IsFinished);
        }

        [Test]
        public void Send_UsesTheLedgerForTheDiagnosis()
        {
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });

            var report = service.Send(NewEncounter(), reinforced).Report;

            Assert.IsTrue(report.CauseDiagnosed);
            Assert.AreEqual(20, report.Rooms[1].Value, "Chemical resistance 10 + 10 bonus");
        }

        [Test]
        public void Send_LastResolveLost_IsADeathAndPaysNothing()
        {
            int goldBefore = economy.Gold;
            var encounter = NewEncounter();

            service.Send(encounter, Dud());
            service.Send(encounter.ForReturnVisit(2), Dud());
            var result = service.Send(encounter.ForReturnVisit(3), Dud());

            Assert.AreEqual(PatronOutcome.Died, result.Report.Outcome);
            Assert.AreEqual(1, state.Deaths);
            Assert.AreEqual(2, state.Retreats);
            Assert.AreEqual(goldBefore, economy.Gold);
            Assert.IsEmpty(economy.Log);
            Assert.AreEqual(PatronOutcome.Died, encounter.Patron.Fate);
            Assert.IsTrue(encounter.Patron.IsFinished);
        }

        [Test]
        public void Send_Depth_ComesFromThePatronsFinished()
        {
            var report = service.Send(NewEncounter(night: 2), reinforced).Report;

            Assert.AreEqual(0, report.PatronIndex, "Nobody has finished yet, whatever the night.");
            Assert.AreEqual(35, report.Rooms[0].Threshold);
        }

        [Test]
        public void Send_Refusals_ChangeNothing()
        {
            int raised = 0;
            service.OnRavenReportReady += r => raised++;

            Assert.AreEqual(SendFailure.NoEncounter, service.Send(null, reinforced).Failure);
            Assert.AreEqual(SendFailure.NoItem, service.Send(NewEncounter(), null).Failure);

            Assert.AreEqual(0, raised);
            Assert.IsEmpty(state.History);
            Assert.IsNull(service.LastReport);
        }

        [Test]
        public void Send_SameVisitTwice_IsRefused()
        {
            var encounter = NewEncounter();
            service.Send(encounter, reinforced);
            var another = CraftedItem.Create(Reinforced, Reinforced.RequiredIngredients);

            var result = service.Send(encounter, another);

            Assert.AreEqual(SendFailure.AlreadySent, result.Failure);
            Assert.IsNull(result.Report);
            Assert.AreEqual(1, state.Retreats);
        }

        [Test]
        public void Send_FinishedPatron_IsRefused()
        {
            var encounter = NewEncounter();
            var neutralised = CraftedItem.Create(Neutralised, Neutralised.RequiredIngredients);
            Assert.AreEqual(PatronOutcome.Triumph, service.Send(encounter, neutralised).Report.Outcome);

            var result = service.Send(encounter.ForReturnVisit(2), reinforced);

            Assert.AreEqual(SendFailure.AlreadySent, result.Failure);
            Assert.AreEqual(1, state.History.Count);
        }

        [Test]
        public void Send_SameItemTwice_IsRefused()
        {
            service.Send(NewEncounter(0), reinforced);
            var nextPatron = NewEncounter(1);

            var result = service.Send(nextPatron, reinforced);

            Assert.AreEqual(SendFailure.ItemAlreadyUsed, result.Failure);
            Assert.IsNull(nextPatron.Patron.Fate);
        }
    }
}
