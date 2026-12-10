using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// A deduction. The player unlocks it by proposing evidence that satisfies ALL of its rules.
    /// RecipeDefinition.UnlockInsight is the source of truth for which recipes it unlocks; UnlockedRecipes
    /// and DiagnosesCause must agree with the recipes and causes that point back at it.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Insight")]
    public sealed class InsightDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private List<InsightRule> rules = new List<InsightRule>();
        [SerializeField] private List<RecipeDefinition> unlockedRecipes = new List<RecipeDefinition>();
        [SerializeField] private CauseDefinition diagnosesCause;

        public string Description => description;
        public IReadOnlyList<InsightRule> Rules => rules;
        public IReadOnlyList<RecipeDefinition> UnlockedRecipes => unlockedRecipes;

        /// <summary>The cause this insight diagnoses, if any. CauseDefinition.DiagnosisInsight must point back here.</summary>
        public CauseDefinition DiagnosesCause => diagnosesCause;

        /// <summary>True if the evidence satisfies every rule, with each piece of evidence used for at most one rule.</summary>
        public bool IsSatisfiedBy(IEnumerable<EvidenceDefinition> proposed)
        {
            return InsightMatcher.IsSatisfied(rules, proposed);
        }

        internal void Setup(string id, string displayName, string text, IEnumerable<InsightRule> ruleList,
            CauseDefinition diagnoses = null)
        {
            SetIdentity(id, displayName);
            description = text;
            rules = new List<InsightRule>(ruleList ?? new InsightRule[0]);
            diagnosesCause = diagnoses;
        }

        internal void SetUnlockedRecipes(IEnumerable<RecipeDefinition> recipes)
        {
            unlockedRecipes = new List<RecipeDefinition>(recipes ?? new RecipeDefinition[0]);
        }

        internal void SetDiagnosesCause(CauseDefinition cause)
        {
            diagnosesCause = cause;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(description)) report.Warning(this, "Description is empty.");
            if (rules.Count == 0) report.Error(this, "Insight has no Rules, so it can never be unlocked.");
            for (int i = 0; i < rules.Count; i++) rules[i].Validate(report, this, i);
            report.CheckReferences(this, "UnlockedRecipes", unlockedRecipes);
        }
    }
}
