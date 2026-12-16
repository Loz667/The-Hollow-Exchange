using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// A piece of gear made by the Crafter. Each stat is the sum of its ingredients' stats (ingredient value times
    /// count), capped to 0..100. Every StatType is present, with 0 if no ingredient provides it. Immutable.
    /// </summary>
    public sealed class CraftedItem
    {
        /// <summary>Lowest value a crafted stat can have.</summary>
        public const int MinStat = 0;

        /// <summary>Highest value a crafted stat can have.</summary>
        public const int MaxStat = 100;

        readonly IngredientAmount[] ingredients;
        readonly TagDefinition[] outputTags;
        readonly StatValue[] stats;

        CraftedItem(RecipeDefinition recipe, IngredientAmount[] ingredients, TagDefinition[] outputTags, StatValue[] stats)
        {
            Recipe = recipe;
            this.ingredients = ingredients;
            this.outputTags = outputTags;
            this.stats = stats;
        }

        public RecipeDefinition Recipe { get; }

        /// <summary>The ingredients consumed to make it.</summary>
        public IReadOnlyList<IngredientAmount> Ingredients => ingredients;

        /// <summary>Tags copied from the recipe (e.g. Reactive).</summary>
        public IReadOnlyList<TagDefinition> OutputTags => outputTags;

        /// <summary>One entry per StatType, in enum order.</summary>
        public IReadOnlyList<StatValue> Stats => stats;

        public int GetStat(StatType stat)
        {
            foreach (var s in stats)
                if (s.Stat == stat) return s.Value;
            return 0;
        }

        public bool HasTag(TagDefinition tag)
        {
            return tag != null && Array.IndexOf(outputTags, tag) >= 0;
        }

        /// <summary>
        /// What a gear recipe would make from its listed ingredients, without crafting anything (the recipe book shows
        /// it). Null for no recipe or an ingredient recipe.
        /// </summary>
        public static CraftedItem Preview(RecipeDefinition recipe)
        {
            if (recipe == null || recipe.MakesIngredient) return null;
            return Create(recipe, recipe.RequiredIngredients);
        }

        /// <summary>Builds the item from a recipe and the ingredients used. Does not touch any inventory.</summary>
        internal static CraftedItem Create(RecipeDefinition recipe, IReadOnlyList<IngredientAmount> used)
        {
            var statTypes = (StatType[])Enum.GetValues(typeof(StatType));
            var statValues = new StatValue[statTypes.Length];
            for (int i = 0; i < statTypes.Length; i++)
            {
                long total = 0;
                foreach (var entry in used)
                    if (entry.Ingredient != null) total += (long)entry.Ingredient.GetStat(statTypes[i]) * entry.Count;
                statValues[i] = new StatValue(statTypes[i], (int)Math.Max(MinStat, Math.Min(MaxStat, total)));
            }

            var ingredientCopy = new IngredientAmount[used.Count];
            for (int i = 0; i < used.Count; i++) ingredientCopy[i] = used[i];

            var tags = new List<TagDefinition>();
            foreach (var tag in recipe.OutputTags)
                if (tag != null) tags.Add(tag);

            return new CraftedItem(recipe, ingredientCopy, tags.ToArray(), statValues);
        }
    }
}
