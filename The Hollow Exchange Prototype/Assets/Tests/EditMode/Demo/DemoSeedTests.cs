using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>
    /// Phase 16: pins the demo seeds in docs/DemoSeeds.md. If a rule or the seed content changes, these fail and the
    /// document must be updated (search again with DemoSeeds).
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

        [Test]
        public void Seed1_Night1_DiagnosedNeutralisedGear_Triumph()
        {
            var night = DemoSeeds.Play(c.Run, 1, new[] { DemoStep.DiagnoseAndCraft() });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual("Mara", night.Patron);
            Assert.AreEqual("Neutralised Gear", night.Recipe);
            CollectionAssert.AreEqual(new[] { "Neutralising Extract" }, night.Bought);
            Assert.AreEqual(PatronOutcome.Triumph, night.Outcome);
        }

        [Test]
        public void Seed1_Night1_ReinforcedGearWithoutDiagnosing_Survived()
        {
            var night = DemoSeeds.Play(c.Run, 1, new[] { DemoStep.CraftWithoutDiagnosing(c.ReinforcedGear) });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual("Mara", night.Patron);
            CollectionAssert.IsEmpty(night.Bought, "The starting stock covers Reinforced Gear.");
            Assert.AreEqual(PatronOutcome.Survived, night.Outcome);
        }

        [Test]
        public void Seed3_Night2_NeutralisedGearForTheWrongCause_Died()
        {
            var first = DemoSeeds.Play(c.Run, 3, new[] { DemoStep.DiagnoseAndCraft() });
            Assert.AreEqual("Mara", first.Patron);
            Assert.AreEqual("Neutralised Gear", first.Recipe);
            Assert.AreEqual(PatronOutcome.Triumph, first.Outcome);

            var night = DemoSeeds.Play(c.Run, 3,
                new[] { DemoStep.DiagnoseAndCraft(), DemoStep.CraftWithoutDiagnosing(c.NeutralisedGear) });

            Assert.IsTrue(night.Playable, night.Note);
            Assert.AreEqual(2, night.Night);
            Assert.AreEqual("Borin", night.Patron);
            CollectionAssert.AreEqual(new[] { "Iron", "Neutralising Extract" }, night.Bought);
            Assert.AreEqual(PatronOutcome.Died, night.Outcome);
        }
    }
}
