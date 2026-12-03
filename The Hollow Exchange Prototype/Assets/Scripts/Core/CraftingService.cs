using System;
using System.Collections.Generic;
using System.Linq;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Turns ingredients into items. Crafting costs no gold (ingredients were already bought).
    /// A craft is all-or-nothing: if anything is wrong, nothing is consumed. Plain C#.
    /// </summary>
    public sealed class CraftingService
    {
        readonly Inventory inventory;
        readonly KnowledgeLedger knowledge;
        readonly List<RecipeDefinition> recipes = new List<RecipeDefinition>();

        /// <summary>Raised after a successful craft.</summary>
        public event Action<CraftedItem> OnItemCrafted;

        /// <param name="recipes">Every recipe in the run, in the order they should be listed. Nulls and duplicates are ignored.</param>
        public CraftingService(Inventory inventory, KnowledgeLedger knowledge, IEnumerable<RecipeDefinition> recipes)
        {
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));

            if (recipes == null) return;
            foreach (var recipe in recipes)
                if (recipe != null && !this.recipes.Contains(recipe)) this.recipes.Add(recipe);
        }

        /// <summary>Crafts a recipe using exactly the ingredients it requires.</summary>
        public CraftResult Craft(RecipeDefinition recipe)
        {
            if (recipe == null) return CraftResult.Failed(CraftFailure.InvalidRecipe, "No recipe given.");
            return Craft(recipe, recipe.RequiredIngredients);
        }

        /// <summary>
        /// Crafts a recipe with the ingredients the player selected. The selection must match the recipe,
        /// the recipe must be unlocked and every selected ingredient must be in stock.
        /// </summary>
        public CraftResult Craft(RecipeDefinition recipe, IReadOnlyList<IngredientAmount> selected)
        {
            if (recipe == null)
                return CraftResult.Failed(CraftFailure.InvalidRecipe, "No recipe given.");

            if (!knowledge.IsRecipeUnlocked(recipe))
                return CraftResult.Failed(CraftFailure.RecipeLocked, "You haven't worked out how to make " + recipe.DisplayName + " yet.");

            if (!MatchesRecipe(recipe, selected, out var used))
                return CraftResult.Failed(CraftFailure.IngredientMismatch,
                    recipe.DisplayName + " needs: " + Describe(recipe.RequiredIngredients) + ".");

            var missing = GetMissing(used);
            if (missing.Count > 0)
                return CraftResult.Failed(CraftFailure.MissingIngredients, "Missing: " + Describe(missing) + ".", missing);

            // Cannot fail: availability was verified above.
            foreach (var amount in used) inventory.Remove(amount.Ingredient, amount.Count);

            var item = new CraftedItem(recipe, used);
            OnItemCrafted?.Invoke(item);
            return CraftResult.Succeeded(item);
        }

        /// <summary>Total BasePrice of a recipe's ingredients (0 for null).</summary>
        public int GetCost(RecipeDefinition recipe)
        {
            if (recipe == null) return 0;
            long total = 0;
            foreach (var amount in recipe.RequiredIngredients)
                if (amount.Ingredient != null && amount.Count > 0) total += (long)amount.Ingredient.BasePrice * amount.Count;
            return (int)Math.Min(total, int.MaxValue);
        }

        /// <summary>
        /// Every recipe in the catalogue with its status. Locked takes priority: a locked recipe is
        /// reported Locked even if the player owns all its ingredients.
        /// </summary>
        public IReadOnlyList<RecipeAvailability> GetAvailableRecipes()
        {
            var result = new List<RecipeAvailability>();
            foreach (var recipe in recipes)
            {
                int cost = GetCost(recipe);

                if (!knowledge.IsRecipeUnlocked(recipe))
                {
                    result.Add(new RecipeAvailability(recipe, RecipeStatus.Locked, cost, recipe.UnlockInsight, null));
                    continue;
                }

                // A recipe with invalid ingredient data (flagged by the validator) is never Available.
                bool valid = TryNormalize(recipe.RequiredIngredients, out var required);
                var missing = valid ? GetMissing(required) : new List<IngredientAmount>();
                var status = !valid || missing.Count > 0 ? RecipeStatus.MissingIngredients : RecipeStatus.Available;
                result.Add(new RecipeAvailability(recipe, status, cost, null, missing));
            }
            return result;
        }

        // ---------- internals ----------

        /// <summary>
        /// EXTENSION POINT: ingredient substitution.
        /// Today a selection must match the recipe exactly: same ingredients, same counts.
        /// To support substitutes later (e.g. any ingredient with a given tag), change only this method:
        /// let it accept a selection that satisfies the recipe by some other rule, and return the
        /// ingredients actually used. Craft, GetMissing and CraftedItem already work from "used".
        /// </summary>
        bool MatchesRecipe(RecipeDefinition recipe, IReadOnlyList<IngredientAmount> selected, out List<IngredientAmount> used)
        {
            if (!TryNormalize(selected, out used)) return false;
            if (!TryNormalize(recipe.RequiredIngredients, out var required)) return false;
            if (required.Count != used.Count) return false;

            foreach (var need in required)
                if (CountOf(used, need.Ingredient) != need.Count) return false;
            return true;
        }

        /// <summary>
        /// Merges duplicate entries and rejects bad data. Returns false for a null or empty list,
        /// a missing ingredient, or a count below 1.
        /// </summary>
        static bool TryNormalize(IReadOnlyList<IngredientAmount> amounts, out List<IngredientAmount> result)
        {
            result = new List<IngredientAmount>();
            if (amounts == null || amounts.Count == 0) return false;

            var position = new Dictionary<IngredientDefinition, int>();
            foreach (var amount in amounts)
            {
                if (amount.Ingredient == null || amount.Count < 1) return false;

                if (position.TryGetValue(amount.Ingredient, out int index))
                {
                    int merged = (int)Math.Min((long)result[index].Count + amount.Count, int.MaxValue);
                    result[index] = new IngredientAmount(amount.Ingredient, merged);
                }
                else
                {
                    position[amount.Ingredient] = result.Count;
                    result.Add(amount);
                }
            }
            return true;
        }

        static int CountOf(List<IngredientAmount> amounts, IngredientDefinition ingredient)
        {
            foreach (var amount in amounts)
                if (amount.Ingredient == ingredient) return amount.Count;
            return 0;
        }

        List<IngredientAmount> GetMissing(List<IngredientAmount> needed)
        {
            var missing = new List<IngredientAmount>();
            foreach (var need in needed)
            {
                int shortfall = need.Count - inventory.Count(need.Ingredient);
                if (shortfall > 0) missing.Add(new IngredientAmount(need.Ingredient, shortfall));
            }
            return missing;
        }

        static string Describe(IEnumerable<IngredientAmount> amounts)
        {
            return string.Join(", ", amounts.Select(a => a.Count + "x " + (a.Ingredient == null ? "?" : a.Ingredient.DisplayName)));
        }
    }
}
