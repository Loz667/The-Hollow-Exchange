using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.EditorTools
{
    /// <summary>Everything the seed builder creates for "The Corroded Shield", so callers and tests can reach it.</summary>
    public sealed class SeedContent
    {
        public IngredientDefinition Iron { get; internal set; }
        public IngredientDefinition Leather { get; internal set; }
        public IngredientDefinition NeutralisingExtract { get; internal set; }
        public IngredientDefinition BlueMineral { get; internal set; }

        public EvidenceDefinition Corrosion { get; internal set; }
        public EvidenceDefinition StrapDecay { get; internal set; }
        public EvidenceDefinition BlueResidue { get; internal set; }
        public EvidenceDefinition MetalEatingClue { get; internal set; }
        public EvidenceDefinition BlueMineralSample { get; internal set; }

        public InsightDefinition ChemicalDamage { get; internal set; }
        public InsightDefinition ReactiveMineralSource { get; internal set; }

        public RecipeDefinition ReinforcedShield { get; internal set; }
        public RecipeDefinition NeutralisingShield { get; internal set; }
        public RecipeDefinition ReactiveShield { get; internal set; }

        public CommissionDefinition CorrodedShield { get; internal set; }
        public RunSetupDefinition RunSetup { get; internal set; }

        /// <summary>Every definition created, in dependency order.</summary>
        public IReadOnlyList<DefinitionBase> All => new DefinitionBase[]
        {
            Iron, Leather, NeutralisingExtract, BlueMineral,
            Corrosion, StrapDecay, BlueResidue, MetalEatingClue, BlueMineralSample,
            ChemicalDamage, ReactiveMineralSource,
            ReinforcedShield, NeutralisingShield, ReactiveShield,
            CorrodedShield, RunSetup
        };
    }
}
