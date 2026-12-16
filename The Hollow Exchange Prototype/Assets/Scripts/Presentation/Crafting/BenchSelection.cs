using System;
using System.Collections.Generic;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The ingredients the player has laid out on the bench's work surface. Plain C#; presentation state only:
    /// nothing leaves the inventory until the shop assembles the selection (ShopFlow.Assemble). An ingredient can be
    /// laid out only as many times as the inventory holds it.
    /// </summary>
    public sealed class BenchSelection
    {
        readonly List<IngredientDefinition> laidOut = new List<IngredientDefinition>();

        /// <summary>Raised whenever the selection changes.</summary>
        public event Action OnChanged;

        /// <summary>Each ingredient laid out, in the order it was laid out (repeats for counts above one).</summary>
        public IReadOnlyList<IngredientDefinition> Items => laidOut;

        public bool IsEmpty => laidOut.Count == 0;

        /// <summary>How many of this ingredient are laid out.</summary>
        public int CountOf(IngredientDefinition ingredient)
        {
            int count = 0;
            foreach (var item in laidOut) if (item == ingredient) count++;
            return count;
        }

        /// <summary>The selection as amounts, one per ingredient, in first-laid-out order.</summary>
        public IReadOnlyList<IngredientAmount> AsAmounts()
        {
            var amounts = new List<IngredientAmount>();
            foreach (var item in laidOut)
            {
                int index = amounts.FindIndex(a => a.Ingredient == item);
                if (index < 0) amounts.Add(new IngredientAmount(item, 1));
                else amounts[index] = new IngredientAmount(item, amounts[index].Count + 1);
            }
            return amounts;
        }

        /// <summary>Lays out one more of the ingredient. Returns a message; refuses if the inventory has no more.</summary>
        public string Add(IngredientDefinition ingredient, Inventory inventory)
        {
            if (ingredient == null || inventory == null) return string.Empty;
            int owned = inventory.Count(ingredient);
            if (owned == 0) return "You have no " + ingredient.DisplayName + ". The vendor sells raw ingredients; refined ones are made here.";
            if (CountOf(ingredient) >= owned) return "All your " + ingredient.DisplayName + " is already on the bench.";
            laidOut.Add(ingredient);
            OnChanged?.Invoke();
            return string.Empty;
        }

        /// <summary>Takes one of the ingredient off the work surface.</summary>
        public void Remove(IngredientDefinition ingredient)
        {
            int index = laidOut.LastIndexOf(ingredient);
            if (index < 0) return;
            laidOut.RemoveAt(index);
            OnChanged?.Invoke();
        }

        public void Clear()
        {
            if (laidOut.Count == 0) return;
            laidOut.Clear();
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Clears the work surface and lays out a recipe's ingredients, as many as the inventory holds. Returns what
        /// is still missing (empty if everything is laid out).
        /// </summary>
        public IReadOnlyList<IngredientAmount> LayOut(RecipeDefinition recipe, Inventory inventory)
        {
            laidOut.Clear();
            var missing = new List<IngredientAmount>();
            if (recipe != null && inventory != null)
            {
                foreach (var entry in recipe.RequiredIngredients)
                {
                    if (entry.Ingredient == null) continue;
                    int have = inventory.Count(entry.Ingredient) - CountOf(entry.Ingredient);
                    int lay = Math.Max(0, Math.Min(have, entry.Count));
                    for (int i = 0; i < lay; i++) laidOut.Add(entry.Ingredient);
                    if (lay < entry.Count) missing.Add(new IngredientAmount(entry.Ingredient, entry.Count - lay));
                }
            }
            OnChanged?.Invoke();
            return missing;
        }

        /// <summary>Drops anything the inventory no longer holds enough of (after buying, crafting or a new night).</summary>
        public void Trim(Inventory inventory)
        {
            if (inventory == null) { Clear(); return; }
            bool changed = false;
            for (int i = laidOut.Count - 1; i >= 0; i--)
            {
                var item = laidOut[i];
                if (CountOf(item) <= inventory.Count(item)) continue;
                laidOut.RemoveAt(i);
                changed = true;
            }
            if (changed) OnChanged?.Invoke();
        }
    }
}
