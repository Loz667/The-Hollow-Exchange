using System;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Builds the seed content. Every definition comes from a provider (an Id and a type in, an instance out), so
    /// tests get plain in-memory instances and the menu item gets saved assets that keep their GUIDs when the content
    /// is generated again. All definitions are provided first, then filled in, so every reference points at a
    /// provided instance.
    ///
    /// Six causes, each with one spoken core clue, one core clue found on the gear, one optional clue on the gear and
    /// a report clue; its own insight (two clues showing its sign), recipe and two hazard rooms. Seven patrons, each
    /// with three possible causes (Brannoc only through an unlock). Noise and report clues are found by inspection.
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
            c.Heat = tag("heat"); c.Frost = tag("frost"); c.Gnawed = tag("gnawed"); c.Spore = tag("spore");

            c.Iron = ingredient("iron"); c.Leather = ingredient("leather");
            c.NeutralisingExtract = ingredient("neutralising_extract"); c.BlueMineral = ingredient("blue_mineral");
            c.Emberglass = ingredient("emberglass"); c.WolfFur = ingredient("wolf_fur");
            c.Ironwood = ingredient("ironwood"); c.SporeResin = ingredient("spore_resin");

            c.CorrosionPitting = evidence("corrosion_pitting"); c.StrapDecay = evidence("strap_decay");
            c.BlueResidue = evidence("blue_residue"); c.HairlineCracks = evidence("hairline_cracks");
            c.VibrationHum = evidence("vibration_hum"); c.BlueMineralDust = evidence("blue_mineral_dust");
            c.ScorchedRivets = evidence("scorched_rivets"); c.SteamBurns = evidence("steam_burns");
            c.SulphurSmell = evidence("sulphur_smell"); c.FrostSplitSeams = evidence("frost_split_seams");
            c.NumbFingers = evidence("numb_fingers"); c.RimeOnBuckles = evidence("rime_on_buckles");
            c.ToothMarks = evidence("tooth_marks"); c.ScratchingInTheDark = evidence("scratching_in_the_dark");
            c.DroppingsInTheLining = evidence("droppings_in_the_lining"); c.MouldBloom = evidence("mould_bloom");
            c.WetCough = evidence("wet_cough"); c.GreenDust = evidence("green_dust");
            c.ScuffedLeather = evidence("scuffed_leather"); c.MudStains = evidence("mud_stains");
            c.BentBuckle = evidence("bent_buckle"); c.OldRepairPatch = evidence("old_repair_patch");
            c.FadedMakersMark = evidence("faded_makers_mark");
            c.PalePoolsBelow = evidence("pale_pools_below"); c.BlueMineralSample = evidence("blue_mineral_sample");
            c.HummingOreVein = evidence("humming_ore_vein"); c.ResonantCrystal = evidence("resonant_crystal");
            c.HissingVentsBelow = evidence("hissing_vents_below"); c.FrozenWaterfall = evidence("frozen_waterfall");
            c.GnawedBones = evidence("gnawed_bones"); c.GlowingFungus = evidence("glowing_fungus");

            c.ChemicalDamage = insight("chemical_damage"); c.ResonantInstability = insight("resonant_instability");
            c.HeatDamage = insight("heat_damage"); c.ColdDamage = insight("cold_damage");
            c.Vermin = insight("vermin"); c.SporeRot = insight("spore_rot");
            c.MineralAffinity = insight("mineral_affinity");

            c.ReinforcedGear = recipe("reinforced_gear"); c.NeutralisedGear = recipe("neutralised_gear");
            c.StabilisedGear = recipe("stabilised_gear"); c.ReactiveGear = recipe("reactive_gear");
            c.TemperedGear = recipe("tempered_gear"); c.FurLinedGear = recipe("fur_lined_gear");
            c.BandedGear = recipe("banded_gear"); c.SealedGear = recipe("sealed_gear");
            c.ExtractRecipe = recipe("make_neutralising_extract"); c.ResinRecipe = recipe("make_spore_resin");

            c.Rockfall = hazard("rockfall"); c.CollapsingLedge = hazard("collapsing_ledge");
            c.CrumblingStair = hazard("crumbling_stair"); c.TangledRoots = hazard("tangled_roots");
            c.FallenPillars = hazard("fallen_pillars");
            c.AcidSeep = hazard("acid_seep"); c.CorrodedDepths = hazard("corroded_depths");
            c.ShakingGallery = hazard("shaking_gallery"); c.SingingVault = hazard("singing_vault");
            c.SteamVents = hazard("steam_vents"); c.MagmaSeam = hazard("magma_seam");
            c.FrozenFalls = hazard("frozen_falls"); c.GlacierThroat = hazard("glacier_throat");
            c.RatWarren = hazard("rat_warren"); c.SwarmNest = hazard("swarm_nest");
            c.FungalGrotto = hazard("fungal_grotto"); c.SporeCathedral = hazard("spore_cathedral");

            c.CorrosivePools = cause("corrosive_pools"); c.ResonantCavern = cause("resonant_cavern");
            c.ScaldingVents = cause("scalding_vents"); c.FrostboundHalls = cause("frostbound_halls");
            c.GnawingSwarm = cause("gnawing_swarm"); c.SporeBloom = cause("spore_bloom");

            c.Mara = patron("mara"); c.Borin = patron("borin"); c.Sefa = patron("sefa"); c.Tamsin = patron("tamsin");
            c.Wick = patron("wick"); c.Ivo = patron("ivo"); c.Brannoc = patron("brannoc");

            c.Haggler = boon("haggler"); c.DeepPockets = boon("deep_pockets"); c.SpareIron = boon("spare_iron");
            c.SharpEyes = boon("sharp_eyes"); c.HardyPatrons = boon("hardy_patrons");
            c.EmberCache = boon("ember_cache"); c.FurBundle = boon("fur_bundle"); c.PatronsTip = boon("patrons_tip");
            c.Windfall = boon("windfall");

            c.VeteranShopkeeper = unlock("veteran_shopkeeper"); c.SharpEyesTraining = unlock("sharp_eyes_training");
            c.HardyPatronsCharm = unlock("hardy_patrons_charm"); c.GuardsContract = unlock("guards_contract");
            c.WindfallFavour = unlock("windfall_favour");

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
            c.Heat.Setup("heat", "Heat", "Signs of scalding heat.");
            c.Frost.Setup("frost", "Frost", "Signs of bitter cold.");
            c.Gnawed.Setup("gnawed", "Gnawing", "Signs of something chewing.");
            c.Spore.Setup("spore", "Spores", "Signs of mould and spores.");
            c.Chemical.SetColor(new Color(0.55f, 0.8f, 0.25f));
            c.Resonance.SetColor(new Color(0.75f, 0.45f, 0.9f));
            c.Blue.SetColor(new Color(0.25f, 0.5f, 0.95f));
            c.Reactive.SetColor(new Color(1f, 0.55f, 0.15f));
            c.Heat.SetColor(new Color(0.95f, 0.3f, 0.15f));
            c.Frost.SetColor(new Color(0.7f, 0.9f, 1f));
            c.Gnawed.SetColor(new Color(0.55f, 0.4f, 0.25f));
            c.Spore.SetColor(new Color(0.4f, 0.65f, 0.35f));

            c.Iron.Setup("iron", "Iron", 10, Stats(40, 0, 0));
            c.Leather.Setup("leather", "Leather", 5, Stats(20, 10, 0));
            c.NeutralisingExtract.Setup("neutralising_extract", "Neutralising Extract", 15, Stats(10, 70, 0));
            c.BlueMineral.Setup("blue_mineral", "Blue Mineral", 25, Stats(20, 30, 50));
            c.Emberglass.Setup("emberglass", "Emberglass", 18, Stats(10, 0, 0, heat: 70));
            c.WolfFur.Setup("wolf_fur", "Wolf Fur", 14, Stats(10, 0, 0, cold: 70));
            c.Ironwood.Setup("ironwood", "Ironwood", 12, Stats(45, 0, 0));
            c.SporeResin.Setup("spore_resin", "Spore Resin", 16, Stats(15, 55, 0));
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

            c.ScorchedRivets.Setup("scorched_rivets", "Scorched Rivets", "The rivets are blackened and the metal round them has gone soft.", Tags(c.Heat), Look);
            c.SteamBurns.Setup("steam_burns", "Steam Burns", "Blisters from scalding steam.", Tags(c.Heat), Talk);
            c.SulphurSmell.Setup("sulphur_smell", "Sulphur Smell", "The lining still reeks of rotten eggs.", Tags(c.Heat), Look, optional: true);

            c.FrostSplitSeams.Setup("frost_split_seams", "Frost-split Seams", "The seams have cracked open like ice on a pond.", Tags(c.Frost), Look);
            c.NumbFingers.Setup("numb_fingers", "Numb Fingers", "Hands too cold to grip.", Tags(c.Frost), Talk);
            c.RimeOnBuckles.Setup("rime_on_buckles", "Rime on the Buckles", "White frost that will not melt, even by the fire.", Tags(c.Frost), Look, optional: true);

            c.ToothMarks.Setup("tooth_marks", "Tooth Marks", "Rows of tiny bite marks along every edge.", Tags(c.Gnawed), Look);
            c.ScratchingInTheDark.Setup("scratching_in_the_dark", "Scratching in the Dark", "Something scratches at the gear at night.", Tags(c.Gnawed), Talk);
            c.DroppingsInTheLining.Setup("droppings_in_the_lining", "Droppings in the Lining", "Small dark droppings packed into the padding.", Tags(c.Gnawed), Look, optional: true);

            c.MouldBloom.Setup("mould_bloom", "Mould Bloom", "Grey-green mould spreading under the straps.", Tags(c.Spore), Look);
            c.WetCough.Setup("wet_cough", "Wet Cough", "A cough that started below.", Tags(c.Spore), Talk);
            c.GreenDust.Setup("green_dust", "Green Dust", "A fine green powder that puffs out when tapped.", Tags(c.Spore), Look, optional: true);

            c.ScuffedLeather.Setup("scuffed_leather", "Scuffed Leather", "Ordinary wear on the grips.", Tags(), Look, noise: true);
            c.MudStains.Setup("mud_stains", "Mud Stains", "Dried mud from the approach tunnels.", Tags(), Look, noise: true);
            c.BentBuckle.Setup("bent_buckle", "Bent Buckle", "A buckle bent by a careless fall.", Tags(), Look, noise: true);
            c.OldRepairPatch.Setup("old_repair_patch", "Old Repair Patch", "A neat patch from a repair years ago.", Tags(), Look, noise: true);
            c.FadedMakersMark.Setup("faded_makers_mark", "Faded Maker's Mark", "A maker's mark, worn almost smooth.", Tags(), Look, noise: true);

            c.PalePoolsBelow.Setup("pale_pools_below", "Pale Pools Below", "The raven saw pale pools that ate at the gear.", Tags(c.Chemical), Look);
            c.BlueMineralSample.Setup("blue_mineral_sample", "Blue Mineral Sample", "A blue shard brought back from the pools.", Tags(c.Blue), Look);
            c.HummingOreVein.Setup("humming_ore_vein", "Humming Ore Vein", "The raven heard an ore vein humming in the walls.", Tags(c.Resonance), Look);
            c.ResonantCrystal.Setup("resonant_crystal", "Resonant Crystal", "A blue crystal that rings when touched.", Tags(c.Blue), Look);
            c.HissingVentsBelow.Setup("hissing_vents_below", "Hissing Vents Below", "The raven saw vents spitting steam across the path.", Tags(c.Heat), Look);
            c.FrozenWaterfall.Setup("frozen_waterfall", "Frozen Waterfall", "The raven saw a waterfall frozen in mid-fall.", Tags(c.Frost), Look);
            c.GnawedBones.Setup("gnawed_bones", "Gnawed Bones", "The raven saw bones picked clean in a side tunnel.", Tags(c.Gnawed), Look);
            c.GlowingFungus.Setup("glowing_fungus", "Glowing Fungus", "The raven saw fungus glowing on every wall.", Tags(c.Spore), Look);

            // How each inspected clue looks on the gear in the 3D inspection view.
            c.CorrosionPitting.SetMark(ClueMark.Pits); c.BlueResidue.SetMark(ClueMark.Stain);
            c.HairlineCracks.SetMark(ClueMark.Cracks); c.BlueMineralDust.SetMark(ClueMark.Dust);
            c.ScorchedRivets.SetMark(ClueMark.Scorch); c.SulphurSmell.SetMark(ClueMark.Stain);
            c.FrostSplitSeams.SetMark(ClueMark.Cracks); c.RimeOnBuckles.SetMark(ClueMark.Frost);
            c.ToothMarks.SetMark(ClueMark.Bites); c.DroppingsInTheLining.SetMark(ClueMark.Droppings);
            c.MouldBloom.SetMark(ClueMark.Mould); c.GreenDust.SetMark(ClueMark.Dust);
            c.ScuffedLeather.SetMark(ClueMark.Scuff); c.MudStains.SetMark(ClueMark.Stain);
            c.BentBuckle.SetMark(ClueMark.Dent); c.OldRepairPatch.SetMark(ClueMark.Patch);
            c.FadedMakersMark.SetMark(ClueMark.Stamp);
        }

        static void FillInsightsAndRecipes(SeedContent c)
        {
            c.ChemicalDamage.Setup("chemical_damage", "Chemical Damage", "Something below eats metal and leather.",
                new[] { new InsightRule(c.Chemical, 2) }, c.CorrosivePools);
            c.ResonantInstability.Setup("resonant_instability", "Resonant Instability", "Something below shakes gear apart.",
                new[] { new InsightRule(c.Resonance, 2) }, c.ResonantCavern);
            c.HeatDamage.Setup("heat_damage", "Heat Damage", "Scalding steam below softens metal and burns the hands.",
                new[] { new InsightRule(c.Heat, 2) }, c.ScaldingVents);
            c.ColdDamage.Setup("cold_damage", "Cold Damage", "A deep cold below splits seams and numbs the grip.",
                new[] { new InsightRule(c.Frost, 2) }, c.FrostboundHalls);
            c.Vermin.Setup("vermin", "Vermin", "Something below chews through anything soft.",
                new[] { new InsightRule(c.Gnawed, 2) }, c.GnawingSwarm);
            c.SporeRot.Setup("spore_rot", "Spore Rot", "Spores below rot gear from the inside and sicken the lungs.",
                new[] { new InsightRule(c.Spore, 2) }, c.SporeBloom);
            c.MineralAffinity.Setup("mineral_affinity", "Mineral Affinity", "The blue mineral reacts with the Hollow's dangers.",
                new[] { new InsightRule(c.Blue, 1), new InsightRule(new[] { c.Chemical, c.Resonance }, 1) });

            c.ReinforcedGear.Setup("reinforced_gear", "Reinforced Gear", Ingredients(c.Iron, c.Leather), Tags());
            c.NeutralisedGear.Setup("neutralised_gear", "Neutralised Gear", Ingredients(c.Iron, c.NeutralisingExtract), Tags(), c.ChemicalDamage);
            c.StabilisedGear.Setup("stabilised_gear", "Stabilised Gear", Ingredients(c.Iron, c.BlueMineral), Tags(), c.ResonantInstability);
            c.ReactiveGear.Setup("reactive_gear", "Reactive Gear", Ingredients(c.Iron, c.BlueMineral, c.NeutralisingExtract),
                Tags(c.Reactive), c.MineralAffinity);
            c.TemperedGear.Setup("tempered_gear", "Tempered Gear", Ingredients(c.Iron, c.Emberglass), Tags(c.Heat), c.HeatDamage);
            c.FurLinedGear.Setup("fur_lined_gear", "Fur-lined Gear", Ingredients(c.Iron, c.WolfFur), Tags(c.Frost), c.ColdDamage);
            c.BandedGear.Setup("banded_gear", "Banded Gear", Ingredients(c.Iron, c.Ironwood), Tags(), c.Vermin);
            c.SealedGear.Setup("sealed_gear", "Sealed Gear", Ingredients(c.Iron, c.SporeResin), Tags(c.Spore), c.SporeRot);

            // Refined ingredients are made at the bench, never sold: the diagnosis that unlocks the gear teaches them.
            c.ExtractRecipe.Setup("make_neutralising_extract", "Neutralising Extract", Ingredients(c.Ironwood, c.Leather), Tags(),
                c.ChemicalDamage, makes: c.NeutralisingExtract);
            c.ResinRecipe.Setup("make_spore_resin", "Spore Resin", Ingredients(c.Ironwood, c.Emberglass), Tags(),
                c.SporeRot, makes: c.SporeResin);

            c.ChemicalDamage.SetUnlockedRecipes(new[] { c.NeutralisedGear, c.ExtractRecipe });
            c.ResonantInstability.SetUnlockedRecipes(new[] { c.StabilisedGear });
            c.HeatDamage.SetUnlockedRecipes(new[] { c.TemperedGear });
            c.ColdDamage.SetUnlockedRecipes(new[] { c.FurLinedGear });
            c.Vermin.SetUnlockedRecipes(new[] { c.BandedGear });
            c.SporeRot.SetUnlockedRecipes(new[] { c.SealedGear, c.ResinRecipe });
            c.MineralAffinity.SetUnlockedRecipes(new[] { c.ReactiveGear });
        }

        static void FillHazardsAndCauses(SeedContent c)
        {
            c.Rockfall.Setup("rockfall", "Rockfall", StatType.Durability, 35, "Loose rock comes down on the patron.");
            c.CollapsingLedge.Setup("collapsing_ledge", "Collapsing Ledge", StatType.Durability, 40, "The path gives way underfoot.");
            c.CrumblingStair.Setup("crumbling_stair", "Crumbling Stair", StatType.Durability, 38, "Old steps break away one by one.");
            c.TangledRoots.Setup("tangled_roots", "Tangled Roots", StatType.Durability, 30, "Roots as thick as arms snag every strap.");
            c.FallenPillars.Setup("fallen_pillars", "Fallen Pillars", StatType.Durability, 36, "The way on is a crawl under fallen stone.");

            c.AcidSeep.Setup("acid_seep", "Acid Seep", StatType.ChemicalResistance, 55, "Acid drips from the ceiling.");
            c.CorrodedDepths.Setup("corroded_depths", "Corroded Depths", StatType.ChemicalResistance, 60, "Pale pools fill the lowest chamber.");
            c.ShakingGallery.Setup("shaking_gallery", "Shaking Gallery", StatType.Stability, 45, "The gallery shakes with every step.");
            c.SingingVault.Setup("singing_vault", "Singing Vault", StatType.Stability, 50, "The vault rings loud enough to crack stone.");
            c.SteamVents.Setup("steam_vents", "Steam Vents", StatType.HeatResistance, 55, "Jets of steam cross the passage without warning.");
            c.MagmaSeam.Setup("magma_seam", "Magma Seam", StatType.HeatResistance, 60, "A seam of molten rock glows beneath a thin crust.");
            c.FrozenFalls.Setup("frozen_falls", "Frozen Falls", StatType.ColdResistance, 55, "A climb up a waterfall of ice.");
            c.GlacierThroat.Setup("glacier_throat", "Glacier Throat", StatType.ColdResistance, 60, "A tunnel of blue ice where breath freezes.");
            c.RatWarren.Setup("rat_warren", "Rat Warren", StatType.Durability, 65, "Thousands of rats pour out of the walls.");
            c.SwarmNest.Setup("swarm_nest", "Swarm Nest", StatType.Durability, 70, "The nest itself, alive with teeth.");
            c.FungalGrotto.Setup("fungal_grotto", "Fungal Grotto", StatType.ChemicalResistance, 45, "Spores hang in the air like fog.");
            c.SporeCathedral.Setup("spore_cathedral", "Spore Cathedral", StatType.ChemicalResistance, 50, "A vast chamber of rotting, breathing fungus.");

            c.CorrosivePools.Setup("corrosive_pools", "Corrosive Pools", new[] { c.CorrosionPitting, c.StrapDecay },
                new[] { c.BlueResidue }, c.ChemicalDamage, c.AcidSeep, c.CorrodedDepths, c.PalePoolsBelow,
                c.Reactive, c.BlueMineralSample);
            c.ResonantCavern.Setup("resonant_cavern", "Resonant Cavern", new[] { c.HairlineCracks, c.VibrationHum },
                new[] { c.BlueMineralDust }, c.ResonantInstability, c.ShakingGallery, c.SingingVault, c.HummingOreVein,
                c.Reactive, c.ResonantCrystal);
            c.ScaldingVents.Setup("scalding_vents", "Scalding Vents", new[] { c.ScorchedRivets, c.SteamBurns },
                new[] { c.SulphurSmell }, c.HeatDamage, c.SteamVents, c.MagmaSeam, c.HissingVentsBelow);
            c.FrostboundHalls.Setup("frostbound_halls", "Frostbound Halls", new[] { c.FrostSplitSeams, c.NumbFingers },
                new[] { c.RimeOnBuckles }, c.ColdDamage, c.FrozenFalls, c.GlacierThroat, c.FrozenWaterfall);
            c.GnawingSwarm.Setup("gnawing_swarm", "Gnawing Swarm", new[] { c.ToothMarks, c.ScratchingInTheDark },
                new[] { c.DroppingsInTheLining }, c.Vermin, c.RatWarren, c.SwarmNest, c.GnawedBones);
            c.SporeBloom.Setup("spore_bloom", "Spore Bloom", new[] { c.MouldBloom, c.WetCough },
                new[] { c.GreenDust }, c.SporeRot, c.FungalGrotto, c.SporeCathedral, c.GlowingFungus);
        }

        static void FillPatrons(SeedContent c)
        {
            c.Mara.Setup("mara", "Mara", "Ranger", "Shield", "My shield keeps failing me down there, and I cannot say why.",
                new[] { c.CorrosivePools, c.ResonantCavern, c.FrostboundHalls }, 60, 3, new[]
                {
                    new DialogueLine(c.StrapDecay, "The straps rot through within days. I have replaced them twice."),
                    new DialogueLine(c.VibrationHum, "After a day below, the whole shield hums in my hand."),
                    new DialogueLine(c.NumbFingers, "My fingers go so numb I nearly dropped it on the ledge.")
                });
            c.Borin.Setup("borin", "Borin", "Miner", "Pick", "This pick was the best in the guild. Now it barely lasts a shift.",
                new[] { c.ResonantCavern, c.CorrosivePools, c.GnawingSwarm }, 55, 3, new[]
                {
                    new DialogueLine(c.StrapDecay, "The leather grip goes soft and falls apart."),
                    new DialogueLine(c.VibrationHum, "It keeps humming long after I stop swinging."),
                    new DialogueLine(c.ScratchingInTheDark, "At night I hear scratching where I left it. In the morning the grip is in ribbons.")
                });
            c.Sefa.Setup("sefa", "Sefa", "Cartographer", "Map satchel", "My satchel falls apart and my maps with it. I lose a week of work every trip.",
                new[] { c.SporeBloom, c.ResonantCavern, c.FrostboundHalls }, 50, 3, new[]
                {
                    new DialogueLine(c.WetCough, "I came back with a cough I cannot shift, and the satchel smells of wet earth."),
                    new DialogueLine(c.VibrationHum, "The brass clasps buzz like bees when I open it."),
                    new DialogueLine(c.NumbFingers, "My fingers were too cold to hold a pen, let alone the clasp.")
                });
            c.Tamsin.Setup("tamsin", "Tamsin", "Lamplighter", "Lantern rig", "The lanterns go out and the rig comes apart. Without light down there, I am done.",
                new[] { c.ScaldingVents, c.SporeBloom, c.GnawingSwarm }, 55, 2, new[]
                {
                    new DialogueLine(c.SteamBurns, "Steam came out of the rock and took the skin off my wrists."),
                    new DialogueLine(c.WetCough, "The air down there sits in my chest. I have coughed since."),
                    new DialogueLine(c.ScratchingInTheDark, "Every time the light dims, something scratches at the wicks.")
                });
            c.Wick.Setup("wick", "Wick", "Old delver", "Boots", "Forty years in the Hollow and never lost a pair of boots. Now I lose one a week.",
                new[] { c.ScaldingVents, c.FrostboundHalls, c.CorrosivePools }, 65, 4, new[]
                {
                    new DialogueLine(c.SteamBurns, "The floor hissed and my soles went soft as butter. My feet are still blistered."),
                    new DialogueLine(c.NumbFingers, "Could not feel my toes, and my fingers would not lace the boots."),
                    new DialogueLine(c.StrapDecay, "The laces just rot away. Leather too.")
                });
            c.Ivo.Setup("ivo", "Ivo", "Herbalist", "Gloves", "My gloves fail me when I gather below. I have the scars to prove it.",
                new[] { c.SporeBloom, c.GnawingSwarm, c.CorrosivePools }, 45, 3, new[]
                {
                    new DialogueLine(c.WetCough, "The mushrooms puff when you touch them. I have coughed for days."),
                    new DialogueLine(c.ScratchingInTheDark, "Something follows the smell of the herbs. I hear it scratching at my pack."),
                    new DialogueLine(c.StrapDecay, "The wrist straps go soft and split.")
                });
            c.Brannoc.Setup("brannoc", "Brannoc", "Guard", "Breastplate", "They pay me to guard the lower camp, and my armour will not last the month.",
                new[] { c.ScaldingVents, c.GnawingSwarm, c.ResonantCavern }, 70, 3, new[]
                {
                    new DialogueLine(c.SteamBurns, "Steam got under the plate. I have the burns to show for it."),
                    new DialogueLine(c.ScratchingInTheDark, "On watch at night, I hear them gnawing at the straps while I stand there."),
                    new DialogueLine(c.VibrationHum, "The whole plate hums when the camp shakes.")
                });
        }

        static void FillBoonsAndUnlocks(SeedContent c)
        {
            c.Haggler.Setup("haggler", "Haggler", "The supplier's prices are 20% lower.", BoonEffectType.SupplierDiscountPercent, 20);
            c.DeepPockets.Setup("deep_pockets", "Deep Pockets", "Gain 30 gold now.", BoonEffectType.GoldNow, 30);
            c.SpareIron.Setup("spare_iron", "Spare Iron", "Gain 2 Iron.", BoonEffectType.GrantIngredient, 2, c.Iron);
            c.SharpEyes.Setup("sharp_eyes", "Sharp Eyes", "+5 knowledge bonus in diagnosed rooms.", BoonEffectType.KnowledgeBonus, 5);
            c.HardyPatrons.Setup("hardy_patrons", "Hardy Patrons", "Patrons start with +1 Resolve.", BoonEffectType.PatronResolve, 1);
            c.EmberCache.Setup("ember_cache", "Ember Cache", "Gain 1 Emberglass.", BoonEffectType.GrantIngredient, 1, c.Emberglass);
            c.FurBundle.Setup("fur_bundle", "Fur Bundle", "Gain 1 Wolf Fur.", BoonEffectType.GrantIngredient, 1, c.WolfFur);
            c.PatronsTip.Setup("patrons_tip", "Patron's Tip", "Gain 15 gold now.", BoonEffectType.GoldNow, 15);
            c.Windfall.Setup("windfall", "Windfall", "Gain 50 gold now. Offered once a run.", BoonEffectType.GoldNow, 50, stackable: false);

            c.VeteranShopkeeper.Setup("veteran_shopkeeper", "Veteran Shopkeeper", "Start each run with 20 more gold.",
                5, UnlockEffectType.StartingGold, 20);
            c.SharpEyesTraining.Setup("sharp_eyes_training", "Sharp Eyes Training", "Sharp Eyes can be offered as a boon.",
                6, UnlockEffectType.AddBoonToPool, 0, c.SharpEyes);
            c.HardyPatronsCharm.Setup("hardy_patrons_charm", "Hardy Patrons Charm", "Hardy Patrons can be offered as a boon.",
                8, UnlockEffectType.AddBoonToPool, 0, c.HardyPatrons);
            c.GuardsContract.Setup("guards_contract", "Guard's Contract", "Brannoc the guard can come to the shop.",
                7, UnlockEffectType.AddPatronToPool, 0, null, c.Brannoc);
            c.WindfallFavour.Setup("windfall_favour", "Windfall Favour", "Windfall can be offered as a boon.",
                5, UnlockEffectType.AddBoonToPool, 0, c.Windfall);
        }

        static void FillRun(SeedContent c)
        {
            c.Run.SetIdentity("seed_run", "The Hollow Exchange (seed run)");
            c.Run.SetNumbers(startingGold: 80, patronCount: 5, maxPatronDeaths: 2, rentPerNight: 8,
                depthThresholdIncrease: 4, knowledgeBonus: 10, roomVariance: 4, survivedRewardFraction: 0.5f,
                triumphBonusReward: 20, boonChoicesPerPick: 3, renownPerPatronSurvived: 2, renownPerTriumph: 1,
                renownPerDiscovery: 3, renownVictoryBonus: 5);
            c.Run.SetRosters(
                hazards: new[] { c.Rockfall, c.CollapsingLedge, c.CrumblingStair, c.TangledRoots, c.FallenPillars },
                noise: new[] { c.ScuffedLeather, c.MudStains, c.BentBuckle, c.OldRepairPatch, c.FadedMakersMark },
                boons: new[] { c.Haggler, c.DeepPockets, c.SpareIron, c.EmberCache, c.FurBundle, c.PatronsTip },
                patrons: new[] { c.Mara, c.Borin, c.Sefa, c.Tamsin, c.Wick, c.Ivo },
                inventory: new[] { new IngredientAmount(c.Iron, 1), new IngredientAmount(c.Leather, 1) },
                insightRoster: new[] { c.ChemicalDamage, c.ResonantInstability, c.HeatDamage, c.ColdDamage, c.Vermin,
                    c.SporeRot, c.MineralAffinity },
                recipeRoster: new[] { c.ReinforcedGear, c.NeutralisedGear, c.StabilisedGear, c.ReactiveGear,
                    c.TemperedGear, c.FurLinedGear, c.BandedGear, c.SealedGear, c.ExtractRecipe, c.ResinRecipe },
                supplier: new[] { c.Leather, c.BlueMineral, c.Emberglass, c.WolfFur, c.Ironwood },
                baseIngredientToStock: c.Iron,
                unlockRoster: new[] { c.VeteranShopkeeper, c.SharpEyesTraining, c.HardyPatronsCharm, c.GuardsContract,
                    c.WindfallFavour });
        }

        static StatValue[] Stats(int durability, int chemical, int stability, int heat = 0, int cold = 0)
        {
            return new[]
            {
                new StatValue(StatType.Durability, durability),
                new StatValue(StatType.ChemicalResistance, chemical),
                new StatValue(StatType.Stability, stability),
                new StatValue(StatType.HeatResistance, heat),
                new StatValue(StatType.ColdResistance, cold)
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
