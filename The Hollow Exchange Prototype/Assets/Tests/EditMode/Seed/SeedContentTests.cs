using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.EditorTools;

namespace HollowExchange.Tests
{
    /// <summary>
    /// The generated seed content itself: it validates, has the run's numbers and rosters, every cause can be found
    /// in the shop and beaten with its own recipe, and the descent gives the expected values (RoomVariance forced to
    /// 0, depth 0, Mara's Resolve 3, diagnosis known unless stated).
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

        CauseDefinition[] Causes => new[] { c.CorrosivePools, c.ResonantCavern, c.ScaldingVents, c.FrostboundHalls,
            c.GnawingSwarm, c.SporeBloom };

        // ---------- content ----------

        [Test]
        public void Content_HasEveryDefinitionOnce()
        {
            Assert.AreEqual(109, c.All.Count);
            Assert.AreEqual(c.All.Count, c.All.Distinct().Count());
            Assert.AreEqual(c.All.Count, c.All.Select(d => d.GetType().Name + "/" + d.Id).Distinct().Count());
        }

        [Test]
        public void Content_ValidatesWithoutErrorsOrWarnings()
        {
            var report = ContentValidator.Validate(c.All);

            Assert.AreEqual(0, report.ErrorCount, string.Join("\n", report.Issues.Select(i => i.Message)));
            Assert.IsEmpty(report.Issues, string.Join("\n", report.Issues.Select(i => i.Message)));
        }

        [Test]
        public void Vendor_SellsRawIngredientsAndRefinedOnesAreCraftedFromThem()
        {
            CollectionAssert.AreEquivalent(new[] { c.Leather, c.BlueMineral, c.Emberglass, c.WolfFur, c.Ironwood },
                c.Run.SupplierIngredients);
            CollectionAssert.DoesNotContain(c.Run.SupplierIngredients, c.NeutralisingExtract);
            CollectionAssert.DoesNotContain(c.Run.SupplierIngredients, c.SporeResin);

            Assert.AreSame(c.NeutralisingExtract, c.ExtractRecipe.OutputIngredient);
            Assert.AreSame(c.ChemicalDamage, c.ExtractRecipe.UnlockInsight, "The diagnosis that unlocks Neutralised Gear teaches it.");
            Assert.AreSame(c.SporeResin, c.ResinRecipe.OutputIngredient);
            Assert.AreSame(c.SporeRot, c.ResinRecipe.UnlockInsight);
            foreach (var recipe in new[] { c.ExtractRecipe, c.ResinRecipe })
                foreach (var input in recipe.RequiredIngredients)
                    Assert.IsTrue(input.Ingredient == c.Iron || c.Run.SupplierIngredients.Contains(input.Ingredient),
                        recipe.Id + " needs " + input.Ingredient.Id + ", which the vendor must sell.");
        }

        [Test]
        public void Run_HasItsNumbersAndRosters()
        {
            var run = c.Run;
            Assert.AreEqual(80, run.StartingGold);
            Assert.AreEqual(5, run.PatronCount);
            Assert.AreEqual(2, run.MaxPatronDeaths);
            Assert.AreEqual(8, run.RentPerNight);
            Assert.AreEqual(4, run.DepthThresholdIncrease);
            Assert.AreEqual(10, run.KnowledgeBonus);
            Assert.AreEqual(4, run.RoomVariance);
            Assert.AreEqual(0.5f, run.SurvivedRewardFraction);
            Assert.AreEqual(20, run.TriumphBonusReward);
            Assert.AreEqual(3, run.BoonChoicesPerPick);
            Assert.AreEqual(5, run.RenownVictoryBonus);
            CollectionAssert.AreEqual(new[] { c.Haggler, c.DeepPockets, c.SpareIron, c.EmberCache, c.FurBundle, c.PatronsTip },
                run.InitialBoonPool);
            CollectionAssert.AreEqual(new[] { c.Mara, c.Borin, c.Sefa, c.Tamsin, c.Wick, c.Ivo }, run.InitialPatronPool);
            Assert.Greater(run.InitialPatronPool.Count, run.PatronCount, "More templates than patrons: a run never repeats one.");
            Assert.AreEqual(c.Iron, run.BaseIngredient);
            CollectionAssert.AreEqual(new[] { "iron:1", "leather:1" },
                run.StartingInventory.Select(a => a.Ingredient.Id + ":" + a.Count));
        }

        [Test]
        public void EveryCause_HasOneSpokenAndOneSeenCoreClue_AnOptionalClueAndAFailureClue()
        {
            foreach (var cause in Causes)
            {
                Assert.AreEqual(1, cause.CoreEvidence.Count(e => e.Source == EvidenceSource.Dialogue), cause.Id);
                Assert.AreEqual(1, cause.CoreEvidence.Count(e => e.Source == EvidenceSource.Inspection), cause.Id);
                Assert.AreEqual(1, cause.OptionalEvidence.Count, cause.Id);
                Assert.IsTrue(cause.OptionalEvidence.All(e => e.IsOptional && e.Source == EvidenceSource.Inspection), cause.Id);
                Assert.IsNotNull(cause.FailureClue, cause.Id);
                Assert.IsNotNull(cause.DiagnosisInsight, cause.Id);
            }
            Assert.IsTrue(new[] { c.ScuffedLeather, c.MudStains, c.BentBuckle, c.OldRepairPatch, c.FadedMakersMark }.All(e => e.IsNoise));
        }

        [Test]
        public void EveryPatron_HasThreeCauses_AndALineForEachSpokenClue()
        {
            foreach (var patron in new[] { c.Mara, c.Borin, c.Sefa, c.Tamsin, c.Wick, c.Ivo, c.Brannoc })
            {
                Assert.AreEqual(3, patron.AllowedCauses.Count, patron.Id);
                foreach (var cause in patron.AllowedCauses)
                    foreach (var spoken in cause.CoreEvidence.Where(e => e.Source == EvidenceSource.Dialogue))
                        Assert.IsTrue(patron.DialogueLines.Any(l => l.Evidence == spoken && !string.IsNullOrEmpty(l.Line)),
                            patron.Id + " has no line for " + spoken.Id);
            }
        }

        [Test]
        public void EveryCause_IsOfferedByAtLeastTwoPatronsInThePool()
        {
            foreach (var cause in Causes)
                Assert.GreaterOrEqual(c.Run.InitialPatronPool.Count(p => p.AllowedCauses.Contains(cause)), 2, cause.Id);
        }

        // ---------- crafting ----------

        [TestCase("reinforced_gear", 60, 10, 0, 0, 0, 15)]
        [TestCase("neutralised_gear", 50, 70, 0, 0, 0, 25)]
        [TestCase("stabilised_gear", 60, 30, 50, 0, 0, 35)]
        [TestCase("reactive_gear", 70, 100, 50, 0, 0, 50)]
        [TestCase("tempered_gear", 50, 0, 0, 70, 0, 28)]
        [TestCase("fur_lined_gear", 50, 0, 0, 0, 70, 24)]
        [TestCase("banded_gear", 85, 0, 0, 0, 0, 22)]
        [TestCase("sealed_gear", 55, 55, 0, 0, 0, 26)]
        public void Recipes_GiveTheirStatsAndCost(string id, int d, int chem, int s, int heat, int cold, int cost)
        {
            var recipe = c.All.OfType<RecipeDefinition>().Single(r => r.Id == id);
            var item = CraftedItem.Create(recipe, recipe.RequiredIngredients);

            Assert.AreEqual(d, item.GetStat(StatType.Durability));
            Assert.AreEqual(chem, item.GetStat(StatType.ChemicalResistance), "Capped at 100.");
            Assert.AreEqual(s, item.GetStat(StatType.Stability));
            Assert.AreEqual(heat, item.GetStat(StatType.HeatResistance));
            Assert.AreEqual(cold, item.GetStat(StatType.ColdResistance));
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
        public void EveryCause_IsDiagnosedByLinkingTheCluesThatShareItsSign()
        {
            foreach (var cause in Causes)
            {
                var ledger = new KnowledgeLedger(c.Run);
                foreach (var clue in cause.CoreEvidence) ledger.CollectEvidence(clue);
                foreach (var clue in cause.OptionalEvidence) ledger.CollectEvidence(clue);
                ledger.CollectEvidence(c.MudStains);

                foreach (var sign in ledger.GetSigns())
                    if (sign.Value.Count >= 2) ledger.ProposeInsight(sign.Value);

                Assert.IsTrue(ledger.HasInsight(cause.DiagnosisInsight), cause.Id);
                Assert.IsFalse(ledger.ProposeInsight(ledger.GetAllEvidence()).IsUnlocked, cause.Id + ": guessing with the noise clue fails.");
            }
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

        RavenReport Descend(CauseDefinition cause, RecipeDefinition recipe, int depth = 0, bool diagnosed = true)
        {
            c.Run.SetNumbers(roomVariance: 0, depthThresholdIncrease: 4, knowledgeBonus: 10, survivedRewardFraction: 0.5f,
                triumphBonusReward: 20, renownPerPatronSurvived: 2, renownPerTriumph: 1, renownPerDiscovery: 3);
            var item = CraftedItem.Create(recipe, recipe.RequiredIngredients);
            var known = diagnosed ? new[] { cause.DiagnosisInsight } : new InsightDefinition[0];
            return DescentSimulator.Simulate(c.Run, c.Mara, cause, item, known, new RunModifiers(), depth,
                new FixedRandomSource(RockfallThenLedge));
        }

        static string Rooms(RavenReport report)
        {
            return string.Join(" ", report.Rooms.Select(r => r.Hazard.Id + ":" + r.Value + "/" + r.Threshold + (r.Passed ? "+" : "-")));
        }

        [Test]
        public void CorrosivePools_ReinforcedGear_TurnsBackAtTheAcidWithTheFailureClue()
        {
            var report = Descend(c.CorrosivePools, c.ReinforcedGear);

            Assert.AreEqual("rockfall:60/35+ acid_seep:20/55-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Retreated, report.Outcome);
            Assert.AreEqual(2, report.FinalResolve);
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
        public void CorrosivePools_StabilisedGear_WrongDiagnosis_TurnsBack()
        {
            var report = Descend(c.CorrosivePools, c.StabilisedGear, diagnosed: false);

            Assert.AreEqual("rockfall:60/35+ acid_seep:30/55-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Retreated, report.Outcome);
        }

        [Test]
        public void DepthScaling_NeutralisedGearAtDepth3_TurnsBackAtTheLedge()
        {
            var report = Descend(c.CorrosivePools, c.NeutralisedGear, depth: 3);

            Assert.AreEqual("rockfall:50/47+ acid_seep:80/67+ collapsing_ledge:50/52-", Rooms(report));
            Assert.AreEqual(PatronOutcome.Retreated, report.Outcome);
            Assert.AreEqual(2, report.Progress.RoomsCleared);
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
        public void EveryCause_ItsOwnRecipeTriumphs_AndReinforcedGearTurnsBackWithTheFailureClue()
        {
            var own = new Dictionary<CauseDefinition, RecipeDefinition>
            {
                { c.CorrosivePools, c.NeutralisedGear }, { c.ResonantCavern, c.StabilisedGear },
                { c.ScaldingVents, c.TemperedGear }, { c.FrostboundHalls, c.FurLinedGear },
                { c.GnawingSwarm, c.BandedGear }, { c.SporeBloom, c.SealedGear },
            };
            foreach (var cause in Causes)
            {
                var best = Descend(cause, own[cause]);
                Assert.AreEqual(PatronOutcome.Triumph, best.Outcome, cause.Id + ": " + Rooms(best));
                Assert.AreSame(cause.DiagnosisInsight, own[cause].UnlockInsight, cause.Id + "'s recipe is unlocked by its diagnosis.");

                var basic = Descend(cause, c.ReinforcedGear, diagnosed: false);
                Assert.AreEqual(PatronOutcome.Retreated, basic.Outcome, cause.Id + ": " + Rooms(basic));
                CollectionAssert.Contains(basic.ClueEvidence, cause.FailureClue, cause.Id);
            }
        }

        [Test]
        public void ReturningWithTheRightGear_ClearsTheRest()
        {
            var first = Descend(c.ScaldingVents, c.ReinforcedGear, diagnosed: false);
            Assert.AreEqual(PatronOutcome.Retreated, first.Outcome);

            var item = CraftedItem.Create(c.TemperedGear, c.TemperedGear.RequiredIngredients);
            var back = DescentSimulator.Simulate(c.Run, c.Mara, c.ScaldingVents, item, new[] { c.HeatDamage }, new RunModifiers(),
                0, first.Progress, new FixedRandomSource(new[] { 0, 0, 0, 0 }));

            Assert.AreEqual(PatronOutcome.Survived, back.Outcome, Rooms(back));
            Assert.AreEqual(3, back.Rooms.Count, "Starts at the room that turned them back.");
            Assert.AreEqual(DescentSimulator.SurvivedReward(c.Mara.BaseReward, 0.5f), back.GoldEarned);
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
            Assert.Greater(snapshots.Count, 3);
        }

        [Test]
        public void ManySeeds_MeetEveryCauseAndEveryPatron()
        {
            var causes = new HashSet<string>();
            var patrons = new HashSet<string>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var session = StartSession(c.Run, seed);
                patrons.Add(session.Encounter.Patron.Template.Id);
                foreach (var cause in Causes)
                    if (cause.CoreEvidence.All(session.Encounter.Contains)) causes.Add(cause.Id);
                session.Dispose();
            }
            Assert.AreEqual(6, causes.Count, string.Join(",", causes));
            Assert.AreEqual(6, patrons.Count, string.Join(",", patrons));
        }

        [Test]
        public void BoonPool_EachBoonAppliesItsEffect()
        {
            var state = RunState.Create(c.Run, 5);
            var economy = new Economy(state);
            var inventory = new Inventory(c.Run.StartingInventory);
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.MetaHub);

            void Pick(BoonDefinition boon)
            {
                var boons = new BoonService(state, economy, inventory, machine, new[] { boon });
                foreach (var next in new[] { GameState.NightStart, GameState.Investigating, GameState.Crafting,
                             GameState.RavenReport, GameState.BoonPick })
                    Assert.IsTrue(machine.TryTransition(next));
                CollectionAssert.AreEqual(new[] { boon }, boons.CurrentOffer);
                Assert.IsTrue(boons.Pick(boon).Success, boon.Id);
                boons.Dispose();
                Assert.IsTrue(machine.TryTransition(GameState.NightEnd));
            }

            foreach (var boon in new[] { c.Haggler, c.DeepPockets, c.SpareIron, c.EmberCache, c.FurBundle, c.PatronsTip,
                         c.SharpEyes, c.HardyPatrons, c.Windfall })
                Pick(boon);

            Assert.AreEqual(20, state.Modifiers.SupplierDiscountPercent);
            Assert.AreEqual(80 + 30 + 15 + 50, economy.Gold);
            Assert.AreEqual(3, inventory.Count(c.Iron));
            Assert.AreEqual(1, inventory.Count(c.Emberglass));
            Assert.AreEqual(1, inventory.Count(c.WolfFur));
            Assert.AreEqual(5, state.Modifiers.KnowledgeBonus);
            Assert.AreEqual(1, state.Modifiers.PatronResolve);
        }

        [Test]
        public void WholeRun_PlaysToTheEndOnTheSeedContent()
        {
            var session = StartSession(c.Run, 2026);
            int returns = 0;

            for (int night = 0; night < 40 && !session.IsRunOver; night++)
            {
                if (night > 0) Assert.IsTrue(session.NextNight().Success);
                if (session.Encounter.IsReturn) returns++;
                Assert.IsTrue(session.BeginInvestigation().Success);
                foreach (var item in session.Encounter.Evidence)
                    if (!session.Ledger.HasEvidence(item.Evidence)) session.RevealEvidence(item.Evidence);
                Assert.IsTrue(session.GoToCrafting().Success);

                session.Inventory.Add(c.Iron, 1);
                session.Inventory.Add(c.Leather, 1);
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
