using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 8: sending a patron applies the Raven Report (gold, history, clues, fate, event).</summary>
    public sealed class DescentServiceTests : WorldTestBase
    {
        // The world's generic pool is [Rockfall], so both generic draws are NextInt(0, 1); variance draws are 0.
        static readonly int[] DescentDraws = { 0, 0, 0, 0, 0, 0 };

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

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new DescentService(null, economy, ledger));
            Assert.Throws<ArgumentNullException>(() => new DescentService(state, null, ledger));
            Assert.Throws<ArgumentNullException>(() => new DescentService(state, economy, null));
        }

        [Test]
        public void Send_AppliesTheReport()
        {
            var encounter = NewEncounter();
            var reports = new List<RavenReport>();
            service.OnRavenReportReady += reports.Add;
            int goldBefore = economy.Gold;

            var result = service.Send(encounter, reinforced);

            // Rockfall 60 vs 35 pass, Acid Seep 10 vs 55 fail (not diagnosed), Rockfall pass, Corroded Depths 10 vs 60 fail.
            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(PatronOutcome.Survived, result.Report.Outcome);
            Assert.AreEqual(goldBefore + 30, economy.Gold);
            Assert.AreEqual(1, state.History.Count);
            Assert.AreEqual(PatronOutcome.Survived, state.History[0].Outcome);
            Assert.AreEqual(30, state.History[0].GoldEarned);
            Assert.AreSame(Corrosive, state.History[0].Cause);
            Assert.IsTrue(ledger.HasEvidence(PaleClue));
            Assert.AreEqual(PatronOutcome.Survived, encounter.Patron.Fate);
            CollectionAssert.AreEqual(new[] { result.Report }, reports);
            Assert.AreSame(result.Report, service.LastReport);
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
        public void Send_Death_IsRecordedAndPaysNothing()
        {
            var dudRecipe = MakeRecipe("dud_gear", null, new[] { Amt(MakeIngredient("dud", 1), 1) });
            var dud = CraftedItem.Create(dudRecipe, dudRecipe.RequiredIngredients);
            int goldBefore = economy.Gold;
            var encounter = NewEncounter();

            var result = service.Send(encounter, dud);

            Assert.AreEqual(PatronOutcome.Died, result.Report.Outcome);
            Assert.AreEqual(1, state.Deaths);
            Assert.AreEqual(goldBefore, economy.Gold);
            Assert.IsEmpty(economy.Log);
            Assert.AreEqual(PatronOutcome.Died, encounter.Patron.Fate);
            Assert.IsTrue(ledger.HasEvidence(PaleClue));
        }

        [Test]
        public void Send_PatronIndex_ComesFromTheNight()
        {
            var report = service.Send(NewEncounter(night: 2), reinforced).Report;

            Assert.AreEqual(2, report.PatronIndex);
            Assert.AreEqual(35 + 16, report.Rooms[0].Threshold);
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
        public void Send_SamePatronTwice_IsRefused()
        {
            var encounter = NewEncounter();
            service.Send(encounter, reinforced);
            var another = CraftedItem.Create(Reinforced, Reinforced.RequiredIngredients);

            var result = service.Send(encounter, another);

            Assert.AreEqual(SendFailure.AlreadySent, result.Failure);
            Assert.IsNull(result.Report);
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
            Assert.AreEqual(1, state.History.Count);
        }
    }
}
