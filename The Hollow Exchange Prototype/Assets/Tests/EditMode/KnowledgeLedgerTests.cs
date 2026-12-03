using System.Collections.Generic;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Tests
{
    public class KnowledgeLedgerTests : ContentTestBase
    {
        EvidenceDefinition corrosion, strap, blue, lantern;
        InsightDefinition chemical, reactive;
        RecipeDefinition reinforced, neutralising, reactiveShield;
        KnowledgeLedger ledger;
        List<string> log;

        [SetUp]
        public void SetUp()
        {
            corrosion = MakeEvidence("corrosion");
            strap = MakeEvidence("strap_decay");
            blue = MakeEvidence("blue_residue", true);
            lantern = MakeEvidence("lantern");

            reactive = MakeInsight("reactive_mineral_source", new EvidenceDefinition[0]);
            chemical = MakeInsight("chemical_damage", new[] { corrosion, strap }, new[] { blue }, reactive);

            reinforced = MakeRecipe("reinforced_shield", null);
            neutralising = MakeRecipe("neutralising_shield", chemical);
            reactiveShield = MakeRecipe("reactive_shield", reactive);

            ledger = new KnowledgeLedger(new[] { chemical, reactive }, new[] { reinforced, neutralising, reactiveShield });

            log = new List<string>();
            ledger.OnEvidenceCollected += (e, s) => log.Add("evidence:" + e.Id + ":" + s);
            ledger.OnInsightUnlocked += i => log.Add("insight:" + i.Id);
            ledger.OnRecipeUnlocked += r => log.Add("recipe:" + r.Id);
        }

        // ---------- evidence ----------

        [Test]
        public void StartsEmpty()
        {
            Assert.AreEqual(EvidenceStatus.Unknown, ledger.GetStatus(corrosion));
            Assert.IsFalse(ledger.HasEvidence(corrosion));
            Assert.AreEqual(0, ledger.GetEvidence().Count);
            Assert.AreEqual(0, ledger.GetInsights().Count);
        }

        [Test]
        public void CollectRecordsConfirmedStatusByDefaultAndRaisesAnEvent()
        {
            bool isNew = ledger.CollectEvidence(corrosion);

            Assert.IsTrue(isNew);
            Assert.AreEqual(EvidenceStatus.Confirmed, ledger.GetStatus(corrosion));
            Assert.IsTrue(ledger.HasEvidence(corrosion));
            CollectionAssert.AreEqual(new[] { "evidence:corrosion:Confirmed" }, log);
        }

        [Test]
        public void CollectNeverDowngradesOrRepeats()
        {
            ledger.CollectEvidence(corrosion);

            Assert.IsFalse(ledger.CollectEvidence(corrosion, EvidenceStatus.Suspected));
            Assert.IsFalse(ledger.CollectEvidence(corrosion));
            Assert.AreEqual(EvidenceStatus.Confirmed, ledger.GetStatus(corrosion));
            Assert.AreEqual(1, log.Count);
        }

        [Test]
        public void SuspectedThenConfirmedRaisesBothEvents()
        {
            Assert.IsTrue(ledger.CollectEvidence(corrosion, EvidenceStatus.Suspected));
            Assert.IsTrue(ledger.CollectEvidence(corrosion, EvidenceStatus.Confirmed));

            CollectionAssert.AreEqual(new[] { "evidence:corrosion:Suspected", "evidence:corrosion:Confirmed" }, log);
            Assert.AreEqual(1, ledger.GetEvidence().Count);
        }

        [Test]
        public void CollectIgnoresNullAndUnknown()
        {
            Assert.IsFalse(ledger.CollectEvidence(null));
            Assert.IsFalse(ledger.CollectEvidence(corrosion, EvidenceStatus.Unknown));
            Assert.AreEqual(0, log.Count);
            Assert.IsFalse(ledger.HasEvidence(corrosion));
        }

        // ---------- linking ----------

        [Test]
        public void LinkingConfirmedPairUnlocksTheInsightThenItsRecipe()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            log.Clear();

            var result = ledger.LinkEvidence(corrosion, strap);

            Assert.AreEqual(InsightOutcome.Unlocked, result.Outcome);
            Assert.AreSame(chemical, result.Insight);
            Assert.AreEqual(1, result.NewlyUnlocked.Count);
            Assert.IsTrue(ledger.HasInsight(chemical));
            CollectionAssert.AreEqual(new[] { "insight:chemical_damage", "recipe:neutralising_shield" }, log);
        }

        [Test]
        public void LinkRequiresConfirmedEvidence()
        {
            ledger.CollectEvidence(corrosion);

            var notFound = ledger.LinkEvidence(corrosion, strap);
            Assert.AreEqual(InsightOutcome.None, notFound.Outcome);
            Assert.IsNotEmpty(notFound.Message);

            ledger.CollectEvidence(strap, EvidenceStatus.Suspected);
            var suspected = ledger.LinkEvidence(corrosion, strap);
            Assert.AreEqual(InsightOutcome.None, suspected.Outcome);
            Assert.IsFalse(ledger.HasInsight(chemical));

            ledger.CollectEvidence(strap, EvidenceStatus.Confirmed);
            Assert.AreEqual(InsightOutcome.Unlocked, ledger.LinkEvidence(corrosion, strap).Outcome);
        }

        [Test]
        public void LinkingUnrelatedEvidenceDoesNothing()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.CollectEvidence(lantern);
            log.Clear();

            var result = ledger.LinkEvidence(corrosion, lantern);

            Assert.AreEqual(InsightOutcome.None, result.Outcome);
            Assert.IsNull(result.Insight);
            Assert.AreEqual(0, result.NewlyUnlocked.Count);
            Assert.AreEqual(0, log.Count);
        }

        [Test]
        public void LinkingAgainReturnsAlreadyKnownWithoutNewEvents()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);
            log.Clear();

            var again = ledger.LinkEvidence(corrosion, strap);

            Assert.AreEqual(InsightOutcome.AlreadyKnown, again.Outcome);
            Assert.AreSame(chemical, again.Insight);
            Assert.AreEqual(0, again.NewlyUnlocked.Count);
            Assert.AreEqual(0, log.Count);
        }

        [Test]
        public void LinkOrderDoesNotMatter()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);

            Assert.AreEqual(InsightOutcome.Unlocked, ledger.LinkEvidence(strap, corrosion).Outcome);
        }

        [Test]
        public void LinkingTooFewOrIdenticalItemsDoesNothing()
        {
            ledger.CollectEvidence(corrosion);

            Assert.AreEqual(InsightOutcome.None, ledger.LinkEvidence(corrosion, corrosion).Outcome);
            Assert.AreEqual(InsightOutcome.None, ledger.LinkEvidence(corrosion, null).Outcome);
            Assert.AreEqual(InsightOutcome.None, ledger.LinkEvidence((IReadOnlyList<EvidenceDefinition>)null).Outcome);
        }

        // ---------- upgrades ----------

        [Test]
        public void BlueResidueFoundAfterChemicalDamageUpgradesAutomatically()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);
            log.Clear();

            ledger.CollectEvidence(blue);

            Assert.IsTrue(ledger.HasInsight(reactive));
            CollectionAssert.AreEqual(
                new[] { "evidence:blue_residue:Confirmed", "insight:reactive_mineral_source", "recipe:reactive_shield" }, log);
        }

        [Test]
        public void BlueResidueFoundBeforeChemicalDamageUpgradesWhenTheBaseUnlocks()
        {
            ledger.CollectEvidence(blue);
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            Assert.IsFalse(ledger.HasInsight(reactive));
            log.Clear();

            var result = ledger.LinkEvidence(corrosion, strap);

            Assert.AreEqual(InsightOutcome.Unlocked, result.Outcome);
            Assert.AreSame(chemical, result.Insight);
            CollectionAssert.AreEqual(new[] { chemical, reactive }, result.NewlyUnlocked);
            CollectionAssert.AreEqual(
                new[] { "insight:chemical_damage", "recipe:neutralising_shield", "insight:reactive_mineral_source", "recipe:reactive_shield" }, log);
        }

        [Test]
        public void SuspectedBlueResidueDoesNotUpgradeUntilConfirmed()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);

            ledger.CollectEvidence(blue, EvidenceStatus.Suspected);
            Assert.IsFalse(ledger.HasInsight(reactive));

            ledger.CollectEvidence(blue, EvidenceStatus.Confirmed);
            Assert.IsTrue(ledger.HasInsight(reactive));
        }

        [Test]
        public void UpgradeKeepsTheBaseInsightAndItsRecipe()
        {
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.CollectEvidence(blue);
            ledger.LinkEvidence(corrosion, strap);

            Assert.IsTrue(ledger.HasInsight(chemical));
            Assert.IsTrue(ledger.IsRecipeUnlocked(neutralising));
            Assert.IsTrue(ledger.IsRecipeUnlocked(reactiveShield));
        }

        [Test]
        public void UpgradeInsightCannotBeUnlockedByLinkingAlone()
        {
            ledger.CollectEvidence(blue);
            ledger.CollectEvidence(corrosion);

            Assert.AreEqual(InsightOutcome.None, ledger.LinkEvidence(blue, corrosion).Outcome);
            Assert.IsFalse(ledger.HasInsight(reactive));
        }

        // ---------- recipes ----------

        [Test]
        public void RecipesUnlockWithTheirInsights()
        {
            Assert.IsTrue(ledger.IsRecipeUnlocked(reinforced));
            Assert.IsFalse(ledger.IsRecipeUnlocked(neutralising));
            Assert.IsFalse(ledger.IsRecipeUnlocked(reactiveShield));
            Assert.IsFalse(ledger.IsRecipeUnlocked(null));

            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);

            Assert.IsTrue(ledger.IsRecipeUnlocked(neutralising));
            Assert.IsFalse(ledger.IsRecipeUnlocked(reactiveShield));
        }

        [Test]
        public void GetUnlockedRecipesFollowsCatalogueOrder()
        {
            CollectionAssert.AreEqual(new[] { reinforced }, ledger.GetUnlockedRecipes());

            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);

            CollectionAssert.AreEqual(new[] { reinforced, neutralising }, ledger.GetUnlockedRecipes());
        }

        // ---------- bigger insights and consistency ----------

        [Test]
        public void InsightWithThreePiecesNeedsAllConfirmedAndRejectsExtras()
        {
            var x = MakeEvidence("x");
            var y = MakeEvidence("y");
            var z = MakeEvidence("z");
            var triple = MakeInsight("triple", new[] { x, y, z });
            var tripleLedger = new KnowledgeLedger(new[] { triple }, null);

            tripleLedger.CollectEvidence(x);
            tripleLedger.CollectEvidence(y);
            Assert.AreEqual(InsightOutcome.None, tripleLedger.LinkEvidence(x, y).Outcome); // z missing

            tripleLedger.CollectEvidence(z);
            tripleLedger.CollectEvidence(lantern);
            Assert.AreEqual(InsightOutcome.None, tripleLedger.LinkEvidence(new[] { x, y, lantern }).Outcome); // extra item

            Assert.AreEqual(InsightOutcome.Unlocked, tripleLedger.LinkEvidence(x, y).Outcome); // two of the three is enough
            Assert.IsTrue(tripleLedger.HasInsight(triple));
        }

        [Test]
        public void GetInsightsKeepsUnlockOrder()
        {
            ledger.CollectEvidence(blue);
            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);

            CollectionAssert.AreEqual(new[] { chemical, reactive }, ledger.GetInsights());
        }

        [Test]
        public void HandlersSeeTheLedgerAlreadyUpdated()
        {
            bool sawEvidence = false, sawInsight = false, sawRecipe = false;
            ledger.OnEvidenceCollected += (e, s) => sawEvidence = ledger.HasEvidence(e);
            ledger.OnInsightUnlocked += i => sawInsight = ledger.HasInsight(chemical);
            ledger.OnRecipeUnlocked += r => sawRecipe = ledger.IsRecipeUnlocked(neutralising);

            ledger.CollectEvidence(corrosion);
            ledger.CollectEvidence(strap);
            ledger.LinkEvidence(corrosion, strap);

            Assert.IsTrue(sawEvidence);
            Assert.IsTrue(sawInsight);
            Assert.IsTrue(sawRecipe);
        }
    }
}
