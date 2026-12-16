using System.Collections.Generic;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.Presentation;

namespace HollowExchange.EditorTools
{
    /// <summary>
    /// What the demo does on one night. Diagnose: talk until done, inspect every mark, connect the clues showing each
    /// sign and craft the first recipe that unlocks. Otherwise: greet the patron only, propose nothing and craft the
    /// named recipe.
    /// The boon is always skipped.
    /// </summary>
    public readonly struct DemoStep
    {
        DemoStep(bool diagnose, RecipeDefinition recipe)
        {
            Diagnose = diagnose;
            Recipe = recipe;
        }

        public bool Diagnose { get; }

        /// <summary>The recipe to craft when not diagnosing.</summary>
        public RecipeDefinition Recipe { get; }

        public static DemoStep DiagnoseAndCraft() => new DemoStep(true, null);

        public static DemoStep CraftWithoutDiagnosing(RecipeDefinition recipe) => new DemoStep(false, recipe);

        public string Describe() => Diagnose
            ? "talk until they have nothing more to say, inspect every glowing mark, connect the clues that share a sign; craft the recipe that unlocks"
            : "greet the patron only (propose nothing); craft " + Recipe.DisplayName;
    }

    /// <summary>What the last night of a demo gave. Playable is false if a step could not be followed.</summary>
    public readonly struct DemoNight
    {
        public DemoNight(int seed, int night, bool playable, string patron, string recipe, IReadOnlyList<string> bought,
            PatronOutcome outcome, string note, int visit = 1)
        {
            Seed = seed;
            Night = night;
            Playable = playable;
            Patron = patron;
            Visit = visit;
            Recipe = recipe;
            Bought = bought;
            Outcome = outcome;
            Note = note;
        }

        public int Seed { get; }

        /// <summary>The night played last (1-based).</summary>
        public int Night { get; }

        public bool Playable { get; }
        public string Patron { get; }

        /// <summary>The patron's visit that night: 1 on arrival, 2 or more when they came back after turning back.</summary>
        public int Visit { get; }
        public string Recipe { get; }
        public IReadOnlyList<string> Bought { get; }
        public PatronOutcome Outcome { get; }

        /// <summary>The report's summary, or why the step could not be followed.</summary>
        public string Note { get; }
    }

    /// <summary>
    /// Plays the first nights of a seed the way a player would, through the shop's own steps (ShopInvestigation,
    /// ShopFlow), on a fresh profile, one DemoStep per night and skipping every boon. Used to find and pin the demo
    /// seeds. The result depends only on the seed and these choices: stock and patrons are drawn at night start, the
    /// descent rolls only when the patron is sent, and talking, inspecting and buying draw nothing.
    /// </summary>
    public static class DemoSeeds
    {
        /// <summary>Plays one step per night and returns the last night played.</summary>
        public static DemoNight Play(RunDefinition run, int seed, IReadOnlyList<DemoStep> steps)
        {
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.MetaHub);
            var profiles = new ProfileService(new DiscardSaveStore());
            var session = new RunSession(run, new UnlockService(run, profiles).BuildRunStart(), seed, machine, profiles);
            var flow = new ShopFlow(() => session);
            try
            {
                session.Begin();
                for (int i = 0; ; i++)
                {
                    var result = PlayNight(session, seed, i + 1, steps[i]);
                    if (!result.Playable || i == steps.Count - 1) return result;

                    flow.ContinueFromReport();
                    flow.SkipBoon();
                    if (session.IsRunOver) return Unplayable(seed, i + 1, result.Patron, "the run ended after night " + (i + 1));
                    flow.Continue();
                }
            }
            finally
            {
                session.Dispose();
            }
        }

        static DemoNight PlayNight(RunSession session, int seed, int night, DemoStep step)
        {
            var shop = new ShopInvestigation(() => session);
            var flow = new ShopFlow(() => session);
            string patron = session.Encounter.Patron.Template.DisplayName;
            shop.Talk();

            RecipeDefinition recipe = step.Recipe;
            if (step.Diagnose)
            {
                foreach (var _ in session.Encounter.GetEvidenceFrom(EvidenceSource.Dialogue)) shop.Talk();
                foreach (var item in session.Encounter.GetEvidenceFrom(EvidenceSource.Inspection)) shop.Inspect(item.Evidence);
                recipe = ConnectBySign(session.Ledger);
                if (recipe == null) return Unplayable(seed, night, patron, "connecting the clues by sign unlocked no recipe");
            }
            if (recipe == null) return Unplayable(seed, night, patron, "no recipe to craft");

            flow.OpenBench();
            var bought = new List<string>();
            foreach (var missing in session.Crafter.GetAvailability(recipe).Missing)
            {
                for (int i = 0; i < missing.Count; i++)
                {
                    string message = flow.Buy(missing.Ingredient);
                    if (!message.StartsWith("Bought")) return Unplayable(seed, night, patron, message);
                    bought.Add(missing.Ingredient.DisplayName);
                }
            }

            var crafted = session.Craft(recipe);
            if (!crafted.Success) return Unplayable(seed, night, patron, crafted.Message);
            flow.Send();
            var report = session.Descent.LastReport;
            return new DemoNight(seed, night, true, patron, recipe.DisplayName, bought, report.Outcome, report.Summary,
                session.Encounter.Visit);
        }

        /// <summary>
        /// Connects the clues showing each sign, in the order the notebook lists the signs, and returns the first recipe
        /// a connection unlocks (null if none does).
        /// </summary>
        static RecipeDefinition ConnectBySign(KnowledgeLedger ledger)
        {
            foreach (var sign in ledger.GetSigns())
            {
                if (sign.Value.Count < 2) continue;
                var proposal = ledger.ProposeInsight(sign.Value);
                if (proposal.IsUnlocked && proposal.UnlockedRecipes.Count > 0) return proposal.UnlockedRecipes[0];
            }
            return null;
        }

        static DemoNight Unplayable(int seed, int night, string patron, string why) =>
            new DemoNight(seed, night, false, patron, string.Empty, new string[0], PatronOutcome.Died, why);

        /// <summary>A save store that starts empty and keeps nothing, so demo runs never touch the real profile.</summary>
        sealed class DiscardSaveStore : ISaveStore
        {
            public bool TryRead(out string text)
            {
                text = null;
                return false;
            }

            public bool TryWrite(string text) => true;
        }
    }
}
