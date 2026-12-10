using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Tonight's patron and the evidence the player can find. The cause is hidden: outside Core it can only be read
    /// through TryGetDiagnosedCause, which succeeds once the ledger holds the cause's diagnosis insight (unlocked
    /// for this patron or an earlier one this run). Immutable.
    /// </summary>
    public sealed class Encounter
    {
        readonly EncounterEvidence[] evidence;

        internal Encounter(PatronInstance patron, CauseDefinition cause, EncounterEvidence[] evidence)
        {
            Patron = patron;
            Cause = cause;
            this.evidence = evidence;
        }

        public PatronInstance Patron { get; }

        /// <summary>Everything the player can find, in a seeded order.</summary>
        public IReadOnlyList<EncounterEvidence> Evidence => evidence;

        /// <summary>The hidden cause. Core only (the descent needs it); the UI must use TryGetDiagnosedCause.</summary>
        internal CauseDefinition Cause { get; }

        /// <summary>The evidence that comes from one source, in list order.</summary>
        public IReadOnlyList<EncounterEvidence> GetEvidenceFrom(EvidenceSource source)
        {
            var result = new List<EncounterEvidence>();
            foreach (var entry in evidence)
                if (entry.Source == source) result.Add(entry);
            return result;
        }

        public bool Contains(EvidenceDefinition item)
        {
            if (item == null) return false;
            foreach (var entry in evidence)
                if (entry.Evidence == item) return true;
            return false;
        }

        /// <summary>True once the ledger holds the cause's diagnosis insight.</summary>
        public bool IsDiagnosed(KnowledgeLedger ledger)
        {
            return ledger != null && Cause.DiagnosisInsight != null && ledger.HasInsight(Cause.DiagnosisInsight);
        }

        /// <summary>Reveals the cause once it is diagnosed; otherwise returns false and null.</summary>
        public bool TryGetDiagnosedCause(KnowledgeLedger ledger, out CauseDefinition cause)
        {
            cause = IsDiagnosed(ledger) ? Cause : null;
            return cause != null;
        }
    }
}
