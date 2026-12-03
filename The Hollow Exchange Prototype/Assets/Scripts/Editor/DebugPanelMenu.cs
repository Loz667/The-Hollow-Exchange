using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.DebugHarness;

namespace HollowExchange.EditorTools
{
    /// <summary>Adds the debug panel to a Bootstrap scene that was created before Phase 7.</summary>
    public static class DebugPanelMenu
    {
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("Hollow Exchange/Phase 7/Add Debug Harness To Bootstrap Scene")]
        public static void AddToBootstrapScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError("[HollowExchange] " + ScenePath + " not found. Run Hollow Exchange > Phase 0 > Create Bootstrap Scene first.");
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

            if (manager.GetComponent<DebugPanel>() == null) manager.gameObject.AddComponent<DebugPanel>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HollowExchange] Debug panel added to the Bootstrap scene.");
        }
    }
}
