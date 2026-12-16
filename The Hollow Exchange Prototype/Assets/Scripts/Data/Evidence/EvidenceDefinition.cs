using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// A clue. Tags decide which insights it can support. Noise is a decoy: it has no tags and
    /// never helps an insight.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Evidence")]
    public sealed class EvidenceDefinition : DefinitionBase
    {
        [SerializeField, TextArea] private string description = string.Empty;
        [SerializeField] private List<TagDefinition> tags = new List<TagDefinition>();
        [SerializeField] private bool isOptional;
        [SerializeField] private bool isNoise;
        [SerializeField] private EvidenceSource source;
        [Tooltip("How an inspected clue looks on the gear in the 3D inspection view.")]
        [SerializeField] private ClueMark mark;

        public string Description => description;

        /// <summary>How the clue looks on the gear (presentation only).</summary>
        public ClueMark Mark => mark;
        public IReadOnlyList<TagDefinition> Tags => tags;

        /// <summary>Optional evidence is easy to miss and not needed for the basic diagnosis.</summary>
        public bool IsOptional => isOptional;

        /// <summary>A decoy with no tags.</summary>
        public bool IsNoise => isNoise;

        public EvidenceSource Source => source;

        public bool HasTag(TagDefinition tag)
        {
            return tag != null && tags.Contains(tag);
        }

        /// <summary>True if the evidence carries at least one of the given tags.</summary>
        public bool HasAnyTag(IReadOnlyList<TagDefinition> candidates)
        {
            if (candidates == null) return false;
            foreach (var candidate in candidates)
                if (candidate != null && tags.Contains(candidate)) return true;
            return false;
        }

        internal void Setup(string id, string displayName, string text, IEnumerable<TagDefinition> tagList,
            EvidenceSource evidenceSource, bool optional = false, bool noise = false)
        {
            SetIdentity(id, displayName);
            description = text;
            tags = new List<TagDefinition>(tagList ?? new TagDefinition[0]);
            source = evidenceSource;
            isOptional = optional;
            isNoise = noise;
        }

        internal void SetMark(ClueMark value)
        {
            mark = value;
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (string.IsNullOrWhiteSpace(description)) report.Warning(this, "Description is empty.");
            report.CheckReferences(this, "Tags", tags);
            if (isNoise && tags.Count > 0) report.Error(this, "Noise evidence must have no tags.");
        }
    }
}
