using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The crafting bench, close up. Using the bench starts crafting (Investigating to Crafting) and the camera moves
    /// over the bench top: jars of every ingredient along the back (filled to how much the shop holds), a work board
    /// in front, and an open recipe book with what the shop knows how to make and what the gear would be like. Click a
    /// jar to lay an ingredient on the board, click a piece on the board to put it back, or let the recipe book lay a
    /// recipe out; Assemble makes whatever the board holds (ShopFlow.Assemble). Gear appears on the bench; a refined
    /// ingredient goes into its jar. Gamepad: the left stick moves a cursor and E / the south button clicks.
    /// Holds no rules.
    /// </summary>
    public sealed class BenchView : ShopPanel
    {
        const float CursorPixelsPerSecond = 900f;
        const float JarSpacing = 0.19f;

        [SerializeField] CloseUpCamera closeUp;
        [SerializeField] Transform cameraAnchor;
        [SerializeField] Transform jarRow;
        [SerializeField] Transform workBoard;
        [SerializeField] Material potMaterial;
        [SerializeField] Material contentsMaterial;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly BenchSelection selection = new BenchSelection();
        readonly List<BenchJar> jars = new List<BenchJar>();
        readonly Dictionary<IngredientDefinition, Color> colours = new Dictionary<IngredientDefinition, Color>();
        readonly List<GameObject> trayPieces = new List<GameObject>();
        ShopFlow flow;
        RunDefinition jarsFor;
        Vector2 cursor, bookScroll;
        bool usingStickCursor;
        Object hovered;
        GUIStyle hint, label, small;

        protected override string Title => "Crafting bench";

        protected override bool IsOverlay => true;

        /// <summary>What is laid out on the work board.</summary>
        public BenchSelection Selection => selection;

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
            selection.OnChanged += RebuildTray;
        }

        public override bool CanOpen => flow != null && flow.CanUseBench;

        protected override void OnOpened()
        {
            Message = flow.OpenBench();
            selection.Trim(Session != null ? Session.Inventory : null);
            if (closeUp != null) closeUp.Focus(cameraAnchor);
            cursor = new Vector2(Screen.width * 0.4f, Screen.height * 0.5f);
            usingStickCursor = false;
            if (Controls != null) Controls.OnInteract += ClickAtPointer;
        }

        protected override void OnClosed()
        {
            if (Controls != null) Controls.OnInteract -= ClickAtPointer;
            if (closeUp != null) closeUp.Release();
            hovered = null;
        }

        protected override void Update()
        {
            base.Update();
            var session = Session;
            var run = session != null ? session.Run : null;
            if (run != jarsFor) BuildJars(run);
            if (session != null) RefreshJars(session.Inventory);
            if (session == null || session.CurrentState != GameState.Crafting && session.CurrentState != GameState.Investigating)
                selection.Clear();

            if (!IsOpen || Controls == null) return;
            MoveStickCursor();
            Hover();
            if (Controls.ClickPressed) { usingStickCursor = false; ClickAtPointer(); }
        }

        // ---------- jars and the board ----------

        void BuildJars(RunDefinition run)
        {
            foreach (var jar in jars) if (jar != null) Destroy(jar.gameObject);
            jars.Clear();
            colours.Clear();
            jarsFor = run;
            if (run == null || jarRow == null) return;

            var ingredients = new List<IngredientDefinition>();
            void Add(IngredientDefinition ingredient)
            {
                if (ingredient != null && !ingredients.Contains(ingredient)) ingredients.Add(ingredient);
            }
            Add(run.BaseIngredient);
            foreach (var ingredient in run.SupplierIngredients) Add(ingredient);
            foreach (var entry in run.StartingInventory) Add(entry.Ingredient);
            foreach (var recipe in run.Recipes) if (recipe != null) Add(recipe.OutputIngredient);

            float start = -(ingredients.Count - 1) * JarSpacing * 0.5f;
            for (int i = 0; i < ingredients.Count; i++)
            {
                colours[ingredients[i]] = BenchProps.ColourAt(i);
                jars.Add(BuildJar(ingredients[i], new Vector3(start + i * JarSpacing, 0f, 0f), colours[ingredients[i]]));
            }
        }

        /// <summary>An open clay pot with a coloured heap of the ingredient rising from it as the stock grows.</summary>
        BenchJar BuildJar(IngredientDefinition ingredient, Vector3 localPosition, Color colour)
        {
            var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "Jar: " + ingredient.DisplayName;
            pot.transform.SetParent(jarRow, false);
            pot.transform.localPosition = localPosition + new Vector3(0f, 0.06f, 0f);
            pot.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
            Paint(pot.GetComponent<Renderer>(), potMaterial, new Color(0.48f, 0.36f, 0.26f));
            GearModelBuilder.Part(PrimitiveType.Cylinder, "Band", pot.transform, new Vector3(0f, 0.75f, 0f),
                new Vector3(1.06f, 0.12f, 1.06f), Vector3.zero, contentsMaterial, colour * 0.8f);
            var contents = GearModelBuilder.Part(PrimitiveType.Sphere, "Contents", pot.transform, new Vector3(0f, 1f, 0f),
                new Vector3(0.85f, 0.5f, 0.85f), Vector3.zero, contentsMaterial, colour);

            var jar = pot.AddComponent<BenchJar>();
            jar.Ingredient = ingredient;
            jar.Contents = contents;
            return jar;
        }

        /// <summary>Heaps the contents to how many the shop holds (less what is on the board); none shows an empty pot.</summary>
        void RefreshJars(Inventory inventory)
        {
            foreach (var jar in jars)
            {
                if (jar == null || jar.Contents == null) continue;
                int count = inventory.Count(jar.Ingredient) - selection.CountOf(jar.Ingredient);
                float heap = Mathf.Lerp(0.4f, 2.2f, Mathf.Clamp01((count - 1) / 4f));
                jar.Contents.gameObject.SetActive(count > 0);
                jar.Contents.localScale = new Vector3(0.85f, heap, 0.85f);
            }
        }

        void RebuildTray()
        {
            foreach (var piece in trayPieces) if (piece != null) Destroy(piece);
            trayPieces.Clear();
            if (workBoard == null) return;
            var items = selection.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Laid out: " + items[i].DisplayName;
                piece.transform.SetParent(workBoard, false);
                int column = i % 4, row = i / 4;
                piece.transform.localPosition = new Vector3(-0.21f + column * 0.14f, 0.04f, 0.06f - row * 0.13f);
                piece.transform.localScale = new Vector3(0.09f, 0.06f, 0.09f);
                piece.transform.localRotation = Quaternion.Euler(0f, i * 23f, 0f);
                colours.TryGetValue(items[i], out var colour);
                Paint(piece.GetComponent<Renderer>(), contentsMaterial, colour == default ? Color.grey : colour);
                piece.AddComponent<BenchTrayItem>().Ingredient = items[i];
                trayPieces.Add(piece);
            }
        }

        static void Paint(Renderer renderer, Material material, Color colour)
        {
            if (material != null) renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(block);
        }

        // ---------- pointer ----------

        void MoveStickCursor()
        {
            var move = Controls.Move;
            if (move.sqrMagnitude > 0.04f)
            {
                usingStickCursor = true;
                cursor += move * CursorPixelsPerSecond * Time.unscaledDeltaTime;
                cursor.x = Mathf.Clamp(cursor.x, 0f, Screen.width);
                cursor.y = Mathf.Clamp(cursor.y, 0f, Screen.height);
            }
            if (Controls.PointerDelta.sqrMagnitude > 0.5f) usingStickCursor = false;
        }

        Vector2 Pointer => usingStickCursor ? cursor : Controls.PointerPosition;

        void Hover()
        {
            hovered = null;
            var cam = closeUp != null ? closeUp.Camera : Camera.main;
            if (cam == null || PointerOverGui()) return;
            Physics.SyncTransforms();
            if (!Physics.Raycast(cam.ScreenPointToRay(Pointer), out var hit, 5f, ~0, QueryTriggerInteraction.Collide)) return;
            if (hit.collider.TryGetComponent<BenchJar>(out var jar)) hovered = jar;
            else if (hit.collider.TryGetComponent<BenchTrayItem>(out var piece)) hovered = piece;
        }

        void ClickAtPointer()
        {
            if (!IsOpen || Session == null) return;
            Hover();
            if (hovered is BenchJar jar)
            {
                string why = selection.Add(jar.Ingredient, Session.Inventory);
                Message = why;
            }
            else if (hovered is BenchTrayItem piece)
            {
                selection.Remove(piece.Ingredient);
                Message = string.Empty;
            }
        }

        // ---------- overlay ----------

        Rect BookRect => new Rect(ShopGui.Width - 700f, 90f, 660f, ShopGui.Height - 220f);

        Rect BoardRect => new Rect(40f, ShopGui.Height - 250f, ShopGui.Width - 800f, 220f);

        /// <summary>True when the pointer is over the recipe book or the board controls (clicks there are for the GUI).</summary>
        bool PointerOverGui()
        {
            var p = ShopGui.FromScreen(Pointer);
            return BookRect.Contains(p) || BoardRect.Contains(p);
        }

        protected override void DrawOverlay()
        {
            var session = Session;
            if (session == null) return;
            hint = hint ?? ShopGui.SceneLabel(ShopGui.SmallSize, new Color(0.95f, 0.92f, 0.85f));
            hint.wordWrap = true;
            label = label ?? ShopGui.SceneLabel(ShopGui.SmallSize, Color.white);
            small = small ?? ShopGui.SceneLabel(ShopGui.SmallSize, new Color(1f, 0.9f, 0.55f));

            GUI.Label(new Rect(40f, 24f, ShopGui.Width - 800f, 70f),
                "Click a jar to lay an ingredient on the board; click the board to put it back. Assemble makes whatever the " +
                "board holds. Gold: " + session.Economy.Gold + ". The vendor sells raw ingredients.", hint);

            var cam = closeUp != null ? closeUp.Camera : Camera.main;
            foreach (var jar in jars)
            {
                if (jar == null) continue;
                int count = session.Inventory.Count(jar.Ingredient) - selection.CountOf(jar.Ingredient);
                var style = (Object)jar == hovered ? small : label;
                ShopGui.WorldLabel(cam, jar.LabelPoint, jar.Ingredient.DisplayName + " x" + count, style, 260f, 30f);
            }

            if (usingStickCursor)
            {
                var c = ShopGui.FromScreen(cursor);
                GUI.Label(new Rect(c.x - 20f, c.y - 20f, 40f, 40f), "+", small);
            }

            DrawRecipeBook(session);
            DrawBoardControls(session);
        }

        void DrawRecipeBook(RunSession session)
        {
            var book = BookStyle.Get(BookLook.Tome);
            var inner = book.DrawPage(BookRect);
            book.Apply();
            try
            {
                GUILayout.BeginArea(inner);
                GUILayout.Label("Recipe book", book.Title);
                book.Rule();
                bookScroll = GUILayout.BeginScrollView(bookScroll, GUIStyle.none, GUI.skin.verticalScrollbar);
                bool refinedHeading = false;
                foreach (var known in flow.KnownRecipes())
                {
                    var recipe = known.Recipe;
                    if (recipe.MakesIngredient && !refinedHeading)
                    {
                        GUILayout.Space(10);
                        GUILayout.Label("Refined ingredients", book.Heading);
                        refinedHeading = true;
                    }
                    GUILayout.Space(8);
                    GUILayout.Label("<b>" + recipe.DisplayName + "</b>", book.Label);
                    GUILayout.Label(ShopText.Amounts(recipe.RequiredIngredients), book.Faded);
                    var preview = CraftedItem.Preview(recipe);
                    GUILayout.Label(preview != null
                        ? ShopText.Stats(preview)
                        : "Makes " + recipe.OutputCount + " " + recipe.OutputIngredient.DisplayName + " for your stores.", book.Faded);
                    if (known.Missing.Count > 0)
                        GUILayout.Label("You are short of " + ShopText.Amounts(known.Missing) + ".", book.Faded);
                    if (GUILayout.Button("Lay it out", GUILayout.Width(200f)))
                    {
                        var missing = selection.LayOut(recipe, session.Inventory);
                        Message = missing.Count > 0 ? "Not enough for that: short of " + ShopText.Amounts(missing) + "." : string.Empty;
                    }
                }
                GUILayout.Space(10);
                GUILayout.Label("Diagnose a patron's trouble to learn new recipes.", book.Faded);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            finally
            {
                book.Restore();
            }
        }

        void DrawBoardControls(RunSession session)
        {
            var box = BoardRect;
            GUI.Box(box, GUIContent.none);
            GUILayout.BeginArea(new Rect(box.x + 16f, box.y + 12f, box.width - 32f, box.height - 24f));
            GUILayout.Label("On the board: " + (selection.IsEmpty ? "nothing" : ShopText.Amounts(selection.AsAmounts())));
            if (session.CraftedItem != null)
                GUILayout.Label("Tonight's gear is ready: " + session.CraftedItem.Recipe.DisplayName + ". Take the patron to the door.");
            if (!string.IsNullOrEmpty(Message)) GUILayout.Label(Message);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUI.enabled = !selection.IsEmpty && session.CurrentState == GameState.Crafting;
            if (GUILayout.Button("Assemble", GUILayout.Width(220f))) Message = flow.Assemble(selection);
            GUI.enabled = !selection.IsEmpty;
            if (GUILayout.Button("Clear the board", GUILayout.Width(240f))) { selection.Clear(); Message = string.Empty; }
            GUI.enabled = true;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Step away (Esc)", GUILayout.Width(260f))) Close();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        protected override void DrawContents() { }
    }
}
