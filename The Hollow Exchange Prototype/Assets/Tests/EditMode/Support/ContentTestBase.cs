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

        protected static IngredientAmount Amt(IngredientDefinition ingredient, int count)
        {
            return new IngredientAmount(ingredient, count);
        }

        protected TagDefinition MakeTag(string id)
        {
            var o = ScriptableObject.CreateInstance<TagDefinition>();
            o.Setup(id, id, id + " tag");
            Created.Add(o);
            return o;
        }

        protected IngredientDefinition MakeIngredient(string id, int price, int durability = 0, int chemical = 0, int stability = 0)
        {
            var o = ScriptableObject.CreateInstance<IngredientDefinition>();
            o.Setup(id, id, price, new[]
            {
                new StatValue(StatType.Durability, durability),
                new StatValue(StatType.ChemicalResistance, chemical),
                new StatValue(StatType.Stability, stability)
            });
            Created.Add(o);
            return o;
        }

        protected EvidenceDefinition MakeEvidence(string id, EvidenceSource source = EvidenceSource.Inspection,
            TagDefinition[] tags = null, bool optional = false, bool noise = false)
        {
            var o = ScriptableObject.CreateInstance<EvidenceDefinition>();
            o.Setup(id, id, id + " description", tags, source, optional, noise);
            Created.Add(o);
            return o;
        }

        protected InsightDefinition MakeInsight(string id, InsightRule[] rules, CauseDefinition diagnoses = null)
        {
            var o = ScriptableObject.CreateInstance<InsightDefinition>();
            o.Setup(id, id, id + " description", rules, diagnoses);
            Created.Add(o);
            return o;
        }

        protected RecipeDefinition MakeRecipe(string id, InsightDefinition unlock, IngredientAmount[] ingredients,
            TagDefinition[] outputTags = null, IngredientDefinition makes = null, int makesCount = 1)
        {
            var o = ScriptableObject.CreateInstance<RecipeDefinition>();
            o.Setup(id, id, ingredients, outputTags, unlock, makes, makesCount);
            Created.Add(o);
            return o;
        }

        protected HazardDefinition MakeHazard(string id, StatType stat, int threshold)
        {
            var o = ScriptableObject.CreateInstance<HazardDefinition>();
            o.Setup(id, id, stat, threshold, id + " flavour");
            Created.Add(o);
            return o;
        }

        protected CauseDefinition MakeCause(string id, EvidenceDefinition[] core, EvidenceDefinition[] optional,
            InsightDefinition diagnosis, HazardDefinition room, HazardDefinition deepRoom, EvidenceDefinition failureClue,
            TagDefinition discoveryTag = null, EvidenceDefinition discovery = null)
        {
            var o = ScriptableObject.CreateInstance<CauseDefinition>();
            o.Setup(id, id, core, optional, diagnosis, room, deepRoom, failureClue, discoveryTag, discovery);
            Created.Add(o);
            return o;
        }

        protected PatronTemplate MakePatron(string id, CauseDefinition[] causes, DialogueLine[] lines = null,
            int reward = 60, int resolve = 3)
        {
            var o = ScriptableObject.CreateInstance<PatronTemplate>();
            o.Setup(id, id, "archetype", "gear", id + " problem", causes, reward, resolve, lines);
            Created.Add(o);
            return o;
        }

        protected BoonDefinition MakeBoon(string id, BoonEffectType effect, int magnitude = 1,
            IngredientDefinition ingredient = null, bool stackable = true)
        {
            var o = ScriptableObject.CreateInstance<BoonDefinition>();
            o.Setup(id, id, id + " description", effect, magnitude, ingredient, stackable);
            Created.Add(o);
            return o;
        }

        protected UnlockDefinition MakeUnlock(string id, UnlockEffectType effect, int magnitude = 0, int cost = 5,
            BoonDefinition boon = null, PatronTemplate patron = null)
        {
            var o = ScriptableObject.CreateInstance<UnlockDefinition>();
            o.Setup(id, id, id + " description", cost, effect, magnitude, boon, patron);
            Created.Add(o);
            return o;
        }

        protected RunDefinition MakeRun(string id)
        {
            var o = ScriptableObject.CreateInstance<RunDefinition>();
            o.SetIdentity(id, id);
            Created.Add(o);
            return o;
        }
    }
}
