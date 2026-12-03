using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>A craftable material with a price and stat values.</summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Ingredient")]
    public sealed class IngredientDefinition : DefinitionBase
    {
        [SerializeField] private int basePrice;
        [SerializeField] private List<StatValue> stats = new List<StatValue>();
        [SerializeField] private List<string> tags = new List<string>();

        public int BasePrice => basePrice;
        public IReadOnlyList<StatValue> Stats => stats;
        public IReadOnlyList<string> Tags => tags;

        /// <summary>Total value of a stat on this ingredient (0 if it has none).</summary>
        public int GetStat(StatType stat)
        {
            int total = 0;
            foreach (var s in stats)
                if (s.Stat == stat) total += s.Value;
            return total;
        }

        internal void Setup(string id, string displayName, int price,
            IEnumerable<StatValue> statValues, IEnumerable<string> tagList = null)
        {
            SetIdentity(id, displayName);
            basePrice = price;
            stats = new List<StatValue>(statValues ?? new StatValue[0]);
            tags = new List<string>(tagList ?? new string[0]);
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            if (basePrice < 0) report.Error(this, "BasePrice is negative.");
            if (stats.Count == 0) report.Warning(this, "Ingredient has no stats, so it adds nothing to crafted items.");

            var seen = new HashSet<StatType>();
            foreach (var s in stats)
                if (!seen.Add(s.Stat)) report.Warning(this, "Stat " + s.Stat + " is listed more than once; values are summed.");

            foreach (var t in tags)
                if (string.IsNullOrWhiteSpace(t)) report.Warning(this, "A tag is empty.");
        }
    }
}
