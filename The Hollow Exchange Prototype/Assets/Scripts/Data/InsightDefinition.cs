using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// A deduction made from evidence. Unlocks when all RequiredEvidence is collected.
    /// If AdditionalEvidence is also collected, the insight upgrades into UpgradeInsight.
    /// An upgrade insight has no RequiredEvidence of its own; it is reached through its base insight.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Insight")]
    public sealed class InsightDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private List<EvidenceDefinition> requiredEvidence = new List<EvidenceDefinition>();
        [SerializeField] private List<EvidenceDefinition> additionalEvidence = new List<EvidenceDefinition>();
        [SerializeField] private InsightDefinition upgradeInsight;
        [SerializeField] private List<RecipeDefinition> unlockedRecipes = new List<RecipeDefinition>();

        public string Description => description;
        public IReadOnlyList<EvidenceDefinition> RequiredEvidence => requiredEvidence;
        public IReadOnlyList<EvidenceDefinition> AdditionalEvidence => additionalEvidence;
        public InsightDefinition UpgradeInsight => upgradeInsight;

        /// <summary>Recipes this insight unlocks. RecipeDefinition.UnlockInsight is the source of truth; this list must agree with it.</summary>
        public IReadOnlyList<RecipeDefinition> UnlockedRecipes => unlockedRecipes;

        internal void Setup(string id, string displayName, string text,
            IEnumerable<EvidenceDefinition> required, IEnumerable<EvidenceDefinition> additional = null,
            InsightDefinition upgrade = null)
        {
            SetIdentity(id, displayName);
            description = text;
            requiredEvidence = new List<EvidenceDefinition>(required ?? new EvidenceDefinition[0]);
            additionalEvidence = new List<EvidenceDefinition>(additional ?? new EvidenceDefinition[0]);
            upgradeInsight = upgrade;
        }

        internal void SetUnlockedRecipes(IEnumerable<RecipeDefinition> recipes)
        {
            unlockedRecipes = new List<RecipeDefinition>(recipes ?? new RecipeDefinition[0]);
        }

        internal void SetUpgradeInsight(InsightDefinition upgrade)
        {
            upgradeInsight = upgrade;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(description)) report.Warning(this, "Description is empty.");

            report.CheckReferences(this, "RequiredEvidence", requiredEvidence);
            report.CheckReferences(this, "AdditionalEvidence", additionalEvidence);
            report.CheckReferences(this, "UnlockedRecipes", unlockedRecipes);

            if (upgradeInsight == this) report.Error(this, "UpgradeInsight points to itself.");
            if (upgradeInsight != null && additionalEvidence.Count == 0)
                report.Error(this, "UpgradeInsight is set but AdditionalEvidence is empty, so the upgrade can never trigger.");
            if (upgradeInsight == null && additionalEvidence.Count > 0)
                report.Warning(this, "AdditionalEvidence is set but there is no UpgradeInsight, so it has no effect.");
        }
    }
}
