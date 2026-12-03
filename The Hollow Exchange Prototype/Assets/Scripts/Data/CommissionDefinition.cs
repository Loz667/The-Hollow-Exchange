using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// One customer job. DisplayName is the commission title (e.g. "The Corroded Shield").
    /// Adding a commission means creating one of these assets; no code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Commission")]
    public sealed class CommissionDefinition : DefinitionBase
    {
        [SerializeField] private string customerName = string.Empty;
        [SerializeField, TextArea] private string problemText = string.Empty;
        [SerializeField] private List<StatWeight> statWeights = new List<StatWeight>();
        [SerializeField] private List<OutcomeTier> outcomeTable = new List<OutcomeTier>();
        [SerializeField] private int baseReward;
        [SerializeField, Range(1, 5)] private int difficulty = 1;
        [SerializeField] private List<EvidenceDefinition> newEvidenceOnReport = new List<EvidenceDefinition>();
        [SerializeField] private List<EvidenceDefinition> availableEvidence = new List<EvidenceDefinition>();

        public string CustomerName => customerName;
        public string ProblemText => problemText;

        /// <summary>How much each stat counts toward the item's score.</summary>
        public IReadOnlyList<StatWeight> StatWeights => statWeights;

        /// <summary>Result bands, matched by MinScore.</summary>
        public IReadOnlyList<OutcomeTier> OutcomeTable => outcomeTable;

        public int BaseReward => baseReward;
        public int Difficulty => difficulty;

        /// <summary>Evidence granted by the Raven Report whatever the tier. Tiers can grant more.</summary>
        public IReadOnlyList<EvidenceDefinition> NewEvidenceOnReport => newEvidenceOnReport;

        /// <summary>Evidence that can be found during this commission's investigation.</summary>
        public IReadOnlyList<EvidenceDefinition> AvailableEvidence => availableEvidence;

        internal void Setup(string id, string title, string customer, string problem,
            IEnumerable<StatWeight> weights, IEnumerable<OutcomeTier> tiers, int reward, int difficultyLevel,
            IEnumerable<EvidenceDefinition> reportEvidence = null, IEnumerable<EvidenceDefinition> available = null)
        {
            SetIdentity(id, title);
            customerName = customer;
            problemText = problem;
            statWeights = new List<StatWeight>(weights ?? new StatWeight[0]);
            outcomeTable = new List<OutcomeTier>(tiers ?? new OutcomeTier[0]);
            baseReward = reward;
            difficulty = difficultyLevel;
            newEvidenceOnReport = new List<EvidenceDefinition>(reportEvidence ?? new EvidenceDefinition[0]);
            availableEvidence = new List<EvidenceDefinition>(available ?? new EvidenceDefinition[0]);
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(customerName)) report.Warning(this, "CustomerName is empty.");
            if (string.IsNullOrWhiteSpace(problemText)) report.Warning(this, "ProblemText is empty.");
            if (baseReward < 0) report.Error(this, "BaseReward is negative.");
            if (difficulty < 1 || difficulty > 5) report.Warning(this, "Difficulty " + difficulty + " is outside 1-5.");

            report.CheckReferences(this, "NewEvidenceOnReport", newEvidenceOnReport);
            report.CheckReferences(this, "AvailableEvidence", availableEvidence);

            ValidateWeights(report);
            ValidateOutcomeTable(report);
        }

        void ValidateWeights(ValidationReport report)
        {
            if (statWeights.Count == 0)
            {
                report.Error(this, "StatWeights is empty, so every item would score 0.");
                return;
            }

            var seen = new HashSet<StatType>();
            float sum = 0f;
            foreach (var w in statWeights)
            {
                if (!seen.Add(w.Stat)) report.Error(this, "Stat " + w.Stat + " has more than one weight.");
                if (w.Weight < 0f) report.Error(this, "Weight for " + w.Stat + " is negative.");
                sum += w.Weight;
            }

            if (Mathf.Abs(sum - 1f) > 0.001f)
                report.Warning(this, "StatWeights sum to " + sum.ToString("0.###") + "; a sum of 1 keeps scores on a 0-100 scale.");
        }

        void ValidateOutcomeTable(ValidationReport report)
        {
            if (outcomeTable.Count == 0)
            {
                report.Error(this, "OutcomeTable is empty.");
                return;
            }

            var seenScores = new HashSet<int>();
            int lowest = int.MaxValue;
            for (int i = 0; i < outcomeTable.Count; i++)
            {
                outcomeTable[i].Validate(report, this, i);
                if (!seenScores.Add(outcomeTable[i].MinScore))
                    report.Error(this, "OutcomeTable[" + i + "] repeats MinScore " + outcomeTable[i].MinScore + ".");
                if (outcomeTable[i].MinScore < lowest) lowest = outcomeTable[i].MinScore;
            }

            if (lowest > 0) report.Error(this, "No tier has MinScore 0, so low scores match no outcome.");
        }
    }
}
