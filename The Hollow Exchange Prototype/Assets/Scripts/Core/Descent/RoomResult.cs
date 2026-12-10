using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// One room of a descent: the gear's stat against the room's threshold. Value already includes the knowledge
    /// bonus and the random variance, which are also listed separately so the report can explain itself. Immutable.
    /// </summary>
    public sealed class RoomResult
    {
        internal RoomResult(HazardDefinition hazard, bool isCauseRoom, int itemStat, int knowledgeBonus, int variance,
            int threshold, int resolveAfter)
        {
            Hazard = hazard;
            IsCauseRoom = isCauseRoom;
            ItemStat = itemStat;
            KnowledgeBonus = knowledgeBonus;
            Variance = variance;
            Threshold = threshold;
            ResolveAfter = resolveAfter;
        }

        public HazardDefinition Hazard { get; }
        public string RoomName => Hazard.DisplayName;
        public StatType Stat => Hazard.RequiredStat;
        public string FlavourText => Hazard.FlavourText;

        /// <summary>True for the cause's HazardRoom and DeepHazardRoom, the only rooms the knowledge bonus applies to.</summary>
        public bool IsCauseRoom { get; }

        /// <summary>The crafted item's value for the room's stat.</summary>
        public int ItemStat { get; }

        /// <summary>Added because the cause was diagnosed (0 on generic rooms or without the diagnosis).</summary>
        public int KnowledgeBonus { get; }

        /// <summary>The seeded variance, between -RoomVariance and +RoomVariance.</summary>
        public int Variance { get; }

        /// <summary>ItemStat + KnowledgeBonus + Variance.</summary>
        public int Value => ItemStat + KnowledgeBonus + Variance;

        /// <summary>The hazard's BaseThreshold plus DepthThresholdIncrease for each earlier patron.</summary>
        public int Threshold { get; }

        public bool Passed => Value >= Threshold;

        /// <summary>The patron's Resolve after this room.</summary>
        public int ResolveAfter { get; }
    }
}
