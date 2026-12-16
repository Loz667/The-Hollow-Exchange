using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Data;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>
    /// Phase 11: a RunSession plays whole runs through its steps, refuses steps out of order, replays a seed
    /// identically, records the run in the profile and stops listening once disposed.
    /// </summary>
    public sealed class RunSessionTests : WorldTestBase
    {
        GameStateMachine machine;
        MemorySaveStore store;
        ProfileService profiles;

        [SetUp]
        public void BuildServices()
        {
            Run.SetNumbers(patronCount: 3, boonChoicesPerPick: 2);
            machine = new GameStateMachine();
            Assert.IsTrue(machine.TryTransition(GameState.MetaHub));
            store = new MemorySaveStore();
            profiles = new ProfileService(store);
        }

        RunSession NewSession(int seed)
        {
            return new RunSession(Run, new UnlockService(Run, profiles).BuildRunStart(), seed, machine, profiles);
        }

        static void Ok(StepResult result)
        {
            Assert.IsTrue(result.Success, result.Message);
        }

        /// <summary>Plays one night the same way every time: reveal all, craft Reinforced Gear (or the given recipe),
        /// take the first boon.</summary>
        RavenReport PlayNight(RunSession session, RecipeDefinition recipe = null)
        {
            recipe = recipe ?? Reinforced;
            Ok(session.BeginInvestigation());
            foreach (var item in session.Encounter.Evidence)
                if (!session.Ledger.HasEvidence(item.Evidence)) Ok(session.RevealEvidence(item.Evidence));
            if (recipe != Reinforced)
                foreach (var sign in session.Ledger.GetSigns())
                    if (sign.Value.Count >= 2) session.Ledger.ProposeInsight(sign.Value);
            Ok(session.GoToCrafting());
            foreach (var amount in recipe.RequiredIngredients) session.Inventory.Add(amount.Ingredient, amount.Count);

            var craft = session.Craft(recipe);
            Assert.IsTrue(craft.Success, craft.Message);
            var sent = session.Send();
            Assert.IsTrue(sent.Success, sent.Message);
            Assert.AreEqual(GameState.RavenReport, session.CurrentState);

            Ok(session.GoToBoonPick());
            if (session.Boons.HasOpenOffer) Assert.IsTrue(session.Boons.Pick(session.Boons.CurrentOffer[0]).Success);
            Ok(session.EndNight());
            return sent.Report;
        }

        List<string> PlayWholeRun(RunSession session)
        {
            var log = new List<string>();
            Ok(session.Begin());
            for (int night = 0; night < 10; night++)
            {
                var report = PlayNight(session);
                log.Add(report.Outcome + "/" + report.GoldEarned + "/" + report.FinalResolve + "/" + session.Economy.Gold);
                if (session.IsRunOver) break;
                Ok(session.NextNight());
            }
            Assert.IsTrue(session.IsRunOver, "The run ends within the patron count.");
            Ok(session.FinishRun());
            return log;
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var options = new UnlockService(Run, profiles).BuildRunStart();
            Assert.Throws<ArgumentNullException>(() => new RunSession(null, options, 1, machine, profiles));
            Assert.Throws<ArgumentNullException>(() => new RunSession(Run, null, 1, machine, profiles));
            Assert.Throws<ArgumentNullException>(() => new RunSession(Run, options, 1, null, profiles));
            Assert.Throws<ArgumentNullException>(() => new RunSession(Run, options, 1, machine, null));
        }

        [Test]
        public void Begin_StartsTheFirstNightWithAPatronAndStock()
        {
            var session = NewSession(7);

            Ok(session.Begin());

            Assert.AreEqual(GameState.NightStart, session.CurrentState);
            Assert.IsNotNull(session.Encounter);
            Assert.AreEqual(0, session.Encounter.Patron.NightIndex);
            Assert.IsNotEmpty(session.Supplier.Offers);
            Assert.AreEqual(Run.StartingGold, session.Economy.Gold);
        }

        [Test]
        public void WholeRun_EndsRecordsTheProfileAndReturnsToTheHub()
        {
            var session = NewSession(11);

            PlayWholeRun(session);

            Assert.AreEqual(GameState.RunEnd, session.CurrentState);
            Assert.IsNotNull(session.NightEnd.Summary);
            Assert.AreEqual(1, profiles.Profile.RunsPlayed);
            Assert.AreEqual(session.NightEnd.Summary.RenownEarned, profiles.Profile.Renown);
            Assert.AreEqual(1, store.Writes, "Saved once, at run end.");
            Ok(session.ReturnToHub());
            Assert.AreEqual(GameState.MetaHub, machine.Current);
        }

        [Test]
        public void SameSeed_SameChoices_GiveTheSameRun()
        {
            var first = NewSession(2024);
            var firstLog = PlayWholeRun(first);
            Ok(first.ReturnToHub());
            first.Dispose();

            var second = NewSession(2024);
            var secondLog = PlayWholeRun(second);

            CollectionAssert.AreEqual(firstLog, secondLog);
            Assert.AreEqual(first.NightEnd.Summary.Outcome, second.NightEnd.Summary.Outcome);
        }

        [Test]
        public void DisposedSession_NoLongerReactsToTheStateMachine()
        {
            var old = NewSession(5);
            PlayWholeRun(old);
            Ok(old.ReturnToHub());
            var oldEncounter = old.Encounter;
            old.Dispose();
            int restocks = 0, offers = 0, nightEnds = 0;
            old.Supplier.OnRestocked += () => restocks++;
            old.Boons.OnBoonsOffered += _ => offers++;
            old.NightEnd.OnNightEnded += _ => nightEnds++;

            var next = NewSession(6);
            Ok(next.Begin());
            PlayNight(next);

            Assert.AreSame(oldEncounter, old.Encounter, "The old run drew no new patron.");
            Assert.AreEqual(0, restocks, "The old supplier did not restock.");
            Assert.AreEqual(0, offers, "The old boon service made no offer.");
            Assert.AreEqual(0, nightEnds, "The old night end did not run.");
            Assert.AreEqual(1, profiles.Profile.RunsPlayed);
            Assert.AreEqual(GameState.NightEnd, next.CurrentState);
        }

        [Test]
        public void Steps_OutOfOrder_AreRefusedAndChangeNothing()
        {
            var session = NewSession(3);

            Assert.IsFalse(session.BeginInvestigation().Success);
            Assert.IsFalse(session.EndNight().Success);
            Assert.IsFalse(session.FinishRun().Success);
            Assert.IsFalse(session.Craft(Reinforced).Success);
            Assert.IsFalse(session.Send().Success);
            Assert.IsFalse(session.RevealEvidence(Pitting).Success);
            Assert.AreEqual(GameState.MetaHub, session.CurrentState);

            Ok(session.Begin());
            Assert.IsFalse(session.Begin().Success);
            Assert.IsFalse(session.GoToCrafting().Success);
            Assert.AreEqual(GameState.NightStart, session.CurrentState);
        }

        [Test]
        public void Crafting_IngredientRecipes_DoNotUseTheNightsGearCraft()
        {
            var makeExtract = MakeRecipe("make_extract", ChemicalDamage, new[] { Amt(Leather, 1) }, makes: Extract);
            RunRecipes.Add(makeExtract);
            ApplyRosters();
            var session = NewSession(9);
            Ok(session.Begin());
            Ok(session.BeginInvestigation());
            session.Ledger.CollectEvidence(Pitting);
            session.Ledger.CollectEvidence(StrapDecay);
            Assert.IsTrue(session.Ledger.ProposeInsight(new[] { Pitting, StrapDecay }).IsUnlocked);

            Assert.IsFalse(session.Craft(makeExtract).Success, "Only at the bench.");
            Ok(session.GoToCrafting());
            session.Inventory.Add(Iron, 1);
            session.Inventory.Add(Leather, 3);

            var made = session.Craft(makeExtract);
            Assert.IsTrue(made.MadeIngredient, made.Message);
            Assert.IsNull(session.CraftedItem, "Making an ingredient is not tonight's gear.");

            Assert.IsTrue(session.Craft(Neutralised).Success);
            Assert.IsTrue(session.Craft(makeExtract).MadeIngredient, "Ingredients can still be made after the gear.");
            Assert.AreSame(Neutralised, session.CraftedItem.Recipe);
        }

        [Test]
        public void Crafting_OneItemPerNight_AndSendNeedsIt()
        {
            var session = NewSession(9);
            Ok(session.Begin());
            Ok(session.BeginInvestigation());
            Ok(session.GoToCrafting());

            var noItem = session.Send();
            Assert.AreEqual(SendFailure.NoItem, noItem.Failure);
            Assert.AreEqual(GameState.Crafting, session.CurrentState);

            session.Inventory.Add(Iron, 2);
            session.Inventory.Add(Leather, 2);
            Assert.IsTrue(session.Craft(Reinforced).Success);
            Assert.IsFalse(session.Craft(Reinforced).Success, "One item per night.");
            Assert.IsNotNull(session.CraftedItem);

            Ok(session.BackToInvestigating());
            Ok(session.GoToCrafting());
            Assert.IsTrue(session.Send().Success);
            Assert.IsNull(session.CraftedItem);
        }

        [Test]
        public void RevealEvidence_OnlyTonightsAndOnlyOnce()
        {
            var session = NewSession(4);
            Ok(session.Begin());
            Ok(session.BeginInvestigation());
            var first = session.Encounter.Evidence[0].Evidence;

            Ok(session.RevealEvidence(first));
            Assert.IsFalse(session.RevealEvidence(first).Success);
            Assert.IsFalse(session.RevealEvidence(PaleClue).Success, "Not part of tonight's encounter.");
            Assert.IsTrue(session.Ledger.HasEvidence(first));
        }

        [Test]
        public void NextNight_RefusedOnceTheRunIsOver_FinishRunRefusedBefore()
        {
            Run.SetNumbers(patronCount: 1, boonChoicesPerPick: 2);
            var session = NewSession(8);
            Ok(session.Begin());
            var report = PlayNight(session, Neutralised);

            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsTrue(session.IsRunOver);
            Assert.IsFalse(session.NextNight().Success);
            Ok(session.FinishRun());
        }

        [Test]
        public void PatronWhoTurnedBack_KeepsTheRunGoing_AndReturnsWithTheSameProblem()
        {
            Run.SetNumbers(patronCount: 1, boonChoicesPerPick: 2);
            var session = NewSession(8);
            Ok(session.Begin());
            var first = session.Encounter;

            var report = PlayNight(session);

            Assert.AreEqual(PatronOutcome.Retreated, report.Outcome);
            Assert.IsFalse(session.IsRunOver, "The only patron is still waiting to finish.");
            Ok(session.NextNight());
            Assert.AreSame(first.Patron, session.Encounter.Patron);
            Assert.IsTrue(session.Encounter.IsReturn);

            var second = PlayNight(session, Neutralised);
            Assert.AreEqual(1, second.RoomsClearedBefore);
            Assert.AreEqual(PatronOutcome.Survived, second.Outcome);
            Assert.IsTrue(session.IsRunOver);
        }

        [Test]
        public void Dispose_TwiceIsSafe_AndStepsAreRefusedAfterwards()
        {
            var session = NewSession(1);
            session.Dispose();

            Assert.DoesNotThrow(() => session.Dispose());
            Assert.IsFalse(session.Begin().Success);
            Assert.AreEqual(GameState.MetaHub, machine.Current);
        }

        [Test]
        public void UnlocksApply_ToTheNextSession()
        {
            profiles.RecordRun(ProfileServiceTests.Summary(RunOutcome.Victory, 5, 1));
            Assert.IsTrue(new UnlockService(Run, profiles).Buy(Veteran).Success);

            var session = NewSession(12);

            Assert.AreEqual(Run.StartingGold + 20, session.Economy.Gold);
        }
    }
}
