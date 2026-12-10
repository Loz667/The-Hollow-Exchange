using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>The seed definitions built by SeedContentFactory, by name, plus every definition in one list.</summary>
    public sealed class SeedContent
    {
        public TagDefinition Chemical, Resonance, Blue, Reactive;
        public IngredientDefinition Iron, Leather, NeutralisingExtract, BlueMineral;

        public EvidenceDefinition CorrosionPitting, StrapDecay, BlueResidue;
        public EvidenceDefinition HairlineCracks, VibrationHum, BlueMineralDust;
        public EvidenceDefinition ScuffedLeather, MudStains;
        public EvidenceDefinition PalePoolsBelow, BlueMineralSample, HummingOreVein, ResonantCrystal;

        public InsightDefinition ChemicalDamage, ResonantInstability, MineralAffinity;
        public RecipeDefinition ReinforcedGear, NeutralisedGear, StabilisedGear, ReactiveGear;

        public HazardDefinition Rockfall, CollapsingLedge, AcidSeep, CorrodedDepths, ShakingGallery, SingingVault;
        public CauseDefinition CorrosivePools, ResonantCavern;

        public PatronTemplate Mara, Borin;
        public BoonDefinition Haggler, DeepPockets, SpareIron, SharpEyes, HardyPatrons;
        public UnlockDefinition VeteranShopkeeper, SharpEyesTraining, HardyPatronsCharm;

        public RunDefinition Run;

        /// <summary>Every definition, in the order it was created.</summary>
        public readonly List<DefinitionBase> All = new List<DefinitionBase>();
    }
}
