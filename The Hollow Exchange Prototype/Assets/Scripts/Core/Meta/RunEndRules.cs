using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>Pure rules used at run end: Renown and the soft-lock check.</summary>
    public static class RunEndRules
    {
        /// <summary>The sum of the patrons' Renown contributions, plus RenownVictoryBonus on a Victory.</summary>
        public static int Renown(RunDefinition run, IReadOnlyList<PatronResult> history, RunOutcome outcome)
        {
            long total = 0;
            if (history != null)
                foreach (var result in history)
                    if (result != null) total += Math.Max(0, result.RenownContribution);
            if (outcome == RunOutcome.Victory) total += Math.Max(0, run.RenownVictoryBonus);
            return (int)Math.Min(int.MaxValue, total);
        }

        /// <summary>
        /// True if no unlocked gear recipe can be made: for each one, the ingredients the inventory is short of must
        /// be ones the vendor sells (the base ingredient or the roster), priced at the lowest multiplier with the
        /// discount applied, or refined ingredients an unlocked ingredient recipe makes from such ingredients (priced
        /// as its inputs, one level deep); that total must fit the gold. False as soon as one recipe passes.
        /// </summary>
        public static bool IsSoftLocked(RunDefinition run, KnowledgeLedger ledger, Inventory inventory, int gold,
            int discountPercent)
        {
            int cheapestMultiplier = int.MaxValue;
            foreach (int percent in SupplierPricing.MultiplierPercents)
                cheapestMultiplier = Math.Min(cheapestMultiplier, percent);

            foreach (var recipe in run.Recipes)
            {
                if (recipe == null || recipe.MakesIngredient || !ledger.IsRecipeUnlocked(recipe)) continue;
                if (CostToComplete(run, ledger, recipe, inventory, cheapestMultiplier, discountPercent, out long cost) && cost <= gold)
                    return false;
            }
            return true;
        }

        static bool CostToComplete(RunDefinition run, KnowledgeLedger ledger, RecipeDefinition recipe, Inventory inventory,
            int multiplier, int discountPercent, out long cost)
        {
            cost = 0;
            var stillOwned = new Dictionary<IngredientDefinition, int>();
            foreach (var pair in Combine(recipe.RequiredIngredients))
            {
                int shortBy = pair.Value - Take(inventory, stillOwned, pair.Key, pair.Value);
                if (shortBy <= 0) continue;

                if (CanEverBuy(run, pair.Key))
                {
                    cost += (long)shortBy * SupplierPricing.ComputePrice(pair.Key.BasePrice, multiplier, discountPercent);
                    continue;
                }

                var maker = FindMaker(run, ledger, pair.Key);
                if (maker == null) return false;
                int crafts = (shortBy + maker.OutputCount - 1) / maker.OutputCount;
                foreach (var input in Combine(maker.RequiredIngredients))
                {
                    int inputShort = input.Value * crafts - Take(inventory, stillOwned, input.Key, input.Value * crafts);
                    if (inputShort <= 0) continue;
                    if (!CanEverBuy(run, input.Key)) return false;
                    cost += (long)inputShort * SupplierPricing.ComputePrice(input.Key.BasePrice, multiplier, discountPercent);
                }
            }
            return true;
        }

        /// <summary>Uses up to wanted of what the inventory holds (minus what earlier lines already used); returns how many.</summary>
        static int Take(Inventory inventory, Dictionary<IngredientDefinition, int> used, IngredientDefinition ingredient, int wanted)
        {
            used.TryGetValue(ingredient, out int already);
            int available = Math.Max(0, inventory.Count(ingredient) - already);
            int taken = Math.Min(available, wanted);
            used[ingredient] = already + taken;
            return taken;
        }

        static Dictionary<IngredientDefinition, int> Combine(IReadOnlyList<IngredientAmount> entries)
        {
            var needed = new Dictionary<IngredientDefinition, int>();
            foreach (var entry in entries)
            {
                if (entry.Ingredient == null || entry.Count < 1) continue;
                needed.TryGetValue(entry.Ingredient, out int count);
                needed[entry.Ingredient] = count + entry.Count;
            }
            return needed;
        }

        static RecipeDefinition FindMaker(RunDefinition run, KnowledgeLedger ledger, IngredientDefinition ingredient)
        {
            foreach (var recipe in run.Recipes)
                if (recipe != null && recipe.OutputIngredient == ingredient && recipe.OutputCount > 0 && ledger.IsRecipeUnlocked(recipe))
                    return recipe;
            return null;
        }

        static bool CanEverBuy(RunDefinition run, IngredientDefinition ingredient)
        {
            if (ingredient == run.BaseIngredient) return true;
            foreach (var stocked in run.SupplierIngredients)
                if (stocked == ingredient) return true;
            return false;
        }
    }
}
