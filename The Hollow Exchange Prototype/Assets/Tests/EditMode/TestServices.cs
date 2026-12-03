using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>Builds a complete, empty set of services for tests that just need a valid session.</summary>
    public static class TestServices
    {
        public static GameServices Create()
        {
            var inventory = new Inventory();
            var economy = new Economy();
            var supplier = new Supplier(economy, inventory, null);
            var knowledge = new KnowledgeLedger(null, null);
            var crafting = new CraftingService(inventory, knowledge, null);
            var reputation = new Reputation();
            var ravenReports = new RavenReportService(economy, reputation, knowledge);
            return new GameServices(inventory, economy, supplier, knowledge, crafting, reputation, ravenReports);
        }
    }
}
