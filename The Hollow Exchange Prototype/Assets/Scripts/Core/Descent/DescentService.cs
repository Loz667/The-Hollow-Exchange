using System;
using System.Collections.Generic;

namespace HollowExchange.Core
{
    /// <summary>
    /// Sends the night's patron into the Hollow with a crafted item. Send simulates the descent with the run's
    /// DescentVariance stream and applies the report at once: pays the gold, records the patron result (which is how
    /// deaths are counted), grants the clue evidence to the ledger, sets the patron's Fate, then raises
    /// OnRavenReportReady. A refusal changes nothing. Plain C#.
    /// </summary>
    public sealed class DescentService
    {
        readonly RunState state;
        readonly Economy economy;
        readonly KnowledgeLedger ledger;
        readonly HashSet<CraftedItem> usedItems = new HashSet<CraftedItem>();

        /// <summary>Raised after a report has been fully applied.</summary>
        public event Action<RavenReport> OnRavenReportReady;

        public DescentService(RunState state, Economy economy, KnowledgeLedger ledger)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        }

        /// <summary>The most recent report, or null before the first patron is sent.</summary>
        public RavenReport LastReport { get; private set; }

        public SendResult Send(Encounter encounter, CraftedItem item)
        {
            if (encounter == null) return SendResult.Fail(SendFailure.NoEncounter, "There is no patron to send.");
            if (item == null) return SendResult.Fail(SendFailure.NoItem, "Craft an item before sending the patron.");
            if (encounter.Patron.Fate.HasValue)
                return SendResult.Fail(SendFailure.AlreadySent, encounter.Patron.Template.DisplayName + " has already been sent.");
            if (usedItems.Contains(item))
                return SendResult.Fail(SendFailure.ItemAlreadyUsed, "That item has already gone into the Hollow.");

            var report = DescentSimulator.Simulate(state.Definition, encounter.Patron.Template, encounter.Cause, item,
                ledger.GetInsights(), state.Modifiers, encounter.Patron.NightIndex,
                state.Streams.Get(RandomPurpose.DescentVariance));

            Apply(encounter, item, report);
            return SendResult.Sent(report);
        }

        void Apply(Encounter encounter, CraftedItem item, RavenReport report)
        {
            usedItems.Add(item);
            encounter.Patron.Fate = report.Outcome;

            if (report.GoldEarned > 0)
                economy.Earn(report.GoldEarned, encounter.Patron.Template.DisplayName + " paid (" + report.Outcome + ")");

            state.RecordPatronResult(new PatronResult(report.PatronIndex, report.Patron, report.Cause, report.Outcome,
                report.GoldEarned, report.RenownContribution, report.DiscoveryGranted));

            foreach (var clue in report.ClueEvidence) ledger.CollectEvidence(clue);

            LastReport = report;
            OnRavenReportReady?.Invoke(report);
        }
    }
}
