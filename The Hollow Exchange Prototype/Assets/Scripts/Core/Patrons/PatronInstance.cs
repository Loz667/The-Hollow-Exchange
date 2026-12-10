using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// One patron visiting the shop on one night, made from a template. Templates are one-off patrons for now.
    ///
    /// EXTENSION POINT (returning patrons, not built): InstanceId and Fate exist so a later version can remember
    /// patrons and bring them back without refactoring. Nothing reads Fate yet; the descent (Phase 8) will set it.
    /// </summary>
    public sealed class PatronInstance
    {
        internal PatronInstance(PatronTemplate template, int nightIndex)
        {
            Template = template;
            NightIndex = nightIndex;
            InstanceId = template.Id + "-" + nightIndex;
        }

        /// <summary>Stable Id: the template Id and the night index (e.g. "mara-0"). Unique within a run, and the same when a seed is replayed.</summary>
        public string InstanceId { get; }

        public PatronTemplate Template { get; }

        /// <summary>The night (0-based) the patron arrived, which is also the patron index.</summary>
        public int NightIndex { get; }

        /// <summary>What happened to the patron in the Hollow, or null until the patron has been sent.</summary>
        public PatronOutcome? Fate { get; internal set; }
    }
}
