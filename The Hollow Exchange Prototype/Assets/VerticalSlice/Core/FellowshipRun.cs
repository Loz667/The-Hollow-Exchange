using System;
using System.Collections.Generic;
using System.Linq;

namespace Fellowship.VerticalSlice
{
    /// <summary>Authoritative one-night state machine. All mutations pass through validated commands.</summary>
    public sealed class FellowshipRun
    {
        private readonly Dictionary<MaterialId, MaterialDefinition> materials;
        private readonly Dictionary<RecipeId, RecipeDefinition> recipes;
        private readonly Dictionary<ResearchId, ResearchDefinition> research;
        private readonly int startingGold, rent;
        private readonly string testimonyText, teaserText, clueText;
        private readonly Dictionary<MaterialId, int> inventory = new Dictionary<MaterialId, int>();
        private readonly Dictionary<MaterialId, int> stock = new Dictionary<MaterialId, int>();
        private readonly List<EvidenceId> evidence = new List<EvidenceId>();
        private readonly List<EvidenceLink> links = new List<EvidenceLink>();
        private readonly HashSet<DeductionId> confirmed = new HashSet<DeductionId>();
        private readonly List<ResearchId> completedResearch = new List<ResearchId>();
        private readonly MaterialId[] slots = new MaterialId[3];
        private RunPhase phase;
        private bool paused, testimony, returnedIngredient, rentCharged;
        private int gold;
        private RecipeId selected;
        private CraftedShield shield;
        private DeliveryResult delivery;
        private MorningResult morning;
        public FellowshipState State { get; private set; }
        public event Action Changed;
        public IReadOnlyList<MaterialDefinition> Materials { get; }
        public IReadOnlyList<RecipeDefinition> Recipes { get; }
        public IReadOnlyList<ResearchDefinition> ResearchOptions { get; }
        public string CommissionText { get; }

        public FellowshipRun(IFellowshipContent content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            ValidateContent(content);
            startingGold = content.StartingGold; rent = content.Rent; testimonyText = content.TestimonyText;
            teaserText = content.TeaserText; clueText = content.NewClueText; CommissionText = content.CommissionText;
            materials = content.Materials.ToDictionary(m => m.Id);
            recipes = content.Recipes.ToDictionary(r => r.Id);
            research = content.Research.ToDictionary(r => r.Id);
            Materials = materials.Values.OrderBy(m => m.Id).ToList().AsReadOnly();
            Recipes = recipes.Values.OrderBy(r => r.Id).ToList().AsReadOnly();
            ResearchOptions = research.Values.OrderBy(r => r.Id).ToList().AsReadOnly();
            Initialise(); Publish(false);
        }

        public MaterialDefinition Material(MaterialId id) => materials.TryGetValue(id, out var value) ? value : null;
        public RecipeDefinition Recipe(RecipeId id) => recipes.TryGetValue(id, out var value) ? value : null;
        public ResearchDefinition ResearchOption(ResearchId id) => research.TryGetValue(id, out var value) ? value : null;
        public bool IsRecipeAvailable(RecipeId id) => recipes.ContainsKey(id) && (id == RecipeId.Basic || confirmed.Contains(id == RecipeId.Neutralising ? DeductionId.ChemicalDamage : DeductionId.ReactiveMineral));
        public bool IsMaterialUnlocked(MaterialId id)
        {
            if (!materials.TryGetValue(id, out var definition)) return false;
            return definition.UnlockRule == MaterialUnlockRule.Always ||
                definition.UnlockRule == MaterialUnlockRule.ReactiveInsight && confirmed.Contains(DeductionId.ReactiveMineral) ||
                definition.UnlockRule == MaterialUnlockRule.ReturnedSample && returnedIngredient;
        }
        public KnowledgeStatus Knowledge(DeductionId id)
        {
            if (confirmed.Contains(id)) return KnowledgeStatus.Confirmed;
            if (id == DeductionId.ChemicalDamage && (evidence.Contains(EvidenceId.Pitting) || evidence.Contains(EvidenceId.Straps))) return KnowledgeStatus.Suspected;
            if (id == DeductionId.ReactiveMineral && evidence.Contains(EvidenceId.Residue)) return KnowledgeStatus.Suspected;
            return KnowledgeStatus.Unknown;
        }
        public CraftPreview PreviewFor(RecipeId id)
        {
            if (!recipes.TryGetValue(id, out var recipe)) return null;
            var requirements = new List<IngredientPreview>();
            int ingredientValue = 0;
            foreach (var ingredient in recipe.Ingredients)
            {
                int slotted = selected == id ? slots.Count(m => m == ingredient.Material) : 0;
                requirements.Add(new IngredientPreview(ingredient.Material, ingredient.Quantity, inventory[ingredient.Material], slotted, materials[ingredient.Material].Price));
                ingredientValue += materials[ingredient.Material].Price * ingredient.Quantity;
            }
            bool ready = selected == id && phase == RunPhase.Commission && !paused && IsRecipeAvailable(id) && gold >= recipe.CraftCost &&
                requirements.All(i => i.Owned >= i.Required && i.Slotted == i.Required) && slots.Count(m => m != MaterialId.None) == recipe.Ingredients.Sum(i => i.Quantity);
            return new CraftPreview(recipe, IsRecipeAvailable(id), ready, ingredientValue, requirements);
        }
        public CommandResult BeginCommission()
        {
            if (paused) return Reject(CommandError.Paused);
            if (phase != RunPhase.Start) return Reject(CommandError.WrongPhase);
            phase = RunPhase.Commission; return Commit();
        }
        public CommandResult RecordTestimony()
        {
            var check = Editing(); if (!check.Success) return check;
            if (testimony) return Reject(CommandError.AlreadyDone);
            testimony = true; AwardPreviousLead(); return Commit();
        }
        public CommandResult AddEvidence(EvidenceId id)
        {
            var check = Editing(); if (!check.Success) return check;
            if (!Enum.IsDefined(typeof(EvidenceId), id) || id == EvidenceId.PreviousBlueMineralLead) return Reject(CommandError.InvalidId);
            if (evidence.Contains(id)) return Reject(CommandError.AlreadyDone);
            evidence.Add(id); AwardPreviousLead(); return Commit();
        }
        public CommandResult ConnectEvidence(EvidenceId first, EvidenceId second)
        {
            var check = Editing(); if (!check.Success) return check;
            if (!Enum.IsDefined(typeof(EvidenceId), first) || !Enum.IsDefined(typeof(EvidenceId), second) || first == second || first == EvidenceId.PreviousBlueMineralLead || second == EvidenceId.PreviousBlueMineralLead) return Reject(CommandError.InvalidId);
            if (!evidence.Contains(first) || !evidence.Contains(second)) return Reject(CommandError.MissingEvidence);
            var link = new EvidenceLink(first, second);
            if (links.Contains(link)) return Reject(CommandError.AlreadyDone);
            links.Add(link); return Commit();
        }
        public CommandResult Deduce(DeductionId id)
        {
            var check = Editing(); if (!check.Success) return check;
            if (!Enum.IsDefined(typeof(DeductionId), id)) return Reject(CommandError.InvalidId);
            if (confirmed.Contains(id)) return Reject(CommandError.AlreadyDone);
            if (!evidence.Contains(EvidenceId.Pitting) || !evidence.Contains(EvidenceId.Straps) || id == DeductionId.ReactiveMineral && !evidence.Contains(EvidenceId.Residue)) return Reject(CommandError.MissingEvidence);
            if (!links.Contains(new EvidenceLink(EvidenceId.Pitting, EvidenceId.Straps))) return Reject(CommandError.MissingConnection);
            if (id == DeductionId.ReactiveMineral)
            {
                if (!confirmed.Contains(DeductionId.ChemicalDamage)) return Reject(CommandError.MissingDeduction);
                if (!links.Contains(new EvidenceLink(EvidenceId.Residue, EvidenceId.Pitting)) && !links.Contains(new EvidenceLink(EvidenceId.Residue, EvidenceId.Straps))) return Reject(CommandError.MissingConnection);
            }
            confirmed.Add(id); return Commit();
        }
        public CommandResult Purchase(MaterialId id, int quantity = 1)
        {
            var check = Editing(); if (!check.Success) return check;
            if (!materials.ContainsKey(id)) return Reject(CommandError.InvalidId);
            if (quantity <= 0) return Reject(CommandError.InvalidQuantity);
            if (!IsMaterialUnlocked(id)) return Reject(CommandError.Locked);
            if (stock[id] < quantity) return Reject(CommandError.OutOfStock);
            long cost = (long)materials[id].Price * quantity;
            if (cost > gold) return Reject(CommandError.InsufficientGold);
            if ((long)inventory[id] + quantity > int.MaxValue) return Reject(CommandError.InvalidQuantity);
            gold -= (int)cost; inventory[id] += quantity; stock[id] -= quantity; return Commit();
        }
        public CommandResult Research(ResearchId id)
        {
            var check = Editing(); if (!check.Success) return check;
            if (!research.TryGetValue(id, out var definition)) return Reject(CommandError.InvalidId);
            if (completedResearch.Contains(id)) return Reject(CommandError.AlreadyDone);
            if (gold < definition.Price) return Reject(CommandError.InsufficientGold);
            gold -= definition.Price; completedResearch.Add(id); return Commit();
        }
        public CommandResult SelectRecipe(RecipeId id)
        {
            var check = Editing(); if (!check.Success) return check;
            if (!recipes.ContainsKey(id)) return Reject(CommandError.InvalidId);
            if (!IsRecipeAvailable(id)) return Reject(CommandError.Locked);
            if (selected == id) return Reject(CommandError.AlreadyDone);
            selected = id; Array.Clear(slots, 0, slots.Length); return Commit();
        }
        public CommandResult SlotMaterial(int slot, MaterialId id)
        {
            var check = Editing(); if (!check.Success) return check;
            if (slot < 0 || slot >= slots.Length) return Reject(CommandError.InvalidSlot);
            if (!materials.ContainsKey(id)) return Reject(CommandError.InvalidId);
            if (!IsMaterialUnlocked(id)) return Reject(CommandError.Locked);
            if (slots[slot] == id) return Reject(CommandError.AlreadyDone);
            if (inventory[id] <= slots.Where((m, i) => i != slot).Count(m => m == id)) return Reject(CommandError.InsufficientMaterial);
            slots[slot] = id; return Commit();
        }
        public CommandResult ClearSlot(int slot)
        {
            var check = Editing(); if (!check.Success) return check;
            if (slot < 0 || slot >= slots.Length) return Reject(CommandError.InvalidSlot);
            if (slots[slot] == MaterialId.None) return Reject(CommandError.AlreadyDone);
            slots[slot] = MaterialId.None; return Commit();
        }
        public CommandResult Craft()
        {
            var check = Editing(); if (!check.Success) return check;
            var recipe = recipes[selected];
            if (!IsRecipeAvailable(selected)) return Reject(CommandError.Locked);
            if (gold < recipe.CraftCost) return Reject(CommandError.InsufficientGold);
            if (!PreviewFor(selected).CanCraft) return Reject(CommandError.IncompleteRecipe);
            foreach (var ingredient in recipe.Ingredients) inventory[ingredient.Material] -= ingredient.Quantity;
            gold -= recipe.CraftCost; shield = new CraftedShield(recipe); phase = RunPhase.Crafted;
            Array.Clear(slots, 0, slots.Length); return Commit();
        }
        public CommandResult Deliver()
        {
            if (paused) return Reject(CommandError.Paused);
            if (phase != RunPhase.Crafted) return Reject(CommandError.WrongPhase);
            var recipe = recipes[shield.Recipe];
            if ((long)gold + recipe.Payment > int.MaxValue) return Reject(CommandError.InvalidQuantity);
            gold += recipe.Payment; delivery = new DeliveryResult(recipe.Payment, recipe.DeliveryReaction); phase = RunPhase.Delivered; return Commit();
        }
        public CommandResult AdvanceMorning()
        {
            if (paused) return Reject(CommandError.Paused);
            if (phase != RunPhase.Delivered) return Reject(CommandError.WrongPhase);
            bool sample = shield.Recipe == RecipeId.Reactive;
            gold -= rent; rentCharged = true;
            if (sample) { returnedIngredient = true; inventory[MaterialId.ReturnedCrystal]++; }
            morning = new MorningResult(recipes[shield.Recipe].MorningReport, rent, teaserText, clueText, sample);
            phase = RunPhase.Morning; return Commit();
        }
        public CommandResult Pause()
        { if (paused) return Reject(CommandError.AlreadyDone); paused = true; return Commit(); }
        public CommandResult Resume()
        { if (!paused) return Reject(CommandError.AlreadyDone); paused = false; return Commit(); }
        public CommandResult Reset()
        { if (paused) return Reject(CommandError.Paused); Initialise(); return Commit(); }
        private void Initialise()
        {
            phase = RunPhase.Start; paused = false; testimony = false; returnedIngredient = false; rentCharged = false;
            gold = startingGold; selected = RecipeId.Basic; shield = null; delivery = null; morning = null;
            evidence.Clear(); links.Clear(); confirmed.Clear(); completedResearch.Clear(); inventory.Clear(); stock.Clear(); Array.Clear(slots, 0, slots.Length);
            foreach (var m in materials.Values) { inventory.Add(m.Id, m.StartingQuantity); stock.Add(m.Id, m.VendorStock); }
        }
        private void AwardPreviousLead()
        { if (testimony && evidence.Contains(EvidenceId.Residue) && !evidence.Contains(EvidenceId.PreviousBlueMineralLead)) evidence.Add(EvidenceId.PreviousBlueMineralLead); }
        private CommandResult Editing() => paused ? Reject(CommandError.Paused) : phase != RunPhase.Commission ? Reject(CommandError.WrongPhase) : new CommandResult(CommandError.None, "");
        private static CommandResult Reject(CommandError error)
        {
            string message;
            switch (error)
            {
                case CommandError.Paused: message = "Resume the night before taking this action."; break;
                case CommandError.WrongPhase: message = "This action is unavailable at this stage of the commission."; break;
                case CommandError.InvalidId: message = "Choose a valid observation, ingredient, or recipe."; break;
                case CommandError.InvalidQuantity: message = "Choose a positive quantity within the available stock."; break;
                case CommandError.AlreadyDone: message = "That action has already been completed."; break;
                case CommandError.MissingEvidence: message = "Inspect the required physical evidence first."; break;
                case CommandError.MissingConnection: message = "Manually connect the relevant physical observations in the Notebook first."; break;
                case CommandError.MissingDeduction: message = "Confirm Chemical Damage before confirming Reactive Mineral."; break;
                case CommandError.Locked: message = "Confirm the required Notebook deduction to unlock this option."; break;
                case CommandError.InsufficientGold: message = "You do not have enough gold. Your basic shield can always be completed with the starter iron and leather."; break;
                case CommandError.OutOfStock: message = "The supplier does not have that many units remaining."; break;
                case CommandError.InsufficientMaterial: message = "There are no unreserved units of that ingredient left."; break;
                case CommandError.InvalidSlot: message = "Choose one of the three ingredient slots."; break;
                default: message = "Slot exactly the recipe's required ingredients before crafting."; break;
            }
            return new CommandResult(error, message);
        }
        private CommandResult Commit() { Publish(true); return new CommandResult(CommandError.None, ""); }
        private void Publish(bool notify)
        {
            var deductions = new Dictionary<DeductionId, KnowledgeStatus>();
            foreach (DeductionId d in Enum.GetValues(typeof(DeductionId))) deductions.Add(d, Knowledge(d));
            State = new FellowshipState(phase, paused, gold, rent, rentCharged, testimony, testimonyText, selected,
                inventory, stock, evidence, links, deductions, completedResearch,
                materials.Keys.Where(IsMaterialUnlocked).OrderBy(m => m).ToList(), recipes.Keys.Where(IsRecipeAvailable).OrderBy(r => r).ToList(),
                slots, PreviewFor(selected), shield, delivery, morning, returnedIngredient);
            if (notify) Changed?.Invoke();
        }
        private static void ValidateContent(IFellowshipContent content)
        {
            if (content.StartingGold < 0 || content.Rent < 0) throw new ArgumentException("Starting gold and rent must be nonnegative.");
            var ms = content.Materials; var rs = content.Recipes; var study = content.Research;
            if (ms == null || rs == null || study == null || ms.Any(m => m == null) || rs.Any(r => r == null) || study.Any(r => r == null)) throw new ArgumentException("Content tables are required.");
            if (ms.Count != 5 || ms.Select(m => m.Id).Distinct().Count() != 5 || ms.Any(m => m.Id == MaterialId.None || !Enum.IsDefined(typeof(MaterialId), m.Id) || !Enum.IsDefined(typeof(MaterialUnlockRule), m.UnlockRule) || m.StartingQuantity < 0 || m.Price < 0 || m.VendorStock < 0)) throw new ArgumentException("Materials require one valid entry per material.");
            if (rs.Count != 3 || rs.Select(r => r.Id).Distinct().Count() != 3 || rs.Any(r => !Enum.IsDefined(typeof(RecipeId), r.Id) || r.CraftCost < 0 || r.Payment < 0 || r.Quality < 0 || r.Quality > 100 || r.Effectiveness < 0 || r.Effectiveness > 100 || r.Risk < 0 || r.Risk > 100)) throw new ArgumentException("Recipes require valid unique entries and metrics from 0 to 100.");
            if (study.Count != 2 || study.Select(r => r.Id).Distinct().Count() != 2 || study.Any(r => !Enum.IsDefined(typeof(ResearchId), r.Id) || r.Price < 0)) throw new ArgumentException("Research requires valid unique entries.");
            foreach (var r in rs)
            {
                var expected = r.Id == RecipeId.Basic ? new[] { MaterialId.Iron, MaterialId.Leather } : r.Id == RecipeId.Neutralising ? new[] { MaterialId.Iron, MaterialId.NeutralisingExtract } : new[] { MaterialId.Iron, MaterialId.BlueMineral, MaterialId.NeutralisingExtract };
                if (r.Ingredients.Count != expected.Length || r.Ingredients.Any(i => i == null || i.Quantity != 1) || !r.Ingredients.Select(i => i.Material).OrderBy(i => i).SequenceEqual(expected.OrderBy(i => i))) throw new ArgumentException("Shield routes must retain their authored base ingredients.");
            }
            var returned = ms.First(m => m.Id == MaterialId.ReturnedCrystal);
            if (returned.StartingQuantity != 0 || returned.VendorStock != 0 || returned.UnlockRule != MaterialUnlockRule.ReturnedSample || ms.First(m => m.Id == MaterialId.BlueMineral).UnlockRule != MaterialUnlockRule.ReactiveInsight) throw new ArgumentException("Sample and blue mineral must preserve their unlock rules.");
            if (rs.Any(r => (long)content.StartingGold + r.Payment > int.MaxValue)) throw new ArgumentException("Economy exceeds integer range.");
        }
    }
}
