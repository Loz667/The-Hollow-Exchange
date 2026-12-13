using System.Linq;
using UnityEditor;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>Menu command that validates every definition asset in the project.</summary>
    public static class ContentValidationMenu
    {
        [MenuItem("Hollow Exchange/Validate Content")]
        public static void Validate()
        {
            var definitions = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<DefinitionBase>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(d => d != null)
                .ToList();

            var report = ContentValidator.Validate(definitions);

            foreach (var issue in report.Issues)
            {
                if (issue.Severity == ValidationSeverity.Error) Debug.LogError("[Content] " + issue.Message, issue.Context);
                else Debug.LogWarning("[Content] " + issue.Message, issue.Context);
            }

            string summary = "[Content] Checked " + definitions.Count + " definitions: "
                + report.ErrorCount + " errors, " + report.WarningCount + " warnings.";
            if (report.IsValid) Debug.Log(summary);
            else Debug.LogError(summary);
        }
    }
}
