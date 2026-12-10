using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Fellowship.VerticalSlice
{
    public enum EvidenceId { Pitting, Straps, Residue, PreviousBlueMineralLead }
    public enum DeductionId { ChemicalDamage, ReactiveMineral }
    public enum MaterialId { None, Iron, Leather, NeutralisingExtract, BlueMineral, ReturnedCrystal }
    public enum RecipeId { Basic, Neutralising, Reactive }
    public enum ResearchId { NeutralisingExtract, BlueMineral }
    public enum RunPhase { Start, Commission, Crafted, Delivered, Morning }
    public enum KnowledgeStatus { Unknown, Suspected, Confirmed }
    public enum MaterialUnlockRule { Always, ReactiveInsight, ReturnedSample }
    public enum CommandError { None, Paused, WrongPhase, InvalidId, InvalidQuantity, AlreadyDone, MissingEvidence, MissingConnection, MissingDeduction, Locked, InsufficientGold, OutOfStock, InsufficientMaterial, InvalidSlot, IncompleteRecipe }

    public readonly struct CommandResult
    {
        public bool Success { get; }
        public CommandError Error { get; }
        public string Message { get; }
        internal CommandResult(CommandError error, string message) { Error = error; Message = message; Success = error == CommandError.None; }
    }

    public readonly struct EvidenceLink : IEquatable<EvidenceLink>
    {
        public EvidenceId First { get; }
        public EvidenceId Second { get; }
        public EvidenceLink(EvidenceId first, EvidenceId second)
        { First = first < second ? first : second; Second = first < second ? second : first; }
        public bool Equals(EvidenceLink other) => First == other.First && Second == other.Second;
        public override bool Equals(object obj) => obj is EvidenceLink other && Equals(other);
        public override int GetHashCode() => ((int)First * 397) ^ (int)Second;
    }

    public sealed class IngredientDefinition
    {
        public MaterialId Material { get; }
        public int Quantity { get; }
        public IngredientDefinition(MaterialId material, int quantity = 1) { Material = material; Quantity = quantity; }
    }
    public sealed class MaterialDefinition
    {
        public MaterialId Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int StartingQuantity { get; }
        public int Price { get; }
        public int VendorStock { get; }
        public MaterialUnlockRule UnlockRule { get; }
        public MaterialDefinition(MaterialId id, string name, string description, int startingQuantity, int price, int vendorStock, MaterialUnlockRule unlockRule)
        { Id = id; Name = name; Description = description; StartingQuantity = startingQuantity; Price = price; VendorStock = vendorStock; UnlockRule = unlockRule; }
    }
    public sealed class RecipeDefinition
    {
        public RecipeId Id { get; }
        public string Name { get; }
        public IReadOnlyList<IngredientDefinition> Ingredients { get; }
        public int CraftCost { get; }
        public int Quality { get; }
        public int Effectiveness { get; }
        public int Risk { get; }
        public int Payment { get; }
        public string DeliveryReaction { get; }
        public string MorningReport { get; }
        public RecipeDefinition(RecipeId id, string name, IEnumerable<IngredientDefinition> ingredients, int craftCost, int quality, int effectiveness, int risk, int payment, string deliveryReaction, string morningReport)
        { Id = id; Name = name; Ingredients = new List<IngredientDefinition>(ingredients).AsReadOnly(); CraftCost = craftCost; Quality = quality; Effectiveness = effectiveness; Risk = risk; Payment = payment; DeliveryReaction = deliveryReaction; MorningReport = morningReport; }
    }
    public sealed class ResearchDefinition
    {
        public ResearchId Id { get; }
        public string Name { get; }
        public int Price { get; }
        public string Note { get; }
        public ResearchDefinition(ResearchId id, string name, int price, string note) { Id = id; Name = name; Price = price; Note = note; }
    }
    public interface IFellowshipContent
    {
        int StartingGold { get; }
        int Rent { get; }
        string CommissionText { get; }
        string TestimonyText { get; }
        string TeaserText { get; }
        string NewClueText { get; }
        IReadOnlyList<MaterialDefinition> Materials { get; }
        IReadOnlyList<RecipeDefinition> Recipes { get; }
        IReadOnlyList<ResearchDefinition> Research { get; }
    }
    public sealed class IngredientPreview
    {
        public MaterialId Material { get; }
        public int Required { get; }
        public int Owned { get; }
        public int Slotted { get; }
        public int UnitValue { get; }
        internal IngredientPreview(MaterialId material, int required, int owned, int slotted, int unitValue)
        { Material = material; Required = required; Owned = owned; Slotted = slotted; UnitValue = unitValue; }
    }
    public sealed class CraftPreview
    {
        public RecipeId Recipe { get; }
        public string Name { get; }
        public bool Unlocked { get; }
        public bool CanCraft { get; }
        public int CraftCost { get; }
        public int IngredientValue { get; }
        public int TotalCost => CraftCost + IngredientValue;
        public int Quality { get; }
        public int Effectiveness { get; }
        public int Risk { get; }
        public IReadOnlyList<IngredientPreview> Ingredients { get; }
        internal CraftPreview(RecipeDefinition recipe, bool unlocked, bool canCraft, int ingredientValue, List<IngredientPreview> ingredients)
        { Recipe = recipe.Id; Name = recipe.Name; Unlocked = unlocked; CanCraft = canCraft; CraftCost = recipe.CraftCost; IngredientValue = ingredientValue; Quality = recipe.Quality; Effectiveness = recipe.Effectiveness; Risk = recipe.Risk; Ingredients = ingredients.AsReadOnly(); }
    }
    public sealed class CraftedShield
    {
        public RecipeId Recipe { get; }
        public string Name { get; }
        public int Quality { get; }
        public int Effectiveness { get; }
        public int Risk { get; }
        internal CraftedShield(RecipeDefinition recipe) { Recipe = recipe.Id; Name = recipe.Name; Quality = recipe.Quality; Effectiveness = recipe.Effectiveness; Risk = recipe.Risk; }
    }
    public sealed class DeliveryResult
    {
        public int Payment { get; }
        public string Reaction { get; }
        internal DeliveryResult(int payment, string reaction) { Payment = payment; Reaction = reaction; }
    }
    public sealed class MorningResult
    {
        public string Report { get; }
        public int Rent { get; }
        public string Teaser { get; }
        public string NewClue { get; }
        public MaterialId SampleMaterial { get; }
        public int SampleQuantity { get; }
        internal MorningResult(string report, int rent, string teaser, string clue, bool sample)
        { Report = report; Rent = rent; Teaser = teaser; NewClue = clue; SampleMaterial = sample ? MaterialId.ReturnedCrystal : MaterialId.None; SampleQuantity = sample ? 1 : 0; }
    }
}
