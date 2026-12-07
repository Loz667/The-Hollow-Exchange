using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Fellowship.VerticalSlice
{
    /// <summary>Presentation and scene adapter. All consequential commands are owned by FellowshipRun.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FellowshipSliceController : MonoBehaviour
    {
        [SerializeField] private FellowshipContent content;
        [SerializeField] private MaraEvidence evidence;
        [SerializeField] private MaraConversation conversation;
        [SerializeField] private ShieldInspection inspection;
        [SerializeField] private Canvas sceneCanvas;
        [SerializeField] private GameObject nativeNotebook;
        [SerializeField] private GameObject nativeDialogue;
        [SerializeField] private GameObject[] originalControlsToHide;
        [SerializeField] private Graphic[] originalInspectionGraphicsToHide;
        private RectTransform root;
        private Transform body;
        private TMP_Text status;
        private string view = "Start";
        private string notice = "";
        private MaterialId selectedMaterial = MaterialId.None;
        private bool renderPending;
        private RectTransform dragGhost;
        private readonly Dictionary<string, float> scrollPositions = new Dictionary<string, float>();
        private readonly Color ink = new Color(.89f, .91f, .9f);
        private readonly Color panel = new Color(.075f, .09f, .11f, .98f);
        private readonly Color accent = new Color(.24f, .34f, .36f);

        public FellowshipRun Run { get; private set; }
        public string CurrentView => view;
        public MaterialId SelectedMaterial => selectedMaterial;
        public event Action<string> ViewChanged;
        public event Action<string> ActionInvoked;

        public void Configure(FellowshipContent data, MaraEvidence journal, MaraConversation dialogue,
            ShieldInspection shieldInspection, Canvas canvas, GameObject notebook, GameObject conversationPanel,
            GameObject[] originalControls, Graphic[] inspectionGraphics)
        {
            content = data;
            evidence = journal;
            conversation = dialogue;
            inspection = shieldInspection;
            sceneCanvas = canvas;
            nativeNotebook = notebook;
            nativeDialogue = conversationPanel;
            originalControlsToHide = originalControls;
            originalInspectionGraphicsToHide = inspectionGraphics;
        }

        private void Start()
        {
            if (content == null || evidence == null || conversation == null || inspection == null || sceneCanvas == null || nativeNotebook == null || nativeDialogue == null)
            {
                Debug.LogError("Assign the commission content, investigation components and Canvas references on the slice controller in the entry scene.", this);
                enabled = false;
                return;
            }
            Run = new FellowshipRun(content);
            Run.Changed += OnRunChanged;
            evidence.EvidenceRecorded += OnObservation;
            evidence.TestimonyRecorded += OnTestimony;
            PrepareNativeUI();
            Render();
        }

        private void OnDestroy()
        {
            if (Run != null) Run.Changed -= OnRunChanged;
            if (evidence != null)
            {
                evidence.EvidenceRecorded -= OnObservation;
                evidence.TestimonyRecorded -= OnTestimony;
            }
        }

        private void Update()
        {
            if (Run == null) return;
#if ENABLE_INPUT_SYSTEM
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            bool escape = Input.GetKeyDown(KeyCode.Escape);
#else
            bool escape = false;
#endif
            if (escape)
            {
                if (conversation.IsOpen) conversation.CloseConversation();
                else if (Run.State.IsPaused) Resume();
                else if (view == "Notebook" || view == "Supplier" || view == "Street" || view == "Bench") SetView("Workshop");
                else if (view != "Start") Pause();
            }
            inspection.InputBlocked = view != "Workshop" || Run.State.IsPaused || Run.State.Phase != RunPhase.Commission;
            if (renderPending && !conversation.IsOpen) { renderPending = false; Render(); }
        }

        private void PrepareNativeUI()
        {
            foreach (GameObject control in originalControlsToHide)
                if (control != null) control.SetActive(false);
            inspection.gameObject.SetActive(true);
            foreach (Graphic graphic in originalInspectionGraphicsToHide)
                if (graphic != null) graphic.enabled = false;
            nativeNotebook.SetActive(false);
            nativeDialogue.SetActive(false);
            sceneCanvas.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720);
            sceneCanvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        private void OnObservation(EvidenceId id)
        {
            Execute("Record_" + id, () => Run.AddEvidence(id), evidence.LatestObservation.Replace("\n", "  "));
        }

        private void OnTestimony() => Execute("RecordTestimony", () => Run.RecordTestimony(), "Mara's account is in the Notebook.");
        private void OnRunChanged() => renderPending = true;

        public void SetView(string next)
        {
            if (Run == null || Run.State.IsPaused) return;
            if (conversation.IsOpen) conversation.CloseConversation();
            view = next;
            notice = "";
            ActionInvoked?.Invoke("View" + next);
            ViewChanged?.Invoke(next);
            Render();
        }

        private void Execute(string action, Func<CommandResult> command, string success = "")
        {
            CommandResult result = command();
            notice = result.Success ? success : ErrorMessage(result.Error);
            ActionInvoked?.Invoke(action);
            renderPending = true;
        }

        private void Begin()
        {
            Execute("StartCommission", () => Run.BeginCommission());
            if (Run.State.Phase == RunPhase.Commission) SetView("Workshop");
        }

        private void Pause()
        {
            if (conversation.IsOpen) conversation.CloseConversation();
            Execute("PauseRun", () => Run.Pause());
            Render();
        }

        private void Resume()
        {
            Execute("ResumeRun", () => Run.Resume());
            Render();
        }

        public void Restart()
        {
            if (Run.State.IsPaused) Run.Resume();
            Run.Reset();
            evidence.ResetEvidence();
            inspection.ResetInspection();
            selectedMaterial = MaterialId.None;
            scrollPositions.Clear();
            nativeNotebook.SetActive(false);
            conversation.CloseConversation();
            view = "Start";
            notice = "";
            ActionInvoked?.Invoke("RestartRun");
            ViewChanged?.Invoke(view);
            Render();
        }

        private void Render()
        {
            if (root != null)
            {
                foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>()) scrollPositions[scroll.name] = scroll.verticalNormalizedPosition;
                root.gameObject.SetActive(false); Destroy(root.gameObject);
            }
            root = Rect("FellowshipUI", sceneCanvas.transform, 0, 0, 1280, 720);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            RectTransform header = Box("Header", root, 0, 0, 1280, 82, panel);
            header.GetComponent<Image>().raycastTarget = false;
            LabelAt("Title", header, "THE HOLLOW EXCHANGE", 24, 10, 430, 28, 24);
            status = LabelAt("RunStatus", header, StatusText(), 24, 42, 1040, 30, 17);
            if (view != "Start") ButtonAt("PauseRun", header, "Pause", 1136, 20, 120, 40, Pause);
            RectTransform footer = Box("Footer", root, 0, 0, 1280, 46, panel);
            footer.anchorMin = Vector2.zero;
            footer.anchorMax = Vector2.right;
            footer.pivot = Vector2.zero;
            footer.anchoredPosition = Vector2.zero;
            footer.sizeDelta = new Vector2(0, 46);
            footer.GetComponent<Image>().raycastTarget = false;
            LabelAt("Notice", footer, notice, 24, 4, 1232, 38, 17);

            if (Run.State.IsPaused) { RenderPause(); RestoreScroll(); return; }
            if (view == "Start") { RenderStart(); RestoreScroll(); return; }
            if (view == "Workshop") RenderWorkshop();
            else if (view == "Bench") RenderBench();
            else
            {
                body = ScrollPanel(view + "Panel", root, 24, 100, 1232, 556, fillToFooter: true);
                Button("ViewWorkshop", "← Return to the workshop", () => SetView("Workshop"));
                if (view == "Notebook") RenderNotebook();
                else if (view == "Street") RenderStreet();
                else if (view == "Supplier") RenderSupplier();
                else if (view == "Report") RenderMorning();
            }
            RestoreScroll();
        }

        private void RestoreScroll()
        {
            Canvas.ForceUpdateCanvases();
            foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>())
                if (scrollPositions.TryGetValue(scroll.name, out float position)) scroll.verticalNormalizedPosition = position;
        }

        private string StatusText()
        {
            bool morning = Run.State.Phase == RunPhase.Morning;
            return (morning ? "Day 2 · " : "Day 1 · ") + Friendly(Run.State.Phase.ToString()) + "     |     Gold " + Run.State.Gold +
                "     |     Rent " + content.Rent + (morning ? " paid at dawn" : " due at dawn");
        }

        private void RenderStart()
        {
            body = ScrollPanel("StartPanel", root, 180, 120, 920, 500);
            Heading("A shield before the next descent");
            Text("Mara needs a shield for her next descent. You already have the materials to reinforce it. Inspect her shield and connect clues in your Notebook to discover other repairs.", 82);
            Text("The shop has a little gold and basic stock. A supplier across the street sells specialist ingredients. Crafting, handing over the shield, and collecting the payment are deliberate steps. Rent is charged the next morning.", 100);
            Text("Drag the shield to turn it. Click the numbered marks. At the bench, click a material then a slot, or drag it into a slot. Escape opens pause.", 72);
            Button("StartCommission", "Open the shop · begin Mara's commission", Begin);
        }

        private void RenderPause()
        {
            body = ScrollPanel("PausePanel", root, 300, 140, 680, 430);
            Heading("Shop paused");
            Text("Your notes, purchases and ingredient slots are kept while paused.", 60);
            Button("ResumeRun", "Resume", Resume);
            Button("RestartRun", "Restart this commission", Restart);
        }

        private void RenderWorkshop()
        {
            body = ScrollPanel("WorkshopPanel", root, 850, 100, 406, 556, fillToFooter: true);
            Heading("Mara's commission");
            Text("Mara brought the shield back from her last descent. You can take it to the bench now or look for clues first.", 92);
            if (Run.State.Phase == RunPhase.Commission)
            {
                Button("TalkToMara", "Talk to Mara", () =>
                {
                    ActionInvoked?.Invoke("TalkToMara");
                    conversation.OpenConversation();
                });
                Button("ViewNotebook", "Open Notebook · connect evidence", () => SetView("Notebook"));
                Button("ViewStreet", "Step into the street", () => SetView("Street"));
                Button("ViewBench", "Use the workbench", () => SetView("Bench"));
                if (evidence.ObservationContents.Length > 0)
                {
                    Heading("Evidence found");
                    Text(evidence.ObservationContents, Mathf.Max(64, Run.State.Evidence.Count * 72));
                }
            }
            else if (Run.State.Phase == RunPhase.Crafted)
            {
                Text("The shield is finished. Hand it to Mara to receive payment.", 65);
                Button("DeliverShield", "Deliver the shield to Mara", Deliver);
                Button("ViewBench", "Review the finished shield", () => SetView("Bench"));
            }
            else if (Run.State.Phase == RunPhase.Delivered)
            {
                Text(DeliveryText(), 160).name = "DeliveryReactionText";
                Button("AdvanceMorning", "Close the shop · next morning", Morning);
            }
            else if (Run.State.Phase == RunPhase.Morning)
                Button("ViewReport", "Read Mara's field report", () => SetView("Report"));
            LabelAt("InspectionInstructions", root,
                "INSPECTION\nDrag the shield to rotate it. Click numbered marks.\nTurn it over to examine the straps on the reverse.", 24, 556, 792, 100, 20);
        }

        private void RenderNotebook()
        {
            Heading("Notebook · observations and connections");
            Text(evidence.NotebookContents.Length == 0 ? "No notes yet. Talk to Mara and inspect the shield." : evidence.NotebookContents, Mathf.Max(78, evidence.NoteCount * 78));
            EvidenceId[] choices = Run.State.Evidence
                .Where(id => id != EvidenceId.PreviousBlueMineralLead)
                .OrderBy(id => id).ToArray();
            Text(choices.Length < 2
                ? "Inspect two marks on the shield to compare your observations here."
                : "Choose two observations that might share a cause, then record the deduction they support.", 78);
            for (int a = 0; a < choices.Length; a++)
                for (int b = a + 1; b < choices.Length; b++)
                {
                    EvidenceId first = choices[a], second = choices[b];
                    Button("Connect_" + first + "_" + second, "Connect " + Friendly(first.ToString()) + " + " + Friendly(second.ToString()),
                        () => Execute("Connect_" + first + "_" + second, () => Run.ConnectEvidence(first, second), "Connection recorded. Choose the supported deduction below."));
                }
            Button("Deduce_ChemicalDamage", "Record deduction · chemical damage", () => Execute("Deduce_ChemicalDamage", () => Run.Deduce(DeductionId.ChemicalDamage), "Chemical damage confirmed. The neutralising repair is now available."));
            Button("Deduce_ReactiveMineral", "Record deduction · reactive mineral", () => Execute("Deduce_ReactiveMineral", () => Run.Deduce(DeductionId.ReactiveMineral), "Reactive mineral confirmed. The reactive repair is now available."));
            Text(KnowledgeText(), 94).name = "KnowledgeText";
        }

        private void RenderStreet()
        {
            Heading("The street · supplier's stall");
            Text("Across from your shop, a supplier is unpacking reagents and mineral fragments. Ask about each specialist material before buying it.", 80);
            Button("ViewSupplier", "Visit the reagent supplier", () => SetView("Supplier"));
            Button("ViewBench", "Return directly to the workbench", () => SetView("Bench"));
        }

        private void RenderSupplier()
        {
            Heading("Supplier · stock and research");
            Text("Research and purchases spend shop gold immediately. Stock is limited; purchases cannot be undone.", 58);
            foreach (ResearchId id in Enum.GetValues(typeof(ResearchId)))
            {
                ResearchId research = id;
                ResearchDefinition option = Run.ResearchOption(id);
                bool known = Run.State.CompletedResearch.Contains(id);
                Button("Research_" + id, option.Name + (known ? " · researched" : " · " + option.Price + " gold"), () => Execute("Research_" + research, () => Run.Research(research), option.Note));
                if (known) Text(option.Note, 64);
            }
            RenderSupplierStock();
            Text(KnowledgeText(), 94);
            Button("ViewBench", "Go to the workbench", () => SetView("Bench"));
        }

        private void RenderBench()
        {
            body = ScrollPanel("BenchRecipesPanel", root, 24, 100, 592, 556, fillToFooter: true);
            Button("ViewWorkshop", "← Return to the workshop", () => SetView("Workshop"));
            Heading("Workbench · choose a recipe");
            foreach (RecipeId id in Enum.GetValues(typeof(RecipeId)))
            {
                RecipeId recipe = id;
                Button("SelectRecipe_" + id, RecipeButtonText(id), () => Execute("SelectRecipe_" + recipe, () => Run.SelectRecipe(recipe), "Recipe selected. Fill its ingredient slots."));
            }
            RenderPreview();
            body = ScrollPanel("BenchIngredientsPanel", root, 634, 100, 622, 556, fillToFooter: true);
            Heading("Ingredients");
            Text("Click a material, then a slot · or drag into a slot.\nSelected: " + Friendly(selectedMaterial.ToString()), 48, 17);
            RenderInventory();
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                RectTransform row = LayoutRow("IngredientSlotRow", 44);
                Button slotButton = ButtonAt("Slot_" + i, row, SlotText(i), 0, 0, 432, 44, () => Slot(slot, selectedMaterial));
                slotButton.gameObject.AddComponent<FellowshipMaterialDrop>().Configure(this, i);
                ButtonAt("ClearSlot_" + i, row, "Clear", 442, 0, 112, 44, () => Execute("ClearSlot_" + slot, () => Run.ClearSlot(slot), "Ingredient returned to available inventory."));
            }
            Text("Slots reserve stock. Crafting consumes ingredients and its gold fee together.", 44, 17);
            if (Run.State.Phase == RunPhase.Commission) Button("CraftShield", "Craft the shield", () => Execute("CraftShield", () => Run.Craft(), "Shield crafted. Return to Mara to deliver it and receive payment."));
            if (Run.State.Phase == RunPhase.Crafted) Button("DeliverShield", "Deliver the finished shield to Mara", Deliver);
            if (Run.State.Phase == RunPhase.Delivered) { Text(DeliveryText(), 130); Button("AdvanceMorning", "Close the shop · next morning", Morning); }
        }

        private void Deliver() => Execute("DeliverShield", () => Run.Deliver(), "Mara accepted the shield. Payment received. Close the shop when ready.");
        private void Morning()
        {
            Execute("AdvanceMorning", () => Run.AdvanceMorning());
            if (Run.State.Phase == RunPhase.Morning) SetView("Report");
        }

        private void RenderMorning()
        {
            Heading("The next morning");
            RenderMorningReport();
            Button("ReplayCommission", "Replay Mara's commission", Restart);
        }

        private string KnowledgeText()
        {
            string links = Run.State.Links.Count == 0 ? "No connections recorded." : string.Join("; ", Run.State.Links.Select(x => Friendly(x.First.ToString()) + " + " + Friendly(x.Second.ToString())));
            return "Chemical damage: " + Run.Knowledge(DeductionId.ChemicalDamage) + "\nReactive mineral: " + Run.Knowledge(DeductionId.ReactiveMineral) + "\nConnections: " + links;
        }

        private string RecipeButtonText(RecipeId id)
        {
            RecipeDefinition recipe = Run.Recipe(id);
            bool available = Run.IsRecipeAvailable(id);
            string requirement = id == RecipeId.Neutralising ? "confirm chemical damage in Notebook" : "confirm reactive mineral in Notebook";
            return (Run.State.SelectedRecipe == id ? "Selected · " : "") + recipe.Name + " · " + (available ? "available" : "LOCKED · " + requirement);
        }

        private void RenderPreview()
        {
            CraftPreview p = Run.State.Preview;
            Heading(p.Name);
            Text("Quality " + p.Quality + " / 100     Effectiveness " + p.Effectiveness + " / 100\nRisk " + p.Risk + " / 100\nCrafting fee " + p.CraftCost + " gold · ingredient value " + p.IngredientValue + " gold\nTotal investment " + p.TotalCost + " gold · payment " + Run.Recipe(p.Recipe).Payment + " gold", 125).name = "CraftPreviewText";
            Text("REQUIRED\n" + string.Join("\n", p.Ingredients.Select(x => x.Required + " × " + Run.Material(x.Material).Name + " · owned " + x.Owned + " · slotted " + x.Slotted)), 110).name = "RecipeRequirementsText";
            Text(p.CanCraft ? "Ready to craft." : "Fill the exact recipe ingredients into the slots. The third slot is unused for a two-ingredient recipe.", 62);
        }

        private void RenderInventory()
        {
            List<MaterialDefinition> materials = Run.Materials.Where(x => x.Id != MaterialId.ReturnedCrystal || Run.State.Inventory[x.Id] > 0).ToList();
            for (int i = 0; i < materials.Count; i += 2)
            {
                RectTransform row = LayoutRow("InventoryRow", 46);
                for (int col = 0; col < 2 && i + col < materials.Count; col++)
                {
                    MaterialDefinition material = materials[i + col];
                    int reserved = Run.State.Slots.Count(x => x == material.Id);
                    string label = material.Name + " × " + Run.State.Inventory[material.Id] + (reserved > 0 ? " (" + reserved + " reserved)" : "");
                    Button button = ButtonAt("Inventory_" + material.Id, row, label, col * 282, 0, 272, 46, () => SelectMaterial(material.Id));
                    button.gameObject.AddComponent<FellowshipMaterialDrag>().Configure(this, material.Id);
                }
            }
        }

        private string SlotText(int index)
        {
            MaterialId material = Run.State.Slots[index];
            bool used = index < Run.Recipe(Run.State.SelectedRecipe).Ingredients.Sum(x => x.Quantity);
            return "Slot " + (index + 1) + " · " + (material == MaterialId.None ? (used ? "empty" : "unused for this recipe") : Run.Material(material).Name);
        }

        private void RenderSupplierStock()
        {
            foreach (MaterialDefinition material in Run.Materials.Where(x => x.VendorStock > 0))
            {
                MaterialId id = material.Id;
                bool unlocked = Run.IsMaterialUnlocked(id);
                Text(material.Name + " · " + material.Price + " gold each · stock " + Run.State.VendorStock[id] + " · owned " + Run.State.Inventory[id] + "\n" + material.Description + (unlocked ? "" : "\nLOCKED · confirm the reactive-mineral deduction in the Notebook."), unlocked ? 82 : 108);
                Button("Purchase_" + id, "Buy 1 " + material.Name + " · " + material.Price + " gold", () => Execute("Purchase_" + id, () => Run.Purchase(id, 1), "Purchased " + material.Name + "."));
            }
        }

        private string DeliveryText()
        {
            DeliveryResult result = Run.State.Delivery;
            return result == null ? "The finished shield is ready for Mara." : "MARA\n" + result.Reaction + "\n\nPayment received: " + result.Payment + " gold.\nGold now: " + Run.State.Gold + ". Rent " + Run.State.RentDue + " will be charged at dawn.";
        }

        private void RenderMorningReport()
        {
            MorningResult morning = Run.State.MorningReport;
            if (morning == null) { Text("Close the shop after delivering Mara's shield to see her next field report.", 72); return; }
            Text("MARA'S FIELD REPORT\n" + morning.Report, 115).name = "MorningReportText";
            Text("Shop ledger\nPayment received " + Run.State.Delivery.Payment + " gold · rent paid " + morning.Rent + " gold\nGold remaining " + Run.State.Gold, 86).name = "LedgerText";
            if (morning.SampleQuantity > 0)
            {
                Text("RETURNED SAMPLE\n" + morning.NewClue + "\n" + Run.Material(morning.SampleMaterial).Name + " × " + morning.SampleQuantity + " has been added to inventory. A new ingredient is unlocked.", 116).name = "ReturnedSampleText";
            }
            else Text("No physical sample returned with this repair. A different approach may reveal more on a replay.", 60);
            Text("A NEW COMMISSION\n" + morning.Teaser, 105).name = "TeaserText";
        }

        private static string ErrorMessage(CommandError error)
        {
            switch (error)
            {
                case CommandError.Paused: return "Resume the shop before taking that action.";
                case CommandError.WrongPhase: return "That action is not available at this stage of the commission.";
                case CommandError.AlreadyDone: return "Already recorded or selected. Nothing was spent.";
                case CommandError.MissingEvidence: return "Inspect the required shield marks before making that connection or deduction.";
                case CommandError.MissingConnection: return "Connect pitting + straps first. For reactive mineral, also connect residue with pitting or straps.";
                case CommandError.MissingDeduction: return "Confirm chemical damage before deducing the reactive mineral.";
                case CommandError.Locked: return "Confirm the required deduction in the Notebook to unlock this option.";
                case CommandError.InsufficientGold: return "Not enough shop gold. Nothing was spent.";
                case CommandError.OutOfStock: return "The supplier has no more of that material. Nothing was spent.";
                case CommandError.InsufficientMaterial: return "No unreserved unit of that material remains in inventory.";
                case CommandError.IncompleteRecipe: return "Slots must contain exactly the required ingredients. Check the recipe and clear extra materials.";
                default: return "That selection is not available. Nothing changed.";
            }
        }

        public void SelectMaterial(MaterialId material)
        {
            selectedMaterial = material;
            notice = "Selected " + Friendly(material.ToString()) + ". Click an ingredient slot.";
            ActionInvoked?.Invoke("Inventory_" + material);
            renderPending = true;
        }

        public void Slot(int index, MaterialId material)
        {
            if (material == MaterialId.None) { notice = "Choose an inventory material first."; renderPending = true; return; }
            Execute("Slot_" + index, () => Run.SlotMaterial(index, material), "Ingredient reserved in slot " + (index + 1) + ".");
        }

        public void BeginMaterialDrag(MaterialId material, PointerEventData pointer)
        {
            selectedMaterial = material;
            if (dragGhost != null) Destroy(dragGhost.gameObject);
            dragGhost = Box("DraggedMaterial", root, 0, 0, 250, 46, accent);
            dragGhost.GetComponent<Image>().raycastTarget = false;
            LabelAt("DragLabel", dragGhost, Friendly(material.ToString()), 10, 4, 230, 38, 18);
            MoveMaterialDrag(pointer);
        }

        public void MoveMaterialDrag(PointerEventData pointer)
        {
            if (dragGhost != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer.position, null, out Vector2 p))
                dragGhost.anchoredPosition = p + new Vector2(20, -20);
        }

        public void EndMaterialDrag()
        {
            if (dragGhost != null) Destroy(dragGhost.gameObject);
            dragGhost = null;
        }

        private static string Friendly(string value)
        {
            return System.Text.RegularExpressions.Regex.Replace(value, "(?<!^)([A-Z])", " $1").Trim();
        }

        private RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        private RectTransform Box(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            RectTransform rt = Rect(name, parent, x, y, width, height);
            rt.gameObject.AddComponent<Image>().color = color;
            return rt;
        }

        private TMP_Text LabelAt(string name, Transform parent, string text, float x, float y, float width, float height, float size)
        {
            RectTransform rt = Rect(name, parent, x, y, width, height);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text; label.fontSize = size; label.color = ink;
            label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        private Button ButtonAt(string name, Transform parent, string text, float x, float y, float width, float height, Action clicked)
        {
            RectTransform rt = Box(name, parent, x, y, width, height, accent);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            var colors = b.colors; colors.highlightedColor = new Color(1.25f, 1.25f, 1.2f); colors.pressedColor = new Color(.7f, .8f, .8f); b.colors = colors;
            TMP_Text label = LabelAt(name + "_Label", rt, text, 12, 4, width - 24, height - 8, 19);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            b.onClick.AddListener(() => clicked());
            return b;
        }

        private Transform ScrollPanel(string name, Transform parent, float x, float y, float width, float height, bool fillToFooter = false)
        {
            RectTransform outer = Box(name, parent, x, y, width, height, panel);
            if (fillToFooter)
            {
                outer.anchorMin = Vector2.zero;
                outer.anchorMax = Vector2.up;
                outer.offsetMin = new Vector2(x, 64);
                outer.offsetMax = new Vector2(x + width, -y);
            }
            ScrollRect scroll = outer.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            RectTransform viewport = Rect("Viewport", outer, 12, 8, width - 24, height - 16);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12, 8);
            viewport.offsetMax = new Vector2(-12, -8);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform stack = Rect("Content", viewport, 8, 8, width - 40, 0);
            var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            layout.padding = new RectOffset(0, 0, 0, 20);
            stack.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = stack;
            return stack;
        }

        private void Heading(string text) => Text(text, 42, 25);
        private RectTransform LayoutRow(string name, float height)
        {
            RectTransform row = Rect(name, body, 0, 0, 554, height);
            var e = row.gameObject.AddComponent<LayoutElement>(); e.minHeight = height; e.preferredHeight = height;
            return row;
        }
        private TMP_Text Text(string text, float height = 55, float size = 19)
        {
            TMP_Text label = LabelAt("Text", body, text, 0, 0, 1160, height, size);
            var e = label.gameObject.AddComponent<LayoutElement>(); e.minHeight = height; e.preferredHeight = height;
            return label;
        }

        private Button Button(string name, string text, Action clicked)
        {
            Button b = ButtonAt(name, body, text, 0, 0, 1150, 46, clicked);
            var e = b.gameObject.AddComponent<LayoutElement>(); e.minHeight = 46; e.preferredHeight = 46;
            // Stretch the label to its parent after the layout group applies the actual panel width.
            RectTransform label = b.transform.GetChild(0).GetComponent<RectTransform>();
            label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(12, 4); label.offsetMax = new Vector2(-12, -4);
            return b;
        }
    }

    public sealed class FellowshipMaterialDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private FellowshipSliceController owner;
        private MaterialId material;
        public void Configure(FellowshipSliceController controller, MaterialId id) { owner = controller; material = id; }
        public void OnBeginDrag(PointerEventData e) => owner.BeginMaterialDrag(material, e);
        public void OnDrag(PointerEventData e) => owner.MoveMaterialDrag(e);
        public void OnEndDrag(PointerEventData e) => owner.EndMaterialDrag();
        public MaterialId Material => material;
    }

    public sealed class FellowshipMaterialDrop : MonoBehaviour, IDropHandler
    {
        private FellowshipSliceController owner;
        private int index;
        public void Configure(FellowshipSliceController controller, int slot) { owner = controller; index = slot; }
        public void OnDrop(PointerEventData e)
        {
            if (e.pointerDrag != null && e.pointerDrag.TryGetComponent(out FellowshipMaterialDrag drag)) owner.Slot(index, drag.Material);
        }
    }
}
