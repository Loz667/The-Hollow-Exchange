using System;
using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 10: rent, the run-end checks in order, Renown, and recording the run in the profile.</summary>
    public sealed class NightEndServiceTests : WorldTestBase
    {
        // World: rent 8, MaxPatronDeaths 2, base Iron ($10), supplier roster [Leather $5, Extract $15].
        // Reinforced Gear (Iron + Leather) is always available; its cheapest possible price is 8 + 4 = 12.

        RunState state;
        Economy economy;
        Inventory inventory;
        KnowledgeLedger ledger;
        MemorySaveStore store;
        ProfileService profiles;
        GameStateMachine machine;
        NightEndService service;

        void Build(int patronCount = 3, int startingGold = 80)
        {
            Run.SetNumbers(patronCount: patronCount, boonChoicesPerPick: 2);
            state = RunState.Create(Run, 42, startingGold);
            economy = new Economy(state);
            inventory = new Inventory(Run.StartingInventory);
            ledger = new KnowledgeLedger(Run);
            store = new MemorySaveStore();
            profiles = new ProfileService(store);
            machine = new GameStateMachine();
            service = new NightEndService(state, economy, inventory, ledger, profiles, machine);
        }

        void Record(PatronOutcome outcome, int renown = 0, bool discovery = false)
        {
            state.RecordPatronResult(new PatronResult(state.PatronsServed, Mara, Corrosive, outcome, 0, renown, discovery));
        }

        void EmptyInventory()
        {
            inventory.Remove(Iron, 1);
            inventory.Remove(Leather, 1);
        }

        static void PlayToNightEnd(GameStateMachine machine)
        {
            foreach (var next in new[] { GameState.MetaHub, GameState.NightStart, GameState.Investigating,
                         GameState.Crafting, GameState.RavenReport, GameState.BoonPick, GameState.NightEnd })
                Assert.IsTrue(machine.TryTransition(next));
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Build();
            Assert.Throws<ArgumentNullException>(() => new NightEndService(null, economy, inventory, ledger, profiles, machine));
            Assert.Throws<ArgumentNullException>(() => new NightEndService(state, null, inventory, ledger, profiles, machine));
            Assert.Throws<ArgumentNullException>(() => new NightEndService(state, economy, null, ledger, profiles, machine));
            Assert.Throws<ArgumentNullException>(() => new NightEndService(state, economy, inventory, null, profiles, machine));
            Assert.Throws<ArgumentNullException>(() => new NightEndService(state, economy, inventory, ledger, null, machine));
            Assert.Throws<ArgumentNullException>(() => new NightEndService(state, economy, inventory, ledger, profiles, null));
        }

        [Test]
        public void EnteringNightEnd_PaysRentAndAdvancesTheNight()
        {
            Build();
            Record(PatronOutcome.Survived, 2);
            var outcomes = new List<RunOutcome>();
            service.OnNightEnded += outcomes.Add;

            PlayToNightEnd(machine);

            Assert.AreEqual(RunOutcome.Ongoing, service.Outcome);
            Assert.IsFalse(service.IsRunOver);
            Assert.AreEqual(72, economy.Gold);
            Assert.AreEqual(8, service.LastRentPaid);
            Assert.AreEqual(1, state.NightIndex);
            Assert.IsNull(service.Summary);
            CollectionAssert.AreEqual(new[] { RunOutcome.Ongoing }, outcomes);
            Assert.AreEqual(0, profiles.Profile.RunsPlayed);
            CollectionAssert.Contains(GameStateMachine.AllowedFrom(machine.Current), GameState.NightStart);
        }

        [Test]
        public void CannotPayRent_IsBankruptcyAndPaysNothing()
        {
            Build(startingGold: 7);
            Record(PatronOutcome.Survived, 2);

            service.EndNight();

            Assert.AreEqual(RunOutcome.Bankruptcy, service.Outcome);
            Assert.AreEqual(7, economy.Gold);
            Assert.AreEqual(0, service.LastRentPaid);
            Assert.AreEqual(0, state.NightIndex, "The night does not advance once the run is over.");
            Assert.AreEqual(2, service.Summary.RenownEarned);
        }

        [Test]
        public void ExactlyTheRent_IsPaid()
        {
            Build(patronCount: 1, startingGold: 8);
            Record(PatronOutcome.Survived, 2);

            service.EndNight();

            Assert.AreEqual(RunOutcome.Victory, service.Outcome);
            Assert.AreEqual(0, economy.Gold);
        }

        [Test]
        public void DeathsReachTheLimit_IsDefeatAndNoRentIsCharged()
        {
            Build();
            Record(PatronOutcome.Survived, 2);
            Record(PatronOutcome.Died);
            Record(PatronOutcome.Died);

            service.EndNight();

            Assert.AreEqual(RunOutcome.DefeatByDeaths, service.Outcome);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(2, service.Summary.RenownEarned, "No Victory bonus on a defeat.");
            Assert.IsFalse(service.Summary.Won);
        }

        [Test]
        public void DeathsCheckedBeforeBankruptcy()
        {
            Build(startingGold: 0);
            Record(PatronOutcome.Died);
            Record(PatronOutcome.Died);

            service.EndNight();

            Assert.AreEqual(RunOutcome.DefeatByDeaths, service.Outcome);
        }

        [Test]
        public void AllPatronsServed_IsVictoryWithTheBonus()
        {
            Build(patronCount: 2);
            Record(PatronOutcome.Triumph, 6, discovery: true);
            Record(PatronOutcome.Died);
            var summaries = new List<RunSummary>();
            service.OnRunEnded += summaries.Add;

            service.EndNight();

            Assert.AreEqual(RunOutcome.Victory, service.Outcome);
            var summary = service.Summary;
            CollectionAssert.AreEqual(new[] { summary }, summaries);
            Assert.IsTrue(summary.Won);
            Assert.AreEqual(6 + 5, summary.RenownEarned);
            Assert.AreEqual(2, summary.PatronsServed);
            Assert.AreEqual(1, summary.PatronsSurvived);
            Assert.AreEqual(1, summary.Triumphs);
            Assert.AreEqual(1, summary.Discoveries);
            Assert.AreEqual(1, summary.Deaths);
            Assert.AreEqual(72, summary.GoldAtEnd);
            Assert.AreEqual(42, summary.Seed);
            Assert.AreEqual(1, summary.NightsPlayed);
        }

        [Test]
        public void BankruptcyCheckedBeforeVictory()
        {
            Build(patronCount: 1, startingGold: 3);
            Record(PatronOutcome.Triumph, 3);

            service.EndNight();

            Assert.AreEqual(RunOutcome.Bankruptcy, service.Outcome);
        }

        [Test]
        public void RunEnd_RecordsTheRunInTheSavedProfile()
        {
            Build(patronCount: 1);
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });
            Record(PatronOutcome.Triumph, 3);

            service.EndNight();

            var profile = profiles.Profile;
            Assert.AreEqual(8, profile.Renown);
            Assert.AreEqual(1, profile.RunsPlayed);
            Assert.AreEqual(1, profile.RunsWon);
            Assert.AreEqual(1, profile.BestPatronsServed);
            CollectionAssert.AreEqual(new[] { "chemical_damage" }, profile.RecognisedInsightIds);
            Assert.AreEqual(1, store.Writes);

            var reloaded = new ProfileService(store);
            Assert.AreEqual(ProfileLoadStatus.Loaded, reloaded.Load());
            Assert.AreEqual(8, reloaded.Profile.Renown);
        }

        [Test]
        public void AfterTheRunEnds_FurtherNightEndsDoNothing()
        {
            Build(patronCount: 1);
            Record(PatronOutcome.Survived, 2);
            service.EndNight();
            int goldAfter = economy.Gold;

            service.EndNight();

            Assert.AreEqual(goldAfter, economy.Gold);
            Assert.AreEqual(1, profiles.Profile.RunsPlayed);
        }

        // ---------- soft-lock ----------

        [Test]
        public void NoIngredientsAndTooLittleGold_IsSoftLocked()
        {
            Build(startingGold: 8 + 11);
            EmptyInventory();

            service.EndNight();

            Assert.AreEqual(RunOutcome.DefeatSoftLocked, service.Outcome);
            Assert.AreEqual(11, economy.Gold, "Rent was paid before the check.");
        }

        [Test]
        public void EnoughGoldAtTheCheapestPrices_IsNotSoftLocked()
        {
            Build(startingGold: 8 + 12);
            EmptyInventory();

            service.EndNight();

            Assert.AreEqual(RunOutcome.Ongoing, service.Outcome);
        }

        [Test]
        public void OwnedIngredients_AreNotPaidFor()
        {
            Build(startingGold: 8);
            inventory.Remove(Leather, 1);
            inventory.Add(Leather, 1);

            service.EndNight();

            Assert.AreEqual(RunOutcome.Ongoing, service.Outcome, "Reinforced Gear can be crafted with 0 gold.");
        }

        /// <summary>The vendor sells only Iron; Neutralised Gear is unlocked and its Extract is made from one Iron.</summary>
        void OnlyIronSoldWithExtractMadeFromIron(bool withRecipe)
        {
            RunSupplier.Clear();
            if (withRecipe) RunRecipes.Add(MakeRecipe("make_extract", ChemicalDamage, new[] { Amt(Iron, 1) }, makes: Extract));
            ApplyRosters();
            Build(startingGold: 8 + 16); // rent, then Iron 8 + (Iron 8 for the Extract) at 80%
            EmptyInventory();
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });
        }

        [Test]
        public void ARefinedIngredientTheShopCanMake_PreventsTheSoftLock()
        {
            OnlyIronSoldWithExtractMadeFromIron(withRecipe: true);

            service.EndNight();

            Assert.AreEqual(RunOutcome.Ongoing, service.Outcome);
        }

        [Test]
        public void ARefinedIngredientNobodySellsOrMakes_IsSoftLocked()
        {
            OnlyIronSoldWithExtractMadeFromIron(withRecipe: false);

            service.EndNight();

            Assert.AreEqual(RunOutcome.DefeatSoftLocked, service.Outcome);
        }

        [Test]
        public void ARefinedIngredientsInputs_MustFitTheGold()
        {
            OnlyIronSoldWithExtractMadeFromIron(withRecipe: true);
            economy.Spend(1, "test");

            service.EndNight();

            Assert.AreEqual(RunOutcome.DefeatSoftLocked, service.Outcome);
        }

        [Test]
        public void IngredientTheSupplierNeverStocks_CannotBeBought()
        {
            RunSupplier.Remove(Leather);
            ApplyRosters();
            Build(startingGold: 500);
            inventory.Remove(Leather, 1);

            service.EndNight();

            Assert.AreEqual(RunOutcome.DefeatSoftLocked, service.Outcome);
        }

        [Test]
        public void SupplierDiscount_LowersTheSoftLockPrice()
        {
            Build(startingGold: 8 + 10);
            EmptyInventory();
            state.Modifiers.AddSupplierDiscountPercent(20); // Iron 6 + Leather 3 = 9.

            service.EndNight();

            Assert.AreEqual(RunOutcome.Ongoing, service.Outcome);
        }

        [Test]
        public void UnlockedRecipe_CanPreventTheSoftLock()
        {
            Build(startingGold: 8 + 12);
            EmptyInventory();
            inventory.Add(Iron, 1);
            inventory.Add(Extract, 1);
            ledger.CollectEvidence(Pitting);
            ledger.CollectEvidence(StrapDecay);
            ledger.ProposeInsight(new[] { Pitting, StrapDecay });
            economy.Spend(12, "test");

            service.EndNight();

            Assert.AreEqual(RunOutcome.Ongoing, service.Outcome, "Neutralised Gear is owned outright.");
        }

        // ---------- Renown rule ----------

        [Test]
        public void Renown_SumsContributionsAndAddsTheVictoryBonusOnlyOnVictory()
        {
            Build();
            Record(PatronOutcome.Triumph, 6);
            Record(PatronOutcome.Survived, 2);

            Assert.AreEqual(13, RunEndRules.Renown(Run, state.History, RunOutcome.Victory));
            Assert.AreEqual(8, RunEndRules.Renown(Run, state.History, RunOutcome.Bankruptcy));
            Assert.AreEqual(0, RunEndRules.Renown(Run, null, RunOutcome.DefeatByDeaths));
        }
    }
}
