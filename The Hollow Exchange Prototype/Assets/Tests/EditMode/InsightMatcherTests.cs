using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class InsightMatcherTests : ContentTestBase
    {
        TagDefinition chem, res, blue;
        EvidenceDefinition pit, strap, crack, residue, dust, scuffed;
        InsightDefinition chemicalDamage, mineralAffinity;

        [SetUp]
        public void SetUp()
        {
            chem = MakeTag("chemical");
            res = MakeTag("resonance");
            blue = MakeTag("blue");

            pit = MakeEvidence("pitting", EvidenceSource.Inspection, new[] { chem });
            strap = MakeEvidence("strap_decay", EvidenceSource.Inspection, new[] { chem });
            crack = MakeEvidence("hairline_cracks", EvidenceSource.Inspection, new[] { res });
            residue = MakeEvidence("blue_residue", EvidenceSource.Inspection, new[] { chem, blue });
            dust = MakeEvidence("blue_dust", EvidenceSource.Inspection, new[] { res, blue });
            scuffed = MakeEvidence("scuffed_leather", EvidenceSource.Inspection, null, noise: true);

            chemicalDamage = MakeInsight("chemical_damage", new[] { new InsightRule(chem, 2) });
            mineralAffinity = MakeInsight("mineral_affinity",
                new[] { new InsightRule(blue, 1), new InsightRule(new[] { chem, res }, 1) });
        }

        [Test]
        public void ChemicalDamageNeedsTwoChemicalClues()
        {
            Assert.IsFalse(chemicalDamage.IsSatisfiedBy(new[] { pit }));
            Assert.IsTrue(chemicalDamage.IsSatisfiedBy(new[] { pit, strap }));
            Assert.IsFalse(chemicalDamage.IsSatisfiedBy(new[] { pit, crack }));
        }

        [Test]
        public void ExtraEvidenceAndNoiseDoNotPreventAMatch()
        {
            Assert.IsTrue(chemicalDamage.IsSatisfiedBy(new[] { pit, strap, scuffed, crack }));
        }

        [Test]
        public void DuplicatesCountOnce()
        {
            Assert.IsFalse(chemicalDamage.IsSatisfiedBy(new[] { pit, pit }));
            Assert.IsTrue(chemicalDamage.IsSatisfiedBy(new[] { pit, pit, strap }));
        }

        [Test]
        public void NullsAreIgnored()
        {
            Assert.IsTrue(chemicalDamage.IsSatisfiedBy(new[] { pit, null, strap }));
            Assert.IsFalse(chemicalDamage.IsSatisfiedBy(null));
        }

        [Test]
        public void OrderDoesNotMatter()
        {
            Assert.IsTrue(chemicalDamage.IsSatisfiedBy(new[] { strap, pit }));
        }

        [Test]
        public void OneClueCannotMeetTwoRulesByItself()
        {
            Assert.IsFalse(mineralAffinity.IsSatisfiedBy(new[] { residue })); // Blue and Chemical, but only one clue
        }

        [Test]
        public void MineralAffinityNeedsABlueClueAndAnotherClue()
        {
            Assert.IsTrue(mineralAffinity.IsSatisfiedBy(new[] { residue, pit }));
            Assert.IsTrue(mineralAffinity.IsSatisfiedBy(new[] { dust, crack }));
            Assert.IsTrue(mineralAffinity.IsSatisfiedBy(new[] { dust, residue }));
            Assert.IsFalse(mineralAffinity.IsSatisfiedBy(new[] { pit, strap })); // nothing blue
        }

        [Test]
        public void MatchingTriesOtherAssignmentsWhenTheFirstChoiceBlocksIt()
        {
            // Rule 1 needs Blue, rule 2 needs Chemical. 'both' could serve either rule, 'blueOnly' only the first.
            var both = MakeEvidence("both", EvidenceSource.Inspection, new[] { chem, blue });
            var blueOnly = MakeEvidence("blue_only", EvidenceSource.Inspection, new[] { blue });
            var insight = MakeInsight("needs_both", new[] { new InsightRule(blue, 1), new InsightRule(chem, 1) });

            Assert.IsTrue(insight.IsSatisfiedBy(new[] { both, blueOnly })); // blueOnly must take rule 1, both takes rule 2
        }

        [Test]
        public void AnInsightWithNoRulesIsNeverSatisfied()
        {
            var empty = MakeInsight("empty", new InsightRule[0]);
            Assert.IsFalse(empty.IsSatisfiedBy(new[] { pit, strap }));
        }
    }
}
