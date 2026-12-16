using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>The seed definitions built by SeedContentFactory, by name, plus every definition in one list.</summary>
    public sealed class SeedContent
    {
        public TagDefinition Chemical, Resonance, Blue, Reactive, Heat, Frost, Gnawed, Spore;
        public IngredientDefinition Iron, Leather, NeutralisingExtract, BlueMineral, Emberglass, WolfFur, Ironwood, SporeResin;

        public EvidenceDefinition CorrosionPitting, StrapDecay, BlueResidue;
        public EvidenceDefinition HairlineCracks, VibrationHum, BlueMineralDust;
        public EvidenceDefinition ScorchedRivets, SteamBurns, SulphurSmell;
        public EvidenceDefinition FrostSplitSeams, NumbFingers, RimeOnBuckles;
        public EvidenceDefinition ToothMarks, ScratchingInTheDark, DroppingsInTheLining;
        public EvidenceDefinition MouldBloom, WetCough, GreenDust;
        public EvidenceDefinition ScuffedLeather, MudStains, BentBuckle, OldRepairPatch, FadedMakersMark;
        public EvidenceDefinition PalePoolsBelow, BlueMineralSample, HummingOreVein, ResonantCrystal;
        public EvidenceDefinition HissingVentsBelow, FrozenWaterfall, GnawedBones, GlowingFungus;

        public InsightDefinition ChemicalDamage, ResonantInstability, HeatDamage, ColdDamage, Vermin, SporeRot, MineralAffinity;
        public RecipeDefinition ReinforcedGear, NeutralisedGear, StabilisedGear, ReactiveGear;
        public RecipeDefinition TemperedGear, FurLinedGear, BandedGear, SealedGear;

        /// <summary>Ingredient recipes: refined ingredients are made at the bench, not sold.</summary>
        public RecipeDefinition ExtractRecipe, ResinRecipe;

        public HazardDefinition Rockfall, CollapsingLedge, CrumblingStair, TangledRoots, FallenPillars;
        public HazardDefinition AcidSeep, CorrodedDepths, ShakingGallery, SingingVault;
        public HazardDefinition SteamVents, MagmaSeam, FrozenFalls, GlacierThroat, RatWarren, SwarmNest, FungalGrotto, SporeCathedral;
        public CauseDefinition CorrosivePools, ResonantCavern, ScaldingVents, FrostboundHalls, GnawingSwarm, SporeBloom;

        public PatronTemplate Mara, Borin, Sefa, Tamsin, Wick, Ivo, Brannoc;
        public BoonDefinition Haggler, DeepPockets, SpareIron, SharpEyes, HardyPatrons, EmberCache, FurBundle, PatronsTip, Windfall;
        public UnlockDefinition VeteranShopkeeper, SharpEyesTraining, HardyPatronsCharm, GuardsContract, WindfallFavour;

        public RunDefinition Run;

        /// <summary>Every definition, in the order it was created.</summary>
        public readonly List<DefinitionBase> All = new List<DefinitionBase>();
    }
}
