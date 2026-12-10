using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.DebugHarness;
using HollowExchange.Presentation;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Builds the greybox Shop scene from primitives: floor, two back walls (the front and left are open so the
    /// isometric camera never looks through a wall), the seven stations, the player, the camera rig and a
    /// GameManager using the seed run with the debug harness. Flat-colour URP materials are saved under
    /// Assets/Content/Shop/Materials and updated in place when the scene is built again.
    /// </summary>
    public static class ShopSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Shop.unity";
        const string MaterialFolder = "Assets/Content/Shop/Materials";

        [MenuItem("Hollow Exchange/Phase 13/Build Shop Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Create the scene first: opening a scene unloads assets nothing references, so everything below
            // (materials, the run) is loaded after it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureFolder(MaterialFolder);

            BuildRoom();
            var game = BuildGameManager();
            BuildStations(game, out var counter, out var notebookDesk);
            var player = BuildPlayer();
            var camera = BuildCamera(player.transform);
            Wire(player, camera, game);
            BuildInvestigation(game, counter, notebookDesk, player, camera);
            BuildLight();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettingsFirst(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Shop] Shop scene built at " + ScenePath + ".");
        }

        // ---------- room ----------

        static void BuildRoom()
        {
            var room = new GameObject("Room").transform;
            Block("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 10f), Mat("Floor", new Color(0.55f, 0.5f, 0.45f)));
            var wall = Mat("Wall", new Color(0.35f, 0.32f, 0.3f));
            Block("Back Wall", room, new Vector3(0f, 1.5f, 5.1f), new Vector3(12.4f, 3f, 0.2f), wall);
            Block("Right Wall", room, new Vector3(6.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 10.4f), wall);
        }

        // ---------- stations ----------

        static void BuildStations(GameManager game, out Station counter, out Station notebookDesk)
        {
            var parent = new GameObject("Stations").transform;

            // The talking point sits left of centre; the patron's gear (and its clues) is on the right end.
            counter = AddStation(parent, game, StationKind.Counter, "Counter", "Talk to patron",
                "talk to the patron here.", new Vector3(0f, 0.5f, -1.5f), new Vector3(3f, 1f, 0.8f),
                Mat("Counter", new Color(0.55f, 0.35f, 0.2f)), new Vector3(-0.6f, 0f, 0f));
            notebookDesk = AddStation(parent, game, StationKind.NotebookDesk, "Notebook Desk", "Open notebook",
                "the notebook panel arrives in Phase 14.", new Vector3(-3.5f, 0.4f, 1f), new Vector3(1.6f, 0.8f, 1f),
                Mat("NotebookDesk", new Color(0.25f, 0.4f, 0.7f)));
            AddStation(parent, game, StationKind.CraftingBench, "Crafting Bench", "Use crafting bench",
                "crafting arrives in Phase 15.", new Vector3(2.5f, 0.5f, 2.5f), new Vector3(2.4f, 1f, 1.2f),
                Mat("CraftingBench", new Color(0.35f, 0.22f, 0.12f)));
            AddStation(parent, game, StationKind.SupplierShelf, "Supplier Shelf", "Browse supplier",
                "the supplier's stock arrives in Phase 15.", new Vector3(5.4f, 1.2f, -1f), new Vector3(0.8f, 2.4f, 3f),
                Mat("SupplierShelf", new Color(0.3f, 0.55f, 0.3f)));
            AddStation(parent, game, StationKind.Door, "Door", "Send patron",
                "sending patrons arrives in Phase 15.", new Vector3(-4.5f, 1.1f, 4.95f), new Vector3(1.2f, 2.2f, 0.15f),
                Mat("Door", new Color(0.45f, 0.2f, 0.15f)));
            var window = AddStation(parent, game, StationKind.RavenWindow, "Raven Window", "Read the raven's report",
                "the raven arrives in Phase 15.", new Vector3(-1f, 2f, 4.95f), new Vector3(1.6f, 1.2f, 0.1f),
                Mat("RavenWindow", new Color(0.6f, 0.8f, 0.9f)));
            Block("Perch", window.transform.parent, new Vector3(-1f, 1.3f, 4.6f), new Vector3(1.4f, 0.1f, 0.3f),
                Mat("Perch", new Color(0.1f, 0.1f, 0.1f)));
            AddStation(parent, game, StationKind.LedgerDesk, "Ledger Desk", "Open ledger",
                "the ledger (hub, rent and run end) arrives in Phase 16.", new Vector3(-4.5f, 0.5f, -2.5f),
                new Vector3(1.4f, 1f, 1.2f), Mat("LedgerDesk", new Color(0.8f, 0.65f, 0.2f)));
        }

        static Station AddStation(Transform parent, GameManager game, StationKind kind, string name, string prompt,
            string message, Vector3 position, Vector3 size, Material material, Vector3 interactionOffset = default)
        {
            var block = Block(name, parent, position, size, material);
            var station = block.AddComponent<Station>();
            station.Configure(kind, name, prompt, char.ToUpper(message[0]) + message.Substring(1), game,
                block.GetComponent<Renderer>(), interactionOffset);
            return station;
        }

        // ---------- investigation (Phase 14) ----------

        static void BuildInvestigation(GameManager game, Station counter, Station notebookDesk, GameObject player, Camera camera)
        {
            var talk = counter.gameObject.AddComponent<TalkToPatronAction>();
            SetField(talk, "game", game);

            var ui = new GameObject("Shop UI");
            var notebook = ui.AddComponent<NotebookPanel>();
            SetField(notebook, "game", game);
            SetField(notebook, "mover", player.GetComponent<PlayerMover>());
            SetField(notebook, "input", player.GetComponent<ShopInput>());
            var open = notebookDesk.gameObject.AddComponent<OpenNotebookAction>();
            SetField(open, "panel", notebook);

            var hud = camera.gameObject.AddComponent<ShopHud>();
            SetField(hud, "game", game);

            var gearRoot = new GameObject("Patron Gear");
            gearRoot.transform.position = new Vector3(1f, 1f, -1.5f);
            var gear = gearRoot.AddComponent<GearDisplay>();
            SetField(gear, "game", game);
            SetField(gear, "driver", player.GetComponent<InteractionDriver>());
            SetField(gear, "gearMaterial", Mat("Gear", new Color(0.45f, 0.5f, 0.6f)));
            SetField(gear, "markerMaterial", Mat("InspectionGlow", new Color(0.4f, 0.95f, 1f), emissive: true));

            var presenter = new GameObject("Patron Presenter");
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Patron";
            Object.DestroyImmediate(capsule.GetComponent<CapsuleCollider>());
            capsule.transform.SetParent(presenter.transform, false);
            capsule.GetComponent<Renderer>().sharedMaterial = Mat("Patron", new Color(0.85f, 0.5f, 0.25f));
            var patron = presenter.AddComponent<PatronPresenter>();
            SetField(patron, "game", game);
            SetField(patron, "patron", capsule.transform);
        }

        // ---------- player, camera, light, game ----------

        static GameObject BuildPlayer()
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 1f, -3.5f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            player.GetComponent<Renderer>().sharedMaterial = Mat("Player", new Color(0.9f, 0.9f, 0.85f));

            var controller = player.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = Vector3.zero;

            player.AddComponent<ShopInput>();
            player.AddComponent<PlayerMover>();
            player.AddComponent<InteractionDriver>();
            return player;
        }

        static Camera BuildCamera(Transform target)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.12f, 0.15f);
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            go.AddComponent<AudioListener>();

            var rig = go.AddComponent<IsometricCameraRig>();
            rig.Target = target;
            rig.SnapToTarget();
            go.AddComponent<StationLabels>();
            return camera;
        }

        static GameManager BuildGameManager()
        {
            var go = new GameObject("GameManager");
            var game = go.AddComponent<GameManager>();
            var run = AssetDatabase.LoadAssetAtPath<RunDefinition>(SeedContentMenu.RunPath);
            if (run == null) Debug.LogWarning("[Shop] No seed run at " + SeedContentMenu.RunPath + ". Generate the seed content (Phase 12).");
            SetField(game, "runDefinition", run);

            var panel = go.AddComponent<DebugHarnessPanel>();
            SetBool(panel, "visible", false);
            go.AddComponent<HarnessPauseToggle>();
            return game;
        }

        static void Wire(GameObject player, Camera camera, GameManager game)
        {
            SetField(player.GetComponent<PlayerMover>(), "input", player.GetComponent<ShopInput>());
            SetField(player.GetComponent<PlayerMover>(), "cameraTransform", camera.transform);
            SetField(player.GetComponent<InteractionDriver>(), "input", player.GetComponent<ShopInput>());
            SetField(game.GetComponent<HarnessPauseToggle>(), "input", player.GetComponent<ShopInput>());
        }

        static void BuildLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        // ---------- helpers ----------

        static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Loads or creates a flat-colour material asset and sets its colour.</summary>
        static Material Mat(string name, Color color, bool emissive = false)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
            if (emissive && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", color * 2f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static void SetField(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddToBuildSettingsFirst(string path)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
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
