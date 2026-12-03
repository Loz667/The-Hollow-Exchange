using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>Builds the seed content in memory and gives tests helpers to play Mara's commission.</summary>
    public abstract class SeedTestBase
    {
        protected MemoryAssetSource Source;
        protected SeedContent Seed;

        [SetUp]
        public void BuildSeed()
        {
            Source = new MemoryAssetSource();
            Seed = SeedContentBuilder.Build(Source);
        }

        [TearDown]
        public void DestroySeed()
        {
            Source.DestroyAll();
        }

        /// <summary>A fresh run built from the seed setup, already in the ShopIdle state.</summary>
        protected GameRun StartRun()
        {
            var run = GameRunFactory.Create(Seed.RunSetup, 1);
            Assert.IsTrue(run.Session.StateMachine.TryTransition(GameState.ShopIdle));
            return run;
        }

        /// <summary>Calls Mara in and accepts the commission.</summary>
        protected static void StartCommission(GameRun run)
        {
            Assert.IsTrue(run.Commissions.CallNextCustomer().Success);
            Assert.IsTrue(run.Commissions.Accept().Success);
        }

        /// <summary>Confirms the two main clues and links them into Chemical Damage.</summary>
        protected void UnlockChemicalDamage(GameRun run)
        {
            run.Session.Knowledge.CollectEvidence(Seed.Corrosion);
            run.Session.Knowledge.CollectEvidence(Seed.StrapDecay);
            Assert.AreEqual(InsightOutcome.Unlocked, run.Session.Knowledge.LinkEvidence(Seed.Corrosion, Seed.StrapDecay).Outcome);
        }

        /// <summary>Goes to crafting, crafts the recipe, delivers it and receives the report.</summary>
        protected static RavenReport CraftAndDeliver(GameRun run, HollowExchange.Data.RecipeDefinition recipe)
        {
            Assert.IsTrue(run.Commissions.BeginCrafting().Success);

            var craft = run.Session.Crafting.Craft(recipe);
            Assert.IsTrue(craft.Success, craft.Message);

            Assert.IsTrue(run.Commissions.Deliver().Success);
            var received = run.Commissions.ReceiveRavenReport();
            Assert.IsTrue(received.Success, received.Message);
            return received.Report;
        }
    }
}
