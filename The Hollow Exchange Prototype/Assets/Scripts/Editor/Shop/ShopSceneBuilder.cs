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

            BuildRoom(Mat("Floor", new Color(0.55f, 0.5f, 0.45f)), Mat("Wall", new Color(0.35f, 0.32f, 0.3f)));
            var game = BuildGameManager();
            var stations = BuildStations(game);
            var player = BuildPlayer();
            var camera = BuildCamera(player.transform);
            Wire(player, camera, game);
            var ui = new GameObject("Shop UI");
            var flash = camera.gameObject.AddComponent<FeedbackFlash>();
            SetField(flash, "game", game);
            BuildInvestigation(game, stations, ui, player, camera);
            BuildNightLoop(game, stations, ui, player, flash);
            BuildRunLoop(game, stations, ui, player);
            BuildLight();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettingsFirst(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Shop] Shop scene built at " + ScenePath + ".");
        }

        // ---------- room ----------

        /// <summary>
        /// The floor, the two visible walls (back and right) and two invisible ones (front and left, the sides the
        /// camera looks in from), so the player can never walk off the floor.
        /// </summary>
        public static Transform BuildRoom(Material floor, Material wall)
        {
            var room = new GameObject("Room").transform;
            Block("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 10f), floor);
            Block("Back Wall", room, new Vector3(0f, 1.5f, 5.1f), new Vector3(12.4f, 3f, 0.2f), wall);
            Block("Right Wall", room, new Vector3(6.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 10.4f), wall);
            InvisibleWall("Front Edge", room, new Vector3(0f, 1.5f, -5.1f), new Vector3(12.4f, 3f, 0.2f));
            InvisibleWall("Left Edge", room, new Vector3(-6.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 10.4f));
            return room;
        }

        static void InvisibleWall(string name, Transform parent, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ---------- stations ----------

        static Station[] BuildStations(GameManager game)
        {
            var parent = new GameObject("Stations").transform;

            // The talking point sits left of centre; the patron's gear (and its clues) is on the right end.
            var counter = AddStation(parent, game, StationKind.Counter, "Counter", "Talk to patron",
                "talk to the patron here.", new Vector3(0f, 0.5f, -1.5f), new Vector3(3f, 1f, 0.8f),
                Mat("Counter", new Color(0.55f, 0.35f, 0.2f)), new Vector3(-0.6f, 0f, 0f));
            var notebookDesk = AddStation(parent, game, StationKind.NotebookDesk, "Notebook Desk", "Open notebook",
                "the notebook is here.", new Vector3(-3.5f, 0.4f, 1f), new Vector3(1.6f, 0.8f, 1f),
                Mat("NotebookDesk", new Color(0.25f, 0.4f, 0.7f)));
            var bench = AddStation(parent, game, StationKind.CraftingBench, "Crafting Bench", "Use crafting bench",
                "the bench is here.", new Vector3(2.5f, 0.5f, 2.5f), new Vector3(2.4f, 1f, 1.2f),
                Mat("CraftingBench", new Color(0.35f, 0.22f, 0.12f)));
            var shelf = AddStation(parent, game, StationKind.SupplierShelf, "Supplier Shelf", "Browse supplier",
                "the supplier's stock is here.", new Vector3(5.4f, 1.2f, -1f), new Vector3(0.8f, 2.4f, 3f),
                Mat("SupplierShelf", new Color(0.3f, 0.55f, 0.3f)));
            var door = AddStation(parent, game, StationKind.Door, "Door", "Send patron",
                "the patron leaves from here.", new Vector3(-4.5f, 1.1f, 4.95f), new Vector3(1.2f, 2.2f, 0.15f),
                Mat("Door", new Color(0.45f, 0.2f, 0.15f)));
            var window = AddStation(parent, game, StationKind.RavenWindow, "Raven Window", "Visit the raven",
                "the raven lands here.", new Vector3(-1f, 2f, 4.95f), new Vector3(1.6f, 1.2f, 0.1f),
                Mat("RavenWindow", new Color(0.6f, 0.8f, 0.9f)));
            Block("Perch", window.transform.parent, new Vector3(-1f, 1.3f, 4.6f), new Vector3(1.4f, 0.1f, 0.3f),
                Mat("Perch", new Color(0.1f, 0.1f, 0.1f)));
            var ledger = AddStation(parent, game, StationKind.LedgerDesk, "Ledger Desk", "Open ledger",
                "the hub and the run's end arrive here in Phase 16.", new Vector3(-4.5f, 0.5f, -2.5f),
                new Vector3(1.4f, 1f, 1.2f), Mat("LedgerDesk", new Color(0.8f, 0.65f, 0.2f)));
            return new[] { counter, notebookDesk, bench, shelf, door, window, ledger };
        }

        static Station Find(Station[] stations, StationKind kind) => stations.First(s => s.Kind == kind);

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

        static void BuildInvestigation(GameManager game, Station[] stations, GameObject ui, GameObject player, Camera camera)
        {
            var talk = Find(stations, StationKind.Counter).gameObject.AddComponent<TalkToPatronAction>();
            SetField(talk, "game", game);

            var notebook = AddPanel<NotebookPanel>(ui, game, player);
            OpenWith(Find(stations, StationKind.NotebookDesk), notebook);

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

        // ---------- crafting, sending, report, boon and night end (Phase 15) ----------

        static void BuildNightLoop(GameManager game, Station[] stations, GameObject ui, GameObject player, FeedbackFlash flash)
        {
            OpenWith(Find(stations, StationKind.SupplierShelf), AddPanel<SupplierPanel>(ui, game, player));
            OpenWith(Find(stations, StationKind.CraftingBench), AddPanel<BenchPanel>(ui, game, player));

            var send = Find(stations, StationKind.Door).gameObject.AddComponent<SendPatronAction>();
            SetField(send, "game", game);

            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = "Crafted Item";
            Object.DestroyImmediate(item.GetComponent<BoxCollider>());
            item.transform.position = new Vector3(2.5f, 1.2f, 2.5f);
            item.transform.localScale = new Vector3(0.6f, 0.35f, 0.4f);
            item.GetComponent<Renderer>().sharedMaterial = Mat("CraftedItem", Color.white);
            var display = new GameObject("Crafted Item Display").AddComponent<CraftedItemDisplay>();
            item.transform.SetParent(display.transform, true);
            SetField(display, "game", game);
            SetField(display, "item", item.transform);

            var raven = GameObject.CreatePrimitive(PrimitiveType.Cube);
            raven.name = "Raven";
            Object.DestroyImmediate(raven.GetComponent<BoxCollider>());
            raven.transform.position = new Vector3(-1f, 1.48f, 4.6f);
            raven.transform.localScale = Vector3.one * 0.25f;
            raven.GetComponent<Renderer>().sharedMaterial = Mat("Raven", new Color(0.08f, 0.08f, 0.1f));
            var ravenPresenter = new GameObject("Raven Presenter").AddComponent<RavenPresenter>();
            raven.transform.SetParent(ravenPresenter.transform, true);
            SetField(ravenPresenter, "game", game);
            SetField(ravenPresenter, "raven", raven.transform);

            var boons = AddPanel<BoonPanel>(ui, game, player);
            var report = AddPanel<ReportPanel>(ui, game, player);
            SetField(report, "boonPanel", boons);
            SetField(report, "flash", flash);
            var window = Find(stations, StationKind.RavenWindow).gameObject.AddComponent<RavenWindowAction>();
            SetField(window, "raven", ravenPresenter);
            SetField(window, "report", report);
            SetField(window, "boons", boons);
        }

        // ---------- hub, run end, help and pause (Phase 16) ----------

        static void BuildRunLoop(GameManager game, Station[] stations, GameObject ui, GameObject player)
        {
            var help = AddPanel<HelpPanel>(ui, game, player);
            var hub = AddPanel<HubPanel>(ui, game, player);
            SetField(hub, "help", help);
            var nightEnd = AddPanel<NightEndPanel>(ui, game, player);
            var runEnd = AddPanel<RunEndPanel>(ui, game, player);
            OpenWith(Find(stations, StationKind.LedgerDesk), hub, nightEnd, runEnd);

            var pause = AddPanel<PauseMenu>(ui, game, player);
            SetField(pause, "pauseInput", player.GetComponent<ShopInput>());
            SetField(pause, "help", help);
        }

        static T AddPanel<T>(GameObject ui, GameManager game, GameObject player) where T : ShopPanel
        {
            var panel = ui.AddComponent<T>();
            SetField(panel, "game", game);
            SetField(panel, "mover", player.GetComponent<PlayerMover>());
            SetField(panel, "input", player.GetComponent<ShopInput>());
            return panel;
        }

        static void OpenWith(Station station, params ShopPanel[] panels)
        {
            var open = station.gameObject.AddComponent<OpenPanelAction>();
            var serialized = new SerializedObject(open);
            var list = serialized.FindProperty("panels");
            list.arraySize = panels.Length;
            for (int i = 0; i < panels.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = panels[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
            SetBool(panel, "showButtonWhenHidden", false);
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
