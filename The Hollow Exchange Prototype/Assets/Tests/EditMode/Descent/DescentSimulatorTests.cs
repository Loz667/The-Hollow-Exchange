using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>
    /// Phase 8: the build prompt's expected test values (RoomVariance 0, patron index 0, Resolve 3, the ledger holds
    /// the cause's diagnosis insight unless stated), plus room choice, variance, modifiers and rewards.
    /// </summary>
    public sealed class DescentSimulatorTests : ContentTestBase
    {
        // Generic draws pick Rockfall then Collapsing Ledge; every variance draw is 0.
        static readonly int[] RockfallThenLedge = { 0, 0, 0, 0, 0, 0 };

        TagDefinition chemical, resonance, reactive;
        IngredientDefinition iron, leather, extract, mineral;
        HazardDefinition rockfall, ledge, acidSeep, corrodedDepths, shakingGallery, singingVault;
        InsightDefinition chemicalDamage, resonantInstability;
        EvidenceDefinition paleClue, sample, hummingClue, crystal;
        CauseDefinition corrosive, resonant;
        PatronTemplate mara;
        RunDefinition run;
        RunModifiers modifiers;

        CraftedItem reinforced, neutralised, stabilised, reactiveGear;

        [SetUp]
        public void SetUp()
        {
            chemical = MakeTag("chemical");
            resonance = MakeTag("resonance");
            reactive = MakeTag("reactive");

            iron = MakeIngredient("iron", 10, durability: 40);
            leather = MakeIngredient("leather", 5, durability: 20, chemical: 10);
            extract = MakeIngredient("neutralising_extract", 15, durability: 10, chemical: 70);
            mineral = MakeIngredient("blue_mineral", 25, durability: 20, chemical: 30, stability: 50);

            rockfall = MakeHazard("Rockfall", StatType.Durability, 35);
            ledge = MakeHazard("Collapsing Ledge", StatType.Durability, 40);
            acidSeep = MakeHazard("Acid Seep", StatType.ChemicalResistance, 55);
            corrodedDepths = MakeHazard("Corroded Depths", StatType.ChemicalResistance, 60);
            shakingGallery = MakeHazard("Shaking Gallery", StatType.Stability, 45);
            singingVault = MakeHazard("Singing Vault", StatType.Stability, 50);

            chemicalDamage = MakeInsight("chemical_damage", new[] { new InsightRule(chemical, 2) });
            resonantInstability = MakeInsight("resonant_instability", new[] { new InsightRule(resonance, 2) });

            paleClue = MakeEvidence("pale_pools_below");
            sample = MakeEvidence("blue_mineral_sample");
            hummingClue = MakeEvidence("humming_ore_vein");
            crystal = MakeEvidence("resonant_crystal");

            corrosive = MakeCause("corrosive_pools", new EvidenceDefinition[0], null, chemicalDamage, acidSeep,
                corrodedDepths, paleClue, reactive, sample);
            resonant = MakeCause("resonant_cavern", new EvidenceDefinition[0], null, resonantInstability, shakingGallery,
                singingVault, hummingClue, reactive, crystal);

            mara = MakePatron("Mara", new[] { corrosive, resonant }, reward: 60, resolve: 3);

            run = MakeRun("seed_run");
            run.SetNumbers(roomVariance: 0);
            run.SetRosters(hazards: new[] { rockfall, ledge });
            modifiers = new RunModifiers();

            reinforced = Item(Amt(iron, 1), Amt(leather, 1));
            neutralised = Item(Amt(iron, 1), Amt(extract, 1));
            stabilised = Item(Amt(iron, 1), Amt(mineral, 1));
            reactiveGear = Item(new[] { reactive }, Amt(iron, 1), Amt(mineral, 1), Amt(extract, 1));
        }

        CraftedItem Item(params IngredientAmount[] ingredients)
        {
            return Item(null, ingredients);
        }

        CraftedItem Item(TagDefinition[] tags, params IngredientAmount[] ingredients)
        {
            var recipe = MakeRecipe("recipe", null, ingredients, tags);
            return CraftedItem.Create(recipe, recipe.RequiredIngredients);
        }

        RavenReport Simulate(CauseDefinition cause, CraftedItem item, InsightDefinition[] known, int patronIndex = 0,
            params int[] draws)
        {
            return DescentSimulator.Simulate(run, mara, cause, item, known, modifiers, patronIndex,
                new FixedRandomSource(draws.Length > 0 ? draws : RockfallThenLedge));
        }

        static void AssertRooms(RavenReport report, string[] names, int[] values, int[] thresholds, bool[] passed, int[] resolve)
        {
            CollectionAssert.AreEqual(names, report.Rooms.Select(r => r.RoomName), "room names");
            CollectionAssert.AreEqual(values, report.Rooms.Select(r => r.Value), "values");
            CollectionAssert.AreEqual(thresholds, report.Rooms.Select(r => r.Threshold), "thresholds");
            CollectionAssert.AreEqual(passed, report.Rooms.Select(r => r.Passed), "passed");
            CollectionAssert.AreEqual(resolve, report.Rooms.Select(r => r.ResolveAfter), "resolve after");
        }

        static readonly string[] CorrosiveRooms = { "Rockfall", "Acid Seep", "Collapsing Ledge", "Corroded Depths" };
        static readonly string[] ResonantRooms = { "Rockfall", "Shaking Gallery", "Collapsing Ledge", "Singing Vault" };

        // ---------- expected test values: Corrosive Pools ----------

        [Test]
        public void Corrosive_Reinforced_SurvivesWithFailureClue()
        {
            var report = Simulate(corrosive, reinforced, new[] { chemicalDamage });

            AssertRooms(report, CorrosiveRooms, new[] { 60, 20, 60, 20 }, new[] { 35, 55, 40, 60 },
                new[] { true, false, true, false }, new[] { 3, 2, 2, 1 });
            Assert.AreEqual(PatronOutcome.Survived, report.Outcome);
            Assert.AreEqual(1, report.FinalResolve);
            Assert.IsTrue(report.CauseDiagnosed);
            CollectionAssert.AreEqual(new[] { paleClue }, report.ClueEvidence);
            Assert.IsFalse(report.DiscoveryGranted);
            Assert.AreEqual(30, report.GoldEarned, "60 x 0.5");
            Assert.AreEqual(2, report.RenownContribution);
            StringAssert.Contains("Failed Acid Seep: Chemical resistance 20 vs 55.", report.Summary);
            StringAssert.Contains("Failed Corroded Depths: Chemical resistance 20 vs 60.", report.Summary);
        }

        [Test]
        public void Corrosive_Neutralised_Triumphs()
        {
            var report = Simulate(corrosive, neutralised, new[] { chemicalDamage });

            AssertRooms(report, CorrosiveRooms, new[] { 50, 80, 50, 80 }, new[] { 35, 55, 40, 60 },
                new[] { true, true, true, true }, new[] { 3, 3, 3, 3 });
            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsEmpty(report.ClueEvidence);
            Assert.IsFalse(report.DiscoveryGranted, "Neutralised Gear has no Reactive tag.");
            Assert.AreEqual(80, report.GoldEarned, "60 + 20");
            Assert.AreEqual(3, report.RenownContribution);
        }

        [Test]
        public void Corrosive_Reactive_TriumphsWithDiscovery()
        {
            var report = Simulate(corrosive, reactiveGear, new[] { chemicalDamage });

            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsTrue(report.DiscoveryGranted);
            CollectionAssert.AreEqual(new[] { sample }, report.ClueEvidence);
            Assert.AreEqual(80, report.GoldEarned);
            Assert.AreEqual(6, report.RenownContribution, "2 survived + 1 Triumph + 3 Discovery");
            StringAssert.Contains("discovery", report.Summary);
        }

        [Test]
        public void Corrosive_Stabilised_WithWrongDiagnosis_GetsNoBonus()
        {
            var report = Simulate(corrosive, stabilised, new[] { resonantInstability });

            AssertRooms(report, CorrosiveRooms, new[] { 60, 30, 60, 30 }, new[] { 35, 55, 40, 60 },
                new[] { true, false, true, false }, new[] { 3, 2, 2, 1 });
            Assert.IsFalse(report.CauseDiagnosed);
            Assert.IsTrue(report.Rooms.All(r => r.KnowledgeBonus == 0));
            Assert.AreEqual(PatronOutcome.Survived, report.Outcome);
        }

        [Test]
        public void Corrosive_Reinforced_AtPatronIndex3_DiesAtTheLastRoom()
        {
            var report = Simulate(corrosive, reinforced, new[] { chemicalDamage }, patronIndex: 3);

            AssertRooms(report, CorrosiveRooms, new[] { 60, 20, 60, 20 }, new[] { 59, 79, 64, 84 },
                new[] { true, false, false, false }, new[] { 3, 2, 1, 0 });
            Assert.AreEqual(PatronOutcome.Died, report.Outcome);
            Assert.AreEqual(0, report.GoldEarned);
            Assert.AreEqual(0, report.RenownContribution);
            CollectionAssert.AreEqual(new[] { paleClue }, report.ClueEvidence);
            StringAssert.StartsWith("Mara died in Corroded Depths.", report.Summary);
        }

        // ---------- expected test values: Resonant Cavern ----------

        [Test]
        public void Resonant_Stabilised_Triumphs()
        {
            var report = Simulate(resonant, stabilised, new[] { resonantInstability });

            AssertRooms(report, ResonantRooms, new[] { 60, 60, 60, 60 }, new[] { 35, 45, 40, 50 },
                new[] { true, true, true, true }, new[] { 3, 3, 3, 3 });
            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            Assert.IsFalse(report.DiscoveryGranted);
        }

        [Test]
        public void Resonant_Reactive_TriumphsWithDiscovery()
        {
            var report = Simulate(resonant, reactiveGear, new[] { resonantInstability });

            Assert.AreEqual(PatronOutcome.Triumph, report.Outcome);
            CollectionAssert.AreEqual(new[] { crystal }, report.ClueEvidence);
        }

        // ---------- rules ----------

        [Test]
        public void Death_StopsTheDescent()
        {
            var dud = Item(Amt(MakeIngredient("dud", 1), 1));

            var report = Simulate(corrosive, dud, null);

            Assert.AreEqual(PatronOutcome.Died, report.Outcome);
            Assert.AreEqual(3, report.Rooms.Count, "Resolve 3 runs out in the third room.");
            Assert.AreEqual(0, report.FinalResolve);
            StringAssert.StartsWith("Mara died in Collapsing Ledge.", report.Summary);
        }

        [Test]
        public void Variance_IsDrawnPerRoomAndAddedToTheValue()
        {
            run.SetNumbers(roomVariance: 4);

            var report = Simulate(corrosive, reinforced, new[] { chemicalDamage }, 0, 0, 0, 4, -4, 0, 3);

            CollectionAssert.AreEqual(new[] { 4, -4, 0, 3 }, report.Rooms.Select(r => r.Variance));
            CollectionAssert.AreEqual(new[] { 64, 16, 60, 23 }, report.Rooms.Select(r => r.Value));
        }

        [Test]
        public void GenericRooms_AreDrawnDistinctFromThePool()
        {
            var report = Simulate(corrosive, neutralised, null, 0, 1, 0, 0, 0, 0, 0);

            Assert.AreSame(ledge, report.Rooms[0].Hazard);
            Assert.AreSame(rockfall, report.Rooms[2].Hazard);
        }

        [Test]
        public void GenericRooms_SingleHazardPool_IsUsedTwice()
        {
            run.SetRosters(hazards: new[] { rockfall });

            var report = Simulate(corrosive, neutralised, null);

            Assert.AreSame(rockfall, report.Rooms[0].Hazard);
            Assert.AreSame(rockfall, report.Rooms[2].Hazard);
        }

        [Test]
        public void KnowledgeBonus_AppliesOnlyToCauseRooms_AndIncludesTheModifier()
        {
            modifiers.AddKnowledgeBonus(5);

            var report = Simulate(corrosive, reinforced, new[] { chemicalDamage });

            CollectionAssert.AreEqual(new[] { 0, 15, 0, 15 }, report.Rooms.Select(r => r.KnowledgeBonus));
            CollectionAssert.AreEqual(new[] { false, true, false, true }, report.Rooms.Select(r => r.IsCauseRoom));
        }

        [Test]
        public void PatronResolveModifier_AddsStartingResolve()
        {
            modifiers.AddPatronResolve(1);

            var report = Simulate(corrosive, reinforced, new[] { chemicalDamage }, patronIndex: 3);

            Assert.AreEqual(4, report.StartingResolve);
            Assert.AreEqual(PatronOutcome.Survived, report.Outcome, "Three failures leave 1 of 4 Resolve.");
            Assert.AreEqual(1, report.FinalResolve);
        }

        [Test]
        public void SurvivedReward_RoundsHalvesUp()
        {
            Assert.AreEqual(28, DescentSimulator.SurvivedReward(55, 0.5f));
            Assert.AreEqual(30, DescentSimulator.SurvivedReward(60, 0.5f));
            Assert.AreEqual(0, DescentSimulator.SurvivedReward(60, 0f));
            Assert.AreEqual(18, DescentSimulator.SurvivedReward(60, 0.3f));
        }

        [Test]
        public void SameSeed_GivesTheSameReport()
        {
            run.SetNumbers(roomVariance: 4);
            for (int seed = 0; seed < 20; seed++)
            {
                var a = DescentSimulator.Simulate(run, mara, corrosive, reinforced, null, modifiers, 1,
                    new SeededRandomStreams(seed).Get(RandomPurpose.DescentVariance));
                var b = DescentSimulator.Simulate(run, mara, corrosive, reinforced, null, modifiers, 1,
                    new SeededRandomStreams(seed).Get(RandomPurpose.DescentVariance));
                Assert.AreEqual(a.Summary, b.Summary);
                CollectionAssert.AreEqual(a.Rooms.Select(r => r.Value), b.Rooms.Select(r => r.Value));
            }
        }
    }
}
