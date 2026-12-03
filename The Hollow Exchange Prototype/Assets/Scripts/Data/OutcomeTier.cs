using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// One result band of a commission. The Raven Report uses the highest tier whose
    /// MinScore is at or below the item's score.
    /// </summary>
    [Serializable]
    public struct OutcomeTier
    {
        static readonly EvidenceDefinition[] NoEvidence = new EvidenceDefinition[0];

        [SerializeField] private string name;
        [SerializeField] private int minScore;
        [SerializeField, TextArea] private string reportText;
        [SerializeField] private int reputationDelta;
        [SerializeField] private int goldBonus;
        [SerializeField] private List<EvidenceDefinition> newEvidenceGranted;

        public OutcomeTier(string name, int minScore, string reportText, int reputationDelta,
            int goldBonus, IEnumerable<EvidenceDefinition> newEvidenceGranted)
        {
            this.name = name;
            this.minScore = minScore;
            this.reportText = reportText;
            this.reputationDelta = reputationDelta;
            this.goldBonus = goldBonus;
            this.newEvidenceGranted = newEvidenceGranted == null
                ? new List<EvidenceDefinition>()
                : new List<EvidenceDefinition>(newEvidenceGranted);
        }

        public string Name => name;
        public int MinScore => minScore;
        public string ReportText => reportText;
        public int ReputationDelta => reputationDelta;
        public int GoldBonus => goldBonus;
        public IReadOnlyList<EvidenceDefinition> NewEvidenceGranted =>
            (IReadOnlyList<EvidenceDefinition>)newEvidenceGranted ?? NoEvidence;

        internal void Validate(ValidationReport report, UnityEngine.Object context, int index)
        {
            string where = "OutcomeTable[" + index + "]";
            if (string.IsNullOrWhiteSpace(name)) report.Warning(context, where + ": tier Name is empty.");
            if (minScore < 0 || minScore > 100) report.Error(context, where + ": MinScore " + minScore + " is outside 0-100.");
            if (string.IsNullOrWhiteSpace(reportText)) report.Warning(context, where + ": ReportText is empty.");
            report.CheckReferences(context, where + ".NewEvidenceGranted", NewEvidenceGranted);
        }
    }
}
