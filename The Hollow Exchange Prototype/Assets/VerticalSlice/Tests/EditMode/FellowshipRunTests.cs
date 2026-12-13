using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fellowship.VerticalSlice.Tests
{
    public sealed class FellowshipRunTests
    {
        private FellowshipContent content;
        private FellowshipRun run;
        private int notifications;

        [SetUp] public void SetUp()
        {
            notifications = 0;
            content = ScriptableObject.CreateInstance<FellowshipContent>();
            run = new FellowshipRun(content);
            run.Changed += () => notifications++;
        }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(content);
        private static void Ok(CommandResult result) => Assert.That(result.Success, Is.True, result.Error + ": " + result.Message);
        private void Reject(Func<CommandResult> command, CommandError error)
        {
            var before = run.State; int changes = notifications;
            var result = command();
            Assert.That(result.Success, Is.False);
            Assert.That(result.Error, Is.EqualTo(error));
            Assert.That(result.Message, Is.Not.Empty);
            Assert.That(run.State, Is.SameAs(before), "A rejected command must leave the entire published snapshot unchanged.");
            Assert.That(notifications, Is.EqualTo(changes));
        }
        private void Start() => Ok(run.BeginCommission());
        private void Chemical()
        {
            Ok(run.AddEvidence(EvidenceId.Pitting)); Ok(run.AddEvidence(EvidenceId.Straps));
            Ok(run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Straps)); Ok(run.Deduce(DeductionId.ChemicalDamage));
        }
        private void Reactive()
        {
            Chemical(); Ok(run.AddEvidence(EvidenceId.Residue));
            Ok(run.ConnectEvidence(EvidenceId.Residue, EvidenceId.Pitting)); Ok(run.Deduce(DeductionId.ReactiveMineral));
        }
        private void Prepare(RecipeId recipe)
        {
            Start();
            if (recipe == RecipeId.Neutralising) Chemical();
            if (recipe == RecipeId.Reactive) Reactive();
            if (recipe != RecipeId.Basic) { Ok(run.SelectRecipe(recipe)); Ok(run.Purchase(MaterialId.NeutralisingExtract)); }
            if (recipe == RecipeId.Reactive) Ok(run.Purchase(MaterialId.BlueMineral));
            var ingredients = run.Recipe(recipe).Ingredients;
            for (int i = 0; i < ingredients.Count; i++) Ok(run.SlotMaterial(i, ingredients[i].Material));
        }

        [Test] public void FreshRunIsEmptyAndOwnsStarterInventory()
        {
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Start)); Assert.That(run.State.Gold, Is.EqualTo(24));
            Assert.That(run.State.Inventory[MaterialId.Iron], Is.EqualTo(2)); Assert.That(run.State.Inventory[MaterialId.Leather], Is.EqualTo(1));
            Assert.That(run.State.Evidence, Is.Empty); Assert.That(run.State.Links, Is.Empty);
            Assert.That(run.State.HasTestimony, Is.False); Assert.That(run.State.TestimonyNote, Is.Empty);
            Assert.That(run.Knowledge(DeductionId.ChemicalDamage), Is.EqualTo(KnowledgeStatus.Unknown));
            Assert.That(run.Knowledge(DeductionId.ReactiveMineral), Is.EqualTo(KnowledgeStatus.Unknown));
            Assert.That(run.IsRecipeAvailable(RecipeId.Basic), Is.True);
            Assert.That(run.IsRecipeAvailable(RecipeId.Neutralising), Is.False);
            Assert.That(run.State.Inventory[MaterialId.ReturnedCrystal], Is.Zero);
            Assert.That(run.IsMaterialUnlocked(MaterialId.ReturnedCrystal), Is.False);
        }
        [TestCase(true)] [TestCase(false)] public void PreviousLeadAwardsInEitherOrderWithoutUnlockingRecipes(bool talkFirst)
        {
            Start();
            if (talkFirst) { Ok(run.RecordTestimony()); Ok(run.AddEvidence(EvidenceId.Residue)); }
            else { Ok(run.AddEvidence(EvidenceId.Residue)); Ok(run.RecordTestimony()); }
            Assert.That(run.State.Evidence, Does.Contain(EvidenceId.PreviousBlueMineralLead));
            Assert.That(run.State.HasTestimony, Is.True);
            Assert.That(run.Knowledge(DeductionId.ChemicalDamage), Is.EqualTo(KnowledgeStatus.Unknown));
            Assert.That(run.Knowledge(DeductionId.ReactiveMineral), Is.EqualTo(KnowledgeStatus.Suspected));
            Assert.That(run.IsRecipeAvailable(RecipeId.Reactive), Is.False);
            Reject(() => run.Deduce(DeductionId.ReactiveMineral), CommandError.MissingEvidence);
            Reject(() => run.AddEvidence(EvidenceId.PreviousBlueMineralLead), CommandError.InvalidId);
        }
        [Test] public void PhysicalObservationsAreSuspicionsUntilManuallyConnectedAndDeduced()
        {
            Start(); Ok(run.AddEvidence(EvidenceId.Pitting));
            Assert.That(run.Knowledge(DeductionId.ChemicalDamage), Is.EqualTo(KnowledgeStatus.Suspected));
            Reject(() => run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Straps), CommandError.MissingEvidence);
            Reject(() => run.Deduce(DeductionId.ChemicalDamage), CommandError.MissingEvidence);
            Ok(run.AddEvidence(EvidenceId.Straps));
            Reject(() => run.Deduce(DeductionId.ChemicalDamage), CommandError.MissingConnection);
            Ok(run.ConnectEvidence(EvidenceId.Straps, EvidenceId.Pitting));
            Assert.That(run.Knowledge(DeductionId.ChemicalDamage), Is.EqualTo(KnowledgeStatus.Suspected));
            Ok(run.Deduce(DeductionId.ChemicalDamage));
            Assert.That(run.IsRecipeAvailable(RecipeId.Neutralising), Is.True);
            Assert.That(run.IsRecipeAvailable(RecipeId.Reactive), Is.False);
            Reject(() => run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Straps), CommandError.AlreadyDone);
            Reject(() => run.Deduce(DeductionId.ChemicalDamage), CommandError.AlreadyDone);
        }
        [Test] public void ReactiveRequiresChemicalDeductionAndItsOwnManualResidueConnection()
        {
            Start(); Ok(run.AddEvidence(EvidenceId.Residue)); Chemical();
            Reject(() => run.Deduce(DeductionId.ReactiveMineral), CommandError.MissingConnection);
            Ok(run.ConnectEvidence(EvidenceId.Residue, EvidenceId.Straps)); Ok(run.Deduce(DeductionId.ReactiveMineral));
            Assert.That(run.IsRecipeAvailable(RecipeId.Reactive), Is.True);
            Assert.That(run.IsMaterialUnlocked(MaterialId.BlueMineral), Is.True);
            Assert.That(run.State.HasTestimony, Is.False, "Dialogue is optional for every route.");
        }
        [Test] public void ReactiveCannotSkipConfirmedChemicalDeduction()
        {
            Start(); foreach (var id in new[] {EvidenceId.Pitting, EvidenceId.Straps, EvidenceId.Residue}) Ok(run.AddEvidence(id));
            Ok(run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Straps)); Ok(run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Residue));
            Reject(() => run.Deduce(DeductionId.ReactiveMineral), CommandError.MissingDeduction);
        }
        [Test] public void ResearchCostsOnceAndDoesNotBypassDeduction()
        {
            Start(); Ok(run.Research(ResearchId.NeutralisingExtract)); Ok(run.Research(ResearchId.BlueMineral));
            Assert.That(run.State.Gold, Is.EqualTo(19)); Assert.That(run.State.CompletedResearch.Count, Is.EqualTo(2));
            Assert.That(run.State.Evidence, Is.Empty); Assert.That(run.IsRecipeAvailable(RecipeId.Neutralising), Is.False);
            Reject(() => run.Research(ResearchId.BlueMineral), CommandError.AlreadyDone);
            Reject(() => run.Purchase(MaterialId.BlueMineral), CommandError.Locked);
        }
        [Test] public void PurchasesAreFinitePricedAndAtomic()
        {
            Start(); Ok(run.Purchase(MaterialId.NeutralisingExtract, 2));
            Assert.That(run.State.Gold, Is.EqualTo(14)); Assert.That(run.State.Inventory[MaterialId.NeutralisingExtract], Is.EqualTo(2));
            Assert.That(run.State.VendorStock[MaterialId.NeutralisingExtract], Is.Zero);
            Reject(() => run.Purchase(MaterialId.NeutralisingExtract), CommandError.OutOfStock);
            Reject(() => run.Purchase(MaterialId.Iron, 0), CommandError.InvalidQuantity);
            Reject(() => run.Purchase(MaterialId.Iron, -1), CommandError.InvalidQuantity);
            Reject(() => run.Purchase(MaterialId.Iron, int.MaxValue), CommandError.OutOfStock);
            Reject(() => run.Purchase(MaterialId.None), CommandError.InvalidId);
        }
        [Test] public void InsufficientFundsCannotMutateStockOrInventoryOrResearch()
        {
            run = new FellowshipRun(new ContentOverride(content, 0)); Start();
            Reject(() => run.Purchase(MaterialId.NeutralisingExtract), CommandError.InsufficientGold);
            Reject(() => run.Research(ResearchId.BlueMineral), CommandError.InsufficientGold);
        }
        [Test] public void LegalOptionalSpendingCannotSoftlockBasicShield()
        {
            Start(); Ok(run.Research(ResearchId.NeutralisingExtract)); Ok(run.Research(ResearchId.BlueMineral));
            Ok(run.Purchase(MaterialId.NeutralisingExtract, 2)); Ok(run.Purchase(MaterialId.Iron, 2));
            Assert.That(run.State.Gold, Is.EqualTo(1));
            Ok(run.SlotMaterial(0, MaterialId.Iron)); Ok(run.SlotMaterial(1, MaterialId.Leather));
            Ok(run.Craft()); Ok(run.Deliver()); Ok(run.AdvanceMorning());
            Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Morning)); Assert.That(run.State.Gold, Is.EqualTo(9));
        }
        [Test] public void ZeroBudgetCanStillCompleteBasicAndPayRent()
        {
            run = new FellowshipRun(new ContentOverride(content, 0)); Prepare(RecipeId.Basic);
            Ok(run.Craft()); Ok(run.Deliver()); Ok(run.AdvanceMorning()); Assert.That(run.State.Gold, Is.EqualTo(8));
        }
        [Test] public void SlotsReserveWithoutDebitingAndCanBeReplacedOrCleared()
        {
            Start(); var original = run.State; Ok(run.SlotMaterial(0, MaterialId.Leather));
            Reject(() => run.SlotMaterial(1, MaterialId.Leather), CommandError.InsufficientMaterial);
            Ok(run.SlotMaterial(0, MaterialId.Iron)); Ok(run.SlotMaterial(1, MaterialId.Leather));
            Assert.That(run.State.Preview.CanCraft, Is.True); Ok(run.ClearSlot(0));
            Assert.That(run.State.Preview.CanCraft, Is.False);
            Assert.That(run.State.Inventory, Is.EquivalentTo(original.Inventory)); Assert.That(run.State.Gold, Is.EqualTo(original.Gold));
            Reject(() => run.ClearSlot(-1), CommandError.InvalidSlot); Reject(() => run.SlotMaterial(3, MaterialId.Iron), CommandError.InvalidSlot);
        }
        [Test] public void RecipeSwitchClearsReservationsWithoutSpending()
        {
            Start(); Chemical(); Ok(run.SlotMaterial(0, MaterialId.Iron)); Ok(run.SelectRecipe(RecipeId.Neutralising));
            Assert.That(run.State.Slots, Is.All.EqualTo(MaterialId.None)); Assert.That(run.State.Gold, Is.EqualTo(24));
            Assert.That(run.State.Inventory[MaterialId.Iron], Is.EqualTo(2));
            Reject(() => run.SelectRecipe(RecipeId.Reactive), CommandError.Locked);
        }
        [Test] public void WrongOrExtraIngredientsCannotCraft()
        {
            Start(); Ok(run.SlotMaterial(0, MaterialId.Iron)); Ok(run.SlotMaterial(1, MaterialId.Iron));
            Reject(() => run.Craft(), CommandError.IncompleteRecipe);
            Ok(run.SlotMaterial(1, MaterialId.Leather)); Ok(run.SlotMaterial(2, MaterialId.Iron));
            Reject(() => run.Craft(), CommandError.IncompleteRecipe); Ok(run.ClearSlot(2)); Ok(run.Craft());
        }
        [TestCase(RecipeId.Basic, 32, 20, 0)]
        [TestCase(RecipeId.Neutralising, 32, 28, 3)]
        [TestCase(RecipeId.Reactive, 29, 34, 4)]
        public void EveryRouteCommitsOnceThenDeliversThenReportsAndChargesRent(RecipeId recipe, int finalGold, int payment, int craftCost)
        {
            Prepare(recipe); int beforeCraft = run.State.Gold;
            Assert.That(run.State.Preview.CanCraft, Is.True); Assert.That(run.State.Preview.CraftCost, Is.EqualTo(craftCost));
            Assert.That(run.State.Preview.Ingredients.Select(i => i.Material), Does.Contain(MaterialId.Iron));
            Ok(run.Craft()); Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Crafted));
            Assert.That(run.State.Gold, Is.EqualTo(beforeCraft - craftCost)); Assert.That(run.State.Delivery, Is.Null);
            Assert.That(run.State.Inventory[MaterialId.Iron], Is.EqualTo(1));
            Reject(() => run.Craft(), CommandError.WrongPhase); Reject(() => run.AdvanceMorning(), CommandError.WrongPhase);
            Ok(run.Deliver()); Assert.That(run.State.Delivery.Payment, Is.EqualTo(payment)); Assert.That(run.State.Delivery.Reaction, Is.Not.Empty);
            Assert.That(run.State.Gold, Is.EqualTo(beforeCraft - craftCost + payment));
            Reject(() => run.Deliver(), CommandError.WrongPhase); Ok(run.AdvanceMorning());
            Assert.That(run.State.Gold, Is.EqualTo(finalGold)); Assert.That(run.State.RentCharged, Is.True);
            Assert.That(run.State.MorningReport.Rent, Is.EqualTo(12)); Assert.That(run.State.TeaserUnlocked, Is.True);
            Assert.That(run.State.MorningReport.Teaser, Does.Contain("Trembling Pick")); Assert.That(run.State.MorningReport.NewClue, Does.Contain("picks"));
            bool sample = recipe == RecipeId.Reactive;
            Assert.That(run.State.ReturnedIngredientUnlocked, Is.EqualTo(sample)); Assert.That(run.IsMaterialUnlocked(MaterialId.ReturnedCrystal), Is.EqualTo(sample));
            Assert.That(run.State.Inventory[MaterialId.ReturnedCrystal], Is.EqualTo(sample ? 1 : 0));
            Assert.That(run.State.MorningReport.SampleQuantity, Is.EqualTo(sample ? 1 : 0));
            Reject(() => run.AdvanceMorning(), CommandError.WrongPhase);
        }
        [Test] public void ReportsHaveDistinctAuthoredConsequences()
        {
            Assert.That(run.Recipe(RecipeId.Basic).MorningReport, Does.Contain("corrosion continued"));
            Assert.That(run.Recipe(RecipeId.Neutralising).MorningReport, Does.Contain("Pale-blue pools"));
            Assert.That(run.Recipe(RecipeId.Reactive).MorningReport, Does.Contain("field crystal"));
            Assert.That(content.TestimonyText, Does.Contain("seam").And.Not.Contain("pools"));
        }
        [Test] public void PreviewIncludesOwnedBaseIngredientsAndAllMetrics()
        {
            Start(); var preview = run.State.Preview;
            Assert.That(preview.CraftCost, Is.Zero); Assert.That(preview.IngredientValue, Is.EqualTo(7)); Assert.That(preview.TotalCost, Is.EqualTo(7));
            Assert.That(preview.Quality, Is.EqualTo(45)); Assert.That(preview.Effectiveness, Is.EqualTo(30)); Assert.That(preview.Risk, Is.EqualTo(70));
            Assert.That(preview.Ingredients.Select(i => i.Material), Is.EquivalentTo(new[] {MaterialId.Iron, MaterialId.Leather}));
            Assert.That(preview.Ingredients.Single(i => i.Material == MaterialId.Iron).Owned, Is.EqualTo(2));
        }
        [Test] public void PauseRejectsEveryGameplayCommandAndPreservesSnapshot()
        {
            Prepare(RecipeId.Reactive); Ok(run.Pause());
            var commands = new Func<CommandResult>[] {() => run.BeginCommission(), () => run.RecordTestimony(), () => run.AddEvidence(EvidenceId.Pitting),
                () => run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Straps), () => run.Deduce(DeductionId.ChemicalDamage),
                () => run.Purchase(MaterialId.Iron), () => run.Research(ResearchId.BlueMineral), () => run.SelectRecipe(RecipeId.Basic),
                () => run.SlotMaterial(0, MaterialId.Iron), () => run.ClearSlot(0), () => run.Craft(), () => run.Deliver(), () => run.AdvanceMorning(), () => run.Reset()};
            foreach (var command in commands) Reject(command, CommandError.Paused);
            Assert.That(run.State.Preview.CanCraft, Is.False); Reject(() => run.Pause(), CommandError.AlreadyDone);
            Ok(run.Resume()); Assert.That(run.State.Preview.CanCraft, Is.True); Ok(run.Craft());
            Ok(run.Pause()); Reject(() => run.Deliver(), CommandError.Paused); Ok(run.Resume()); Ok(run.Deliver());
            Ok(run.Pause()); Reject(() => run.AdvanceMorning(), CommandError.Paused); Ok(run.Resume()); Ok(run.AdvanceMorning());
        }
        [Test] public void ResetRestoresEveryTransientSystemIncludingReturnedSample()
        {
            Prepare(RecipeId.Reactive); Ok(run.RecordTestimony()); Ok(run.Research(ResearchId.BlueMineral));
            Ok(run.Craft()); Ok(run.Deliver()); Ok(run.AdvanceMorning()); Ok(run.Reset());
            var fresh = new FellowshipRun(content).State;
            Assert.That(run.State.Phase, Is.EqualTo(fresh.Phase)); Assert.That(run.State.Gold, Is.EqualTo(fresh.Gold));
            Assert.That(run.State.Inventory, Is.EquivalentTo(fresh.Inventory)); Assert.That(run.State.VendorStock, Is.EquivalentTo(fresh.VendorStock));
            Assert.That(run.State.Evidence, Is.Empty); Assert.That(run.State.Links, Is.Empty); Assert.That(run.State.CompletedResearch, Is.Empty);
            Assert.That(run.State.HasTestimony, Is.False); Assert.That(run.State.CraftedShield, Is.Null); Assert.That(run.State.Delivery, Is.Null);
            Assert.That(run.State.MorningReport, Is.Null); Assert.That(run.State.RentCharged, Is.False); Assert.That(run.State.TeaserUnlocked, Is.False);
            Assert.That(run.State.ReturnedIngredientUnlocked, Is.False); Assert.That(run.State.Slots, Is.All.EqualTo(MaterialId.None));
            Assert.That(run.State.UnlockedRecipes, Is.EqualTo(new[] {RecipeId.Basic}));
        }
        [Test] public void WrongOrderAndInvalidIdsAreInert()
        {
            Reject(() => run.Deliver(), CommandError.WrongPhase); Reject(() => run.AdvanceMorning(), CommandError.WrongPhase);
            Reject(() => run.Craft(), CommandError.WrongPhase); Reject(() => run.Purchase(MaterialId.Iron), CommandError.WrongPhase);
            Start(); Reject(() => run.BeginCommission(), CommandError.WrongPhase);
            Reject(() => run.AddEvidence((EvidenceId)999), CommandError.InvalidId); Reject(() => run.Deduce((DeductionId)999), CommandError.InvalidId);
            Reject(() => run.SelectRecipe((RecipeId)999), CommandError.InvalidId); Reject(() => run.Research((ResearchId)999), CommandError.InvalidId);
            Reject(() => run.ConnectEvidence(EvidenceId.Pitting, EvidenceId.Pitting), CommandError.InvalidId);
            Ok(run.RecordTestimony()); Reject(() => run.RecordTestimony(), CommandError.AlreadyDone);
            Ok(run.AddEvidence(EvidenceId.Pitting)); Reject(() => run.AddEvidence(EvidenceId.Pitting), CommandError.AlreadyDone);
        }
        [Test] public void PublicSnapshotsAreReadOnlyAndDetachedFromFutureMutations()
        {
            var snapshot = run.State;
            Assert.Throws<NotSupportedException>(() => ((IDictionary<MaterialId,int>)snapshot.Inventory)[MaterialId.Iron] = 999);
            Assert.Throws<NotSupportedException>(() => ((IList<EvidenceId>)snapshot.Evidence).Add(EvidenceId.Pitting));
            Start(); Ok(run.Purchase(MaterialId.Iron));
            Assert.That(snapshot.Phase, Is.EqualTo(RunPhase.Start)); Assert.That(snapshot.Gold, Is.EqualTo(24)); Assert.That(snapshot.Inventory[MaterialId.Iron], Is.EqualTo(2));
        }
        [Test] public void NotificationsFireOncePerSuccessfulCommandOnly()
        {
            Assert.That(notifications, Is.Zero); Start(); Assert.That(notifications, Is.EqualTo(1));
            Ok(run.AddEvidence(EvidenceId.Pitting)); Assert.That(notifications, Is.EqualTo(2));
            Reject(() => run.AddEvidence(EvidenceId.Pitting), CommandError.AlreadyDone);
        }
        [Test] public void SerializedAssetLoadsAndRunsAllThreeRoutes()
        {
            var asset = AssetDatabase.LoadAssetAtPath<FellowshipContent>("Assets/VerticalSlice/Content/FellowshipContent.asset");
            Assert.That(asset, Is.Not.Null);
            foreach (RecipeId route in Enum.GetValues(typeof(RecipeId)))
            {
                run = new FellowshipRun(asset); Prepare(route); Ok(run.Craft()); Ok(run.Deliver()); Ok(run.AdvanceMorning());
                Assert.That(run.State.Phase, Is.EqualTo(RunPhase.Morning));
            }
        }
        [Test] public void ContentEditsAffectNewRunsAndCannotMutateAnExistingRun()
        {
            var serialized = new SerializedObject(content); serialized.FindProperty("startingGold").intValue = 40;
            serialized.FindProperty("rent").intValue = 8; serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(run.State.Gold, Is.EqualTo(24)); Assert.That(run.State.RentDue, Is.EqualTo(12));
            run = new FellowshipRun(content); Assert.That(run.State.Gold, Is.EqualTo(40)); Assert.That(run.State.RentDue, Is.EqualTo(8));
        }
        private sealed class ContentOverride : IFellowshipContent
        {
            private readonly IFellowshipContent source;
            public ContentOverride(IFellowshipContent source, int gold) { this.source = source; StartingGold = gold; }
            public int StartingGold { get; }
            public int Rent => source.Rent;
            public string CommissionText => source.CommissionText;
            public string TestimonyText => source.TestimonyText;
            public string TeaserText => source.TeaserText;
            public string NewClueText => source.NewClueText;
            public IReadOnlyList<MaterialDefinition> Materials => source.Materials;
            public IReadOnlyList<RecipeDefinition> Recipes => source.Recipes;
            public IReadOnlyList<ResearchDefinition> Research => source.Research;
        }
    }
}
