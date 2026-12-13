using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    public class SupplierPricingTests
    {
        [Test]
        public void TheMultipliersAreEightyOneHundredAndOneHundredTwentyPercent()
        {
            CollectionAssert.AreEqual(new[] { 80, 100, 120 }, SupplierPricing.MultiplierPercents);
        }

        [Test]
        public void MultipliersScaleTheBasePrice()
        {
            Assert.AreEqual(10, SupplierPricing.ComputePrice(10, 100, 0));
            Assert.AreEqual(8, SupplierPricing.ComputePrice(10, 80, 0));
            Assert.AreEqual(12, SupplierPricing.ComputePrice(10, 120, 0));
            Assert.AreEqual(30, SupplierPricing.ComputePrice(25, 120, 0));
            Assert.AreEqual(4, SupplierPricing.ComputePrice(5, 80, 0));
        }

        [Test]
        public void TheDiscountIsAppliedAfterTheMultiplierAndRoundedOnce()
        {
            Assert.AreEqual(10, SupplierPricing.ComputePrice(10, 120, 20)); // 9.6 rounds to 10
            Assert.AreEqual(6, SupplierPricing.ComputePrice(10, 80, 20));   // 6.4 rounds to 6
            Assert.AreEqual(14, SupplierPricing.ComputePrice(15, 120, 20)); // 14.4 rounds to 14
            Assert.AreEqual(4, SupplierPricing.ComputePrice(5, 100, 20));
        }

        [Test]
        public void HalvesRoundUp()
        {
            Assert.AreEqual(5, SupplierPricing.ComputePrice(5, 100, 10)); // 4.5 rounds to 5
        }

        [Test]
        public void ADiscountOfOneHundredPercentIsFree()
        {
            Assert.AreEqual(0, SupplierPricing.ComputePrice(25, 120, 100));
        }

        [Test]
        public void OutOfRangeInputsAreClampedAndNeverGiveANegativePrice()
        {
            Assert.AreEqual(0, SupplierPricing.ComputePrice(10, 100, 150)); // discount limited to 100
            Assert.AreEqual(10, SupplierPricing.ComputePrice(10, 100, -20)); // discount limited to 0
            Assert.AreEqual(0, SupplierPricing.ComputePrice(-5, 100, 0));
            Assert.AreEqual(0, SupplierPricing.ComputePrice(0, 120, 0));
        }
    }
}
