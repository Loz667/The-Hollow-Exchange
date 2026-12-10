using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Saves the seed content as assets under Assets/Content/Seed (one folder per type, one asset per Id) and
    /// validates it. Running it again updates the existing assets in place, so their GUIDs and every reference
    /// to them survive. A second item assigns the seed RunDefinition to the bootstrap scene's GameManager.
    /// </summary>
    public static class SeedContentMenu
    {
        public const string Root = "Assets/Content/Seed";
        public const string RunPath = Root + "/Run/seed_run.asset";
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        static readonly Dictionary<Type, string> Folders = new Dictionary<Type, string>
        {
            { typeof(TagDefinition), "Tags" },
            { typeof(IngredientDefinition), "Ingredients" },
            { typeof(EvidenceDefinition), "Evidence" },
            { typeof(InsightDefinition), "Insights" },
            { typeof(RecipeDefinition), "Recipes" },
            { typeof(HazardDefinition), "Hazards" },
            { typeof(CauseDefinition), "Causes" },
            { typeof(PatronTemplate), "Patrons" },
            { typeof(BoonDefinition), "Boons" },
            { typeof(UnlockDefinition), "Unlocks" },
            { typeof(RunDefinition), "Run" }
        };

        [MenuItem("Hollow Exchange/Phase 12/Generate Seed Content")]
        public static void Generate()
        {
            var content = SeedContentFactory.Build(ProvideAsset);
            foreach (var definition in content.All) EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();

            var report = ContentValidator.Validate(content.All);
            foreach (var issue in report.Issues)
            {
                if (issue.Severity == ValidationSeverity.Error) Debug.LogError("[Seed] " + issue.Message, issue.Context);
                else Debug.LogWarning("[Seed] " + issue.Message, issue.Context);
            }

            string summary = "[Seed] Generated " + content.All.Count + " definitions under " + Root + ": " +
                             report.ErrorCount + " errors, " + report.WarningCount + " warnings.";
            if (report.IsValid) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        [MenuItem("Hollow Exchange/Phase 12/Assign Seed Run To Bootstrap Scene")]
        public static void AssignToBootstrapScene()
        {
            if (AssetDatabase.LoadAssetAtPath<RunDefinition>(RunPath) == null)
            {
                Debug.LogWarning("[Seed] No RunDefinition at " + RunPath + ". Generate the seed content first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            // Load after OpenScene: opening a scene unloads assets nothing references, which would leave the
            // reference empty.
            var run = AssetDatabase.LoadAssetAtPath<RunDefinition>(RunPath);
            var manager = BootstrapSceneBuilder.FindGameManager(scene);
            if (manager == null)
            {
                Debug.LogWarning("[Seed] No GameManager in " + ScenePath + ".");
                return;
            }

            var serialized = new SerializedObject(manager);
            serialized.FindProperty("runDefinition").objectReferenceValue = run;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Seed] " + ScenePath + " now uses " + RunPath + ".");
        }

        /// <summary>Loads the asset for this Id, or creates and saves an empty one.</summary>
        static DefinitionBase ProvideAsset(Type type, string id)
        {
            string folder = Root + "/" + Folders[type];
            EnsureFolder(folder);
            string path = folder + "/" + id + ".asset";

            var existing = AssetDatabase.LoadAssetAtPath(path, type) as DefinitionBase;
            if (existing != null) return existing;

            var created = (DefinitionBase)ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
