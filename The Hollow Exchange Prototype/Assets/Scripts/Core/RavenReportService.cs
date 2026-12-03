using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Scores a delivered item, builds the Raven Report and applies it: pays gold, changes
    /// reputation and grants evidence. Deliver is all-or-nothing and does not remember
    /// earlier deliveries, so the commission flow must deliver each commission only once.
    /// </summary>
    public sealed class RavenReportService
    {
        readonly Economy economy;
        readonly Reputation reputation;
        readonly KnowledgeLedger knowledge;

        /// <summary>Raised after a report has been applied, so handlers see the updated gold, reputation and knowledge.</summary>
        public event Action<RavenReport> OnRavenReportReady;

        public RavenReportService(Economy economy, Reputation reputation, KnowledgeLedger knowledge)
        {
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.reputation = reputation ?? throw new ArgumentNullException(nameof(reputation));
            this.knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
        }

        /// <summary>Builds the report without changing anything (for debugging or a "what if" display).</summary>
        public RavenReportResult Preview(CommissionDefinition commission, CraftedItem item)
        {
            return Build(commission, item);
        }

        /// <summary>
        /// Builds the report and applies it. Gold is paid first; if that fails nothing else changes.
        /// Then reputation changes, evidence is granted as Confirmed, and OnRavenReportReady fires.
        /// </summary>
        public RavenReportResult Deliver(CommissionDefinition commission, CraftedItem item)
        {
            var built = Build(commission, item);
            if (!built.Success) return built;

            var report = built.Report;

            if (report.GoldReward > 0)
            {
                var payment = economy.Earn(report.GoldReward, "Delivered " + report.Item.Name + " to " + report.CustomerName + " (" + report.TierName + ")");
                if (!payment.Success) return RavenReportResult.Failed(ReportFailure.PaymentFailed, payment.Message);
            }

            reputation.Change(report.ReputationDelta);
            foreach (var evidence in report.NewEvidence)
                knowledge.CollectEvidence(evidence, EvidenceStatus.Confirmed);

            OnRavenReportReady?.Invoke(report);
            return built;
        }

        static RavenReportResult Build(CommissionDefinition commission, CraftedItem item)
        {
            if (commission == null)
                return RavenReportResult.Failed(ReportFailure.InvalidCommission, "No commission given.");
            if (item == null)
                return RavenReportResult.Failed(ReportFailure.InvalidItem, "No item given.");

            var evaluation = OutcomeCalculator.Evaluate(commission, item);
            if (!evaluation.HasTier)
                return RavenReportResult.Failed(ReportFailure.NoMatchingTier,
                    "The commission has no outcome for a score of " + evaluation.Score + ".");

            var tier = evaluation.Tier;
            long payment = (long)commission.BaseReward + tier.GoldBonus;
            int goldReward = (int)Math.Max(0, Math.Min(int.MaxValue, payment));

            var evidence = new List<EvidenceDefinition>();
            foreach (var granted in tier.NewEvidenceGranted)
                if (granted != null && !evidence.Contains(granted)) evidence.Add(granted);
            foreach (var granted in commission.NewEvidenceOnReport)
                if (granted != null && !evidence.Contains(granted)) evidence.Add(granted);

            var report = new RavenReport(commission, ItemSummary.From(item), evaluation.Score, evaluation.RawScore,
                evaluation.Breakdown, tier, goldReward, evidence);
            return RavenReportResult.Succeeded(report);
        }
    }
}
