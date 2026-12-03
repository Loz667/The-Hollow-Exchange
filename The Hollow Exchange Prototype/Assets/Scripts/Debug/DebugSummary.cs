using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.DebugHarness
{
    /// <summary>Builds the plain-text readouts shown by the debug panel. Pure functions so they can be tested.</summary>
    public static class DebugSummary
    {
        /// <summary>A multi-line status: state, night, commission, gold, reputation, stock, knowledge and item.</summary>
        public static string Build(GameSession session, CommissionService commissions)
        {
            var sb = new StringBuilder();
            sb.AppendLine("State: " + session.StateMachine.Current + "  |  Night " + session.NightNumber + "/" + session.TotalNights);

            var commission = session.CurrentCommission;
            sb.AppendLine("Commission: " + (commission == null ? "none" : commission.DisplayName + " (" + commission.CustomerName + ")"));
            sb.AppendLine("Gold: " + session.Economy.Gold + "  |  Reputation: " + session.Reputation.Value);

            sb.AppendLine("Inventory: " + Join(session.Inventory.GetAll().Select(a => a.Ingredient.DisplayName + " x" + a.Count)));
            sb.AppendLine("Evidence: " + Join(session.Knowledge.GetEvidence()
                .Select(e => e.DisplayName + " (" + session.Knowledge.GetStatus(e) + ")")));
            sb.AppendLine("Insights: " + Join(session.Knowledge.GetInsights().Select(i => i.DisplayName)));
            sb.AppendLine("Recipes unlocked: " + Join(session.Knowledge.GetUnlockedRecipes().Select(r => r.DisplayName)));

            var item = commissions == null ? null : commissions.CurrentItem;
            sb.Append("Crafted item: " + (item == null ? "none" : item.Name + " (" + DescribeStats(item.Stats) + ")"));
            return sb.ToString();
        }

        /// <summary>A multi-line explanation of a Raven Report, including where the score came from.</summary>
        public static string DescribeReport(RavenReport report)
        {
            if (report == null) return "No report yet.";

            var breakdown = string.Join(" + ", report.Breakdown.Select(b =>
                b.Stat + " " + b.ItemValue + " x " + b.Weight.ToString("0.##", CultureInfo.InvariantCulture)));

            var sb = new StringBuilder();
            sb.AppendLine("Raven Report for " + report.CustomerName + ": " + report.TierName);
            sb.AppendLine(report.ReportText);
            sb.AppendLine("Item: " + report.Item.Name + " (" + DescribeStats(report.Item.Stats) + ")");
            sb.AppendLine("Score: " + report.Score + " (raw " + report.RawScore.ToString("0.##", CultureInfo.InvariantCulture) + ") = " + breakdown);
            sb.AppendLine("Gold: +" + report.GoldReward + "  |  Reputation: " + report.ReputationDelta.ToString("+#;-#;0", CultureInfo.InvariantCulture));
            sb.Append("New evidence: " + Join(report.NewEvidence.Select(e => e.DisplayName)));
            return sb.ToString();
        }

        public static string DescribeStats(IEnumerable<StatValue> stats)
        {
            return string.Join(", ", stats.Select(s => s.Stat + " " + s.Value));
        }

        static string Join(IEnumerable<string> items)
        {
            var list = items.ToList();
            return list.Count == 0 ? "none" : string.Join(", ", list);
        }
    }
}
