using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.DebugHarness;

namespace HollowExchange.EditorTools
{
    /// <summary>Creates the bootstrap scene (GameManager plus the debug harness) and the project folders.</summary>
    public static class BootstrapSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("Hollow Exchange/Phase 0/Create Bootstrap Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets/Content");
            EnsureFolder("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
            go.AddComponent<DebugHarnessPanel>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[HollowExchange] Bootstrap scene created at " + ScenePath);
        }

        /// <summary>Adds the debug harness to the existing bootstrap scene's GameManager, keeping everything else.</summary>
        [MenuItem("Hollow Exchange/Phase 11/Add Debug Harness To Bootstrap Scene")]
        public static void AddHarness()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<GameManager>();
            if (manager == null)
            {
                Debug.LogWarning("[HollowExchange] No GameManager in " + ScenePath + ". Use Create Bootstrap Scene.");
                return;
            }

            if (manager.GetComponent<DebugHarnessPanel>() == null)
            {
                manager.gameObject.AddComponent<DebugHarnessPanel>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[HollowExchange] Debug harness added to " + ScenePath);
            }
            else
            {
                Debug.Log("[HollowExchange] " + ScenePath + " already has the debug harness.");
            }
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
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
