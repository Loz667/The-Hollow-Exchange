using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Fellowship.VerticalSlice
{
    [CreateAssetMenu(fileName = "FellowshipContent", menuName = "Fellowship/Vertical Slice Content")]
    public sealed class FellowshipContent : ScriptableObject, IFellowshipContent
    {
        [SerializeField, Min(0)] private int startingGold = 24;
        [SerializeField, Min(0)] private int rent = 12;
        [SerializeField, TextArea(2, 6)] private string commissionText = "Mara brings a ruined shield from the mine. Forge one replacement before she returns tonight. You can deliver a basic shield immediately, or investigate the damage for a more suitable coating.";
        [SerializeField, TextArea(2, 6)] private string testimonyText = "Mara recalls squeezing past a blue mineral seam on her last descent. Her shield scraped the seam, and she noticed blue dust on its rim afterward. She does not know what the mineral was.";
        [SerializeField, TextArea(2, 6)] private string teaserText = "The Trembling Pick — the miners' tools have begun shaking apart. Another commission is coming.";
        [SerializeField, TextArea(2, 6)] private string newClueText = "New clue: miners' picks shake apart even when no one is using them.";
        [SerializeField] private MaterialConfig[] materials =
        {
            new MaterialConfig(MaterialId.Iron, "Iron plate", "The base of every shield. A sturdy plate from your remaining workshop stock.", 2, 4, 2, MaterialUnlockRule.Always),
            new MaterialConfig(MaterialId.Leather, "Tanned leather", "A basic shield's lining and straps.", 1, 3, 2, MaterialUnlockRule.Always),
            new MaterialConfig(MaterialId.NeutralisingExtract, "Neutralising extract", "A fantasy botanical coating that calms the mine's corrosive seep.", 0, 5, 2, MaterialUnlockRule.Always),
            new MaterialConfig(MaterialId.BlueMineral, "Blue mineral", "A reactive mineral used with extract to strengthen the shield's coating. Its application requires a confirmed deduction.", 0, 8, 1, MaterialUnlockRule.ReactiveInsight),
            new MaterialConfig(MaterialId.ReturnedCrystal, "Pale-blue field crystal", "Mara's returned field sample. A newly available ingredient for a future commission.", 0, 0, 0, MaterialUnlockRule.ReturnedSample)
        };
        [SerializeField] private RecipeConfig[] recipes =
        {
            new RecipeConfig(RecipeId.Basic, "Reinforced shield", new[] {MaterialId.Iron, MaterialId.Leather}, 0, 45, 30, 70, 20,
                "Mara: Sturdy work. I will take this shield on my next descent and hope it lasts.",
                "Mara returns shaken. The reinforced shield held against blows, but corrosion continued along its plate and straps. She retreated before reaching the lower gallery."),
            new RecipeConfig(RecipeId.Neutralising, "Neutralising shield", new[] {MaterialId.Iron, MaterialId.NeutralisingExtract}, 3, 70, 75, 25, 28,
                "Mara: A coating for the damage itself? That gives me a chance to get through.",
                "Mara returns safely. The neutralising coating resisted the corrosion and let her cross the gallery. Pale-blue pools remain beneath the workings; the mine is still hiding their source."),
            new RecipeConfig(RecipeId.Reactive, "Reactive mineral shield", new[] {MaterialId.Iron, MaterialId.BlueMineral, MaterialId.NeutralisingExtract}, 4, 90, 95, 5, 34,
                "Mara: You found what was eating the shield — and made it part of the answer. I will bring back what I can.",
                "Mara returns with the shield intact. Its reactive coating held through the pale-blue pools, allowing her to explore the lower gallery and bring back a pale-blue field crystal. The sample is now a real ingredient in your inventory.")
        };
        [SerializeField] private ResearchConfig[] research =
        {
            new ResearchConfig(ResearchId.NeutralisingExtract, "Ask about neutralising extract", 2, "Supplier's note: the extract settles the mine's corrosive seep. Compare damage to metal and leather in the Notebook before drawing a conclusion."),
            new ResearchConfig(ResearchId.BlueMineral, "Ask about blue mineral", 3, "Supplier's note: blue mineral reacts with the extract in a protective coating. Testimony is only a lead; link physical residue to the damaged materials and confirm your deduction.")
        };
        public int StartingGold => startingGold;
        public int Rent => rent;
        public string CommissionText => commissionText;
        public string TestimonyText => testimonyText;
        public string TeaserText => teaserText;
        public string NewClueText => newClueText;
        public IReadOnlyList<MaterialDefinition> Materials => Array.AsReadOnly(materials.Select(m => m.Definition()).ToArray());
        public IReadOnlyList<RecipeDefinition> Recipes => Array.AsReadOnly(recipes.Select(r => r.Definition()).ToArray());
        public IReadOnlyList<ResearchDefinition> Research => Array.AsReadOnly(research.Select(r => r.Definition()).ToArray());

        [Serializable] private sealed class MaterialConfig
        {
            public MaterialId id; public string name; [TextArea] public string description;
            [Min(0)] public int startingQuantity; [Min(0)] public int price; [Min(0)] public int vendorStock; public MaterialUnlockRule unlockRule;
            public MaterialConfig(MaterialId id, string name, string description, int startingQuantity, int price, int vendorStock, MaterialUnlockRule unlockRule)
            { this.id = id; this.name = name; this.description = description; this.startingQuantity = startingQuantity; this.price = price; this.vendorStock = vendorStock; this.unlockRule = unlockRule; }
            public MaterialDefinition Definition() => new MaterialDefinition(id, name, description, startingQuantity, price, vendorStock, unlockRule);
        }
        [Serializable] private sealed class RecipeConfig
        {
            public RecipeId id; public string name; public MaterialId[] ingredients;
            [Min(0)] public int craftCost; [Range(0,100)] public int quality; [Range(0,100)] public int effectiveness; [Range(0,100)] public int risk;
            [Min(0)] public int payment; [TextArea(2,6)] public string deliveryReaction; [TextArea(3,8)] public string morningReport;
            public RecipeConfig(RecipeId id, string name, MaterialId[] ingredients, int cost, int quality, int effectiveness, int risk, int payment, string reaction, string report)
            { this.id = id; this.name = name; this.ingredients = ingredients; craftCost = cost; this.quality = quality; this.effectiveness = effectiveness; this.risk = risk; this.payment = payment; deliveryReaction = reaction; morningReport = report; }
            public RecipeDefinition Definition() => new RecipeDefinition(id, name, ingredients.Select(m => new IngredientDefinition(m)), craftCost, quality, effectiveness, risk, payment, deliveryReaction, morningReport);
        }
        [Serializable] private sealed class ResearchConfig
        {
            public ResearchId id; public string name; [Min(0)] public int price; [TextArea(2,6)] public string note;
            public ResearchConfig(ResearchId id, string name, int price, string note) { this.id = id; this.name = name; this.price = price; this.note = note; }
            public ResearchDefinition Definition() => new ResearchDefinition(id, name, price, note);
        }
    }
}
