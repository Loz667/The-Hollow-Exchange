using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>A clue the player can find during an investigation.</summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Evidence")]
    public sealed class EvidenceDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private bool isOptional;
        [SerializeField, TextArea] private string sourceHint = string.Empty;

        public string Description => description;

        /// <summary>Optional evidence is easy to miss and is not needed for the basic solution.</summary>
        public bool IsOptional => isOptional;

        /// <summary>Where the player might find it (for hints and design notes).</summary>
        public string SourceHint => sourceHint;

        internal void Setup(string id, string displayName, string text, bool optional = false, string hint = "")
        {
            SetIdentity(id, displayName);
            description = text;
            isOptional = optional;
            sourceHint = hint;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(description)) report.Warning(this, "Description is empty.");
        }
    }
}
