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
        /// True if no unlocked recipe can be made: for each one, the ingredients the inventory is short of must be
        /// ones the supplier can ever stock (the base ingredient or the roster), priced at the lowest multiplier with
        /// the discount applied, and that total must fit the gold. False as soon as one recipe passes.
        /// </summary>
        public static bool IsSoftLocked(RunDefinition run, KnowledgeLedger ledger, Inventory inventory, int gold,
            int discountPercent)
        {
            int cheapestMultiplier = int.MaxValue;
            foreach (int percent in SupplierPricing.MultiplierPercents)
                cheapestMultiplier = Math.Min(cheapestMultiplier, percent);

            foreach (var recipe in run.Recipes)
            {
                if (recipe == null || !ledger.IsRecipeUnlocked(recipe)) continue;
                if (CostToComplete(run, recipe, inventory, cheapestMultiplier, discountPercent, out long cost) && cost <= gold)
                    return false;
            }
            return true;
        }

        static bool CostToComplete(RunDefinition run, RecipeDefinition recipe, Inventory inventory, int multiplier,
            int discountPercent, out long cost)
        {
            cost = 0;
            var needed = new Dictionary<IngredientDefinition, int>();
            foreach (var entry in recipe.RequiredIngredients)
            {
                if (entry.Ingredient == null || entry.Count < 1) continue;
                needed.TryGetValue(entry.Ingredient, out int count);
                needed[entry.Ingredient] = count + entry.Count;
            }

            foreach (var pair in needed)
            {
                int shortBy = pair.Value - inventory.Count(pair.Key);
                if (shortBy <= 0) continue;
                if (!CanEverBuy(run, pair.Key)) return false;
                cost += (long)shortBy * SupplierPricing.ComputePrice(pair.Key.BasePrice, multiplier, discountPercent);
            }
            return true;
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
