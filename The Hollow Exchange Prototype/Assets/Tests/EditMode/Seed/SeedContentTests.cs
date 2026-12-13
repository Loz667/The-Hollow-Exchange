using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>
    /// Phase 12: the generated seed content itself. It validates, has the build prompt's numbers, and gives the
    /// expected descent values (RoomVariance forced to 0, patron index 0, Resolve 3, diagnosis known).
    /// </summary>
    public sealed class SeedContentTests
    {
        // Generic draws pick Rockfall then Collapsing Ledge; every variance draw is 0.
        static readonly int[] RockfallThenLedge = { 0, 0, 0, 0, 0, 0 };

        SeedContent c;

        [SetUp]
        public void Build()
        {
            c = SeedContentFactory.BuildInMemory();
        }

        [TearDown]
        public void Destroy()
        {
            foreach (var definition in c.All) UnityEngine.Object.DestroyImmediate(definition);
        }

        // ---------- content ----------

        [Test]
        public void Content_HasEveryDefinitionOnce()
        {
            Assert.AreEqual(46, c.All.Count);
            Assert.AreEqual(c.All.Count, c.All.Distinct().Count());
            Assert.AreEqual(c.All.Count, c.All.Select(d => d.GetType().Name + "/" + d.Id).Distinct().Count());
        }

        [Test]
        public void Content_ValidatesWithoutErrors()
        {
            var report = ContentValidator.Validate(c.All);

            Assert.AreEqual(0, report.ErrorCount, string.Join("\n", report.Issues.Select(i => i.Message)));
            foreach (var issue in report.Issues)
                StringAssert.Contains("patrons will repeat", issue.Message, "The only expected warning: 2 templates, 3 patrons.");
        }

        [Test]
        public void Run_HasTheBuildPromptNumbersAndRosters()
        {
            var run = c.Run;
            Assert.AreEqual(80, run.StartingGold);
            Assert.AreEqual(3, run.PatronCount);
            Assert.AreEqual(2, run.MaxPatronDeaths);
            Assert.AreEqual(8, run.RentPerNight);
            Assert.AreEqual(8, run.DepthThresholdIncrease);
            Assert.AreEqual(10, run.KnowledgeBonus);
            Assert.AreEqual(4, run.RoomVariance);
            Assert.AreEqual(0.5f, run.SurvivedRewardFraction);
            Assert.AreEqual(20, run.TriumphBonusReward);
            Assert.AreEqual(3, run.BoonChoicesPerPick);
            Assert.AreEqual(5, run.RenownVictoryBonus);
            CollectionAssert.AreEqual(new[] { c.Haggler, c.DeepPockets, c.SpareIron }, run.InitialBoonPool);
            CollectionAssert.AreEqual(new[] { c.Mara, c.Borin }, run.InitialPatronPool);
            Assert.AreEqual(c.Iron, run.BaseIngredient);
            CollectionAssert.AreEqual(new[] { "iron:1", "leather:1" },
                run.StartingInventory.Select(a => a.Ingredient.Id + ":" + a.Count));
        }

        [Test]
        public void EvidenceSources_OneSpokenAndOneSeenPerCause()
        {
            var spoken = c.All.OfType<EvidenceDefinition>().Where(e => e.Source == EvidenceSource.Dialogue);
            CollectionAssert.AreEquivalent(new[] { c.StrapDecay, c.VibrationHum }, spoken);
            Assert.IsTrue(c.BlueResidue.IsOptional && c.BlueMineralDust.IsOptional);
            Assert.IsTrue(c.ScuffedLeather.IsNoise && c.MudStains.IsNoise);
        }

        // ---------- crafting ----------

        [TestCase("reinforced_gear", 60, 10, 0, 15)]
        [TestCase("neutralised_gear", 50, 70, 0, 25)]
        [TestCase("stabilised_gear", 60, 30, 50, 35)]
        [TestCase("reactive_gear", 70, 100, 50, 50)]
        public void Recipes_GiveTheBuildPromptStatsAndCost(string id, int d, int chem, int s, int cost)
        {
            var recipe = c.All.OfType<RecipeDefinition>().Single(r => r.Id == id);
            var item = CraftedItem.Create(recipe, recipe.RequiredIngredients);

            Assert.AreEqual(d, item.GetStat(StatType.Durability));
            Assert.AreEqual(chem, item.GetStat(StatType.ChemicalResistance), "Capped at 100.");
            Assert.AreEqual(s, item.GetStat(StatType.Stability));
            Assert.AreEqual(cost, recipe.RequiredIngredients.Sum(a => a.Ingredient.BasePrice * a.Count));
        }

        // ---------- insights and recipe locking ----------

        [Test]
        public void CorrosivePoolsCoreClues_UnlockChemicalDamageAndNeutralisedGear()
        {
            var ledger = new KnowledgeLedger(c.Run);
            Assert.IsTrue(ledger.IsRecipeUnlocked(c.ReinforcedGear));
            Assert.IsFalse(ledger.IsRecipeUnlocked(c.NeutralisedGear));

            ledger.CollectEvidence(c.CorrosionPitting);
            ledger.CollectEvidence(c.StrapDecay);
            var result = ledger.ProposeInsight(new[] { c.CorrosionPitting, c.StrapDecay });

            Assert.IsTrue(result.IsUnlocked, result.Message);
            Assert.AreEqual(c.ChemicalDamage, result.Insight);
            Assert.IsTrue(ledger.IsRecipeUnlocked(c.NeutralisedGear));
            Assert.IsFalse(ledger.IsRecipeUnlocked(c.StabilisedGear));
        }

        [Test]
        public void MineralAffinity_NeedsABlueClueAndASeparateChemicalOrResonanceClue()
        {
            var ledger = new KnowledgeLedger(c.Run);
            ledger.CollectEvidence(c.BlueResidue);
            ledger.CollectEvidence(c.HairlineCracks);

            Assert.IsFalse(ledger.ProposeInsight(new[] { c.BlueResidue }).IsUnlocked,
                "One clue cannot satisfy both rules.");

            var result = ledger.ProposeInsight(new[] { c.BlueResidue, c.HairlineCracks });
            Assert.AreEqual(c.MineralAffinity, result.Insight);
            Assert.IsTrue(ledger.IsRecipeUnlocked(c.ReactiveGear));
        }

        // ---------- descent expected values ----------

        RavenReport Descend(CauseDefinition cause, RecipeDefinition recipe, int patronIndex = 0, bool diagnosed = true)
        {
            c.Run.SetNumbers(roomVariance: 0);
            var item = CraftedItem.Create(recipe, recipe.RequiredIngredients);
            var known = diagnosed ? new[] { cause.DiagnosisInsight } : new InsightDefinition[0];
            return DescentSimulator.Simulate(c.Run, c.Mara, cause, item, known, new RunModifiers(), patronIndex,
                new FixedRandomSource(RockfallThenLedge));
        }

        static string Rooms(RavenReport report)
        {
            return string.Join(" ", report.Rooms.Select(r => r.Hazard.Id + ":" + r.Value + "/" + r.Threshold + (r.Passed ? "+" : "-")));
        }

        [Test]
        public void CorrosivePools_ReinforcedGear_SurvivesWithTheFailureClue()
        {
            var report = Descend(c.CorrosivePools, c.ReinforcedGear);

            Assert.AreEqual("rockfall:60/35+ acid_seep:20/55- collapsing_ledge:60/40+ corroded_depths:20/60-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Survived, report.Outcome);
            Assert.AreEqual(1, report.FinalResolve);
            CollectionAssert.Contains(report.ClueEvidence, c.PalePoolsBelow);
        }

        [Test]
        public void CorrosivePools_NeutralisedGear_IsATriumph()
        {
            var report = Descend(c.CorrosivePools, c.NeutralisedGear);

            Assert.AreEqual("rockfall:50/35+ acid_seep:80/55+ collapsing_ledge:50/40+ corroded_depths:80/60+", Rooms(report));
            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsFalse(report.DiscoveryGranted);
        }

        [Test]
        public void CorrosivePools_ReactiveGear_IsATriumphWithADiscovery()
        {
            var report = Descend(c.CorrosivePools, c.ReactiveGear);

            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsTrue(report.DiscoveryGranted);
            CollectionAssert.Contains(report.ClueEvidence, c.BlueMineralSample);
        }

        [Test]
        public void CorrosivePools_StabilisedGear_WrongDiagnosis_Survives()
        {
            var report = Descend(c.CorrosivePools, c.StabilisedGear, diagnosed: false);

            Assert.AreEqual("rockfall:60/35+ acid_seep:30/55- collapsing_ledge:60/40+ corroded_depths:30/60-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Survived, report.Outcome);
            Assert.AreEqual(1, report.FinalResolve);
        }

        [Test]
        public void DepthScaling_ReinforcedGearAtPatronIndex3_DiesAtTheLastRoom()
        {
            var report = Descend(c.CorrosivePools, c.ReinforcedGear, patronIndex: 3);

            Assert.AreEqual("rockfall:60/59+ acid_seep:20/79- collapsing_ledge:60/64- corroded_depths:20/84-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Died, report.Outcome);
            Assert.AreEqual(0, report.FinalResolve);
            Assert.AreEqual(4, report.Rooms.Count, "Died at the last room.");
        }

        [Test]
        public void ResonantCavern_StabilisedGear_IsATriumph()
        {
            var report = Descend(c.ResonantCavern, c.StabilisedGear);

            Assert.AreEqual("rockfall:60/35+ shaking_gallery:60/45+ collapsing_ledge:60/40+ singing_vault:60/50+", Rooms(report));
            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
        }

        [Test]
        public void ResonantCavern_ReactiveGear_IsATriumphWithADiscovery()
        {
            var report = Descend(c.ResonantCavern, c.ReactiveGear);

            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsTrue(report.DiscoveryGranted);
            CollectionAssert.Contains(report.ClueEvidence, c.ResonantCrystal);
        }

        [Test]
        public void ResonantCavern_ReinforcedGear_SurvivesWithTheFailureClue()
        {
            var report = Descend(c.ResonantCavern, c.ReinforcedGear);

            Assert.AreEqual("rockfall:60/35+ shaking_gallery:10/45- collapsing_ledge:60/40+ singing_vault:10/50-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Survived, report.Outcome);
            CollectionAssert.Contains(report.ClueEvidence, c.HummingOreVein);
        }

        // ---------- determinism, boons and a whole run ----------

        static RunSession StartSession(RunDefinition run, int seed)
        {
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.MetaHub);
            var profiles = new ProfileService(new MemorySaveStore());
            var session = new RunSession(run, new UnlockService(run, profiles).BuildRunStart(), seed, machine, profiles);
            Assert.IsTrue(session.Begin().Success);
            return session;
        }

        static string Snapshot(RunSession session)
        {
            var offers = session.Supplier.Offers.Select(o => o.Ingredient.Id + "@" + o.UnitPrice);
            var evidence = session.Encounter.Evidence.Select(e => e.Evidence.Id);
            return session.Encounter.Patron.InstanceId + " | " + string.Join(",", offers) + " | " + string.Join(",", evidence);
        }

        [Test]
        public void SameSeed_GivesTheSameSupplierAndEncounter()
        {
            Assert.AreEqual(Snapshot(StartSession(c.Run, 77)), Snapshot(StartSession(c.Run, 77)));
        }

        [Test]
        public void SomeSeeds_GiveDifferentNights()
        {
            var snapshots = new HashSet<string>();
            for (int seed = 1; seed <= 10; seed++) snapshots.Add(Snapshot(StartSession(c.Run, seed)));
            Assert.Greater(snapshots.Count, 1);
        }

        [Test]
        public void BoonPool_EachBoonAppliesItsEffect()
        {
            var state = RunState.Create(c.Run, 5);
            var economy = new Economy(state);
            var inventory = new Inventory(c.Run.StartingInventory);
            var machine = new GameStateMachine();

            void PickFromNextOffer(BoonDefinition boon)
            {
                var boons = new BoonService(state, economy, inventory, machine);
                foreach (var next in new[] { GameState.NightStart, GameState.Investigating, GameState.Crafting,
                             GameState.RavenReport, GameState.BoonPick })
                    Assert.IsTrue(machine.TryTransition(next));
                CollectionAssert.AreEqual(new[] { c.Haggler, c.DeepPockets, c.SpareIron }, boons.CurrentOffer,
                    "Three boons, three choices: all are offered, in pool order.");
                Assert.IsTrue(boons.Pick(boon).Success);
                boons.Dispose();
                Assert.IsTrue(machine.TryTransition(GameState.NightEnd));
            }

            machine.TryTransition(GameState.MetaHub);
            PickFromNextOffer(c.Haggler);
            PickFromNextOffer(c.DeepPockets);
            PickFromNextOffer(c.SpareIron);

            Assert.AreEqual(20, state.Modifiers.SupplierDiscountPercent);
            Assert.AreEqual(110, economy.Gold);
            Assert.AreEqual(3, inventory.Count(c.Iron));
        }

        [Test]
        public void WholeRun_PlaysToTheEndOnTheSeedContent()
        {
            var session = StartSession(c.Run, 2026);

            for (int night = 0; night < 10 && !session.IsRunOver; night++)
            {
                if (night > 0) Assert.IsTrue(session.NextNight().Success);
                Assert.IsTrue(session.BeginInvestigation().Success);
                foreach (var item in session.Encounter.Evidence)
                    if (!session.Ledger.HasEvidence(item.Evidence)) session.RevealEvidence(item.Evidence);
                Assert.IsTrue(session.GoToCrafting().Success);

                var buyIron = session.Inventory.Has(c.Iron) ? TransactionResult.Ok() : session.Supplier.Buy(c.Iron, 1);
                Assert.IsTrue(buyIron.Success, buyIron.Message);
                if (!session.Inventory.Has(c.Leather)) session.Inventory.Add(c.Leather, 1);

                Assert.IsTrue(session.Craft(c.ReinforcedGear).Success);
                Assert.IsTrue(session.Send().Success);
                Assert.IsTrue(session.GoToBoonPick().Success);
                Assert.IsTrue(session.EndNight().Success);
            }

            Assert.IsTrue(session.IsRunOver);
            Assert.IsTrue(session.FinishRun().Success);
            Assert.AreEqual(GameState.RunEnd, session.CurrentState);
        }
    }
}
