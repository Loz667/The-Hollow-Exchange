using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// What the player knows across the whole run: evidence, insights and the recipes they unlock.
    /// Never reset between commissions. Plain C#.
    ///
    /// Rules:
    /// - Evidence status only moves up (Unknown, Suspected, Confirmed). Only Confirmed evidence counts toward insights.
    /// - A base insight unlocks when the player links evidence: every linked item must belong to the
    ///   insight's RequiredEvidence and all of its RequiredEvidence must be Confirmed.
    /// - An upgrade insight unlocks automatically once its base insight is known and the base's
    ///   AdditionalEvidence is Confirmed. The base insight stays unlocked.
    /// - A recipe is unlocked when its UnlockInsight is known (or it has none).
    /// - State is fully updated before any event is raised, so handlers always see a consistent ledger.
    /// </summary>
    public sealed class KnowledgeLedger
    {
        readonly List<InsightDefinition> insightCatalogue = new List<InsightDefinition>();
        readonly List<RecipeDefinition> recipeCatalogue = new List<RecipeDefinition>();
        readonly Dictionary<EvidenceDefinition, EvidenceStatus> statuses = new Dictionary<EvidenceDefinition, EvidenceStatus>();
        readonly List<EvidenceDefinition> evidenceInOrder = new List<EvidenceDefinition>();
        readonly HashSet<InsightDefinition> unlocked = new HashSet<InsightDefinition>();
        readonly List<InsightDefinition> insightsInOrder = new List<InsightDefinition>();

        /// <summary>Raised when evidence is first collected or its status improves, with the new status.</summary>
        public event Action<EvidenceDefinition, EvidenceStatus> OnEvidenceCollected;

        public event Action<InsightDefinition> OnInsightUnlocked;

        /// <summary>Raised for recipes (from the catalogue) that an unlocked insight makes available.</summary>
        public event Action<RecipeDefinition> OnRecipeUnlocked;

        /// <param name="insights">Every insight that can be unlocked in this run.</param>
        /// <param name="recipes">Every recipe in this run. Null entries and duplicates are ignored in both lists.</param>
        public KnowledgeLedger(IEnumerable<InsightDefinition> insights, IEnumerable<RecipeDefinition> recipes)
        {
            if (insights != null)
                foreach (var insight in insights)
                    if (insight != null && !insightCatalogue.Contains(insight)) insightCatalogue.Add(insight);

            if (recipes != null)
                foreach (var recipe in recipes)
                    if (recipe != null && !recipeCatalogue.Contains(recipe)) recipeCatalogue.Add(recipe);
        }

        // ---------- evidence ----------

        public EvidenceStatus GetStatus(EvidenceDefinition evidence)
        {
            if (evidence == null) return EvidenceStatus.Unknown;
            return statuses.TryGetValue(evidence, out var status) ? status : EvidenceStatus.Unknown;
        }

        /// <summary>True if the evidence has been found at all (Suspected or Confirmed).</summary>
        public bool HasEvidence(EvidenceDefinition evidence)
        {
            return GetStatus(evidence) != EvidenceStatus.Unknown;
        }

        /// <summary>Everything found so far, in the order it was first found.</summary>
        public IReadOnlyList<EvidenceDefinition> GetEvidence()
        {
            return evidenceInOrder;
        }

        /// <summary>
        /// Records evidence. Returns true if this was new information (first find, or a better status);
        /// false if it was ignored. Collecting can unlock an upgrade insight automatically.
        /// </summary>
        public bool CollectEvidence(EvidenceDefinition evidence, EvidenceStatus status = EvidenceStatus.Confirmed)
        {
            if (evidence == null || status == EvidenceStatus.Unknown) return false;
            if (status <= GetStatus(evidence)) return false;

            if (!statuses.ContainsKey(evidence)) evidenceInOrder.Add(evidence);
            statuses[evidence] = status;

            var newlyUnlocked = new List<InsightDefinition>();
            ResolveUpgrades(newlyUnlocked);

            OnEvidenceCollected?.Invoke(evidence, status);
            RaiseUnlockEvents(newlyUnlocked);
            return true;
        }

        // ---------- insights ----------

        public bool HasInsight(InsightDefinition insight)
        {
            return insight != null && unlocked.Contains(insight);
        }

        /// <summary>Insights the player has, in the order they were unlocked.</summary>
        public IReadOnlyList<InsightDefinition> GetInsights()
        {
            return insightsInOrder;
        }

        public InsightResult LinkEvidence(EvidenceDefinition a, EvidenceDefinition b)
        {
            return LinkEvidence(new[] { a, b });
        }

        /// <summary>Links two or more pieces of evidence. See the class summary for the rules.</summary>
        public InsightResult LinkEvidence(IReadOnlyList<EvidenceDefinition> evidence)
        {
            var linked = Distinct(evidence);
            if (linked.Count < 2)
                return InsightResult.NoInsight("Pick at least two different pieces of evidence.");

            foreach (var item in linked)
            {
                var status = GetStatus(item);
                if (status == EvidenceStatus.Unknown)
                    return InsightResult.NoInsight("You haven't found " + item.DisplayName + " yet.");
                if (status == EvidenceStatus.Suspected)
                    return InsightResult.NoInsight(item.DisplayName + " is only a suspicion so far.");
            }

            var matched = insightCatalogue.Where(insight => Matches(insight, linked)).ToList();
            if (matched.Count == 0)
                return InsightResult.NoInsight("These pieces of evidence don't seem connected.");

            var newlyUnlocked = new List<InsightDefinition>();
            foreach (var insight in matched) Unlock(insight, newlyUnlocked);

            if (newlyUnlocked.Count == 0) return InsightResult.AlreadyKnown(matched[0]);

            ResolveUpgrades(newlyUnlocked);
            RaiseUnlockEvents(newlyUnlocked);
            return InsightResult.Unlocked(newlyUnlocked);
        }

        // ---------- recipes ----------

        /// <summary>True if the recipe has no unlock insight, or the player has it.</summary>
        public bool IsRecipeUnlocked(RecipeDefinition recipe)
        {
            if (recipe == null) return false;
            return recipe.UnlockInsight == null || HasInsight(recipe.UnlockInsight);
        }

        /// <summary>Unlocked recipes from the catalogue, in catalogue order.</summary>
        public IReadOnlyList<RecipeDefinition> GetUnlockedRecipes()
        {
            return recipeCatalogue.Where(IsRecipeUnlocked).ToList();
        }

        // ---------- internals ----------

        static List<EvidenceDefinition> Distinct(IReadOnlyList<EvidenceDefinition> evidence)
        {
            var result = new List<EvidenceDefinition>();
            if (evidence == null) return result;
            foreach (var item in evidence)
                if (item != null && !result.Contains(item)) result.Add(item);
            return result;
        }

        bool AllConfirmed(IReadOnlyList<EvidenceDefinition> required)
        {
            if (required.Count == 0) return false;
            foreach (var item in required)
                if (item == null || GetStatus(item) != EvidenceStatus.Confirmed) return false;
            return true;
        }

        /// <summary>
        /// A link matches a base insight when every linked item is part of its RequiredEvidence
        /// and all of its RequiredEvidence is Confirmed. Insights with no RequiredEvidence
        /// (upgrade insights) can never be matched directly.
        /// </summary>
        bool Matches(InsightDefinition insight, List<EvidenceDefinition> linked)
        {
            if (!AllConfirmed(insight.RequiredEvidence)) return false;
            foreach (var item in linked)
                if (!insight.RequiredEvidence.Contains(item)) return false;
            return true;
        }

        bool Unlock(InsightDefinition insight, List<InsightDefinition> newlyUnlocked)
        {
            if (!unlocked.Add(insight)) return false;
            insightsInOrder.Add(insight);
            newlyUnlocked.Add(insight);
            return true;
        }

        void ResolveUpgrades(List<InsightDefinition> newlyUnlocked)
        {
            bool changed;
            do
            {
                changed = false;
                for (int i = 0; i < insightsInOrder.Count; i++)
                {
                    var upgrade = insightsInOrder[i].UpgradeInsight;
                    if (upgrade == null || unlocked.Contains(upgrade)) continue;
                    if (!AllConfirmed(insightsInOrder[i].AdditionalEvidence)) continue;

                    if (Unlock(upgrade, newlyUnlocked)) changed = true;
                }
            } while (changed);
        }

        void RaiseUnlockEvents(List<InsightDefinition> newlyUnlocked)
        {
            foreach (var insight in newlyUnlocked)
            {
                OnInsightUnlocked?.Invoke(insight);
                foreach (var recipe in recipeCatalogue)
                    if (recipe.UnlockInsight == insight) OnRecipeUnlocked?.Invoke(recipe);
            }
        }
    }
}
