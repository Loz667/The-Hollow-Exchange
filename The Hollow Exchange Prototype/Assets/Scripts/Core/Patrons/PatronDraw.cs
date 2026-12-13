using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Picks tonight's patron template. Pure. The candidates are the pool's distinct, non-null templates in pool
    /// order, minus last night's template unless it is the only one. One draw: NextInt(0, candidates).
    /// </summary>
    public static class PatronDraw
    {
        /// <param name="previous">Last night's template, or null on the first night.</param>
        /// <returns>The template, or null if the pool has none.</returns>
        public static PatronTemplate Draw(IReadOnlyList<PatronTemplate> pool, PatronTemplate previous, IRandomSource random)
        {
            if (pool == null || random == null) return null;

            var candidates = new List<PatronTemplate>();
            foreach (var template in pool)
                if (template != null && !candidates.Contains(template)) candidates.Add(template);
            if (candidates.Count == 0) return null;

            if (candidates.Count > 1) candidates.Remove(previous);
            return candidates[random.NextInt(0, candidates.Count)];
        }
    }
}
