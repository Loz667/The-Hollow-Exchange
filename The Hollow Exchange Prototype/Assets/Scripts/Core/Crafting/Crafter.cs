using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Turns ingredients into gear, or (ingredient recipes) into a refined ingredient added to the inventory. Checks,
    /// in order: the recipe is in the run, it is unlocked in the ledger, the selection matches the recipe, the
    /// inventory holds enough (and, for an ingredient recipe, can take the output). Only when every check passes are
    /// the ingredients removed, so a refusal changes nothing. Also reports each recipe's status and previews its cost
    /// at tonight's supplier prices. Plain C#; it does not hold on to crafted items.
    /// </summary>
    public sealed class Crafter
    {
        readonly RunDefinition run;
        readonly Inventory inventory;
        readonly KnowledgeLedger ledger;
        readonly Supplier supplier;

        /// <summary>Raised after gear is crafted, once the ingredients have been removed.</summary>
        public event Action<CraftedItem> OnItemCrafted;

        /// <summary>Raised after an ingredient recipe adds its output to the inventory.</summary>
        public event Action<IngredientDefinition, int> OnIngredientMade;

        public Crafter(RunDefinition run, Inventory inventory, KnowledgeLedger ledger, Supplier supplier)
        {
            this.run = run ? run : throw new ArgumentNullException(nameof(run));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.supplier = supplier ?? throw new ArgumentNullException(nameof(supplier));
        }

        /// <summary>Crafts the recipe with exactly its own ingredients.</summary>
        public CraftResult Craft(RecipeDefinition recipe)
        {
            return recipe == null
                ? CraftResult.Fail(CraftFailure.InvalidRecipe, "No recipe given.")
                : Craft(recipe, recipe.RequiredIngredients);
        }

        /// <summary>
        /// Crafts the recipe from the player's selection, which must be the recipe's ingredients and counts in any
        /// order (entries for the same ingredient are added together).
        /// </summary>
        public CraftResult Craft(RecipeDefinition recipe, IEnumerable<IngredientAmount> selectedIngredients)
        {
            if (recipe == null) return CraftResult.Fail(CraftFailure.InvalidRecipe, "No recipe given.");
            if (!IsInRun(recipe))
                return CraftResult.Fail(CraftFailure.InvalidRecipe, recipe.DisplayName + " is not a recipe in this run.");
            if (!ledger.IsRecipeUnlocked(recipe))
                return CraftResult.Fail(CraftFailure.Locked,
                    recipe.DisplayName + " is locked. Unlock " + recipe.UnlockInsight.DisplayName + " first.");

            var required = Combine(recipe.RequiredIngredients);
            if (!IsAcceptableSelection(required, selectedIngredients))
                return CraftResult.Fail(CraftFailure.WrongIngredients,
                    "Those are not the ingredients for " + recipe.DisplayName + ".");

            var missing = FindShortfalls(required);
            if (missing.Length > 0)
                return CraftResult.Fail(CraftFailure.MissingIngredients, DescribeShortfalls(missing), missing);

            if (recipe.MakesIngredient)
            {
                var canAdd = inventory.CanAdd(recipe.OutputIngredient, recipe.OutputCount);
                if (!canAdd.Success) return CraftResult.Fail(CraftFailure.InvalidRecipe, canAdd.Message);
            }

            foreach (var entry in required)
            {
                var removed = inventory.Remove(entry.Ingredient, entry.Count);
                if (!removed.Success)
                    throw new InvalidOperationException("Inventory refused an ingredient that was checked: " + removed.Message);
            }

            if (recipe.MakesIngredient)
            {
                var added = inventory.Add(recipe.OutputIngredient, recipe.OutputCount);
                if (!added.Success)
                    throw new InvalidOperationException("Inventory refused an ingredient that was checked: " + added.Message);
                OnIngredientMade?.Invoke(recipe.OutputIngredient, recipe.OutputCount);
                return CraftResult.Made(recipe.OutputIngredient, recipe.OutputCount);
            }

            var item = CraftedItem.Create(recipe, required);
            OnItemCrafted?.Invoke(item);
            return CraftResult.Crafted(item);
        }

        /// <summary>
        /// The first recipe in roster order (locked or not) whose ingredients the selection matches, or null. Used by
        /// the bench, where the player lays ingredients out and the recipe follows from them.
        /// </summary>
        public RecipeDefinition FindRecipeFor(IEnumerable<IngredientAmount> selectedIngredients)
        {
            if (selectedIngredients == null) return null;
            var selection = new List<IngredientAmount>(selectedIngredients);
            if (selection.Count == 0) return null;
            foreach (var recipe in run.Recipes)
                if (recipe != null && IsAcceptableSelection(Combine(recipe.RequiredIngredients), selection)) return recipe;
            return null;
        }

        /// <summary>The unlocked ingredient recipe that makes this ingredient, or null if none does.</summary>
        public RecipeDefinition FindRecipeMaking(IngredientDefinition ingredient)
        {
            if (ingredient == null) return null;
            foreach (var recipe in run.Recipes)
                if (recipe != null && recipe.OutputIngredient == ingredient && ledger.IsRecipeUnlocked(recipe)) return recipe;
            return null;
        }

        /// <summary>Every recipe in the run, in roster order, with its status. Null roster entries are skipped.</summary>
        public IReadOnlyList<RecipeAvailability> GetAvailableRecipes()
        {
            var result = new List<RecipeAvailability>();
            foreach (var recipe in run.Recipes)
                if (recipe != null) result.Add(GetAvailability(recipe));
            return result;
        }

        /// <summary>The status of one recipe. A recipe outside the run, or none, reports Locked with no insight.</summary>
        public RecipeAvailability GetAvailability(RecipeDefinition recipe)
        {
            if (recipe == null || !IsInRun(recipe))
                return new RecipeAvailability(recipe, RecipeStatus.Locked, null, new IngredientAmount[0]);

            var missing = FindShortfalls(Combine(recipe.RequiredIngredients));
            if (!ledger.IsRecipeUnlocked(recipe))
                return new RecipeAvailability(recipe, RecipeStatus.Locked, recipe.UnlockInsight, missing);

            var status = missing.Length > 0 ? RecipeStatus.MissingIngredients : RecipeStatus.Available;
            return new RecipeAvailability(recipe, status, null, missing);
        }

        /// <summary>The recipe's cost at tonight's supplier prices, including the supplier discount.</summary>
        public CostPreview PreviewCost(RecipeDefinition recipe)
        {
            var required = recipe == null ? new List<IngredientAmount>() : Combine(recipe.RequiredIngredients);
            var lines = new CostPreviewLine[required.Count];
            for (int i = 0; i < required.Count; i++)
            {
                var entry = required[i];
                bool stocked = supplier.TryGetPrice(entry.Ingredient, out int unitPrice);
                lines[i] = new CostPreviewLine(entry.Ingredient, entry.Count, inventory.Count(entry.Ingredient), stocked, unitPrice);
            }
            return new CostPreview(recipe, lines);
        }

        // ---------- EXTENSION POINT: ingredient substitution ----------
        // Substitution is NOT implemented (see the build prompt, Phase 6). Today a selection is acceptable only if it
        // is exactly the recipe's ingredients and counts. To add substitution, change only this method (for example,
        // accept an ingredient whose stats or tags stand in for a required one) and have Craft build the item and
        // consume from the accepted selection instead of the recipe's list.
        static bool IsAcceptableSelection(List<IngredientAmount> required, IEnumerable<IngredientAmount> selected)
        {
            if (selected == null) return false;
            foreach (var entry in selected)
                if (entry.Ingredient == null || entry.Count < 1) return false;

            var chosen = Combine(selected);
            if (chosen.Count != required.Count) return false;
            foreach (var need in required)
                if (CountOf(chosen, need.Ingredient) != need.Count) return false;
            return true;
        }
        // ---------- end of extension point ----------

        bool IsInRun(RecipeDefinition recipe)
        {
            foreach (var candidate in run.Recipes)
                if (candidate == recipe) return true;
            return false;
        }

        IngredientAmount[] FindShortfalls(List<IngredientAmount> required)
        {
            var missing = new List<IngredientAmount>();
            foreach (var entry in required)
            {
                int owned = inventory.Count(entry.Ingredient);
                if (owned < entry.Count) missing.Add(new IngredientAmount(entry.Ingredient, entry.Count - owned));
            }
            return missing.ToArray();
        }

        /// <summary>Adds together entries for the same ingredient, keeping first-seen order. Skips empty entries.</summary>
        static List<IngredientAmount> Combine(IEnumerable<IngredientAmount> entries)
        {
            var result = new List<IngredientAmount>();
            foreach (var entry in entries)
            {
                if (entry.Ingredient == null || entry.Count < 1) continue;
                int index = result.FindIndex(e => e.Ingredient == entry.Ingredient);
                if (index < 0) result.Add(entry);
                else result[index] = new IngredientAmount(entry.Ingredient, result[index].Count + entry.Count);
            }
            return result;
        }

        static int CountOf(List<IngredientAmount> entries, IngredientDefinition ingredient)
        {
            foreach (var entry in entries)
                if (entry.Ingredient == ingredient) return entry.Count;
            return 0;
        }

        static string DescribeShortfalls(IngredientAmount[] missing)
        {
            var parts = new string[missing.Length];
            for (int i = 0; i < missing.Length; i++)
                parts[i] = missing[i].Count + " " + missing[i].Ingredient.DisplayName;
            return "Missing " + string.Join(", ", parts) + ".";
        }
    }
}
