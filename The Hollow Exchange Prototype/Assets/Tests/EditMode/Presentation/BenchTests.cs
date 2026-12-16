using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.EditorTools;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>
    /// The bench close-up's rules-free logic on the seed content: laying ingredients out (BenchSelection), assembling
    /// what is laid out (ShopFlow.Assemble, through Crafter.FindRecipeFor), making refined ingredients, the recipe
    /// book's list, and where clues sit on the gear.
    /// </summary>
    public sealed class BenchTests
    {
        SeedContent c;
        RunSession session;
        ShopFlow flow;
        ShopInvestigation shop;
        BenchSelection board;

        [SetUp]
        public void Build()
        {
            c = SeedContentFactory.BuildInMemory();
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.MetaHub);
            var profiles = new ProfileService(new MemorySaveStore());
            session = new RunSession(c.Run, new UnlockService(c.Run, profiles).BuildRunStart(), 31, machine, profiles);
            flow = new ShopFlow(() => session);
            shop = new ShopInvestigation(() => session);
            board = new BenchSelection();
        }

        [TearDown]
        public void Destroy()
        {
            session.Dispose();
            foreach (var definition in c.All) Object.DestroyImmediate(definition);
        }

        void ToBench()
        {
            session.Begin();
            shop.Talk();
            flow.OpenBench();
            Assert.AreEqual(GameState.Crafting, session.CurrentState);
        }

        void LearnChemicalDamage()
        {
            session.Ledger.CollectEvidence(c.CorrosionPitting);
            session.Ledger.CollectEvidence(c.StrapDecay);
            Assert.IsTrue(session.Ledger.ProposeInsight(new[] { c.CorrosionPitting, c.StrapDecay }).IsUnlocked);
        }

        // ---------- laying out ----------

        [Test]
        public void Add_LaysOutOnlyWhatTheShopHolds()
        {
            var inventory = new Inventory();
            inventory.Add(c.Iron, 1);

            Assert.AreEqual(string.Empty, board.Add(c.Iron, inventory));
            StringAssert.Contains("already on the bench", board.Add(c.Iron, inventory));
            StringAssert.Contains("You have no Leather", board.Add(c.Leather, inventory));
            Assert.AreEqual(1, board.CountOf(c.Iron));
            Assert.AreEqual(1, inventory.Count(c.Iron), "Laying out takes nothing from the stores.");
        }

        [Test]
        public void RemoveAndClear_PutThingsBack()
        {
            var inventory = new Inventory();
            inventory.Add(c.Iron, 2);
            inventory.Add(c.Leather, 1);
            board.Add(c.Iron, inventory);
            board.Add(c.Iron, inventory);
            board.Add(c.Leather, inventory);
            int changes = 0;
            board.OnChanged += () => changes++;

            board.Remove(c.Iron);
            Assert.AreEqual(1, board.CountOf(c.Iron));
            CollectionAssert.AreEqual(new[] { new IngredientAmount(c.Iron, 1), new IngredientAmount(c.Leather, 1) }, board.AsAmounts());

            board.Clear();
            Assert.IsTrue(board.IsEmpty);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void LayOut_FillsARecipeAndSaysWhatIsShort()
        {
            var inventory = new Inventory();
            inventory.Add(c.Iron, 1);

            var missing = board.LayOut(c.ReinforcedGear, inventory);

            Assert.AreEqual(1, board.CountOf(c.Iron));
            Assert.AreEqual(0, board.CountOf(c.Leather));
            CollectionAssert.AreEqual(new[] { new IngredientAmount(c.Leather, 1) }, missing);
        }

        [Test]
        public void Trim_DropsWhatTheStoresNoLongerHold()
        {
            var inventory = new Inventory();
            inventory.Add(c.Iron, 2);
            board.Add(c.Iron, inventory);
            board.Add(c.Iron, inventory);
            inventory.Remove(c.Iron, 1);

            board.Trim(inventory);

            Assert.AreEqual(1, board.CountOf(c.Iron));
        }

        // ---------- assembling ----------

        [Test]
        public void Assemble_MakesTheGearTheBoardHolds()
        {
            ToBench();
            board.LayOut(c.ReinforcedGear, session.Inventory);

            string message = flow.Assemble(board);

            StringAssert.Contains("Reinforced Gear", message);
            Assert.AreSame(c.ReinforcedGear, session.CraftedItem.Recipe);
            Assert.IsTrue(board.IsEmpty, "The board is cleared once it is used.");
        }

        [Test]
        public void Assemble_RefusesAnEmptyBoardAndAnUnknownMix()
        {
            ToBench();
            Assert.AreEqual(ShopFlow.NothingLaidOut, flow.Assemble(board));

            board.Add(c.Iron, session.Inventory);
            Assert.AreEqual(ShopFlow.UnknownMix, flow.Assemble(board));
            Assert.IsNull(session.CraftedItem);
            Assert.IsFalse(board.IsEmpty, "A refusal leaves the board as it was.");
        }

        [Test]
        public void Assemble_ALockedRecipeIsNotRevealed()
        {
            ToBench();
            session.Inventory.Add(c.Ironwood, 1);
            board.Add(c.Ironwood, session.Inventory);
            board.Add(c.Leather, session.Inventory);

            Assert.AreEqual(ShopFlow.UnknownMix, flow.Assemble(board), "Extract is unknown until Chemical Damage is diagnosed.");
            Assert.AreEqual(0, session.Inventory.Count(c.NeutralisingExtract));
        }

        [Test]
        public void Assemble_RefinedIngredient_GoesToTheStoresAndTheGearCanStillBeMade()
        {
            ToBench();
            LearnChemicalDamage();
            session.Inventory.Add(c.Ironwood, 1);
            board.LayOut(c.ExtractRecipe, session.Inventory);

            string made = flow.Assemble(board);

            StringAssert.Contains("Neutralising Extract", made);
            Assert.AreEqual(1, session.Inventory.Count(c.NeutralisingExtract));
            Assert.IsNull(session.CraftedItem);

            board.LayOut(c.NeutralisedGear, session.Inventory);
            flow.Assemble(board);
            Assert.AreSame(c.NeutralisedGear, session.CraftedItem.Recipe);
        }

        [Test]
        public void Assemble_OnlyWhileCrafting()
        {
            session.Begin();
            shop.Talk();
            board.LayOut(c.ReinforcedGear, session.Inventory);

            StringAssert.Contains("bench", flow.Assemble(board));
            Assert.IsNull(session.CraftedItem);
        }

        // ---------- recipe book ----------

        [Test]
        public void KnownRecipes_GearFirstThenRefinedIngredients_OnlyWhatIsUnlocked()
        {
            ToBench();
            CollectionAssert.AreEqual(new[] { c.ReinforcedGear }, flow.KnownRecipes().Select(r => r.Recipe));

            LearnChemicalDamage();

            CollectionAssert.AreEqual(new[] { c.ReinforcedGear, c.NeutralisedGear, c.ExtractRecipe },
                flow.KnownRecipes().Select(r => r.Recipe));
        }

        [Test]
        public void Preview_ShowsWhatAGearRecipeWouldMake()
        {
            var preview = CraftedItem.Preview(c.ReinforcedGear);

            Assert.AreEqual(60, preview.GetStat(StatType.Durability));
            Assert.IsNull(CraftedItem.Preview(c.ExtractRecipe), "Refined ingredients make no gear.");
        }

        [Test]
        public void FindRecipeFor_MatchesAnyOrderAndIgnoresLockState()
        {
            var crafter = session.Crafter;
            Assert.AreSame(c.ReinforcedGear, crafter.FindRecipeFor(new[] { new IngredientAmount(c.Leather, 1), new IngredientAmount(c.Iron, 1) }));
            Assert.AreSame(c.ExtractRecipe, crafter.FindRecipeFor(new[] { new IngredientAmount(c.Ironwood, 1), new IngredientAmount(c.Leather, 1) }));
            Assert.IsNull(crafter.FindRecipeFor(new[] { new IngredientAmount(c.Iron, 2) }));
            Assert.IsNull(crafter.FindRecipeFor(new IngredientAmount[0]));
        }

        // ---------- clue places on the gear ----------

        [Test]
        public void Assign_AlternatesFrontAndBack_SoSomeCluesNeedTheGearTurned()
        {
            var spots = Enumerable.Range(0, 5).Select(i => new GearSpot(new Vector3(i, 0f, -1f), Vector3.back))
                .Concat(Enumerable.Range(0, 5).Select(i => new GearSpot(new Vector3(i, 0f, 1f), Vector3.forward)))
                .Concat(new[] { new GearSpot(Vector3.left, Vector3.left), new GearSpot(Vector3.right, Vector3.right) }).ToList();

            var chosen = GearModelBuilder.Assign(spots, 4);

            CollectionAssert.AreEqual(new[] { Vector3.back, Vector3.forward, Vector3.back, Vector3.forward }, chosen.Select(s => s.Normal));
            Assert.AreEqual(4, chosen.Select(s => s.Position).Distinct().Count(), "Every clue has its own place.");
        }

        [Test]
        public void SeedClues_LookLikeWhatTheySay()
        {
            Assert.AreEqual(ClueMark.Pits, c.CorrosionPitting.Mark);
            Assert.AreEqual(ClueMark.Cracks, c.HairlineCracks.Mark);
            Assert.AreEqual(ClueMark.Scorch, c.ScorchedRivets.Mark);
            Assert.AreEqual(ClueMark.Frost, c.RimeOnBuckles.Mark);
            Assert.AreEqual(ClueMark.Bites, c.ToothMarks.Mark);
            Assert.AreEqual(ClueMark.Mould, c.MouldBloom.Mark);
            Assert.AreEqual(ClueMark.Dent, c.BentBuckle.Mark, "Decoys are modelled too.");
            Assert.AreEqual(ClueMark.Patch, c.OldRepairPatch.Mark);
        }
    }
}
