using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HollowExchange.Data;
using Object = UnityEngine.Object;

namespace HollowExchange.Tests
{
    /// <summary>Creates throwaway definitions for a test and destroys them afterwards.</summary>
    public abstract class ContentTestBase
    {
        protected readonly List<Object> Created = new List<Object>();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            foreach (var o in Created) Object.DestroyImmediate(o);
            Created.Clear();
        }

        protected IngredientDefinition MakeIngredient(string id, int price)
        {
            var o = ScriptableObject.CreateInstance<IngredientDefinition>();
            o.Setup(id, id, price, new[] { new StatValue(StatType.Durability, 10) });
            Created.Add(o);
            return o;
        }

        protected IngredientDefinition MakeIngredient(string id, int price, int durability, int chemicalResistance)
        {
            var o = ScriptableObject.CreateInstance<IngredientDefinition>();
            o.Setup(id, id, price, new[]
            {
                new StatValue(StatType.Durability, durability),
                new StatValue(StatType.ChemicalResistance, chemicalResistance)
            });
            Created.Add(o);
            return o;
        }

        protected EvidenceDefinition MakeEvidence(string id, bool optional = false)
        {
            var o = ScriptableObject.CreateInstance<EvidenceDefinition>();
            o.Setup(id, id, id + " description", optional);
            Created.Add(o);
            return o;
        }

        protected InsightDefinition MakeInsight(string id, EvidenceDefinition[] required,
            EvidenceDefinition[] additional = null, InsightDefinition upgrade = null)
        {
            var o = ScriptableObject.CreateInstance<InsightDefinition>();
            o.Setup(id, id, id + " description", required, additional, upgrade);
            Created.Add(o);
            return o;
        }

        protected RecipeDefinition MakeRecipe(string id, InsightDefinition unlock)
        {
            var ingredient = MakeIngredient(id + "_ingredient", 1);
            return MakeRecipeWith(id, unlock, new IngredientAmount(ingredient, 1));
        }

        protected RecipeDefinition MakeRecipeWith(string id, InsightDefinition unlock, params IngredientAmount[] ingredients)
        {
            var o = ScriptableObject.CreateInstance<RecipeDefinition>();
            o.Setup(id, id, ingredients, id + " item", unlock);
            Created.Add(o);
            return o;
        }

        protected CommissionDefinition MakeCommission(string id, StatWeight[] weights, OutcomeTier[] tiers,
            int baseReward = 60, EvidenceDefinition[] reportEvidence = null)
        {
            var o = ScriptableObject.CreateInstance<CommissionDefinition>();
            o.Setup(id, "Title " + id, "Mara", "Problem text", weights, tiers, baseReward, 2, reportEvidence, null);
            Created.Add(o);
            return o;
        }
    }
}
