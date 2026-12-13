using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class InventoryTests : ContentTestBase
    {
        IngredientDefinition iron, leather;
        Inventory inventory;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, durability: 40);
            leather = MakeIngredient("leather", 5, durability: 20, chemical: 10);
            inventory = new Inventory();
        }

        [Test]
        public void StartsEmpty()
        {
            Assert.AreEqual(0, inventory.Count(iron));
            Assert.IsFalse(inventory.Has(iron));
            Assert.AreEqual(0, inventory.GetAll().Count);
        }

        [Test]
        public void AddIncreasesCountAndRaisesEvent()
        {
            IngredientDefinition changed = null;
            int newCount = -1;
            inventory.OnCountChanged += (item, count) => { changed = item; newCount = count; };

            var result = inventory.Add(iron, 2);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(2, inventory.Count(iron));
            Assert.AreSame(iron, changed);
            Assert.AreEqual(2, newCount);
        }

        [Test]
        public void AddRejectsInvalidInputWithoutChangingAnything()
        {
            int events = 0;
            inventory.OnCountChanged += (item, count) => events++;

            Assert.AreEqual(TransactionFailure.InvalidItem, inventory.Add(null, 1).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, inventory.Add(iron, 0).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, inventory.Add(iron, -3).Reason);

            Assert.AreEqual(0, events);
            Assert.AreEqual(0, inventory.Count(iron));
        }

        [Test]
        public void RemoveDecreasesCountAndDropsEmptyEntries()
        {
            inventory.Add(iron, 2);

            Assert.IsTrue(inventory.Remove(iron, 1).Success);
            Assert.AreEqual(1, inventory.Count(iron));

            Assert.IsTrue(inventory.Remove(iron, 1).Success);
            Assert.AreEqual(0, inventory.Count(iron));
            Assert.AreEqual(0, inventory.GetAll().Count);
        }

        [Test]
        public void RemoveRaisesEventWithTheNewCount()
        {
            inventory.Add(iron, 3);
            int newCount = -1;
            inventory.OnCountChanged += (item, count) => newCount = count;

            inventory.Remove(iron, 3);

            Assert.AreEqual(0, newCount);
        }

        [Test]
        public void RemovingMoreThanOwnedIsRejected()
        {
            inventory.Add(iron, 1);

            var result = inventory.Remove(iron, 2);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(TransactionFailure.InsufficientItems, result.Reason);
            Assert.AreEqual(1, inventory.Count(iron));
        }

        [Test]
        public void RemoveRejectsInvalidInput()
        {
            Assert.AreEqual(TransactionFailure.InvalidItem, inventory.Remove(null, 1).Reason);
            Assert.AreEqual(TransactionFailure.InvalidAmount, inventory.Remove(iron, 0).Reason);
        }

        [Test]
        public void HasChecksTheRequestedAmount()
        {
            inventory.Add(iron, 2);

            Assert.IsTrue(inventory.Has(iron));
            Assert.IsTrue(inventory.Has(iron, 2));
            Assert.IsFalse(inventory.Has(iron, 3));
            Assert.IsFalse(inventory.Has(iron, 0));
            Assert.IsFalse(inventory.Has(null));
        }

        [Test]
        public void ConstructorSeedsStockAndIgnoresInvalidEntries()
        {
            var seeded = new Inventory(new[]
            {
                new IngredientAmount(iron, 1),
                new IngredientAmount(null, 5),
                new IngredientAmount(leather, 0),
                new IngredientAmount(iron, 2)
            });

            Assert.AreEqual(3, seeded.Count(iron));
            Assert.AreEqual(0, seeded.Count(leather));
        }

        [Test]
        public void CountsCannotOverflow()
        {
            Assert.IsTrue(inventory.Add(iron, int.MaxValue).Success);

            Assert.AreEqual(TransactionFailure.InvalidAmount, inventory.Add(iron, 1).Reason);
            Assert.AreEqual(int.MaxValue, inventory.Count(iron));
            Assert.IsFalse(inventory.CanAdd(iron, 1).Success);
            Assert.IsTrue(inventory.CanAdd(leather, 1).Success);
        }

        [Test]
        public void GetAllIsSortedById()
        {
            inventory.Add(leather, 1);
            inventory.Add(iron, 1);

            var all = inventory.GetAll();

            Assert.AreEqual("iron", all[0].Ingredient.Id);
            Assert.AreEqual("leather", all[1].Ingredient.Id);
        }
    }
}
