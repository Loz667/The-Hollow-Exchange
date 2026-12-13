using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>Phase 9: boon offers (seeded, distinct, non-stackables excluded, none on a lost run) and boon effects.</summary>
    public sealed class BoonServiceTests : ContentTestBase
    {
        IngredientDefinition iron;
        BoonDefinition haggler, deepPockets, spareIron, sharpEyes, hardy;
        RunDefinition run;
        RunState state;
        Economy economy;
        Inventory inventory;
        GameStateMachine machine;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, durability: 40);
            haggler = MakeBoon("haggler", BoonEffectType.SupplierDiscountPercent, 20);
            deepPockets = MakeBoon("deep_pockets", BoonEffectType.GoldNow, 30);
            spareIron = MakeBoon("spare_iron", BoonEffectType.GrantIngredient, 2, iron);
            sharpEyes = MakeBoon("sharp_eyes", BoonEffectType.KnowledgeBonus, 5, stackable: false);
            hardy = MakeBoon("hardy_patrons", BoonEffectType.PatronResolve, 1);

            run = MakeRun("test_run");
            run.SetNumbers(boonChoicesPerPick: 3);
            run.SetRosters(boons: new[] { haggler, deepPockets, spareIron, sharpEyes, hardy });
            inventory = new Inventory();
            machine = new GameStateMachine();
        }

        BoonService Service(int[] boonDraws, IEnumerable<BoonDefinition> pool = null)
        {
            var streams = new FixedRandomStreams().With(RandomPurpose.Boons, new FixedRandomSource(boonDraws));
            state = new RunState(run, 1, streams);
            economy = new Economy(state);
            return new BoonService(state, economy, inventory, machine, pool);
        }

        /// <summary>A service whose pool holds one boon, with an open offer of just that boon.</summary>
        BoonService OfferOnly(BoonDefinition boon)
        {
            var service = Service(new[] { 0 }, new[] { boon });
            service.Offer();
            CollectionAssert.AreEqual(new[] { boon }, service.CurrentOffer);
            return service;
        }

        void RecordDeath()
        {
            state.RecordPatronResult(new PatronResult(state.Deaths, null, null, PatronOutcome.Died, 0, 0, false));
        }

        static void EnterBoonPick(GameStateMachine machine)
        {
            foreach (var next in new[] { GameState.MetaHub, GameState.NightStart, GameState.Investigating,
                         GameState.Crafting, GameState.RavenReport, GameState.BoonPick })
                Assert.IsTrue(machine.TryTransition(next));
        }

        // ---------- construction and offers ----------

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            var service = Service(new int[0]);
            Assert.Throws<ArgumentNullException>(() => new BoonService(null, economy, inventory, machine));
            Assert.Throws<ArgumentNullException>(() => new BoonService(state, null, inventory, machine));
            Assert.Throws<ArgumentNullException>(() => new BoonService(state, economy, null, machine));
            Assert.Throws<ArgumentNullException>(() => new BoonService(state, economy, inventory, null));
            CollectionAssert.AreEqual(run.InitialBoonPool, service.Pool);
        }

        [Test]
        public void BeforeBoonPick_ThereIsNoOffer()
        {
            var service = Service(new int[0]);

            Assert.IsEmpty(service.CurrentOffer);
            Assert.IsFalse(service.HasOpenOffer);
            Assert.AreEqual(BoonPickFailure.NoOffer, service.Pick(haggler).Failure);
        }

        [Test]
        public void EnteringBoonPick_OffersDistinctBoonsInPoolOrder()
        {
            // Indices [0..4]: swap(0,4), swap(1,1), swap(2,2) -> picks 4, 1, 2 -> pool order 1, 2, 4.
            var service = Service(new[] { 4, 1, 2 });
            var offers = new List<IReadOnlyList<BoonDefinition>>();
            service.OnBoonsOffered += offers.Add;

            EnterBoonPick(machine);

            CollectionAssert.AreEqual(new[] { deepPockets, spareIron, hardy }, service.CurrentOffer);
            Assert.IsTrue(service.HasOpenOffer);
            Assert.AreEqual(1, offers.Count);
            CollectionAssert.AreEqual(service.CurrentOffer, offers[0]);
        }

        [Test]
        public void SmallPool_OffersEverythingEligible()
        {
            var service = Service(new[] { 1, 1 }, new[] { haggler, deepPockets, haggler, null });

            service.Offer();

            CollectionAssert.AreEqual(new[] { haggler, deepPockets }, service.CurrentOffer);
        }

        [Test]
        public void NonStackableBoon_IsNotOfferedAgainOnceTaken()
        {
            var service = Service(new[] { 0, 1, 0 }, new[] { sharpEyes, haggler });
            service.Offer();
            Assert.IsTrue(service.Pick(sharpEyes).Success);

            service.Offer();

            CollectionAssert.AreEqual(new[] { haggler }, service.CurrentOffer);
        }

        [Test]
        public void StackableBoon_CanBeTakenAgainAndStacks()
        {
            var service = Service(new[] { 0, 0 }, new[] { haggler });
            service.Offer();
            service.Pick(haggler);

            service.Offer();
            Assert.IsTrue(service.HasOpenOffer, "A new offer reopens the pick.");
            Assert.IsTrue(service.Pick(haggler).Success);

            Assert.AreEqual(40, state.Modifiers.SupplierDiscountPercent);
            CollectionAssert.AreEqual(new[] { haggler, haggler }, service.Taken);
        }

        [Test]
        public void RunAlreadyLost_OffersNothingAndDrawsNothing()
        {
            var service = Service(new int[0]); // Any draw would throw.
            RecordDeath();
            RecordDeath();
            int raised = 0;
            service.OnBoonsOffered += offer => { raised++; Assert.IsEmpty(offer); };

            EnterBoonPick(machine);

            Assert.AreEqual(0, state.LivesRemaining);
            Assert.IsEmpty(service.CurrentOffer);
            Assert.AreEqual(1, raised);
            Assert.AreEqual(BoonPickFailure.NoOffer, service.Pick(haggler).Failure);
        }

        [Test]
        public void OneDeathLeft_StillOffers()
        {
            var service = Service(new[] { 0, 1, 2 });
            RecordDeath();

            service.Offer();

            Assert.AreEqual(3, service.CurrentOffer.Count);
        }

        [Test]
        public void SameSeed_GivesTheSameOffers()
        {
            BoonService Seeded(int seed)
            {
                var seededState = RunState.Create(run, seed);
                return new BoonService(seededState, new Economy(seededState), inventory, new GameStateMachine());
            }

            for (int seed = 0; seed < 20; seed++)
            {
                var a = Seeded(seed);
                var b = Seeded(seed);
                a.Offer();
                b.Offer();
                CollectionAssert.AreEqual(a.CurrentOffer, b.CurrentOffer, "seed " + seed);
                Assert.AreEqual(3, a.CurrentOffer.Count);
                CollectionAssert.AllItemsAreUnique(a.CurrentOffer);
            }
        }

        // ---------- effects ----------

        [Test]
        public void SupplierDiscount_GoesIntoTheModifiers()
        {
            OfferOnly(haggler).Pick(haggler);
            Assert.AreEqual(20, state.Modifiers.SupplierDiscountPercent);
        }

        [Test]
        public void KnowledgeBonus_GoesIntoTheModifiers()
        {
            OfferOnly(sharpEyes).Pick(sharpEyes);
            Assert.AreEqual(5, state.Modifiers.KnowledgeBonus);
        }

        [Test]
        public void PatronResolve_GoesIntoTheModifiers()
        {
            OfferOnly(hardy).Pick(hardy);
            Assert.AreEqual(1, state.Modifiers.PatronResolve);
        }

        [Test]
        public void GoldNow_PaysThroughTheEconomy()
        {
            var service = OfferOnly(deepPockets);
            int before = economy.Gold;

            service.Pick(deepPockets);

            Assert.AreEqual(before + 30, economy.Gold);
            Assert.AreEqual(30, economy.Log.Single().Amount);
        }

        [Test]
        public void GrantIngredient_AddsToTheInventory()
        {
            OfferOnly(spareIron).Pick(spareIron);
            Assert.AreEqual(2, inventory.Count(iron));
        }

        // ---------- picking ----------

        [Test]
        public void Pick_RecordsTheBoonAndRaisesTheEvent()
        {
            var service = OfferOnly(haggler);
            var picked = new List<BoonDefinition>();
            service.OnBoonPicked += picked.Add;

            var result = service.Pick(haggler);

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreSame(haggler, result.Boon);
            CollectionAssert.AreEqual(new[] { haggler }, service.Taken);
            CollectionAssert.AreEqual(new[] { haggler }, picked);
            Assert.IsFalse(service.HasOpenOffer);
        }

        [Test]
        public void Pick_Twice_IsRefusedAndAppliesOnce()
        {
            var service = Service(new[] { 0, 1 }, new[] { haggler, hardy });
            service.Offer();
            service.Pick(haggler);

            var second = service.Pick(hardy);

            Assert.AreEqual(BoonPickFailure.AlreadyPicked, second.Failure);
            Assert.AreEqual(0, state.Modifiers.PatronResolve);
            Assert.AreEqual(1, service.Taken.Count);
        }

        [Test]
        public void Pick_BoonNotOnOffer_IsRefused()
        {
            var service = OfferOnly(haggler);

            Assert.AreEqual(BoonPickFailure.NotOffered, service.Pick(hardy).Failure);
            Assert.AreEqual(BoonPickFailure.NotOffered, service.Pick(null).Failure);
            Assert.IsTrue(service.HasOpenOffer);
            Assert.IsEmpty(service.Taken);
        }

        [Test]
        public void Pick_EffectThatCannotApply_IsRefusedAndTheOfferStaysOpen()
        {
            var broken = MakeBoon("broken", BoonEffectType.GrantIngredient, 2);
            var service = OfferOnly(broken);

            var result = service.Pick(broken);

            Assert.AreEqual(BoonPickFailure.EffectFailed, result.Failure);
            Assert.IsTrue(service.HasOpenOffer);
            Assert.IsEmpty(service.Taken);
        }
    }
}
