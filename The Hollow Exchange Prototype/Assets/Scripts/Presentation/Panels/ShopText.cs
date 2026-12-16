using System;
using System.Collections.Generic;
using System.Text;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>Plain-text formatting shared by the shop panels and the debug harness. No rules: it only reads public state.</summary>
    public static class ShopText
    {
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

        /// <summary>The item's stats that are above 0, e.g. "Durability 60, Chemical resistance 10".</summary>
        public static string Stats(CraftedItem item)
        {
            var parts = new List<string>();
            foreach (StatType stat in Enum.GetValues(typeof(StatType)))
            {
                int value = item.GetStat(stat);
                if (value > 0) parts.Add(StatText.Of(stat) + " " + value);
            }
            return parts.Count > 0 ? string.Join(", ", parts) : "no useful stats";
        }

        /// <summary>
        /// What a clue shows: "It shows signs of Chemical" (and others), or "It shows no sign worth following".
        /// With a book style the sign names are coloured as ink (rich text).
        /// </summary>
        public static string SignsOf(EvidenceDefinition evidence, BookStyle style = null)
        {
            var names = new List<string>();
            foreach (var tag in evidence.Tags)
            {
                if (tag == null) continue;
                names.Add(style != null ? "<color=" + BookStyle.InkHex(tag.Color) + "><b>" + tag.DisplayName + "</b></color>" : tag.DisplayName);
            }
            if (names.Count == 0) return "It shows no sign worth following";
            return "It shows signs of " + JoinAnd(names);
        }

        /// <param name="index">The room's position in the patron's whole descent (0 for the first room).</param>
        public static string Room(int index, RoomResult room)
        {
            return "Room " + (index + 1) + ": " + room.RoomName + (room.IsCauseRoom ? " (cause)" : "") +
                   " - " + StatText.Of(room.Stat) + " " + room.ItemStat +
                   (room.KnowledgeBonus != 0 ? " +" + room.KnowledgeBonus + " knowledge" : "") +
                   (room.Variance >= 0 ? " +" : " ") + room.Variance + " variance = " + room.Value +
                   " vs " + room.Threshold + (room.Passed ? "  PASSED" : "  FAILED") +
                   "   Resolve " + room.ResolveAfter;
        }

        /// <summary>The report's opening line: who went, with what, and whether the cause was known.</summary>
        public static string ReportHeader(RavenReport report)
        {
            string from = report.RoomsClearedBefore > 0
                ? " They went back down, starting at room " + (report.RoomsClearedBefore + 1) + "."
                : string.Empty;
            return report.Patron.DisplayName + " took the " + report.Item.Recipe.DisplayName +
                   (report.CauseDiagnosed ? " (cause diagnosed)" : " (cause not diagnosed)") +
                   ". Starting Resolve " + report.StartingResolve + "." + from;
        }

        /// <summary>The report's result line: outcome, gold, Renown and any Discovery.</summary>
        public static string ReportResult(RavenReport report)
        {
            if (report.Outcome == PatronOutcome.Retreated)
                return "Outcome: turned back with " + report.FinalResolve + " Resolve left. No pay until they make it through.";
            return "Outcome: " + report.Outcome + ". Gold +" + report.GoldEarned + ". Renown +" +
                   report.RenownContribution + (report.DiscoveryGranted ? ". Discovery!" : ".");
        }

        /// <summary>What a returning patron says when greeted: where they got to and what stopped them.</summary>
        public static string ReturnGreeting(Encounter encounter)
        {
            var patron = encounter.Patron;
            var progress = patron.Progress;
            string name = patron.Template.DisplayName;
            if (progress == null || progress.StoppedAt == null) return name + ": \"I am back. I need better gear.\"";
            return name + ": \"I am back. I got past " + progress.RoomsCleared + " of " + progress.TotalRooms +
                   " rooms, but " + progress.StoppedAt.DisplayName + " turned me back. " + StatText.Of(progress.StoppedAt.RequiredStat) +
                   " is what I need for that.\"";
        }

        public static string RunSummary(RunSummary summary)
        {
            return summary.Outcome + " after " + summary.NightsPlayed + " night(s). Served " + summary.PatronsServed +
                   ", survived " + summary.PatronsSurvived + ", triumphs " + summary.Triumphs +
                   ", discoveries " + summary.Discoveries + ", deaths " + summary.Deaths +
                   ". Gold " + summary.GoldAtEnd + ". Renown earned " + summary.RenownEarned + ".";
        }

        static string JoinAnd(List<string> items)
        {
            if (items.Count == 1) return items[0];
            return string.Join(", ", items.GetRange(0, items.Count - 1)) + " and " + items[items.Count - 1];
        }
    }
}
