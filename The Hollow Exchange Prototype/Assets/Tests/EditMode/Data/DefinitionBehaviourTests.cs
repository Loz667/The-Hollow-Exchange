using NUnit.Framework;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class DefinitionBehaviourTests : ContentTestBase
    {
        [Test]
        public void IngredientStatsAreSummedPerStat()
        {
            var o = UnityEngine.ScriptableObject.CreateInstance<IngredientDefinition>();
            Created.Add(o);
            o.Setup("multi", "Multi", 1, new[]
            {
                new StatValue(StatType.Durability, 20), new StatValue(StatType.Durability, 20), new StatValue(StatType.Stability, 5)
            });

            Assert.AreEqual(40, o.GetStat(StatType.Durability));
            Assert.AreEqual(5, o.GetStat(StatType.Stability));
            Assert.AreEqual(0, o.GetStat(StatType.ChemicalResistance));
        }

        [Test]
        public void EvidenceReportsItsTags()
        {
            var chem = MakeTag("chemical");
            var blue = MakeTag("blue");
            var other = MakeTag("resonance");
            var evidence = MakeEvidence("residue", EvidenceSource.Inspection, new[] { chem, blue });

            Assert.IsTrue(evidence.HasTag(chem));
            Assert.IsFalse(evidence.HasTag(other));
            Assert.IsTrue(evidence.HasAnyTag(new[] { other, blue }));
            Assert.IsFalse(evidence.HasAnyTag(new[] { other }));
            Assert.IsFalse(evidence.HasAnyTag(null));
        }

        [Test]
        public void PatronFindsItsDialogueLineForEvidence()
        {
            var chem = MakeTag("chemical");
            var strap = MakeEvidence("strap_decay", EvidenceSource.Dialogue, new[] { chem });
            var pitting = MakeEvidence("pitting", EvidenceSource.Inspection, new[] { chem });
            var patron = MakePatron("mara", new CauseDefinition[0], new[] { new DialogueLine(strap, "They rotted overnight.") });

            Assert.IsTrue(patron.TryGetLine(strap, out var line));
            Assert.AreEqual("They rotted overnight.", line);
            Assert.IsFalse(patron.TryGetLine(pitting, out _));
            Assert.IsFalse(patron.TryGetLine(null, out _));
        }

        [Test]
        public void NewStatsCanBeAddedWithoutBreakingExistingValues()
        {
            Assert.AreEqual(0, (int)StatType.Durability);
            Assert.AreEqual(1, (int)StatType.ChemicalResistance);
            Assert.AreEqual(2, (int)StatType.Stability);
        }
    }
}
