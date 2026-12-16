using System;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.EditorTools;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>Phase 15: a whole night played through the shop's own steps (ShopInvestigation and ShopFlow), on the seed content.</summary>
    public sealed class ShopFlowTests
    {
        SeedContent c;
        RunSession session;
        ShopFlow flow;
        ShopInvestigation shop;

        [SetUp]
        public void Build()
        {
            c = SeedContentFactory.BuildInMemory();
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.MetaHub);
            var profiles = new ProfileService(new MemorySaveStore());
            session = new RunSession(c.Run, new UnlockService(c.Run, profiles).BuildRunStart(), 31, machine, profiles);
            flow = new ShopFlow(() => session);
            shop = new ShopInvestigation(() => session);
        }

        [TearDown]
        public void Destroy()
        {
            session.Dispose();
            foreach (var definition in c.All) UnityEngine.Object.DestroyImmediate(definition);
        }

        void ToBench()
        {
            session.Begin();
            shop.Talk();
            flow.OpenBench();
        }

        void CraftReinforcedGear()
        {
            session.Inventory.Add(c.Iron, 1);
            session.Inventory.Add(c.Leather, 1);
            Assert.IsTrue(session.Craft(c.ReinforcedGear).Success);
        }

        [Test]
        public void Constructor_NeedsAProvider()
        {
            Assert.Throws<ArgumentNullException>(() => new ShopFlow(null));
        }

        [Test]
        public void NoRun_EveryStepSaysSo()
        {
            var none = new ShopFlow(() => null);
            Assert.IsFalse(none.IsShopping);
            Assert.IsFalse(none.CanSend);
            Assert.IsNull(none.Report);
            Assert.AreEqual(ShopFlow.NoRun, none.Buy(c.Iron));
            Assert.AreEqual(ShopFlow.NoRun, none.OpenBench());
            Assert.AreEqual(ShopFlow.NoRun, none.Send());
            Assert.AreEqual(ShopFlow.NoRun, none.Continue());
        }

        [Test]
        public void Supplier_TradesOnlyWhileAPatronIsBeingHelped()
        {
            session.Begin();
            var offer = session.Supplier.Offers[0];
            int gold = session.Economy.Gold;
            Assert.AreEqual(ShopFlow.SupplierClosed, flow.Buy(offer.Ingredient), "Not before the patron is greeted.");
            Assert.AreEqual(gold, session.Economy.Gold);

            shop.Talk();
            int owned = session.Inventory.Count(offer.Ingredient);
            string bought = flow.Buy(offer.Ingredient);

            Assert.AreEqual("Bought 1 " + offer.Ingredient.DisplayName + " for " + offer.UnitPrice + " gold.", bought);
            Assert.AreEqual(gold - offer.UnitPrice, session.Economy.Gold);
            Assert.AreEqual(owned + 1, session.Inventory.Count(offer.Ingredient));
        }

        [Test]
        public void Bench_OpeningStartsCrafting_LeavingGoesBackToTheClues()
        {
            session.Begin();
            Assert.IsFalse(flow.CanUseBench, "Not at NightStart.");
            shop.Talk();
            Assert.IsTrue(flow.CanUseBench);

            flow.OpenBench();
            Assert.AreEqual(GameState.Crafting, session.CurrentState);
            Assert.AreEqual(string.Empty, flow.OpenBench(), "Opening again while crafting changes nothing.");

            flow.LeaveBench();
            Assert.AreEqual(GameState.Investigating, session.CurrentState);
        }

        [Test]
        public void Door_RefusesUntilAnItemIsCrafted()
        {
            ToBench();
            Assert.IsFalse(flow.CanSend);
            Assert.AreEqual(ShopFlow.NothingToSend, flow.Send());
            Assert.AreEqual(GameState.Crafting, session.CurrentState);
        }

        [Test]
        public void WholeNight_PlaysThroughTheShop()
        {
            ToBench();
            CraftReinforcedGear();
            string patron = session.Encounter.Patron.Template.DisplayName;

            Assert.IsTrue(flow.CanSend);
            Assert.AreEqual(patron + " heads into the Hollow with the Reinforced Gear.", flow.Send());
            Assert.AreEqual(GameState.RavenReport, session.CurrentState);
            Assert.IsNull(session.CraftedItem, "The item went with the patron.");

            var report = flow.Report;
            Assert.IsNotNull(report);
            Assert.IsTrue(flow.IsReadingReport);
            StringAssert.StartsWith(patron + " took the Reinforced Gear", ShopText.ReportHeader(report));
            StringAssert.StartsWith(report.Outcome == PatronOutcome.Retreated ? "Outcome: turned back" : "Outcome: " + report.Outcome,
                ShopText.ReportResult(report));

            flow.ContinueFromReport();
            Assert.IsTrue(flow.IsChoosingBoon);
            Assert.AreSame(report, flow.Report, "The report stays readable while choosing a boon.");

            var offer = session.Boons.CurrentOffer;
            if (offer.Count > 0) flow.PickBoon(offer[0]);
            else flow.SkipBoon();

            Assert.IsTrue(flow.IsNightOver);
            Assert.IsNull(flow.Report);
            Assert.AreEqual(c.Run.RentPerNight, session.NightEnd.LastRentPaid);
            Assert.IsFalse(session.IsRunOver, "One night of three cannot end the seed run.");

            flow.Continue();
            Assert.AreEqual(GameState.NightStart, session.CurrentState);
            Assert.AreEqual(2, session.State.NightNumber);
        }

        [Test]
        public void Boon_RefusedPickChangesNothing_SkipEndsTheNight()
        {
            ToBench();
            CraftReinforcedGear();
            flow.Send();
            flow.ContinueFromReport();

            var notOffered = Array.Find(new[] { c.Haggler, c.DeepPockets, c.SpareIron },
                b => !Contains(session.Boons.CurrentOffer, b));
            if (notOffered != null)
            {
                flow.PickBoon(notOffered);
                Assert.IsTrue(flow.IsChoosingBoon, "A refused pick leaves the choice open.");
            }

            flow.SkipBoon();
            Assert.IsTrue(flow.IsNightOver);
            Assert.IsEmpty(session.Boons.Taken);
        }

        static bool Contains(System.Collections.Generic.IReadOnlyList<BoonDefinition> list, BoonDefinition boon)
        {
            foreach (var item in list) if (item == boon) return true;
            return false;
        }

        [Test]
        public void ItemColour_AveragesTagColours_OrFallsBack()
        {
            var grey = TagDefinition.DefaultColor;
            Assert.AreEqual(grey, ItemColour.Mix(null, grey));
            Assert.AreEqual(grey, ItemColour.Mix(new TagDefinition[0], grey));
            Assert.AreEqual(grey, ItemColour.Mix(new TagDefinition[] { null }, grey));
            Assert.AreEqual(c.Reactive.Color, ItemColour.Mix(new[] { c.Reactive }, grey));

            var mixed = ItemColour.Mix(new[] { c.Chemical, c.Blue }, grey);
            Assert.AreEqual((c.Chemical.Color.r + c.Blue.Color.r) / 2f, mixed.r, 0.0001f);
            Assert.AreEqual((c.Chemical.Color.b + c.Blue.Color.b) / 2f, mixed.b, 0.0001f);
        }

        [Test]
        public void SeedTags_HaveDistinctColours_AndReactiveGearIsTinted()
        {
            var tags = new[] { c.Chemical, c.Resonance, c.Blue, c.Reactive };
            for (int i = 0; i < tags.Length; i++)
            {
                Assert.AreNotEqual(TagDefinition.DefaultColor, tags[i].Color, tags[i].Id);
                for (int j = i + 1; j < tags.Length; j++) Assert.AreNotEqual(tags[i].Color, tags[j].Color);
            }
            Assert.AreEqual(c.Reactive.Color, ItemColour.Mix(c.ReactiveGear.OutputTags, TagDefinition.DefaultColor));
        }
    }
}
