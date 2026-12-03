using System;

namespace HollowExchange.Core
{
    /// <summary>
    /// The services a run needs, bundled so GameSession's constructor stays small as phases add more.
    /// GameManager builds one of these and hands it to the session. All members are required.
    /// </summary>
    public sealed class GameServices
    {
        public GameServices(Inventory inventory, Economy economy, Supplier supplier, KnowledgeLedger knowledge,
            CraftingService crafting, Reputation reputation, RavenReportService ravenReports)
        {
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            Supplier = supplier ?? throw new ArgumentNullException(nameof(supplier));
            Knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
            Crafting = crafting ?? throw new ArgumentNullException(nameof(crafting));
            Reputation = reputation ?? throw new ArgumentNullException(nameof(reputation));
            RavenReports = ravenReports ?? throw new ArgumentNullException(nameof(ravenReports));
        }

        public Inventory Inventory { get; }
        public Economy Economy { get; }
        public Supplier Supplier { get; }
        public KnowledgeLedger Knowledge { get; }
        public CraftingService Crafting { get; }
        public Reputation Reputation { get; }
        public RavenReportService RavenReports { get; }
    }
}
