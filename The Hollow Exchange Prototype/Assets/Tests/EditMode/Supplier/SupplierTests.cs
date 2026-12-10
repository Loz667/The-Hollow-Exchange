using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class SupplierTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral;
        RunDefinition definition;
        GameStateMachine machine;
        Inventory inventory;

        // With the roster [leather, extract, mineral] these draws pick extract and mineral, with
        // multipliers 80% (iron), 100% (extract) and 120% (mineral): iron 8, extract 15, mineral 30.
        static readonly int[] FixedDraws = { 2, 2, 1, 0, 1, 2 };

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, durability: 40);
            leather = MakeIngredient("leather", 5, durability: 20, chemical: 10);
            extract = MakeIngredient("neutralising_extract", 15, durability: 10, chemical: 70);
            mineral = MakeIngredient("blue_mineral", 25, durability: 20, chemical: 30, stability: 50);

            definition = MakeRun("test_run");
            definition.SetRosters(supplier: new[] { leather, extract, mineral }, baseIngredientToStock: iron);

            machine = new GameStateMachine();
            inventory = new Inventory();
        }

        RunState FixedState(int gold = 80)
        {
            var streams = new FixedRandomStreams().With(RandomPurpose.Supplier, new FixedRandomSource(FixedDraws));
            return new RunState(definition, 1, streams, gold);
        }

        Supplier StockedSupplier(RunState state, out Economy economy)
        {
            economy = new Economy(state);
            var supplier = new Supplier(state, economy, inventory, machine);
            supplier.Restock();
            return supplier;
        }

        static string Signature(Supplier supplier)
        {
            return string.Join(",", supplier.Offers.Select(o => o.Ingredient.Id + ":" + o.PriceMultiplierPercent));
        }

        // ---------- restocking ----------

        [Test]
        public void NothingIsStockedBeforeTheFirstNight()
        {
            var state = FixedState();
            var supplier = new Supplier(state, new Economy(state), inventory, machine);

            Assert.AreEqual(0, supplier.Offers.Count);
            Assert.AreEqual(TransactionFailure.NotForSale, supplier.Buy(iron, 1).Reason);
        }

        [Test]
        public void StartingANightRestocksTheSupplier()
        {
            var state = RunState.Create(definition, 5, 80);
            var supplier = new Supplier(state, new Economy(state), inventory, machine);
            int restocks = 0;
            supplier.OnRestocked += () => restocks++;

            machine.TryTransition(GameState.MetaHub);
            Assert.AreEqual(0, restocks);

            machine.TryTransition(GameState.NightStart);

            Assert.AreEqual(1, restocks);
            Assert.GreaterOrEqual(supplier.Offers.Count, 2);
            Assert.AreSame(iron, supplier.Offers[0].Ingredient);
        }

        [Test]
        public void TheBaseIngredientIsAlwaysStockedAndExtrasComeFromTheRosterInOrder()
        {
            var state = RunState.Create(definition, 11, 80);
            var supplier = new Supplier(state, new Economy(state), inventory, machine);
            var roster = new List<IngredientDefinition> { leather, extract, mineral };

            for (int night = 0; night < 60; night++)
            {
                supplier.Restock();
                var offers = supplier.Offers;

                Assert.AreSame(iron, offers[0].Ingredient);
                int extras = offers.Count - 1;
                Assert.That(extras, Is.InRange(1, 3));

                int lastIndex = -1;
                for (int i = 1; i < offers.Count; i++)
                {
                    int index = roster.IndexOf(offers[i].Ingredient);
                    Assert.Greater(index, lastIndex, "Extras must be distinct and in roster order.");
                    lastIndex = index;
                }
            }
        }

        [Test]
        public void FixedRandomnessGivesTheExpectedStockAndPrices()
        {
            var supplier = StockedSupplier(FixedState(), out _);
            var offers = supplier.Offers;

            Assert.AreEqual(3, offers.Count);
            Assert.AreSame(iron, offers[0].Ingredient);
            Assert.AreEqual(80, offers[0].PriceMultiplierPercent);
            Assert.AreEqual(8, offers[0].UnitPrice);
            Assert.AreSame(extract, offers[1].Ingredient);
            Assert.AreEqual(15, offers[1].UnitPrice);
            Assert.AreSame(mineral, offers[2].Ingredient);
            Assert.AreEqual(30, offers[2].UnitPrice);
            Assert.IsFalse(supplier.Sells(leather));
        }

        [Test]
        public void TheSameSeedGivesTheSameStockOnEveryNight()
        {
            var stateA = RunState.Create(definition, 99, 80);
            var stateB = RunState.Create(definition, 99, 80);
            var supplierA = new Supplier(stateA, new Economy(stateA), new Inventory(), new GameStateMachine());
            var supplierB = new Supplier(stateB, new Economy(stateB), new Inventory(), new GameStateMachine());

            for (int night = 0; night < 10; night++)
            {
                supplierA.Restock();
                supplierB.Restock();
                Assert.AreEqual(Signature(supplierA), Signature(supplierB), "Night " + night);
            }
        }

        [Test]
        public void TheStockVariesFromNightToNight()
        {
            var state = RunState.Create(definition, 3, 80);
            var supplier = new Supplier(state, new Economy(state), inventory, machine);
            var seen = new HashSet<string>();

            for (int night = 0; night < 30; night++)
            {
                supplier.Restock();
                seen.Add(Signature(supplier));
            }

            Assert.Greater(seen.Count, 1);
        }

        [Test]
        public void ARunWithNoExtrasStocksOnlyTheBaseIngredient()
        {
            definition.SetRosters(supplier: new IngredientDefinition[0], baseIngredientToStock: iron);
            var state = RunState.Create(definition, 1, 80);
            var supplier = new Supplier(state, new Economy(state), inventory, machine);

            supplier.Restock();

            Assert.AreEqual(1, supplier.Offers.Count);
            Assert.AreSame(iron, supplier.Offers[0].Ingredient);
        }

        // ---------- prices ----------

        [Test]
        public void TheDiscountModifierAppliesToCurrentPrices()
        {
            var state = FixedState();
            var supplier = StockedSupplier(state, out _);

            state.Modifiers.AddSupplierDiscountPercent(20);

            Assert.IsTrue(supplier.TryGetPrice(iron, out int ironPrice));
            Assert.AreEqual(6, ironPrice);     // 10 x 0.8 x 0.8 = 6.4
            Assert.IsTrue(supplier.TryGetPrice(extract, out int extractPrice));
            Assert.AreEqual(12, extractPrice); // 15 x 1.0 x 0.8
            Assert.IsTrue(supplier.TryGetPrice(mineral, out int mineralPrice));
            Assert.AreEqual(24, mineralPrice); // 25 x 1.2 x 0.8
        }

        [Test]
        public void TryGetPriceReportsMissingItems()
        {
            var supplier = StockedSupplier(FixedState(), out _);

            Assert.IsFalse(supplier.TryGetPrice(leather, out int price));
            Assert.AreEqual(0, price);
            Assert.IsFalse(supplier.TryGetPrice(null, out _));
        }

        // ---------- buying ----------

        [Test]
        public void BuyAddsItemsSpendsGoldAndLogsTheSale()
        {
            var state = FixedState();
            var supplier = StockedSupplier(state, out var economy);

            var result = supplier.Buy(iron, 2);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, inventory.Count(iron));
            Assert.AreEqual(64, economy.Gold); // 80 - 2 x 8
            Assert.AreEqual(1, economy.Log.Count);
            Assert.AreEqual(-16, economy.Log[0].Amount);
        }

        [Test]
        public void ItemsNotInStockTonightCannotBeBought()
        {
            var supplier = StockedSupplier(FixedState(), out var economy);

            var result = supplier.Buy(leather, 1);

            Assert.AreEqual(TransactionFailure.NotForSale, result.Reason);
            Assert.AreEqual(80, economy.Gold);
        }

        [Test]
        public void CannotBuyWhatYouCannotAfford()
        {
            var supplier = StockedSupplier(FixedState(), out var economy);
            int goldEvents = 0;
            economy.OnGoldChanged += g => goldEvents++;

            var result = supplier.Buy(mineral, 3); // 3 x 30 = 90, have 80

            Assert.AreEqual(TransactionFailure.InsufficientGold, result.Reason);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, inventory.Count(mineral));
            Assert.AreEqual(0, economy.Log.Count);
            Assert.AreEqual(0, goldEvents);
        }

        [Test]
        public void CanSpendExactlyAllGold()
        {
            var supplier = StockedSupplier(FixedState(), out var economy);

            var result = supplier.Buy(iron, 10); // 10 x 8 = 80

            Assert.IsTrue(result.Success);
            Assert.AreEqual(0, economy.Gold);
        }

        [Test]
        public void InvalidInputIsRejected()
        {
            var supplier = StockedSupplier(FixedState(), out var economy);

            Assert.AreEqual(TransactionFailure.InvalidItem, supplier.Buy(null, 1).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, supplier.Buy(iron, 0).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, supplier.Buy(iron, -1).Reason);
            Assert.AreEqual(80, economy.Gold);
        }

        [Test]
        public void FreeItemsAreAddedWithoutALogEntry()
        {
            var state = FixedState();
            var supplier = StockedSupplier(state, out var economy);
            state.Modifiers.AddSupplierDiscountPercent(100);

            var result = supplier.Buy(iron, 2);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, inventory.Count(iron));
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, economy.Log.Count);
        }

        [Test]
        public void ConstructorRejectsMissingServices()
        {
            var state = FixedState();
            var economy = new Economy(state);

            Assert.Throws<ArgumentNullException>(() => new Supplier(null, economy, inventory, machine));
            Assert.Throws<ArgumentNullException>(() => new Supplier(state, null, inventory, machine));
            Assert.Throws<ArgumentNullException>(() => new Supplier(state, economy, null, machine));
            Assert.Throws<ArgumentNullException>(() => new Supplier(state, economy, inventory, null));
        }
    }
}
