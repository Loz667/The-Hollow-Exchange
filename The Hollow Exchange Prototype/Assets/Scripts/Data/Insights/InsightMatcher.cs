using System.Collections.Generic;

namespace HollowExchange.Data
{
    /// <summary>
    /// Decides whether a set of evidence satisfies an insight's rules. Each piece of evidence counts
    /// for at most one rule, so one clue cannot meet two requirements by itself. Duplicates and nulls are ignored.
    /// </summary>
    internal static class InsightMatcher
    {
        public static bool IsSatisfied(IReadOnlyList<InsightRule> rules, IEnumerable<EvidenceDefinition> proposed)
        {
            if (rules == null || rules.Count == 0) return false;

            var items = new List<EvidenceDefinition>();
            if (proposed != null)
                foreach (var evidence in proposed)
                    if (evidence != null && !items.Contains(evidence)) items.Add(evidence);

            return AssignRule(rules, 0, items, new bool[items.Count]);
        }

        static bool AssignRule(IReadOnlyList<InsightRule> rules, int ruleIndex, List<EvidenceDefinition> items, bool[] used)
        {
            if (ruleIndex == rules.Count) return true;

            var candidates = new List<int>();
            for (int i = 0; i < items.Count; i++)
                if (!used[i] && rules[ruleIndex].Matches(items[i])) candidates.Add(i);

            return ChooseItems(rules, ruleIndex, items, used, candidates, 0, rules[ruleIndex].MinCount);
        }

        static bool ChooseItems(IReadOnlyList<InsightRule> rules, int ruleIndex, List<EvidenceDefinition> items,
            bool[] used, List<int> candidates, int start, int needed)
        {
            if (needed <= 0) return AssignRule(rules, ruleIndex + 1, items, used);

            for (int c = start; c < candidates.Count; c++)
            {
                int index = candidates[c];
                used[index] = true;
                bool ok = ChooseItems(rules, ruleIndex, items, used, candidates, c + 1, needed - 1);
                used[index] = false;
                if (ok) return true;
            }
            return false;
        }
    }
}
