using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>
    /// The settings and content roster of one kind of run. The rosters (Insights, Recipes, SupplierIngredients,
    /// Unlocks) tell the game, and the validator, what exists in the run.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Exchange/Definitions/Run")]
    public sealed class RunDefinition : DefinitionBase
    {
        [SerializeField] private int startingGold = 80;
        [SerializeField] private int patronCount = 3;
        [SerializeField] private int maxPatronDeaths = 2;
        [SerializeField] private int rentPerNight = 8;
        [SerializeField] private int depthThresholdIncrease = 8;
        [SerializeField] private int knowledgeBonus = 10;
        [SerializeField] private int roomVariance = 4;
        [SerializeField, Range(0f, 1f)] private float survivedRewardFraction = 0.5f;
        [SerializeField] private int triumphBonusReward = 20;
        [SerializeField] private int boonChoicesPerPick = 3;
        [SerializeField] private int renownPerPatronSurvived = 2;
        [SerializeField] private int renownPerTriumph = 1;
        [SerializeField] private int renownPerDiscovery = 3;
        [SerializeField] private int renownVictoryBonus = 5;

        [SerializeField] private List<HazardDefinition> genericHazards = new List<HazardDefinition>();
        [SerializeField] private List<EvidenceDefinition> noiseEvidence = new List<EvidenceDefinition>();
        [SerializeField] private List<BoonDefinition> initialBoonPool = new List<BoonDefinition>();
        [SerializeField] private List<PatronTemplate> initialPatronPool = new List<PatronTemplate>();
        [SerializeField] private List<IngredientAmount> startingInventory = new List<IngredientAmount>();
        [SerializeField] private List<InsightDefinition> insights = new List<InsightDefinition>();
        [SerializeField] private List<RecipeDefinition> recipes = new List<RecipeDefinition>();
        [SerializeField] private List<IngredientDefinition> supplierIngredients = new List<IngredientDefinition>();
        [SerializeField] private IngredientDefinition baseIngredient;
        [SerializeField] private List<UnlockDefinition> unlocks = new List<UnlockDefinition>();

        public int StartingGold => startingGold;
        public int PatronCount => patronCount;
        public int MaxPatronDeaths => maxPatronDeaths;
        public int RentPerNight => rentPerNight;

        /// <summary>Added to every hazard threshold for each earlier patron in the run.</summary>
        public int DepthThresholdIncrease => depthThresholdIncrease;

        public int KnowledgeBonus => knowledgeBonus;

        /// <summary>Each room's value varies by up to plus or minus this much.</summary>
        public int RoomVariance => roomVariance;

        public float SurvivedRewardFraction => survivedRewardFraction;
        public int TriumphBonusReward => triumphBonusReward;
        public int BoonChoicesPerPick => boonChoicesPerPick;
        public int RenownPerPatronSurvived => renownPerPatronSurvived;
        public int RenownPerTriumph => renownPerTriumph;
        public int RenownPerDiscovery => renownPerDiscovery;
        public int RenownVictoryBonus => renownVictoryBonus;

        public IReadOnlyList<HazardDefinition> GenericHazards => genericHazards;
        public IReadOnlyList<EvidenceDefinition> NoiseEvidence => noiseEvidence;
        public IReadOnlyList<BoonDefinition> InitialBoonPool => initialBoonPool;
        public IReadOnlyList<PatronTemplate> InitialPatronPool => initialPatronPool;
        public IReadOnlyList<IngredientAmount> StartingInventory => startingInventory;

        /// <summary>Every insight that can be unlocked in this run.</summary>
        public IReadOnlyList<InsightDefinition> Insights => insights;

        /// <summary>Every recipe in this run.</summary>
        public IReadOnlyList<RecipeDefinition> Recipes => recipes;

        /// <summary>Ingredients the supplier may stock besides the base ingredient.</summary>
        public IReadOnlyList<IngredientDefinition> SupplierIngredients => supplierIngredients;

        /// <summary>The ingredient the supplier always stocks.</summary>
        public IngredientDefinition BaseIngredient => baseIngredient;

        /// <summary>Every unlock offered in the meta hub.</summary>
        public IReadOnlyList<UnlockDefinition> Unlocks => unlocks;

        internal void SetNumbers(int startingGold = 80, int patronCount = 3, int maxPatronDeaths = 2, int rentPerNight = 8,
            int depthThresholdIncrease = 8, int knowledgeBonus = 10, int roomVariance = 4, float survivedRewardFraction = 0.5f,
            int triumphBonusReward = 20, int boonChoicesPerPick = 3, int renownPerPatronSurvived = 2, int renownPerTriumph = 1,
            int renownPerDiscovery = 3, int renownVictoryBonus = 5)
        {
            this.startingGold = startingGold;
            this.patronCount = patronCount;
            this.maxPatronDeaths = maxPatronDeaths;
            this.rentPerNight = rentPerNight;
            this.depthThresholdIncrease = depthThresholdIncrease;
            this.knowledgeBonus = knowledgeBonus;
            this.roomVariance = roomVariance;
            this.survivedRewardFraction = survivedRewardFraction;
            this.triumphBonusReward = triumphBonusReward;
            this.boonChoicesPerPick = boonChoicesPerPick;
            this.renownPerPatronSurvived = renownPerPatronSurvived;
            this.renownPerTriumph = renownPerTriumph;
            this.renownPerDiscovery = renownPerDiscovery;
            this.renownVictoryBonus = renownVictoryBonus;
        }

        internal void SetRosters(IEnumerable<HazardDefinition> hazards = null, IEnumerable<EvidenceDefinition> noise = null,
            IEnumerable<BoonDefinition> boons = null, IEnumerable<PatronTemplate> patrons = null,
            IEnumerable<IngredientAmount> inventory = null, IEnumerable<InsightDefinition> insightRoster = null,
            IEnumerable<RecipeDefinition> recipeRoster = null, IEnumerable<IngredientDefinition> supplier = null,
            IngredientDefinition baseIngredientToStock = null, IEnumerable<UnlockDefinition> unlockRoster = null)
        {
            genericHazards = new List<HazardDefinition>(hazards ?? new HazardDefinition[0]);
            noiseEvidence = new List<EvidenceDefinition>(noise ?? new EvidenceDefinition[0]);
            initialBoonPool = new List<BoonDefinition>(boons ?? new BoonDefinition[0]);
            initialPatronPool = new List<PatronTemplate>(patrons ?? new PatronTemplate[0]);
            startingInventory = new List<IngredientAmount>(inventory ?? new IngredientAmount[0]);
            insights = new List<InsightDefinition>(insightRoster ?? new InsightDefinition[0]);
            recipes = new List<RecipeDefinition>(recipeRoster ?? new RecipeDefinition[0]);
            supplierIngredients = new List<IngredientDefinition>(supplier ?? new IngredientDefinition[0]);
            baseIngredient = baseIngredientToStock;
            unlocks = new List<UnlockDefinition>(unlockRoster ?? new UnlockDefinition[0]);
        }

        public override void Validate(ValidationReport report)
        {
            base.Validate(report);
            ValidateNumbers(report);
            ValidateReferences(report);
            ValidateRoster(report);
        }

        void ValidateNumbers(ValidationReport report)
        {
            if (startingGold < 0) report.Error(this, "StartingGold is negative.");
            if (patronCount < 1) report.Error(this, "PatronCount must be at least 1.");
            if (maxPatronDeaths < 1) report.Error(this, "MaxPatronDeaths must be at least 1.");
            if (rentPerNight < 0) report.Error(this, "RentPerNight is negative.");
            if (depthThresholdIncrease < 0) report.Error(this, "DepthThresholdIncrease is negative.");
            if (knowledgeBonus < 0) report.Error(this, "KnowledgeBonus is negative.");
            if (roomVariance < 0) report.Error(this, "RoomVariance is negative.");
            if (survivedRewardFraction < 0f || survivedRewardFraction > 1f) report.Error(this, "SurvivedRewardFraction must be between 0 and 1.");
            if (triumphBonusReward < 0) report.Error(this, "TriumphBonusReward is negative.");
            if (boonChoicesPerPick < 1) report.Error(this, "BoonChoicesPerPick must be at least 1.");
            if (renownPerPatronSurvived < 0 || renownPerTriumph < 0 || renownPerDiscovery < 0 || renownVictoryBonus < 0)
                report.Error(this, "A Renown award value is negative.");
        }

        void ValidateReferences(ValidationReport report)
        {
            report.CheckReferences(this, "GenericHazards", genericHazards);
            report.CheckReferences(this, "NoiseEvidence", noiseEvidence);
            report.CheckReferences(this, "InitialBoonPool", initialBoonPool);
            report.CheckReferences(this, "InitialPatronPool", initialPatronPool);
            report.CheckReferences(this, "Insights", insights);
            report.CheckReferences(this, "Recipes", recipes);
            report.CheckReferences(this, "SupplierIngredients", supplierIngredients);
            report.CheckReferences(this, "Unlocks", unlocks);
            report.CheckReference(this, "BaseIngredient", baseIngredient);

            for (int i = 0; i < startingInventory.Count; i++)
            {
                report.CheckReference(this, "StartingInventory[" + i + "].Ingredient", startingInventory[i].Ingredient);
                if (startingInventory[i].Count < 1)
                    report.Error(this, "StartingInventory[" + i + "] has Count " + startingInventory[i].Count + "; it must be at least 1.");
            }

            if (genericHazards.Count == 0) report.Error(this, "GenericHazards is empty.");
            foreach (var e in noiseEvidence)
                if (e != null && !e.IsNoise) report.Error(this, "NoiseEvidence '" + e.Id + "' is not marked as noise.");
            if (initialPatronPool.Count == 0) report.Error(this, "InitialPatronPool is empty.");
            else if (initialPatronPool.Count < patronCount)
                report.Warning(this, "InitialPatronPool has " + initialPatronPool.Count + " patrons but a run serves " + patronCount + ", so patrons will repeat.");
            if (initialBoonPool.Count < boonChoicesPerPick)
                report.Warning(this, "InitialBoonPool has fewer boons than BoonChoicesPerPick, so fewer choices will be offered.");
        }

        void ValidateRoster(ValidationReport report)
        {
            var causes = ReachableCauses();

            foreach (var recipe in recipes)
            {
                if (recipe == null) continue;
                if (recipe.UnlockInsight != null && !insights.Contains(recipe.UnlockInsight))
                    report.Error(this, "Recipe '" + recipe.Id + "' needs insight '" + recipe.UnlockInsight.Id + "', which is not in Insights, so it can never unlock.");

                foreach (var entry in recipe.RequiredIngredients)
                    if (entry.Ingredient != null && !IsPurchasable(entry.Ingredient))
                        report.Warning(this, "Recipe '" + recipe.Id + "' needs '" + entry.Ingredient.Id + "', which the player can never get.");
            }

            foreach (var insight in insights)
                if (insight != null && !IsReachable(insight, causes))
                    report.Warning(this, "Insight '" + insight.Id + "' cannot be unlocked: no reachable cause has evidence that satisfies its rules.");

            foreach (var cause in causes)
                if (cause.DiagnosisInsight != null && !insights.Contains(cause.DiagnosisInsight))
                    report.Error(this, "Cause '" + cause.Id + "' is diagnosed by '" + cause.DiagnosisInsight.Id + "', which is not in Insights.");
        }

        List<CauseDefinition> ReachableCauses()
        {
            var patrons = new List<PatronTemplate>();
            foreach (var p in initialPatronPool)
                if (p != null && !patrons.Contains(p)) patrons.Add(p);
            foreach (var u in unlocks)
                if (u != null && u.Patron != null && !patrons.Contains(u.Patron)) patrons.Add(u.Patron);

            var causes = new List<CauseDefinition>();
            foreach (var p in patrons)
                foreach (var c in p.AllowedCauses)
                    if (c != null && !causes.Contains(c)) causes.Add(c);
            return causes;
        }

        static bool IsReachable(InsightDefinition insight, List<CauseDefinition> causes)
        {
            foreach (var cause in causes)
            {
                var evidence = new List<EvidenceDefinition>();
                evidence.AddRange(cause.CoreEvidence);
                evidence.AddRange(cause.OptionalEvidence);
                if (insight.IsSatisfiedBy(evidence)) return true;
            }
            return false;
        }

        /// <summary>
        /// True if the player can get the ingredient: sold by the vendor, in the starting inventory, or made by an
        /// ingredient recipe in the roster whose own ingredients can be got (followed one level per recipe, no loops).
        /// </summary>
        bool IsPurchasable(IngredientDefinition ingredient)
        {
            return IsObtainable(ingredient, new HashSet<IngredientDefinition>());
        }

        bool IsObtainable(IngredientDefinition ingredient, HashSet<IngredientDefinition> visiting)
        {
            if (ingredient == baseIngredient || supplierIngredients.Contains(ingredient)) return true;
            foreach (var entry in startingInventory)
                if (entry.Ingredient == ingredient) return true;
            if (!visiting.Add(ingredient)) return false;

            foreach (var recipe in recipes)
            {
                if (recipe == null || recipe.OutputIngredient != ingredient) continue;
                bool allInputs = true;
                foreach (var input in recipe.RequiredIngredients)
                    if (input.Ingredient != null && !IsObtainable(input.Ingredient, visiting)) { allInputs = false; break; }
                if (allInputs) return true;
            }
            return false;
        }
    }
}
