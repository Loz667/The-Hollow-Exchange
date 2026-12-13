using System.Collections.Generic;
using System.Linq;

namespace HollowExchange.Data
{
    /// <summary>
    /// Validates a whole set of definitions: each definition's own fields, duplicate Ids, and the links
    /// between definitions that point at each other. Plain C#; the editor menu feeds it every asset.
    /// </summary>
    public static class ContentValidator
    {
        public static ValidationReport Validate(IEnumerable<DefinitionBase> definitions)
        {
            var report = new ValidationReport();
            var all = (definitions ?? new DefinitionBase[0]).Where(d => d != null).ToList();

            foreach (var definition in all) definition.Validate(report);

            CheckDuplicateIds(all, report);
            CheckInsightCauseLinks(all.OfType<InsightDefinition>().ToList(), all.OfType<CauseDefinition>().ToList(), report);
            CheckRecipeInsightLinks(all.OfType<RecipeDefinition>().ToList(), all.OfType<InsightDefinition>().ToList(), report);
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

        static void CheckInsightCauseLinks(List<InsightDefinition> insights, List<CauseDefinition> causes, ValidationReport report)
        {
            foreach (var insight in insights)
            {
                if (insight.DiagnosesCause != null && insight.DiagnosesCause.DiagnosisInsight != insight)
                    report.Error(insight, "Says it diagnoses cause '" + insight.DiagnosesCause.Id + "', but that cause's DiagnosisInsight is a different insight.");
            }

            foreach (var cause in causes)
            {
                if (cause.DiagnosisInsight != null && cause.DiagnosisInsight.DiagnosesCause != cause)
                    report.Warning(cause, "Its DiagnosisInsight '" + cause.DiagnosisInsight.Id + "' does not list this cause in DiagnosesCause.");
            }
        }

        static void CheckRecipeInsightLinks(List<RecipeDefinition> recipes, List<InsightDefinition> insights, ValidationReport report)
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
