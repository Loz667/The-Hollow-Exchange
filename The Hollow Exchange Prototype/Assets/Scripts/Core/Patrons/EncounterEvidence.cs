using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// One piece of evidence the player can find in an encounter, with where it comes from. For dialogue evidence,
    /// DialogueLine is what the patron says about it (empty if the template has no line).
    /// </summary>
    public readonly struct EncounterEvidence
    {
        internal EncounterEvidence(EvidenceDefinition evidence, string dialogueLine)
        {
            Evidence = evidence;
            DialogueLine = dialogueLine ?? string.Empty;
        }

        public EvidenceDefinition Evidence { get; }

        /// <summary>Dialogue (talk to the patron) or Inspection (examine the gear).</summary>
        public EvidenceSource Source => Evidence.Source;

        public string DialogueLine { get; }
        public bool HasDialogueLine => DialogueLine.Length > 0;
    }
}
