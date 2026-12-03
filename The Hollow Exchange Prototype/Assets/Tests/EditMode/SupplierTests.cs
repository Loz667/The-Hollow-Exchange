using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class SupplierTests : ContentTestBase
    {
        IngredientDefinition iron, leather, extract, mineral, relic;
        Economy economy;
        Inventory inventory;
        Supplier supplier;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10);
            leather = MakeIngredient("leather", 5);
            extract = MakeIngredient("neutralising_extract", 15);
            mineral = MakeIngredient("blue_mineral", 25);
            relic = MakeIngredient("relic", 99); // not stocked

            economy = new Economy(80);
            inventory = new Inventory();
            supplier = new Supplier(economy, inventory, new[] { iron, leather, extract, mineral });
        }

        [Test]
        public void BuyAddsItemsSpendsGoldAndLogsTheSale()
        {
            var result = supplier.Buy(iron, 2);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, inventory.Count(iron));
            Assert.AreEqual(60, economy.Gold);
            Assert.AreEqual(1, economy.Log.Count);
            Assert.AreEqual(-20, economy.Log[0].Amount);
        }

        [Test]
        public void CannotBuyWhatYouCannotAfford()
        {
            int goldEvents = 0;
            economy.OnGoldChanged += g => goldEvents++;

            var result = supplier.Buy(iron, 9); // 90 gold, have 80

            Assert.IsFalse(result.Success);
            Assert.AreEqual(TransactionFailure.InsufficientGold, result.Reason);
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, inventory.Count(iron));
            Assert.AreEqual(0, economy.Log.Count);
            Assert.AreEqual(0, goldEvents);
        }

        [Test]
        public void CanSpendExactlyAllGold()
        {
            var result = supplier.Buy(iron, 8); // 80 gold

            Assert.IsTrue(result.Success);
            Assert.AreEqual(0, economy.Gold);
            Assert.AreEqual(8, inventory.Count(iron));
        }

        [Test]
        public void IngredientsOutsideTheCatalogueAreNotForSale()
        {
            var result = supplier.Buy(relic, 1);

            Assert.AreEqual(TransactionFailure.NotForSale, result.Reason);
            Assert.AreEqual(80, economy.Gold);
            Assert.IsFalse(supplier.Sells(relic));
        }

        [Test]
        public void InvalidInputIsRejected()
        {
            Assert.AreEqual(TransactionFailure.InvalidItem, supplier.Buy(null, 1).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, supplier.Buy(iron, 0).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, supplier.Buy(iron, -1).Reason);
            Assert.AreEqual(80, economy.Gold);
        }

        [Test]
        public void FreeIngredientsAreAddedWithoutALogEntry()
        {
            var free = MakeIngredient("free", 0);
            var freeSupplier = new Supplier(economy, inventory, new[] { free });

            var result = freeSupplier.Buy(free, 2);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, inventory.Count(free));
            Assert.AreEqual(80, economy.Gold);
            Assert.AreEqual(0, economy.Log.Count);
        }

        [Test]
        public void CatalogueIgnoresNullsAndDuplicates()
        {
            var tidy = new Supplier(economy, inventory, new[] { iron, null, iron, leather });

            Assert.AreEqual(2, tidy.Catalogue.Count);
            Assert.IsFalse(tidy.Sells(null));
        }

        [Test]
        public void UnitPriceIsTheIngredientsBasePrice()
        {
            Assert.AreEqual(25, supplier.GetUnitPrice(mineral));
            Assert.AreEqual(0, supplier.GetUnitPrice(null));
        }

        [Test]
        public void SeedPricesLeaveRoomForTheMostExpensiveRecipe()
        {
            // Reactive shield needs Iron + Blue Mineral + Neutralising Extract. Iron is already owned.
            Assert.IsTrue(supplier.Buy(extract, 1).Success);
            Assert.IsTrue(supplier.Buy(mineral, 1).Success);
            Assert.AreEqual(40, economy.Gold);
        }
    }
}
