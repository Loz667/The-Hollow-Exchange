using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>How much one stat added to an item's score: the item's value times the commission's weight.</summary>
    public readonly struct ScoreContribution
    {
        public ScoreContribution(StatType stat, int itemValue, float weight)
        {
            Stat = stat;
            ItemValue = itemValue;
            Weight = weight;
        }

        public StatType Stat { get; }
        public int ItemValue { get; }
        public float Weight { get; }

        public double Contribution => (double)Weight * ItemValue;
    }
}
