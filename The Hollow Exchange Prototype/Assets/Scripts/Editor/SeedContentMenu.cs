using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>Menu command that creates the seed assets, validates them and wires them into the Bootstrap scene.</summary>
    public static class SeedContentMenu
    {
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("Hollow Exchange/Phase 8/Create Seed Content")]
        public static void Create()
        {
            var seed = SeedContentBuilder.Build(new DatabaseAssetSource());

            foreach (var definition in seed.All) EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[HollowExchange] Seed content written under Assets/Content/Seed.");
            ContentValidationMenu.Validate();

            AssignToBootstrapScene(seed.RunSetup);
            Selection.activeObject = seed.RunSetup;
            EditorGUIUtility.PingObject(seed.RunSetup);
        }

        static void AssignToBootstrapScene(RunSetupDefinition runSetup)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogWarning("[HollowExchange] " + ScenePath + " not found, so the run setup was not assigned. "
                    + "Run Hollow Exchange > Phase 0 > Create Bootstrap Scene, then run this menu item again.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<GameManager>();
            if (manager == null)
            {
                Debug.LogError("[HollowExchange] No GameManager in the Bootstrap scene.");
                return;
            }

            var serialized = new SerializedObject(manager);
            serialized.FindProperty("runSetup").objectReferenceValue = runSetup;
            serialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HollowExchange] Seed run setup assigned to the GameManager in the Bootstrap scene. Press Play.");
        }
    }
}
