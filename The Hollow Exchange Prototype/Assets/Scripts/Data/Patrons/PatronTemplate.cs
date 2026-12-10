using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// A kind of patron. Each night's patron is an instance made from a template, with a cause drawn
    /// from AllowedCauses. Dialogue lines are keyed by evidence reference.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Patron Template")]
    public sealed class PatronTemplate : DefinitionBase
    {
        [SerializeField] private string archetype = string.Empty;
        [SerializeField] private string gearName = string.Empty;
        [SerializeField, TextArea] private string problemText = string.Empty;
        [SerializeField] private List<CauseDefinition> allowedCauses = new List<CauseDefinition>();
        [SerializeField] private int baseReward;
        [SerializeField] private int startingResolve = 3;
        [SerializeField] private List<DialogueLine> dialogueLines = new List<DialogueLine>();

        public string Archetype => archetype;
        public string GearName => gearName;

        /// <summary>What the patron says on arrival.</summary>
        public string ProblemText => problemText;

        public IReadOnlyList<CauseDefinition> AllowedCauses => allowedCauses;
        public int BaseReward => baseReward;
        public int StartingResolve => startingResolve;
        public IReadOnlyList<DialogueLine> DialogueLines => dialogueLines;

        /// <summary>Finds what this patron says about a piece of evidence.</summary>
        public bool TryGetLine(EvidenceDefinition evidence, out string line)
        {
            foreach (var entry in dialogueLines)
            {
                if (entry.Evidence == evidence && evidence != null)
                {
                    line = entry.Line;
                    return true;
                }
            }
            line = string.Empty;
            return false;
        }

        internal void Setup(string id, string displayName, string archetypeName, string gear, string problem,
            IEnumerable<CauseDefinition> causes, int reward, int resolve, IEnumerable<DialogueLine> lines = null)
        {
            SetIdentity(id, displayName);
            archetype = archetypeName;
            gearName = gear;
            problemText = problem;
            allowedCauses = new List<CauseDefinition>(causes ?? new CauseDefinition[0]);
            baseReward = reward;
            startingResolve = resolve;
            dialogueLines = new List<DialogueLine>(lines ?? new DialogueLine[0]);
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(archetype)) report.Warning(this, "Archetype is empty.");
            if (string.IsNullOrWhiteSpace(gearName)) report.Warning(this, "GearName is empty.");
            if (string.IsNullOrWhiteSpace(problemText)) report.Warning(this, "ProblemText is empty.");
            if (allowedCauses.Count == 0) report.Error(this, "AllowedCauses is empty.");
            report.CheckReferences(this, "AllowedCauses", allowedCauses);
            if (baseReward < 0) report.Error(this, "BaseReward is negative.");
            if (startingResolve < 1) report.Error(this, "StartingResolve must be at least 1.");

            var seen = new HashSet<EvidenceDefinition>();
            for (int i = 0; i < dialogueLines.Count; i++)
            {
                var entry = dialogueLines[i];
                report.CheckReference(this, "DialogueLines[" + i + "].Evidence", entry.Evidence);
                if (string.IsNullOrWhiteSpace(entry.Line)) report.Warning(this, "DialogueLines[" + i + "] has no line.");
                if (entry.Evidence != null && !seen.Add(entry.Evidence))
                    report.Warning(this, "More than one line for evidence '" + entry.Evidence.Id + "'.");
            }

            CheckDialogueCoverage(report);
        }

        void CheckDialogueCoverage(ValidationReport report)
        {
            foreach (var cause in allowedCauses)
            {
                if (cause == null) continue;
                foreach (var e in cause.CoreEvidence)
                    if (NeedsLine(e))
                        report.Error(this, "Cause '" + cause.Id + "' core evidence '" + e.Id + "' comes from dialogue, but this patron has no line for it.");
                foreach (var e in cause.OptionalEvidence)
                    if (NeedsLine(e))
                        report.Warning(this, "Cause '" + cause.Id + "' optional evidence '" + e.Id + "' comes from dialogue, but this patron has no line for it.");
            }
        }

        bool NeedsLine(EvidenceDefinition evidence)
        {
            return evidence != null && evidence.Source == EvidenceSource.Dialogue && !TryGetLine(evidence, out _);
        }
    }
}
