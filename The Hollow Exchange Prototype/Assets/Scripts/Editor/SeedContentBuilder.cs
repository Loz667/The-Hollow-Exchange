using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// Fills in the seed content for the vertical slice (Commission 1: "The Corroded Shield", customer Mara).
    /// All numbers below are placeholders from the design and live in data, not game code.
    /// Calling it again updates the same objects in place.
    /// </summary>
    public static class SeedContentBuilder
    {
        const string Root = "Assets/Content/Seed";
        const string IngredientsFolder = Root + "/Ingredients";
        const string EvidenceFolder = Root + "/Evidence";
        const string InsightsFolder = Root + "/Insights";
        const string RecipesFolder = Root + "/Recipes";
        const string CommissionsFolder = Root + "/Commissions";

        public static SeedContent Build(ISeedAssetSource source)
        {
            var seed = new SeedContent();

            BuildIngredients(source, seed);
            BuildEvidence(source, seed);
            BuildInsights(source, seed);
            BuildRecipes(source, seed);
            LinkInsightsToRecipes(seed);
            BuildCommission(source, seed);
            BuildRunSetup(source, seed);
            return seed;
        }

        // ---------- ingredients (Durability / ChemicalResistance / Price) ----------

        static void BuildIngredients(ISeedAssetSource source, SeedContent seed)
        {
            seed.Iron = Ingredient(source, "Ingredient_Iron", "iron", "Iron", 10, 40, 0);
            seed.Leather = Ingredient(source, "Ingredient_Leather", "leather", "Leather", 5, 20, 10);
            seed.NeutralisingExtract = Ingredient(source, "Ingredient_NeutralisingExtract", "neutralising_extract", "Neutralising Extract", 15, 10, 70);
            seed.BlueMineral = Ingredient(source, "Ingredient_BlueMineral", "blue_mineral", "Blue Mineral", 25, 20, 30);
        }

        static IngredientDefinition Ingredient(ISeedAssetSource source, string assetName, string id, string name,
            int price, int durability, int chemicalResistance)
        {
            var o = source.Obtain<IngredientDefinition>(IngredientsFolder, assetName);
            o.Setup(id, name, price, new[]
            {
                new StatValue(StatType.Durability, durability),
                new StatValue(StatType.ChemicalResistance, chemicalResistance)
            });
            return o;
        }

        // ---------- evidence ----------

        static void BuildEvidence(ISeedAssetSource source, SeedContent seed)
        {
            seed.Corrosion = Evidence(source, "Evidence_Corrosion", "corrosion", "Corrosion",
                "Deep pitting eats into the shield's surface.", false, "Inspect the face of the shield.");
            seed.StrapDecay = Evidence(source, "Evidence_StrapDecay", "strap_decay", "Strap Decay",
                "The straps have rotted in a way ordinary wear does not explain.", false, "Inspect the straps.");
            seed.BlueResidue = Evidence(source, "Evidence_BlueResidue", "blue_residue", "Blue Residue",
                "A faint blue residue clings to the rim.", true, "Look closely at the rim. Easy to miss.");

            // Granted by the Raven Report, not found during the investigation.
            seed.MetalEatingClue = Evidence(source, "Evidence_MetalEatingClue", "metal_eating_clue", "Something Eating Metal",
                "Something in the lower Hollow is eating metal.", false, "Reported by Mara after a failed expedition.");
            seed.BlueMineralSample = Evidence(source, "Evidence_BlueMineralSample", "blue_mineral_sample", "Blue Mineral Sample",
                "A sample of the blue mineral Mara brought back. Miners in the same region report their tools shaking apart.", false,
                "Brought back by Mara after a strong result.");
        }

        static EvidenceDefinition Evidence(ISeedAssetSource source, string assetName, string id, string name,
            string description, bool optional, string hint)
        {
            var o = source.Obtain<EvidenceDefinition>(EvidenceFolder, assetName);
            o.Setup(id, name, description, optional, hint);
            return o;
        }

        // ---------- insights ----------

        static void BuildInsights(ISeedAssetSource source, SeedContent seed)
        {
            // The upgrade is built first so Chemical Damage can point at it. It has no evidence of its own.
            seed.ReactiveMineralSource = source.Obtain<InsightDefinition>(InsightsFolder, "Insight_ReactiveMineralSource");
            seed.ReactiveMineralSource.Setup("reactive_mineral_source", "Reactive Mineral Source Nearby",
                "The residue points to a reactive mineral deposit close to where the damage began.",
                new EvidenceDefinition[0]);

            seed.ChemicalDamage = source.Obtain<InsightDefinition>(InsightsFolder, "Insight_ChemicalDamage");
            seed.ChemicalDamage.Setup("chemical_damage", "Chemical Damage",
                "This was not a blade or a blow. Something is eating the metal and the leather.",
                new[] { seed.Corrosion, seed.StrapDecay },
                new[] { seed.BlueResidue },
                seed.ReactiveMineralSource);
        }

        // ---------- recipes ----------

        static void BuildRecipes(ISeedAssetSource source, SeedContent seed)
        {
            seed.ReinforcedShield = source.Obtain<RecipeDefinition>(RecipesFolder, "Recipe_ReinforcedShield");
            seed.ReinforcedShield.Setup("reinforced_shield", "Reinforced Shield",
                new[] { Amount(seed.Iron, 1), Amount(seed.Leather, 1) }, "Reinforced Shield", null);

            seed.NeutralisingShield = source.Obtain<RecipeDefinition>(RecipesFolder, "Recipe_NeutralisingShield");
            seed.NeutralisingShield.Setup("neutralising_shield", "Neutralising Shield",
                new[] { Amount(seed.Iron, 1), Amount(seed.NeutralisingExtract, 1) }, "Neutralising Shield", seed.ChemicalDamage);

            seed.ReactiveShield = source.Obtain<RecipeDefinition>(RecipesFolder, "Recipe_ReactiveShield");
            seed.ReactiveShield.Setup("reactive_shield", "Reactive Shield",
                new[] { Amount(seed.Iron, 1), Amount(seed.BlueMineral, 1), Amount(seed.NeutralisingExtract, 1) },
                "Reactive Shield", seed.ReactiveMineralSource);
        }

        static IngredientAmount Amount(IngredientDefinition ingredient, int count)
        {
            return new IngredientAmount(ingredient, count);
        }

        static void LinkInsightsToRecipes(SeedContent seed)
        {
            // Recipe.UnlockInsight is the source of truth; these lists must agree with it.
            seed.ChemicalDamage.SetUnlockedRecipes(new[] { seed.NeutralisingShield });
            seed.ReactiveMineralSource.SetUnlockedRecipes(new[] { seed.ReactiveShield });
        }

        // ---------- the commission ----------

        static void BuildCommission(ISeedAssetSource source, SeedContent seed)
        {
            var tiers = new[]
            {
                new OutcomeTier("Partial Failure", 0,
                    "The shield corroded again and Mara had to retreat. She says something down there is eating metal.",
                    -1, 0, new[] { seed.MetalEatingClue }),
                new OutcomeTier("Success", 40,
                    "The coating held. Mara completed the expedition and noticed pale blue pools where the damage began.",
                    1, 0, null),
                new OutcomeTier("Strong Success", 80,
                    "The shield reacted to the mineral and held. Mara brings back a sample of the blue mineral.",
                    2, 20, new[] { seed.BlueMineralSample })
            };

            var weights = new[]
            {
                new StatWeight(StatType.Durability, 0.4f),
                new StatWeight(StatType.ChemicalResistance, 0.6f)
            };

            seed.CorrodedShield = source.Obtain<CommissionDefinition>(CommissionsFolder, "Commission_CorrodedShield");
            seed.CorrodedShield.Setup("corroded_shield", "The Corroded Shield", "Mara",
                "Mara, a ranger, needs her shield replaced before she returns to the lower Hollow. The old one is falling apart and she can't say why.",
                weights, tiers, 60, 2, null,
                new[] { seed.Corrosion, seed.StrapDecay, seed.BlueResidue });
        }

        // ---------- run setup ----------

        static void BuildRunSetup(ISeedAssetSource source, SeedContent seed)
        {
            seed.RunSetup = source.Obtain<RunSetupDefinition>(Root, "RunSetup_VerticalSlice");
            seed.RunSetup.Setup("vertical_slice_run", "Vertical Slice Run", 80,
                new[] { Amount(seed.Iron, 1), Amount(seed.Leather, 1) },
                new[] { seed.Iron, seed.Leather, seed.NeutralisingExtract, seed.BlueMineral },
                new[] { seed.ChemicalDamage, seed.ReactiveMineralSource },
                new[] { seed.ReinforcedShield, seed.NeutralisingShield, seed.ReactiveShield },
                new[] { seed.CorrodedShield });
        }
    }
}
