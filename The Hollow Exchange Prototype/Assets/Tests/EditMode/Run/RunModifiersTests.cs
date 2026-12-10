using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class RunModifiersTests
    {
        [Test]
        public void StartsAtZero()
        {
            var modifiers = new RunModifiers();

            Assert.AreEqual(0, modifiers.SupplierDiscountPercent);
            Assert.AreEqual(0, modifiers.KnowledgeBonus);
            Assert.AreEqual(0, modifiers.PatronResolve);
        }

        [Test]
        public void AddedEffectsAccumulate()
        {
            var modifiers = new RunModifiers();

            modifiers.AddSupplierDiscountPercent(20);
            modifiers.AddSupplierDiscountPercent(20);
            modifiers.AddKnowledgeBonus(5);
            modifiers.AddKnowledgeBonus(5);
            modifiers.AddPatronResolve(1);
            modifiers.AddPatronResolve(2);

            Assert.AreEqual(40, modifiers.SupplierDiscountPercent);
            Assert.AreEqual(10, modifiers.KnowledgeBonus);
            Assert.AreEqual(3, modifiers.PatronResolve);
        }

        [Test]
        public void TheDiscountIsCappedAtOneHundredPercentAndNeverNegative()
        {
            var modifiers = new RunModifiers();

            modifiers.AddSupplierDiscountPercent(90);
            modifiers.AddSupplierDiscountPercent(90);
            Assert.AreEqual(100, modifiers.SupplierDiscountPercent);

            modifiers.AddSupplierDiscountPercent(-500);
            Assert.AreEqual(0, modifiers.SupplierDiscountPercent);
        }

        [Test]
        public void KnowledgeBonusAndResolveNeverGoBelowZero()
        {
            var modifiers = new RunModifiers();
            modifiers.AddKnowledgeBonus(5);
            modifiers.AddPatronResolve(1);

            modifiers.AddKnowledgeBonus(-50);
            modifiers.AddPatronResolve(-9);

            Assert.AreEqual(0, modifiers.KnowledgeBonus);
            Assert.AreEqual(0, modifiers.PatronResolve);
        }

        [Test]
        public void TheChangedEventFiresOnlyWhenAValueActuallyChanges()
        {
            var modifiers = new RunModifiers();
            int events = 0;
            modifiers.OnChanged += () => events++;

            modifiers.AddKnowledgeBonus(0);
            Assert.AreEqual(0, events);

            modifiers.AddKnowledgeBonus(5);
            Assert.AreEqual(1, events);

            modifiers.AddSupplierDiscountPercent(100);
            modifiers.AddSupplierDiscountPercent(10); // already at the cap, so no change
            Assert.AreEqual(2, events);
        }
    }
}
