using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Builds a run from a RunSetupDefinition. GameManager uses this, and so do the tests,
    /// so the wiring that ships is the wiring that is tested. The session is returned in the
    /// Boot state; the caller moves it to ShopIdle.
    /// </summary>
    public static class GameRunFactory
    {
        /// <param name="runSetup">The run's content. Null builds an empty run: no gold, stock or commissions.</param>
        /// <param name="totalNights">How many nights the run lasts (1 for the vertical slice).</param>
        public static GameRun Create(RunSetupDefinition runSetup, int totalNights = 1)
        {
            int startingGold = 0;
            IEnumerable<IngredientAmount> startingItems = null;
            IEnumerable<IngredientDefinition> catalogue = null;
            IEnumerable<InsightDefinition> insights = null;
            IEnumerable<RecipeDefinition> recipes = null;
            IEnumerable<CommissionDefinition> commissionRoster = null;

            if (runSetup != null)
            {
                startingGold = runSetup.StartingGold;
                startingItems = runSetup.StartingInventory;
                catalogue = runSetup.SupplierCatalogue;
                insights = runSetup.Insights;
                recipes = runSetup.Recipes;
                commissionRoster = runSetup.Commissions;
            }

            var inventory = new Inventory(startingItems);
            var economy = new Economy(startingGold);
            var supplier = new Supplier(economy, inventory, catalogue);
            var knowledge = new KnowledgeLedger(insights, recipes);
            var crafting = new CraftingService(inventory, knowledge, recipes);
            var reputation = new Reputation();
            var ravenReports = new RavenReportService(economy, reputation, knowledge);

            var services = new GameServices(inventory, economy, supplier, knowledge, crafting, reputation, ravenReports);
            var session = new GameSession(totalNights, services);
            var commissions = new CommissionService(session, commissionRoster);
            return new GameRun(session, commissions);
        }
    }
}
