using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>Readable names for stats in report text (e.g. "Chemical resistance").</summary>
    public static class StatText
    {
        public static string Of(StatType stat)
        {
            switch (stat)
            {
                case StatType.Durability: return "Durability";
                case StatType.ChemicalResistance: return "Chemical resistance";
                case StatType.Stability: return "Stability";
                default: return stat.ToString();
            }
        }
    }
}
