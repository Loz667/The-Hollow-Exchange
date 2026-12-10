using System;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Builds the build prompt's seed content. Every definition comes from a provider (an Id and a type in, an
    /// instance out), so tests get plain in-memory instances and the menu item gets saved assets that keep their
    /// GUIDs when the content is generated again. All definitions are provided first, then filled in, so every
    /// reference points at a provided instance.
    /// Evidence sources (decided for Phase 12): per cause one core clue is spoken (Strap Decay, Vibration Hum) and
    /// one is found on the gear; optional Blue clues, noise and report clues are found by inspection.
    /// </summary>
    public static class SeedContentFactory
    {
        /// <summary>Returns an instance of the given type for the given Id.</summary>
        public delegate DefinitionBase Provider(Type type, string id);

        /// <summary>Builds the seed content as plain in-memory instances (for tests).</summary>
        public static SeedContent BuildInMemory()
        {
            return Build((type, id) => (DefinitionBase)ScriptableObject.CreateInstance(type));
        }

        public static SeedContent Build(Provider provide)
        {
            if (provide == null) throw new ArgumentNullException(nameof(provide));
            var c = new SeedContent();
            T Get<T>(string id) where T : DefinitionBase
            {
                var definition = (T)provide(typeof(T), id);
                c.All.Add(definition);
                return definition;
            }

            ProvideAll(c, Get<TagDefinition>, Get<IngredientDefinition>, Get<EvidenceDefinition>, Get<InsightDefinition>,
                Get<RecipeDefinition>, Get<HazardDefinition>, Get<CauseDefinition>, Get<PatronTemplate>,
                Get<BoonDefinition>, Get<UnlockDefinition>, Get<RunDefinition>);
            Fill(c);
            return c;
        }

        static void ProvideAll(SeedContent c, Func<string, TagDefinition> tag, Func<string, IngredientDefinition> ingredient,
            Func<string, EvidenceDefinition> evidence, Func<string, InsightDefinition> insight,
            Func<string, RecipeDefinition> recipe, Func<string, HazardDefinition> hazard, Func<string, CauseDefinition> cause,
            Func<string, PatronTemplate> patron, Func<string, BoonDefinition> boon, Func<string, UnlockDefinition> unlock,
            Func<string, RunDefinition> run)
        {
            c.Chemical = tag("chemical"); c.Resonance = tag("resonance"); c.Blue = tag("blue"); c.Reactive = tag("reactive");

            c.Iron = ingredient("iron"); c.Leather = ingredient("leather");
            c.NeutralisingExtract = ingredient("neutralising_extract"); c.BlueMineral = ingredient("blue_mineral");

            c.CorrosionPitting = evidence("corrosion_pitting"); c.StrapDecay = evidence("strap_decay");
            c.BlueResidue = evidence("blue_residue"); c.HairlineCracks = evidence("hairline_cracks");
            c.VibrationHum = evidence("vibration_hum"); c.BlueMineralDust = evidence("blue_mineral_dust");
            c.ScuffedLeather = evidence("scuffed_leather"); c.MudStains = evidence("mud_stains");
            c.PalePoolsBelow = evidence("pale_pools_below"); c.BlueMineralSample = evidence("blue_mineral_sample");
            c.HummingOreVein = evidence("humming_ore_vein"); c.ResonantCrystal = evidence("resonant_crystal");

            c.ChemicalDamage = insight("chemical_damage"); c.ResonantInstability = insight("resonant_instability");
            c.MineralAffinity = insight("mineral_affinity");

            c.ReinforcedGear = recipe("reinforced_gear"); c.NeutralisedGear = recipe("neutralised_gear");
            c.StabilisedGear = recipe("stabilised_gear"); c.ReactiveGear = recipe("reactive_gear");

            c.Rockfall = hazard("rockfall"); c.CollapsingLedge = hazard("collapsing_ledge");
            c.AcidSeep = hazard("acid_seep"); c.CorrodedDepths = hazard("corroded_depths");
            c.ShakingGallery = hazard("shaking_gallery"); c.SingingVault = hazard("singing_vault");

            c.CorrosivePools = cause("corrosive_pools"); c.ResonantCavern = cause("resonant_cavern");

            c.Mara = patron("mara"); c.Borin = patron("borin");

            c.Haggler = boon("haggler"); c.DeepPockets = boon("deep_pockets"); c.SpareIron = boon("spare_iron");
            c.SharpEyes = boon("sharp_eyes"); c.HardyPatrons = boon("hardy_patrons");

            c.VeteranShopkeeper = unlock("veteran_shopkeeper"); c.SharpEyesTraining = unlock("sharp_eyes_training");
            c.HardyPatronsCharm = unlock("hardy_patrons_charm");

            c.Run = run("seed_run");
        }

        static void Fill(SeedContent c)
        {
            FillTagsAndIngredients(c);
            FillEvidence(c);
            FillInsightsAndRecipes(c);
            FillHazardsAndCauses(c);
            FillPatrons(c);
            FillBoonsAndUnlocks(c);
            FillRun(c);
        }

        static void FillTagsAndIngredients(SeedContent c)
        {
            c.Chemical.Setup("chemical", "Chemical", "Signs of chemical attack.");
            c.Resonance.Setup("resonance", "Resonance", "Signs of vibration and shaking.");
            c.Blue.Setup("blue", "Blue", "A blue mineral trace.");
            c.Reactive.Setup("reactive", "Reactive", "Gear that reacts with the Hollow's minerals.");
            c.Chemical.SetColor(new Color(0.55f, 0.8f, 0.25f));
            c.Resonance.SetColor(new Color(0.75f, 0.45f, 0.9f));
            c.Blue.SetColor(new Color(0.25f, 0.5f, 0.95f));
            c.Reactive.SetColor(new Color(1f, 0.55f, 0.15f));

            c.Iron.Setup("iron", "Iron", 10, Stats(40, 0, 0));
            c.Leather.Setup("leather", "Leather", 5, Stats(20, 10, 0));
            c.NeutralisingExtract.Setup("neutralising_extract", "Neutralising Extract", 15, Stats(10, 70, 0));
            c.BlueMineral.Setup("blue_mineral", "Blue Mineral", 25, Stats(20, 30, 50));
        }

        static void FillEvidence(SeedContent c)
        {
            const EvidenceSource Talk = EvidenceSource.Dialogue;
            const EvidenceSource Look = EvidenceSource.Inspection;

            c.CorrosionPitting.Setup("corrosion_pitting", "Corrosion Pitting", "Small pits eaten into the metal.", Tags(c.Chemical), Look);
            c.StrapDecay.Setup("strap_decay", "Strap Decay", "The straps rot through within days.", Tags(c.Chemical), Talk);
            c.BlueResidue.Setup("blue_residue", "Blue Residue", "A faint blue film in the pits.", Tags(c.Chemical, c.Blue), Look, optional: true);

            c.HairlineCracks.Setup("hairline_cracks", "Hairline Cracks", "Fine cracks running along the grain.", Tags(c.Resonance), Look);
            c.VibrationHum.Setup("vibration_hum", "Vibration Hum", "The gear hums after a day below.", Tags(c.Resonance), Talk);
            c.BlueMineralDust.Setup("blue_mineral_dust", "Blue Mineral Dust", "Blue dust packed into the cracks.", Tags(c.Resonance, c.Blue), Look, optional: true);

            c.ScuffedLeather.Setup("scuffed_leather", "Scuffed Leather", "Ordinary wear on the grips.", Tags(), Look, noise: true);
            c.MudStains.Setup("mud_stains", "Mud Stains", "Dried mud from the approach tunnels.", Tags(), Look, noise: true);

            c.PalePoolsBelow.Setup("pale_pools_below", "Pale Pools Below", "The raven saw pale pools that ate at the gear.", Tags(c.Chemical), Look);
            c.BlueMineralSample.Setup("blue_mineral_sample", "Blue Mineral Sample", "A blue shard brought back from the pools.", Tags(c.Blue), Look);
            c.HummingOreVein.Setup("humming_ore_vein", "Humming Ore Vein", "The raven heard an ore vein humming in the walls.", Tags(c.Resonance), Look);
            c.ResonantCrystal.Setup("resonant_crystal", "Resonant Crystal", "A blue crystal that rings when touched.", Tags(c.Blue), Look);
        }

        static void FillInsightsAndRecipes(SeedContent c)
        {
            c.ChemicalDamage.Setup("chemical_damage", "Chemical Damage", "Something below eats metal and leather.",
                new[] { new InsightRule(c.Chemical, 2) }, c.CorrosivePools);
            c.ResonantInstability.Setup("resonant_instability", "Resonant Instability", "Something below shakes gear apart.",
                new[] { new InsightRule(c.Resonance, 2) }, c.ResonantCavern);
            c.MineralAffinity.Setup("mineral_affinity", "Mineral Affinity", "The blue mineral reacts with the Hollow's dangers.",
                new[] { new InsightRule(c.Blue, 1), new InsightRule(new[] { c.Chemical, c.Resonance }, 1) });

            c.ReinforcedGear.Setup("reinforced_gear", "Reinforced Gear", Ingredients(c.Iron, c.Leather), Tags());
            c.NeutralisedGear.Setup("neutralised_gear", "Neutralised Gear", Ingredients(c.Iron, c.NeutralisingExtract), Tags(), c.ChemicalDamage);
            c.StabilisedGear.Setup("stabilised_gear", "Stabilised Gear", Ingredients(c.Iron, c.BlueMineral), Tags(), c.ResonantInstability);
            c.ReactiveGear.Setup("reactive_gear", "Reactive Gear", Ingredients(c.Iron, c.BlueMineral, c.NeutralisingExtract),
                Tags(c.Reactive), c.MineralAffinity);

            c.ChemicalDamage.SetUnlockedRecipes(new[] { c.NeutralisedGear });
            c.ResonantInstability.SetUnlockedRecipes(new[] { c.StabilisedGear });
            c.MineralAffinity.SetUnlockedRecipes(new[] { c.ReactiveGear });
        }

        static void FillHazardsAndCauses(SeedContent c)
        {
            c.Rockfall.Setup("rockfall", "Rockfall", StatType.Durability, 35, "Loose rock comes down on the patron.");
            c.CollapsingLedge.Setup("collapsing_ledge", "Collapsing Ledge", StatType.Durability, 40, "The path gives way underfoot.");
            c.AcidSeep.Setup("acid_seep", "Acid Seep", StatType.ChemicalResistance, 55, "Acid drips from the ceiling.");
            c.CorrodedDepths.Setup("corroded_depths", "Corroded Depths", StatType.ChemicalResistance, 60, "Pale pools fill the lowest chamber.");
            c.ShakingGallery.Setup("shaking_gallery", "Shaking Gallery", StatType.Stability, 45, "The gallery shakes with every step.");
            c.SingingVault.Setup("singing_vault", "Singing Vault", StatType.Stability, 50, "The vault rings loud enough to crack stone.");

            c.CorrosivePools.Setup("corrosive_pools", "Corrosive Pools", new[] { c.CorrosionPitting, c.StrapDecay },
                new[] { c.BlueResidue }, c.ChemicalDamage, c.AcidSeep, c.CorrodedDepths, c.PalePoolsBelow,
                c.Reactive, c.BlueMineralSample);
            c.ResonantCavern.Setup("resonant_cavern", "Resonant Cavern", new[] { c.HairlineCracks, c.VibrationHum },
                new[] { c.BlueMineralDust }, c.ResonantInstability, c.ShakingGallery, c.SingingVault, c.HummingOreVein,
                c.Reactive, c.ResonantCrystal);
        }

        static void FillPatrons(SeedContent c)
        {
            var causes = new[] { c.CorrosivePools, c.ResonantCavern };
            c.Mara.Setup("mara", "Mara", "Ranger", "Shield", "My shield keeps failing me down there, and I cannot say why.",
                causes, 60, 3, new[]
                {
                    new DialogueLine(c.StrapDecay, "The straps rot through within days. I have replaced them twice."),
                    new DialogueLine(c.VibrationHum, "After a day below, the whole shield hums in my hand.")
                });
            c.Borin.Setup("borin", "Borin", "Miner", "Pick", "This pick was the best in the guild. Now it barely lasts a shift.",
                new[] { c.ResonantCavern, c.CorrosivePools }, 55, 3, new[]
                {
                    new DialogueLine(c.StrapDecay, "The leather grip goes soft and falls apart."),
                    new DialogueLine(c.VibrationHum, "It keeps humming long after I stop swinging.")
                });
        }

        static void FillBoonsAndUnlocks(SeedContent c)
        {
            c.Haggler.Setup("haggler", "Haggler", "The supplier's prices are 20% lower.", BoonEffectType.SupplierDiscountPercent, 20);
            c.DeepPockets.Setup("deep_pockets", "Deep Pockets", "Gain 30 gold now.", BoonEffectType.GoldNow, 30);
            c.SpareIron.Setup("spare_iron", "Spare Iron", "Gain 2 Iron.", BoonEffectType.GrantIngredient, 2, c.Iron);
            c.SharpEyes.Setup("sharp_eyes", "Sharp Eyes", "+5 knowledge bonus in diagnosed rooms.", BoonEffectType.KnowledgeBonus, 5);
            c.HardyPatrons.Setup("hardy_patrons", "Hardy Patrons", "Patrons start with +1 Resolve.", BoonEffectType.PatronResolve, 1);

            c.VeteranShopkeeper.Setup("veteran_shopkeeper", "Veteran Shopkeeper", "Start each run with 20 more gold.",
                5, UnlockEffectType.StartingGold, 20);
            c.SharpEyesTraining.Setup("sharp_eyes_training", "Sharp Eyes Training", "Sharp Eyes can be offered as a boon.",
                6, UnlockEffectType.AddBoonToPool, 0, c.SharpEyes);
            c.HardyPatronsCharm.Setup("hardy_patrons_charm", "Hardy Patrons Charm", "Hardy Patrons can be offered as a boon.",
                8, UnlockEffectType.AddBoonToPool, 0, c.HardyPatrons);
        }

        static void FillRun(SeedContent c)
        {
            c.Run.SetIdentity("seed_run", "The Hollow Exchange (seed run)");
            c.Run.SetNumbers(startingGold: 80, patronCount: 3, maxPatronDeaths: 2, rentPerNight: 8,
                depthThresholdIncrease: 8, knowledgeBonus: 10, roomVariance: 4, survivedRewardFraction: 0.5f,
                triumphBonusReward: 20, boonChoicesPerPick: 3, renownPerPatronSurvived: 2, renownPerTriumph: 1,
                renownPerDiscovery: 3, renownVictoryBonus: 5);
            c.Run.SetRosters(
                hazards: new[] { c.Rockfall, c.CollapsingLedge },
                noise: new[] { c.ScuffedLeather, c.MudStains },
                boons: new[] { c.Haggler, c.DeepPockets, c.SpareIron },
                patrons: new[] { c.Mara, c.Borin },
                inventory: new[] { new IngredientAmount(c.Iron, 1), new IngredientAmount(c.Leather, 1) },
                insightRoster: new[] { c.ChemicalDamage, c.ResonantInstability, c.MineralAffinity },
                recipeRoster: new[] { c.ReinforcedGear, c.NeutralisedGear, c.StabilisedGear, c.ReactiveGear },
                supplier: new[] { c.Leather, c.NeutralisingExtract, c.BlueMineral },
                baseIngredientToStock: c.Iron,
                unlockRoster: new[] { c.VeteranShopkeeper, c.SharpEyesTraining, c.HardyPatronsCharm });
        }

        static StatValue[] Stats(int durability, int chemical, int stability)
        {
            return new[]
            {
                new StatValue(StatType.Durability, durability),
                new StatValue(StatType.ChemicalResistance, chemical),
                new StatValue(StatType.Stability, stability)
            };
        }

        static TagDefinition[] Tags(params TagDefinition[] tags) => tags;

        static IngredientAmount[] Ingredients(params IngredientDefinition[] ingredients)
        {
            var result = new IngredientAmount[ingredients.Length];
            for (int i = 0; i < ingredients.Length; i++) result[i] = new IngredientAmount(ingredients[i], 1);
            return result;
        }
    }
}
