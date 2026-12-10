using System.Collections.Generic;
using System.Text;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.DebugHarness
{
    /// <summary>Plain-text formatting for the debug harness. No rules: it only reads public state.</summary>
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

        public static string Amounts(IReadOnlyList<IngredientAmount> amounts)
        {
            if (amounts == null || amounts.Count == 0) return "nothing";
            var sb = new StringBuilder();
            for (int i = 0; i < amounts.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(amounts[i].Count).Append(' ').Append(amounts[i].Ingredient.DisplayName);
            }
            return sb.ToString();
        }

        public static string Stats(CraftedItem item)
        {
            return StatText.Of(StatType.Durability) + " " + item.GetStat(StatType.Durability) + ", " +
                   StatText.Of(StatType.ChemicalResistance) + " " + item.GetStat(StatType.ChemicalResistance) + ", " +
                   StatText.Of(StatType.Stability) + " " + item.GetStat(StatType.Stability);
        }

        public static string Room(int index, RoomResult room)
        {
            return "Room " + (index + 1) + ": " + room.RoomName + (room.IsCauseRoom ? " (cause)" : "") +
                   " - " + StatText.Of(room.Stat) + " " + room.ItemStat +
                   (room.KnowledgeBonus != 0 ? " +" + room.KnowledgeBonus + " knowledge" : "") +
                   (room.Variance >= 0 ? " +" : " ") + room.Variance + " variance = " + room.Value +
                   " vs " + room.Threshold + (room.Passed ? "  PASSED" : "  FAILED") +
                   "   Resolve " + room.ResolveAfter;
        }

        public static string RunSummary(RunSummary summary)
        {
            return summary.Outcome + " after " + summary.NightsPlayed + " night(s). Served " + summary.PatronsServed +
                   ", survived " + summary.PatronsSurvived + ", triumphs " + summary.Triumphs +
                   ", discoveries " + summary.Discoveries + ", deaths " + summary.Deaths +
                   ". Gold " + summary.GoldAtEnd + ". Renown earned " + summary.RenownEarned + ".";
        }
    }
}
