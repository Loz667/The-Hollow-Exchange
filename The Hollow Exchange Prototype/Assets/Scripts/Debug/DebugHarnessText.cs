using System.Collections.Generic;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.Presentation;

namespace HollowExchange.DebugHarness
{
    /// <summary>Plain-text formatting for the debug harness. No rules: it only reads public state. Shared lines come from ShopText.</summary>
    public static class DebugHarnessText
    {
        /// <summary>The always-visible line: night, gold, deaths, seed and modifiers.</summary>
        public static string StatusLine(RunSession session)
        {
            var s = session.State;
            var m = s.Modifiers;
            return "Night " + s.NightNumber + "/" + s.Definition.PatronCount +
                   "   Gold " + session.Economy.Gold +
                   "   Deaths " + s.Deaths + "/" + s.Definition.MaxPatronDeaths +
                   "   Seed " + session.Seed +
                   "   State " + session.CurrentState +
                   "   Discount " + m.SupplierDiscountPercent + "%  Knowledge +" + m.KnowledgeBonus +
                   "  Resolve +" + m.PatronResolve;
        }

        public static string Amounts(IReadOnlyList<IngredientAmount> amounts) => ShopText.Amounts(amounts);

        public static string Stats(CraftedItem item) => ShopText.Stats(item);

        public static string Room(int index, RoomResult room) => ShopText.Room(index, room);

        public static string RunSummary(RunSummary summary) => ShopText.RunSummary(summary);
    }
}
