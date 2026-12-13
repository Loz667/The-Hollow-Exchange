using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    /// <summary>
    /// Builds a small, fully valid world (one cause, one patron, one run) that tests then break on purpose.
    /// Edit the Run* lists and call ApplyRosters() to change what the run contains.
    /// </summary>
    public abstract class WorldTestBase : ContentTestBase
    {
        protected TagDefinition Chemical, Blue, Reactive;
        protected IngredientDefinition Iron, Leather, Extract;
        protected EvidenceDefinition Pitting, StrapDecay, Residue, Scuffed, PaleClue, Sample;
        protected InsightDefinition ChemicalDamage, MineralAffinity;
        protected RecipeDefinition Reinforced, Neutralised, ReactiveGear;
        protected HazardDefinition Rockfall, AcidSeep, CorrodedDepths;
        protected CauseDefinition Corrosive;
        protected PatronTemplate Mara;
        protected BoonDefinition Haggler, DeepPockets;
        protected UnlockDefinition Veteran;
        protected RunDefinition Run;

        protected readonly List<HazardDefinition> RunHazards = new List<HazardDefinition>();
        protected readonly List<EvidenceDefinition> RunNoise = new List<EvidenceDefinition>();
        protected readonly List<BoonDefinition> RunBoons = new List<BoonDefinition>();
        protected readonly List<PatronTemplate> RunPatrons = new List<PatronTemplate>();
        protected readonly List<IngredientAmount> RunInventory = new List<IngredientAmount>();
        protected readonly List<InsightDefinition> RunInsights = new List<InsightDefinition>();
        protected readonly List<RecipeDefinition> RunRecipes = new List<RecipeDefinition>();
        protected readonly List<IngredientDefinition> RunSupplier = new List<IngredientDefinition>();
        protected readonly List<UnlockDefinition> RunUnlocks = new List<UnlockDefinition>();

        [SetUp]
        public void BuildWorld()
        {
            RunHazards.Clear(); RunNoise.Clear(); RunBoons.Clear(); RunPatrons.Clear(); RunInventory.Clear();
            RunInsights.Clear(); RunRecipes.Clear(); RunSupplier.Clear(); RunUnlocks.Clear();

            Chemical = MakeTag("chemical");
            Blue = MakeTag("blue");
            Reactive = MakeTag("reactive");

            Iron = MakeIngredient("iron", 10, durability: 40);
            Leather = MakeIngredient("leather", 5, durability: 20, chemical: 10);
            Extract = MakeIngredient("neutralising_extract", 15, durability: 10, chemical: 70);

            Pitting = MakeEvidence("corrosion_pitting", EvidenceSource.Inspection, new[] { Chemical });
            StrapDecay = MakeEvidence("strap_decay", EvidenceSource.Dialogue, new[] { Chemical });
            Residue = MakeEvidence("blue_residue", EvidenceSource.Inspection, new[] { Chemical, Blue }, optional: true);
            Scuffed = MakeEvidence("scuffed_leather", EvidenceSource.Inspection, null, noise: true);
            PaleClue = MakeEvidence("pale_pools_below", EvidenceSource.Dialogue);
            Sample = MakeEvidence("blue_mineral_sample", EvidenceSource.Inspection, new[] { Blue });

            ChemicalDamage = MakeInsight("chemical_damage", new[] { new InsightRule(Chemical, 2) });
            MineralAffinity = MakeInsight("mineral_affinity",
                new[] { new InsightRule(Blue, 1), new InsightRule(new[] { Chemical }, 1) });

            Reinforced = MakeRecipe("reinforced_gear", null, new[] { Amt(Iron, 1), Amt(Leather, 1) });
            Neutralised = MakeRecipe("neutralised_gear", ChemicalDamage, new[] { Amt(Iron, 1), Amt(Extract, 1) });
            ReactiveGear = MakeRecipe("reactive_gear", MineralAffinity, new[] { Amt(Iron, 1), Amt(Extract, 1) }, new[] { Reactive });
            ChemicalDamage.SetUnlockedRecipes(new[] { Neutralised });
            MineralAffinity.SetUnlockedRecipes(new[] { ReactiveGear });

            Rockfall = MakeHazard("rockfall", StatType.Durability, 35);
            AcidSeep = MakeHazard("acid_seep", StatType.ChemicalResistance, 55);
            CorrodedDepths = MakeHazard("corroded_depths", StatType.ChemicalResistance, 60);

            Corrosive = MakeCause("corrosive_pools", new[] { Pitting, StrapDecay }, new[] { Residue }, ChemicalDamage,
                AcidSeep, CorrodedDepths, PaleClue, Reactive, Sample);
            ChemicalDamage.SetDiagnosesCause(Corrosive);

            Mara = MakePatron("mara", new[] { Corrosive }, new[] { new DialogueLine(StrapDecay, "The straps rotted overnight.") });

            Haggler = MakeBoon("haggler", BoonEffectType.SupplierDiscountPercent, 20);
            DeepPockets = MakeBoon("deep_pockets", BoonEffectType.GoldNow, 30);
            Veteran = MakeUnlock("veteran_shopkeeper", UnlockEffectType.StartingGold, 20);

            Run = MakeRun("test_run");
            Run.SetNumbers(patronCount: 1, boonChoicesPerPick: 2);

            RunHazards.Add(Rockfall);
            RunNoise.Add(Scuffed);
            RunBoons.AddRange(new[] { Haggler, DeepPockets });
            RunPatrons.Add(Mara);
            RunInventory.AddRange(new[] { Amt(Iron, 1), Amt(Leather, 1) });
            RunInsights.AddRange(new[] { ChemicalDamage, MineralAffinity });
            RunRecipes.AddRange(new[] { Reinforced, Neutralised, ReactiveGear });
            RunSupplier.AddRange(new[] { Leather, Extract });
            RunUnlocks.Add(Veteran);
            ApplyRosters();
        }

        /// <summary>Writes the Run* lists into the run definition.</summary>
        protected void ApplyRosters()
        {
            Run.SetRosters(RunHazards, RunNoise, RunBoons, RunPatrons, RunInventory, RunInsights, RunRecipes,
                RunSupplier, Iron, RunUnlocks);
        }

        protected ValidationReport Validate()
        {
            return ContentValidator.Validate(Created.OfType<DefinitionBase>().ToList());
        }
    }
}
