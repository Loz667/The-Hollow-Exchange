using System.Collections.Generic;
using System.Linq;

namespace HollowExchange.Data
{
    /// <summary>
    /// Validates a whole set of definitions: each definition's own fields, duplicate Ids,
    /// and links between definitions. Plain C#; the editor menu feeds it every asset in the project.
    /// </summary>
    public static class ContentValidator
    {
        public static ValidationReport Validate(IEnumerable<DefinitionBase> definitions)
        {
            var report = new ValidationReport();
            var all = (definitions ?? new DefinitionBase[0]).Where(d => d != null).ToList();

            foreach (var definition in all) definition.Validate(report);

            CheckDuplicateIds(all, report);
            CheckInsights(all.OfType<InsightDefinition>().ToList(), report);
            CheckRecipeLinks(all.OfType<RecipeDefinition>().ToList(), all.OfType<InsightDefinition>().ToList(), report);
            return report;
        }

        static void CheckDuplicateIds(List<DefinitionBase> all, ValidationReport report)
        {
            foreach (var typeGroup in all.Where(d => !string.IsNullOrWhiteSpace(d.Id)).GroupBy(d => d.GetType()))
            {
                foreach (var idGroup in typeGroup.GroupBy(d => d.Id).Where(g => g.Count() > 1))
                {
                    foreach (var duplicate in idGroup)
                        report.Error(duplicate, "Duplicate " + typeGroup.Key.Name + " Id '" + idGroup.Key + "'.");
                }
            }
        }

        static void CheckInsights(List<InsightDefinition> insights, ValidationReport report)
        {
            var upgradeTargets = new HashSet<InsightDefinition>();
            foreach (var insight in insights)
                if (insight.UpgradeInsight != null) upgradeTargets.Add(insight.UpgradeInsight);

            foreach (var insight in insights)
            {
                bool isUpgradeTarget = upgradeTargets.Contains(insight);

                if (insight.RequiredEvidence.Count == 0 && !isUpgradeTarget)
                    report.Error(insight, "Insight has no RequiredEvidence and no other insight upgrades into it, so it can never unlock.");

                if (insight.RequiredEvidence.Count > 0 && isUpgradeTarget)
                    report.Warning(insight, "Insight has its own RequiredEvidence but is also an upgrade target; it is unclear which should unlock it.");

                if (HasUpgradeLoop(insight))
                    report.Error(insight, "The UpgradeInsight chain from this insight loops back on itself.");
            }
        }

        static bool HasUpgradeLoop(InsightDefinition start)
        {
            var seen = new HashSet<InsightDefinition>();
            var current = start;
            while (current != null)
            {
                if (!seen.Add(current)) return true;
                current = current.UpgradeInsight;
            }
            return false;
        }

        static void CheckRecipeLinks(List<RecipeDefinition> recipes, List<InsightDefinition> insights, ValidationReport report)
        {
            foreach (var recipe in recipes)
            {
                var insight = recipe.UnlockInsight;
                if (insight != null && !insight.UnlockedRecipes.Contains(recipe))
                    report.Warning(recipe, "UnlockInsight '" + insight.Id + "' does not list this recipe in its UnlockedRecipes.");
            }

            foreach (var insight in insights)
            {
                foreach (var recipe in insight.UnlockedRecipes)
                {
                    if (recipe == null) continue;
                    if (recipe.UnlockInsight != insight)
                    {
                        string actual = recipe.UnlockInsight == null ? "none (always available)" : "'" + recipe.UnlockInsight.Id + "'";
                        report.Error(insight, "Lists recipe '" + recipe.Id + "' as unlocked, but that recipe's UnlockInsight is " + actual + ".");
                    }
                }
            }
        }
    }
}
