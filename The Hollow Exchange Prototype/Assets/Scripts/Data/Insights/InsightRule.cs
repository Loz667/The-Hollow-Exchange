using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// One requirement of an insight: at least MinCount pieces of evidence, each carrying at least one
    /// of the AnyOfTags. Each piece of evidence can satisfy only one rule of the same insight.
    /// </summary>
    [Serializable]
    public struct InsightRule
    {
        static readonly TagDefinition[] None = new TagDefinition[0];

        [SerializeField] private List<TagDefinition> anyOfTags;
        [SerializeField] private int minCount;

        public InsightRule(IEnumerable<TagDefinition> anyOfTags, int minCount)
        {
            this.anyOfTags = anyOfTags == null ? new List<TagDefinition>() : new List<TagDefinition>(anyOfTags);
            this.minCount = minCount;
        }

        public InsightRule(TagDefinition tag, int minCount)
        {
            anyOfTags = new List<TagDefinition> { tag };
            this.minCount = minCount;
        }

        public IReadOnlyList<TagDefinition> AnyOfTags => (IReadOnlyList<TagDefinition>)anyOfTags ?? None;
        public int MinCount => minCount;

        public bool Matches(EvidenceDefinition evidence)
        {
            return evidence != null && evidence.HasAnyTag(AnyOfTags);
        }

        internal void Validate(ValidationReport report, UnityEngine.Object context, int index)
        {
            string where = "Rules[" + index + "]";
            if (AnyOfTags.Count == 0) report.Error(context, where + " has no tags.");
            report.CheckReferences(context, where + ".AnyOfTags", AnyOfTags);
            if (minCount < 1) report.Error(context, where + " has MinCount " + minCount + "; it must be at least 1.");
        }
    }
}
