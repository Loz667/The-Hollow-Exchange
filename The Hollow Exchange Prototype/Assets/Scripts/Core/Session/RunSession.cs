using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// One run: builds every run service on the shared state machine and offers one method per step of the night,
    /// so a UI (the debug harness now, the shop later) never moves the state machine itself. Each step returns a
    /// refusal if it is not allowed in the current state. Holds tonight's crafted item until the patron is sent
    /// (one item per night). Dispose it when the run is replaced so its services stop listening. Plain C#.
    ///
    /// Night flow: Begin (MetaHub -> NightStart), BeginInvestigation, GoToCrafting / BackToInvestigating, Send
    /// (-> RavenReport), GoToBoonPick, EndNight (-> NightEnd), then NextNight (-> NightStart) or FinishRun (-> RunEnd),
    /// and finally ReturnToHub (-> MetaHub).
    /// </summary>
    public sealed class RunSession : IDisposable
    {
        readonly GameStateMachine machine;
        readonly List<IDisposable> listeners = new List<IDisposable>();
        bool disposed;

        public RunSession(RunDefinition run, RunStartOptions options, int seed, GameStateMachine machine,
            ProfileService profiles)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (options == null) throw new ArgumentNullException(nameof(options));
            this.machine = machine ?? throw new ArgumentNullException(nameof(machine));
            if (profiles == null) throw new ArgumentNullException(nameof(profiles));

            Run = run;
            Seed = seed;
            State = RunState.Create(run, seed, options.StartingGold);
            Economy = new Economy(State);
            Inventory = new Inventory(run.StartingInventory);
            Ledger = new KnowledgeLedger(run, options.RecognisedInsights);
            Supplier = new Supplier(State, Economy, Inventory, machine);
            Crafter = new Crafter(run, Inventory, Ledger, Supplier);
            Patrons = new PatronService(State, machine, options.PatronPool);
            Descent = new DescentService(State, Economy, Ledger);
            Boons = new BoonService(State, Economy, Inventory, machine, options.BoonPool);
            NightEnd = new NightEndService(State, Economy, Inventory, Ledger, profiles, machine);
            listeners.AddRange(new IDisposable[] { Supplier, Patrons, Boons, NightEnd });
        }

        public RunDefinition Run { get; }
        public int Seed { get; }
        public RunState State { get; }
        public Economy Economy { get; }
        public Inventory Inventory { get; }
        public KnowledgeLedger Ledger { get; }
        public Supplier Supplier { get; }
        public Crafter Crafter { get; }
        public PatronService Patrons { get; }
        public DescentService Descent { get; }
        public BoonService Boons { get; }
        public NightEndService NightEnd { get; }

        public GameState CurrentState => machine.Current;

        /// <summary>Tonight's encounter, or null before the first night.</summary>
        public Encounter Encounter => Patrons.Current;

        /// <summary>The item crafted tonight and not sent yet, or null.</summary>
        public CraftedItem CraftedItem { get; private set; }

        public bool IsRunOver => NightEnd.IsRunOver;

        /// <summary>Starts the first night. The state machine must be in MetaHub.</summary>
        public StepResult Begin() => Move(GameState.MetaHub, GameState.NightStart, "The shop opens for the night.");

        public StepResult BeginInvestigation() => Move(GameState.NightStart, GameState.Investigating, "Investigating.");

        public StepResult GoToCrafting() => Move(GameState.Investigating, GameState.Crafting, "At the bench.");

        public StepResult BackToInvestigating() => Move(GameState.Crafting, GameState.Investigating, "Back to the clues.");

        /// <summary>Collects a piece of tonight's evidence into the ledger. Allowed while investigating or crafting.</summary>
        public StepResult RevealEvidence(EvidenceDefinition evidence)
        {
            if (CurrentState != GameState.Investigating && CurrentState != GameState.Crafting)
                return StepResult.Fail("Evidence can only be revealed while the patron is in the shop.");
            if (Encounter == null || !Encounter.Contains(evidence))
                return StepResult.Fail("That is not part of tonight's encounter.");

            var outcome = Ledger.CollectEvidence(evidence);
            return outcome == EvidenceCollectOutcome.Collected
                ? StepResult.Ok("Found: " + evidence.DisplayName + ".")
                : StepResult.Fail(evidence.DisplayName + " is already in the notebook.");
        }

        /// <summary>
        /// Crafts at the bench, only while crafting. Gear: tonight's one item, only if no unsent item is waiting.
        /// Ingredient recipes: any number, any time at the bench; the output goes into the inventory.
        /// </summary>
        public CraftResult Craft(RecipeDefinition recipe)
        {
            return recipe == null
                ? CraftResult.Fail(CraftFailure.InvalidRecipe, "No recipe given.")
                : Craft(recipe, recipe.RequiredIngredients);
        }

        /// <summary>As Craft(recipe), from the ingredients the player laid out (they must be exactly the recipe's).</summary>
        public CraftResult Craft(RecipeDefinition recipe, IEnumerable<IngredientAmount> selectedIngredients)
        {
            if (CurrentState != GameState.Crafting)
                return CraftResult.Fail(CraftFailure.InvalidRecipe, "Crafting happens at the bench.");
            if (CraftedItem != null && (recipe == null || !recipe.MakesIngredient))
                return CraftResult.Fail(CraftFailure.InvalidRecipe,
                    "You already crafted " + CraftedItem.Recipe.DisplayName + " tonight. Send it first.");

            var result = Crafter.Craft(recipe, selectedIngredients);
            if (result.Success && result.Item != null) CraftedItem = result.Item;
            return result;
        }

        /// <summary>Sends tonight's patron with the crafted item and moves to RavenReport.</summary>
        public SendResult Send()
        {
            if (CurrentState != GameState.Crafting)
                return SendResult.Fail(SendFailure.NoEncounter, "The patron leaves from the bench, after crafting.");

            var result = Descent.Send(Encounter, CraftedItem);
            if (!result.Success) return result;

            CraftedItem = null;
            machine.TryTransition(GameState.RavenReport);
            return result;
        }

        public StepResult GoToBoonPick() => Move(GameState.RavenReport, GameState.BoonPick, "Choose a boon.");

        /// <summary>Ends the night: rent and the run-end checks happen on entering NightEnd.</summary>
        public StepResult EndNight() => Move(GameState.BoonPick, GameState.NightEnd, "The night ends.");

        /// <summary>Starts the next night. Refused once the run is over.</summary>
        public StepResult NextNight()
        {
            if (IsRunOver) return StepResult.Fail("The run is over.");
            return Move(GameState.NightEnd, GameState.NightStart, "Night " + State.NightNumber + " begins.");
        }

        /// <summary>Moves to RunEnd. Only once the run is over.</summary>
        public StepResult FinishRun()
        {
            if (!IsRunOver) return StepResult.Fail("The run is not over yet.");
            return Move(GameState.NightEnd, GameState.RunEnd, "The run ends: " + NightEnd.Outcome + ".");
        }

        /// <summary>Goes back to the meta hub after RunEnd. Dispose the session afterwards.</summary>
        public StepResult ReturnToHub() => Move(GameState.RunEnd, GameState.MetaHub, "Back at the hub.");

        /// <summary>Stops every run service listening to the state machine. Safe to call twice.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var listener in listeners) listener.Dispose();
        }

        StepResult Move(GameState from, GameState to, string message)
        {
            if (disposed) return StepResult.Fail("This run has been closed.");
            if (CurrentState != from) return StepResult.Fail("Not now: the game is in " + CurrentState + ".");
            return machine.TryTransition(to) ? StepResult.Ok(message) : StepResult.Fail("Cannot go to " + to + ".");
        }
    }
}
