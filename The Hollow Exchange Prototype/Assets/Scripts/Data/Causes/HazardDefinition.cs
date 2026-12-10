using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>A room of the descent. The gear's RequiredStat is tested against BaseThreshold.</summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Hazard")]
    public sealed class HazardDefinition : DefinitionBase
    {
        [SerializeField] private StatType requiredStat;
        [SerializeField] private int baseThreshold;
        [SerializeField, TextArea] private string flavourText = string.Empty;

        public StatType RequiredStat => requiredStat;
        public int BaseThreshold => baseThreshold;
        public string FlavourText => flavourText;

        internal void Setup(string id, string displayName, StatType stat, int threshold, string flavour)
        {
            SetIdentity(id, displayName);
            requiredStat = stat;
            baseThreshold = threshold;
            flavourText = flavour;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (baseThreshold < 0) report.Error(this, "BaseThreshold is negative.");
            if (string.IsNullOrWhiteSpace(flavourText)) report.Warning(this, "FlavourText is empty.");
        }
    }
}
