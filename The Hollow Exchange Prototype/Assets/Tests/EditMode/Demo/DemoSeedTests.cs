using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>
    /// Pins the demo seeds in docs/DemoSeeds.md. If a rule or the seed content changes, these fail and the document
    /// must be updated (search again with DemoSeeds).
    /// </summary>
    public sealed class DemoSeedTests
    {
        SeedContent c;

        [SetUp]
        public void Build() => c = SeedContentFactory.BuildInMemory();

        [TearDown]
        public void Destroy()
        {
            foreach (var definition in c.All) UnityEngine.Object.DestroyImmediate(definition);
        }

        DemoStep Reinforced => DemoStep.CraftWithoutDiagnosing(c.ReinforcedGear);
        static DemoStep Diagnose => DemoStep.DiagnoseAndCraft();

        [Test]
        public void Seed1_Night1_DiagnosedNeutralisedGear_Triumph()
        {
            var night = DemoSeeds.Play(c.Run, 1, new[] { Diagnose });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual("Mara", night.Patron);
            Assert.AreEqual("Neutralised Gear", night.Recipe);
            // Extract is not sold: the shop buys Ironwood and makes it at the bench with the starting Leather.
            CollectionAssert.AreEqual(new[] { "Ironwood" }, night.Bought);
            Assert.AreEqual(PatronOutcome.Triumph, night.Outcome);
        }

        [Test]
        public void Seed1_Night1_ReinforcedGearWithoutDiagnosing_TurnsBack()
        {
            var night = DemoSeeds.Play(c.Run, 1, new[] { Reinforced });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual("Mara", night.Patron);
            CollectionAssert.IsEmpty(night.Bought, "The starting stock covers Reinforced Gear.");
            Assert.AreEqual(PatronOutcome.Retreated, night.Outcome);
            StringAssert.Contains("turned back", night.Note);
        }

        [Test]
        public void Seed3_Night3_MaraReturns_AndMakesItThrough()
        {
            var second = DemoSeeds.Play(c.Run, 3, new[] { Reinforced, Diagnose });
            Assert.IsTrue(second.Playable, second.Note);
            Assert.AreEqual("Borin", second.Patron);
            Assert.AreEqual(PatronOutcome.Triumph, second.Outcome);

            var night = DemoSeeds.Play(c.Run, 3, new[] { Reinforced, Diagnose, Diagnose });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual(3, night.Night);
            Assert.AreEqual("Mara", night.Patron);
            Assert.AreEqual(2, night.Visit);
            Assert.AreEqual(PatronOutcome.Survived, night.Outcome, night.Note);
        }

        [Test]
        public void Seed74_Night3_TamsinReturns_WithTheSameWrongGear_AndDies()
        {
            var night = DemoSeeds.Play(c.Run, 74, new[] { Reinforced, Diagnose, Reinforced });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual(3, night.Night);
            Assert.AreEqual("Tamsin", night.Patron);
            Assert.AreEqual(2, night.Visit);
            Assert.AreEqual(PatronOutcome.Died, night.Outcome);
            StringAssert.StartsWith("Tamsin died in Steam Vents.", night.Note);
        }
    }
}
