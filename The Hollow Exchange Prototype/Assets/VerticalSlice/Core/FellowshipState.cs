using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Fellowship.VerticalSlice
{
    /// <summary>A detached immutable snapshot. Collections cannot expose the run's mutable storage.</summary>
    public sealed class FellowshipState
    {
        public RunPhase Phase { get; }
        public bool IsPaused { get; }
        public int Gold { get; }
        public int RentDue { get; }
        public bool RentCharged { get; }
        public bool HasTestimony { get; }
        public string TestimonyNote { get; }
        public RecipeId SelectedRecipe { get; }
        public IReadOnlyDictionary<MaterialId, int> Inventory { get; }
        public IReadOnlyDictionary<MaterialId, int> VendorStock { get; }
        public IReadOnlyList<EvidenceId> Evidence { get; }
        public IReadOnlyList<EvidenceLink> Links { get; }
        public IReadOnlyDictionary<DeductionId, KnowledgeStatus> Deductions { get; }
        public IReadOnlyList<ResearchId> CompletedResearch { get; }
        public IReadOnlyList<MaterialId> UnlockedMaterials { get; }
        public IReadOnlyList<RecipeId> UnlockedRecipes { get; }
        public IReadOnlyList<MaterialId> Slots { get; }
        public CraftPreview Preview { get; }
        public CraftedShield CraftedShield { get; }
        public DeliveryResult Delivery { get; }
        public MorningResult MorningReport { get; }
        public bool TeaserUnlocked => MorningReport != null;
        public bool ReturnedIngredientUnlocked { get; }
        internal FellowshipState(RunPhase phase, bool paused, int gold, int rent, bool rentCharged, bool testimony, string testimonyNote,
            RecipeId selected, Dictionary<MaterialId, int> inventory, Dictionary<MaterialId, int> stock,
            List<EvidenceId> evidence, List<EvidenceLink> links, Dictionary<DeductionId, KnowledgeStatus> deductions,
            List<ResearchId> research, List<MaterialId> unlockedMaterials, List<RecipeId> unlockedRecipes,
            MaterialId[] slots, CraftPreview preview, CraftedShield shield, DeliveryResult delivery, MorningResult morning, bool returnedIngredient)
        {
            Phase = phase; IsPaused = paused; Gold = gold; RentDue = rent; RentCharged = rentCharged;
            HasTestimony = testimony; TestimonyNote = testimony ? testimonyNote : ""; SelectedRecipe = selected;
            Inventory = new ReadOnlyDictionary<MaterialId, int>(new Dictionary<MaterialId, int>(inventory));
            VendorStock = new ReadOnlyDictionary<MaterialId, int>(new Dictionary<MaterialId, int>(stock));
            Evidence = new List<EvidenceId>(evidence).AsReadOnly(); Links = new List<EvidenceLink>(links).AsReadOnly();
            Deductions = new ReadOnlyDictionary<DeductionId, KnowledgeStatus>(new Dictionary<DeductionId, KnowledgeStatus>(deductions));
            CompletedResearch = new List<ResearchId>(research).AsReadOnly(); UnlockedMaterials = unlockedMaterials.AsReadOnly(); UnlockedRecipes = unlockedRecipes.AsReadOnly();
            Slots = new List<MaterialId>(slots).AsReadOnly(); Preview = preview; CraftedShield = shield; Delivery = delivery; MorningReport = morning; ReturnedIngredientUnlocked = returnedIngredient;
        }
    }
}
