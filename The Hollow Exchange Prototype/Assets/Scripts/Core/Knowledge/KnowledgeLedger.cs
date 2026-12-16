using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// What the shopkeeper knows during one run: collected evidence (Suspected or Confirmed), unlocked insights and
    /// unlocked recipes. It lives for the whole run, so knowledge carries over from one patron to the next. Plain C#.
    ///
    /// Evidence is Confirmed when an unlocked or recognised insight uses one of its tags in a rule; otherwise it is
    /// Suspected. Recognition (from the profile) only confirms evidence: it never unlocks insights or recipes.
    /// Recipe locking follows RecipeDefinition.UnlockInsight.
    /// </summary>
    public sealed class KnowledgeLedger
    {
        readonly RunDefinition run;
        readonly List<EvidenceDefinition> collectedOrder = new List<EvidenceDefinition>();
        readonly Dictionary<EvidenceDefinition, EvidenceState> evidenceStates = new Dictionary<EvidenceDefinition, EvidenceState>();
        readonly List<InsightDefinition> unlockedInsights = new List<InsightDefinition>();
        readonly List<RecipeDefinition> unlockedRecipes = new List<RecipeDefinition>();
        readonly List<TagDefinition> confirmingTags = new List<TagDefinition>();

        /// <summary>Raised after new evidence is added, with the state it was added in.</summary>
        public event Action<EvidenceDefinition, EvidenceState> OnEvidenceCollected;

        /// <summary>Raised after an insight unlocks and the ledger is fully updated (evidence confirmed, recipes unlocked).</summary>
        public event Action<InsightDefinition> OnInsightUnlocked;

        /// <summary>Raised once per recipe an insight unlocks, after OnInsightUnlocked. Not raised for always-available recipes.</summary>
        public event Action<RecipeDefinition> OnRecipeUnlocked;

        /// <param name="run">Supplies the insight and recipe rosters. Only insights in its Insights list can be unlocked.</param>
        /// <param name="recognisedInsights">Insights the profile recognises from earlier runs (Phase 10). Their rule tags
        /// confirm evidence on collection. Null entries are ignored.</param>
        public KnowledgeLedger(RunDefinition run, IEnumerable<InsightDefinition> recognisedInsights = null)
        {
            this.run = run ? run : throw new ArgumentNullException(nameof(run));

            if (recognisedInsights == null) return;
            foreach (var insight in recognisedInsights) AddConfirmingTags(insight);
        }

        /// <summary>Adds evidence as Suspected, or as Confirmed if a known or recognised insight uses one of its tags.</summary>
        public EvidenceCollectOutcome CollectEvidence(EvidenceDefinition evidence)
        {
            if (evidence == null) return EvidenceCollectOutcome.InvalidEvidence;
            if (evidenceStates.ContainsKey(evidence)) return EvidenceCollectOutcome.AlreadyCollected;

            var state = IsConfirmedByTags(evidence) ? EvidenceState.Confirmed : EvidenceState.Suspected;
            collectedOrder.Add(evidence);
            evidenceStates[evidence] = state;
            OnEvidenceCollected?.Invoke(evidence, state);
            return EvidenceCollectOutcome.Collected;
        }

        public bool HasEvidence(EvidenceDefinition evidence)
        {
            return evidence != null && evidenceStates.ContainsKey(evidence);
        }

        /// <summary>The evidence's current state, or false if it has not been collected.</summary>
        public bool TryGetEvidenceState(EvidenceDefinition evidence, out EvidenceState state)
        {
            if (evidence != null && evidenceStates.TryGetValue(evidence, out state)) return true;
            state = EvidenceState.Suspected;
            return false;
        }

        /// <summary>Collected evidence in the given state, in the order it was collected.</summary>
        public IReadOnlyList<EvidenceDefinition> GetEvidence(EvidenceState state)
        {
            var result = new List<EvidenceDefinition>();
            foreach (var evidence in collectedOrder)
                if (evidenceStates[evidence] == state) result.Add(evidence);
            return result;
        }

        /// <summary>All collected evidence, in the order it was collected.</summary>
        public IReadOnlyList<EvidenceDefinition> GetAllEvidence()
        {
            return collectedOrder.ToArray();
        }

        /// <summary>
        /// The player's "connect the clues" action: linking found clues by the signs (tags) they show. Every proposed
        /// item must already be collected. An insight matches when its rules are satisfied AND every linked clue shows
        /// a sign one of its rules uses, so a clue that does not belong spoils the link. Unlocks the first
        /// not-yet-known matching insight in the run's roster order. A wrong link has no cost; its message says why
        /// it failed (a clue with no sign, signs shared but not enough, or no sign in common).
        /// </summary>
        public InsightProposalResult ProposeInsight(IEnumerable<EvidenceDefinition> proposed)
        {
            var items = new List<EvidenceDefinition>();
            if (proposed != null)
            {
                foreach (var evidence in proposed)
                {
                    if (evidence == null)
                        return InsightProposalResult.InvalidEvidence("The proposal contains an empty entry.");
                    if (!evidenceStates.ContainsKey(evidence))
                        return InsightProposalResult.InvalidEvidence("You have not found " + evidence.DisplayName + " yet.");
                    if (!items.Contains(evidence)) items.Add(evidence);
                }
            }

            if (items.Count == 0) return InsightProposalResult.NoConnection("Choose the clues you want to connect.");

            InsightDefinition firstKnownMatch = null;
            foreach (var insight in run.Insights)
            {
                if (insight == null || !EveryClueBelongs(insight, items) || !insight.IsSatisfiedBy(items)) continue;
                if (!unlockedInsights.Contains(insight)) return Unlock(insight);
                if (firstKnownMatch == null) firstKnownMatch = insight;
            }

            return firstKnownMatch != null
                ? InsightProposalResult.AlreadyKnown(firstKnownMatch)
                : InsightProposalResult.NoConnection(WhyNoConnection(items));
        }

        /// <summary>The signs (tags) the collected clues show, each with the clues showing it, in collection order.</summary>
        public IReadOnlyList<KeyValuePair<TagDefinition, IReadOnlyList<EvidenceDefinition>>> GetSigns()
        {
            var order = new List<TagDefinition>();
            var byTag = new Dictionary<TagDefinition, List<EvidenceDefinition>>();
            foreach (var evidence in collectedOrder)
            {
                foreach (var tag in evidence.Tags)
                {
                    if (tag == null) continue;
                    if (!byTag.TryGetValue(tag, out var list))
                    {
                        list = new List<EvidenceDefinition>();
                        byTag[tag] = list;
                        order.Add(tag);
                    }
                    if (!list.Contains(evidence)) list.Add(evidence);
                }
            }

            var result = new List<KeyValuePair<TagDefinition, IReadOnlyList<EvidenceDefinition>>>();
            foreach (var tag in order) result.Add(new KeyValuePair<TagDefinition, IReadOnlyList<EvidenceDefinition>>(tag, byTag[tag]));
            return result;
        }

        static bool EveryClueBelongs(InsightDefinition insight, List<EvidenceDefinition> items)
        {
            foreach (var evidence in items)
                if (!UsesAnyTagOf(insight, evidence)) return false;
            return true;
        }

        static bool UsesAnyTagOf(InsightDefinition insight, EvidenceDefinition evidence)
        {
            foreach (var rule in insight.Rules)
                if (rule.Matches(evidence)) return true;
            return false;
        }

        static string WhyNoConnection(List<EvidenceDefinition> items)
        {
            foreach (var evidence in items)
                if (evidence.Tags.Count == 0)
                    return evidence.DisplayName + " shows no sign worth following. Leave it out.";

            if (items.Count == 1) return "One clue proves nothing on its own. Link it with another that shows the same sign.";

            TagDefinition shared = null;
            foreach (var tag in items[0].Tags)
            {
                if (tag == null) continue;
                bool inAll = true;
                foreach (var evidence in items)
                    if (!evidence.HasTag(tag)) { inAll = false; break; }
                if (inAll) { shared = tag; break; }
            }

            return shared != null
                ? "They all show signs of " + shared.DisplayName + ", but that is not enough yet. Something is missing."
                : "These clues do not point the same way.";
        }

        /// <summary>Insights unlocked this run, in the order they were unlocked.</summary>
        public IReadOnlyList<InsightDefinition> GetInsights()
        {
            return unlockedInsights.ToArray();
        }

        /// <summary>True if the insight was unlocked this run. Recognition from earlier runs does not count.</summary>
        public bool HasInsight(InsightDefinition insight)
        {
            return insight != null && unlockedInsights.Contains(insight);
        }

        /// <summary>True for always-available recipes and for recipes whose UnlockInsight was unlocked this run.</summary>
        public bool IsRecipeUnlocked(RecipeDefinition recipe)
        {
            if (recipe == null) return false;
            return recipe.IsAlwaysAvailable || unlockedRecipes.Contains(recipe);
        }

        InsightProposalResult Unlock(InsightDefinition insight)
        {
            unlockedInsights.Add(insight);
            AddConfirmingTags(insight);
            ConfirmCollectedEvidence();

            var newRecipes = new List<RecipeDefinition>();
            foreach (var recipe in run.Recipes)
            {
                if (recipe == null || recipe.UnlockInsight != insight || unlockedRecipes.Contains(recipe)) continue;
                unlockedRecipes.Add(recipe);
                newRecipes.Add(recipe);
            }

            OnInsightUnlocked?.Invoke(insight);
            foreach (var recipe in newRecipes) OnRecipeUnlocked?.Invoke(recipe);

            return InsightProposalResult.Unlocked(insight, newRecipes);
        }

        void AddConfirmingTags(InsightDefinition insight)
        {
            if (insight == null) return;
            foreach (var rule in insight.Rules)
                foreach (var tag in rule.AnyOfTags)
                    if (tag != null && !confirmingTags.Contains(tag)) confirmingTags.Add(tag);
        }

        void ConfirmCollectedEvidence()
        {
            foreach (var evidence in collectedOrder)
                if (evidenceStates[evidence] == EvidenceState.Suspected && IsConfirmedByTags(evidence))
                    evidenceStates[evidence] = EvidenceState.Confirmed;
        }

        bool IsConfirmedByTags(EvidenceDefinition evidence)
        {
            return evidence.HasAnyTag(confirmingTags);
        }
    }
}
