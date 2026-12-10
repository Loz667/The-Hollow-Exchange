using System;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 10: buying unlocks with Renown and applying them (and recognition) at run start.</summary>
    public sealed class UnlockServiceTests : WorldTestBase
    {
        BoonDefinition sharpEyes;
        PatronTemplate borin;
        UnlockDefinition sharpEyesTraining, borinCharm, hagglerAgain;
        MemorySaveStore store;
        ProfileService profiles;
        UnlockService unlocks;

        [SetUp]
        public void BuildUnlocks()
        {
            sharpEyes = MakeBoon("sharp_eyes", BoonEffectType.KnowledgeBonus, 5);
            borin = MakePatron("borin", new[] { Corrosive });
            sharpEyesTraining = MakeUnlock("sharp_eyes_training", UnlockEffectType.AddBoonToPool, cost: 6, boon: sharpEyes);
            borinCharm = MakeUnlock("borin_charm", UnlockEffectType.AddPatronToPool, cost: 8, patron: borin);
            hagglerAgain = MakeUnlock("haggler_again", UnlockEffectType.AddBoonToPool, cost: 0, boon: Haggler);
            RunUnlocks.AddRange(new[] { sharpEyesTraining, borinCharm, hagglerAgain });
            ApplyRosters();

            store = new MemorySaveStore();
            profiles = new ProfileService(store);
            unlocks = new UnlockService(Run, profiles);
        }

        void GiveRenown(int renown, params string[] insightIds)
        {
            profiles.RecordRun(ProfileServiceTests.Summary(RunOutcome.Victory, renown, 1, insightIds));
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new UnlockService(null, profiles));
            Assert.Throws<ArgumentNullException>(() => new UnlockService(Run, null));
        }

        [Test]
        public void GetUnlocks_ListsTheRosterWithStatus()
        {
            GiveRenown(6);

            var list = unlocks.GetUnlocks();

            CollectionAssert.AreEqual(new[] { Veteran, sharpEyesTraining, borinCharm, hagglerAgain }, list.Select(u => u.Unlock));
            CollectionAssert.AreEqual(new[] { true, true, false, true }, list.Select(u => u.CanAfford));
            Assert.IsTrue(list.All(u => !u.IsPurchased));
        }

        [Test]
        public void Buy_SpendsRenownAndSaves()
        {
            GiveRenown(10);
            int writesBefore = store.Writes;

            var result = unlocks.Buy(Veteran);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(5, profiles.Profile.Renown);
            Assert.IsTrue(unlocks.IsPurchased(Veteran));
            Assert.AreEqual(writesBefore + 1, store.Writes);
            StringAssert.Contains("veteran_shopkeeper", store.Text);
            var status = unlocks.GetUnlocks()[0];
            Assert.IsTrue(status.IsPurchased);
            Assert.IsFalse(status.CanAfford);
        }

        [Test]
        public void Buy_Refusals_ChangeNothing()
        {
            GiveRenown(5);
            unlocks.Buy(Veteran);
            var stranger = MakeUnlock("stranger", UnlockEffectType.StartingGold, 10, cost: 0);

            Assert.AreEqual(UnlockPurchaseFailure.AlreadyOwned, unlocks.Buy(Veteran).Failure);
            Assert.AreEqual(UnlockPurchaseFailure.NotEnoughRenown, unlocks.Buy(sharpEyesTraining).Failure);
            Assert.AreEqual(UnlockPurchaseFailure.NotInRun, unlocks.Buy(stranger).Failure);
            Assert.AreEqual(UnlockPurchaseFailure.NotInRun, unlocks.Buy(null).Failure);
            Assert.AreEqual(0, profiles.Profile.Renown);
            CollectionAssert.AreEqual(new[] { "veteran_shopkeeper" }, profiles.Profile.PurchasedUnlockIds);
        }

        [Test]
        public void BuildRunStart_NothingPurchased_UsesTheRunDefaults()
        {
            var options = unlocks.BuildRunStart();

            Assert.AreEqual(Run.StartingGold, options.StartingGold);
            CollectionAssert.AreEqual(Run.InitialBoonPool, options.BoonPool);
            CollectionAssert.AreEqual(Run.InitialPatronPool, options.PatronPool);
            Assert.IsEmpty(options.RecognisedInsights);
        }

        [Test]
        public void BuildRunStart_AppliesEachPurchasedUnlock()
        {
            GiveRenown(19);
            Assert.IsTrue(unlocks.Buy(Veteran).Success);
            Assert.IsTrue(unlocks.Buy(sharpEyesTraining).Success);
            Assert.IsTrue(unlocks.Buy(borinCharm).Success);
            Assert.IsTrue(unlocks.Buy(hagglerAgain).Success);

            var options = unlocks.BuildRunStart();

            Assert.AreEqual(Run.StartingGold + 20, options.StartingGold);
            CollectionAssert.AreEqual(new[] { Haggler, DeepPockets, sharpEyes }, options.BoonPool, "Haggler is not added twice.");
            CollectionAssert.AreEqual(new[] { Mara, borin }, options.PatronPool);
        }

        [Test]
        public void BuildRunStart_RecognisedIdsBecomeInsights_UnknownIdsAreIgnored()
        {
            GiveRenown(0, "chemical_damage", "forgotten_insight");

            var options = unlocks.BuildRunStart();

            CollectionAssert.AreEqual(new[] { ChemicalDamage }, options.RecognisedInsights);
        }

        [Test]
        public void BuildRunStart_PurchasedIdNotInTheRun_IsIgnored()
        {
            GiveRenown(3);
            profiles.TryPurchase("removed_unlock", 0);

            Assert.AreEqual(Run.StartingGold, unlocks.BuildRunStart().StartingGold);
        }

        [Test]
        public void RunStartOptions_FeedTheRunServices()
        {
            GiveRenown(6, "chemical_damage");
            unlocks.Buy(sharpEyesTraining);
            var options = unlocks.BuildRunStart();

            var state = RunState.Create(Run, 1, options.StartingGold);
            var machine = new GameStateMachine();
            var boons = new BoonService(state, new Economy(state), new Inventory(), machine, options.BoonPool);
            var ledger = new KnowledgeLedger(Run, options.RecognisedInsights);
            ledger.CollectEvidence(Pitting);

            CollectionAssert.Contains(boons.Pool, sharpEyes);
            Assert.IsTrue(ledger.TryGetEvidenceState(Pitting, out var evidenceState));
            Assert.AreEqual(EvidenceState.Confirmed, evidenceState, "Recognised from the earlier run.");
            Assert.IsFalse(ledger.HasInsight(ChemicalDamage), "Recognition never unlocks the insight.");
        }
    }
}
