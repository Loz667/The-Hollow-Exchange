using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.DebugHarness;

namespace HollowExchange.Tests
{
    public class DebugSummaryTests : ContentTestBase
    {
        IngredientDefinition iron;
        Economy economy;
        Inventory inventory;
        KnowledgeLedger knowledge;
        Reputation reputation;
        RavenReportService ravenReports;
        GameSession session;

        [SetUp]
        public void SetUp()
        {
            iron = MakeIngredient("iron", 10, 40, 0);

            inventory = new Inventory();
            economy = new Economy(80);
            var supplier = new Supplier(economy, inventory, null);
            knowledge = new KnowledgeLedger(null, null);
            var crafting = new CraftingService(inventory, knowledge, null);
            reputation = new Reputation();
            ravenReports = new RavenReportService(economy, reputation, knowledge);
            var services = new GameServices(inventory, economy, supplier, knowledge, crafting, reputation, ravenReports);

            session = new GameSession(1, services);
            session.StateMachine.TryTransition(GameState.ShopIdle);
        }

        [Test]
        public void SummaryShowsStateNightGoldReputationAndNoCommission()
        {
            var text = DebugSummary.Build(session, null);

            StringAssert.Contains("State: ShopIdle", text);
            StringAssert.Contains("Night 1/1", text);
            StringAssert.Contains("Gold: 80", text);
            StringAssert.Contains("Reputation: 0", text);
            StringAssert.Contains("Commission: none", text);
            StringAssert.Contains("Crafted item: none", text);
        }

        [Test]
        public void SummaryListsInventoryEvidenceAndInsights()
        {
            var corrosion = MakeEvidence("corrosion");
            var strap = MakeEvidence("strap_decay");
            var chemical = MakeInsight("chemical_damage", new[] { corrosion, strap });
            var ledger = new KnowledgeLedger(new[] { chemical }, null);
            var richSession = new GameSession(1, new GameServices(inventory, economy, new Supplier(economy, inventory, null),
                ledger, new CraftingService(inventory, ledger, null), reputation, new RavenReportService(economy, reputation, ledger)));

            inventory.Add(iron, 2);
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap, EvidenceStatus.Suspected);

            var text = DebugSummary.Build(richSession, null);

            StringAssert.Contains("iron x2", text);
            StringAssert.Contains("corrosion (Confirmed)", text);
            StringAssert.Contains("strap_decay (Suspected)", text);
            StringAssert.Contains("Insights: none", text);

            ledger.CollectEvidence(strap, EvidenceStatus.Confirmed);
            ledger.LinkEvidence(corrosion, strap);
            StringAssert.Contains("Insights: chemical_damage", DebugSummary.Build(richSession, null));
        }

        [Test]
        public void ReportDescriptionIncludesTierScoreGoldReputationAndEvidence()
        {
            var sample = MakeEvidence("blue_mineral_sample");
            var recipe = MakeRecipeWith("strong_shield", null, new IngredientAmount(iron, 1));
            var tiers = new[] { new OutcomeTier("Strong Success", 0, "It reacted.", 2, 20, new[] { sample }) };
            var commission = MakeCommission("test", new[] { new StatWeight(StatType.Durability, 2f) }, tiers, 60);
            var item = new CraftedItem(recipe, recipe.RequiredIngredients);

            var report = ravenReports.Preview(commission, item).Report;
            var text = DebugSummary.DescribeReport(report);

            StringAssert.Contains("Strong Success", text);
            StringAssert.Contains("Score: 80", text); // iron durability 40 x weight 2
            StringAssert.Contains("Gold: +80", text);
            StringAssert.Contains("Reputation: +2", text);
            StringAssert.Contains("blue_mineral_sample", text);
        }

        [Test]
        public void MissingReportIsDescribedWithoutThrowing()
        {
            Assert.AreEqual("No report yet.", DebugSummary.DescribeReport(null));
        }
    }
}
