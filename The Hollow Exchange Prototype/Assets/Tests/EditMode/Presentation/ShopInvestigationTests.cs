using System;
using System.Linq;
using NUnit.Framework;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.EditorTools;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>Phase 14: talking to the patron and inspecting their gear, on the seed content, through a RunSession.</summary>
    public sealed class ShopInvestigationTests
    {
        SeedContent c;
        RunSession session;
        ShopInvestigation shop;

        [SetUp]
        public void Build()
        {
            c = SeedContentFactory.BuildInMemory();
            var machine = new GameStateMachine();
            machine.TryTransition(GameState.MetaHub);
            var profiles = new ProfileService(new MemorySaveStore());
            session = new RunSession(c.Run, new UnlockService(c.Run, profiles).BuildRunStart(), 31, machine, profiles);
            shop = new ShopInvestigation(() => session);
        }

        [TearDown]
        public void Destroy()
        {
            session.Dispose();
            foreach (var definition in c.All) UnityEngine.Object.DestroyImmediate(definition);
        }

        EncounterEvidence Spoken => session.Encounter.GetEvidenceFrom(EvidenceSource.Dialogue).Single();

        [Test]
        public void Constructor_NeedsAProvider()
        {
            Assert.Throws<ArgumentNullException>(() => new ShopInvestigation(null));
        }

        [Test]
        public void NoRunOrNoPatron_NobodyIsAtTheCounter()
        {
            Assert.AreEqual(ShopInvestigation.NobodyHere, new ShopInvestigation(() => null).Talk());
            Assert.IsFalse(shop.IsPatronPresent, "At the hub, before the first night.");
            Assert.AreEqual(ShopInvestigation.NobodyHere, shop.Talk());
        }

        [Test]
        public void FirstTalk_GreetsWithTheProblemAndBeginsTheInvestigation()
        {
            session.Begin();
            var template = session.Encounter.Patron.Template;
            Assert.IsTrue(shop.IsPatronPresent);
            Assert.IsFalse(shop.IsInvestigating);

            string said = shop.Talk();

            StringAssert.Contains(template.ProblemText, said);
            StringAssert.StartsWith(template.DisplayName + ":", said);
            Assert.AreEqual(GameState.Investigating, session.CurrentState);
            Assert.IsEmpty(session.Ledger.GetAllEvidence(), "Greeting reveals no clue.");
        }

        [Test]
        public void LaterTalks_RevealOneSpokenClueEach_ThenNothingMore()
        {
            session.Begin();
            shop.Talk();
            var spoken = Spoken;

            string second = shop.Talk();
            StringAssert.Contains(spoken.DialogueLine, second);
            StringAssert.Contains("Noted: " + spoken.Evidence.DisplayName, second);
            Assert.IsTrue(session.Ledger.HasEvidence(spoken.Evidence));

            StringAssert.Contains("told you everything", shop.Talk());
            Assert.AreEqual(1, session.Ledger.GetAllEvidence().Count);
        }

        [Test]
        public void Inspection_OnlyGearCluesOnlyWhileInvestigatingOnlyOnce()
        {
            session.Begin();
            var clue = session.Encounter.GetEvidenceFrom(EvidenceSource.Inspection).First().Evidence;
            Assert.IsFalse(shop.IsInspectable(clue), "Not before the patron is greeted.");
            Assert.AreEqual(ShopInvestigation.NothingFound, shop.Inspect(clue));

            shop.Talk();
            Assert.IsTrue(shop.IsInspectable(clue));
            Assert.IsFalse(shop.IsInspectable(Spoken.Evidence), "Spoken clues are not on the gear.");
            Assert.IsFalse(shop.IsInspectable(c.ResonantCrystal), "Not part of tonight's encounter.");
            Assert.IsFalse(shop.IsInspectable(null));

            string found = shop.Inspect(clue);
            StringAssert.StartsWith("Found: " + clue.DisplayName, found);
            Assert.IsTrue(session.Ledger.HasEvidence(clue));
            Assert.IsFalse(shop.IsInspectable(clue));
            Assert.AreEqual(ShopInvestigation.NothingFound, shop.Inspect(clue));
        }

        [Test]
        public void EveryClue_CanBeFoundInTheShop_AndUnlocksTheDiagnosis()
        {
            session.Begin();
            shop.Talk();
            shop.Talk();
            foreach (var item in session.Encounter.GetEvidenceFrom(EvidenceSource.Inspection)) shop.Inspect(item.Evidence);

            foreach (var item in session.Encounter.Evidence)
                Assert.IsTrue(session.Ledger.HasEvidence(item.Evidence), item.Evidence.Id);

            var proposal = session.Ledger.ProposeInsight(session.Ledger.GetAllEvidence());
            Assert.IsTrue(proposal.IsUnlocked, proposal.Message);
            Assert.IsTrue(session.Encounter.IsDiagnosed(session.Ledger) || proposal.Insight == c.MineralAffinity);
            Assert.IsNotEmpty(proposal.UnlockedRecipes, "A recipe unlocks: the night reaches its goal in the shop.");
        }

        [Test]
        public void WhileCrafting_TalkAndInspectStillWork_AfterSendingThePatronIsGone()
        {
            session.Begin();
            shop.Talk();
            session.GoToCrafting();
            Assert.IsTrue(shop.IsPatronPresent);
            StringAssert.Contains("Noted", shop.Talk());

            session.Inventory.Add(c.Iron, 1);
            session.Inventory.Add(c.Leather, 1);
            session.Craft(c.ReinforcedGear);
            Assert.IsTrue(session.Send().Success);

            Assert.IsFalse(shop.IsPatronPresent);
            Assert.AreEqual(ShopInvestigation.NobodyHere, shop.Talk());
        }

        [Test]
        public void StateHints_EveryStateHasAHint()
        {
            foreach (GameState state in Enum.GetValues(typeof(GameState)))
                Assert.IsNotEmpty(StateHints.For(state), state.ToString());
            StringAssert.Contains("counter", StateHints.For(GameState.NightStart));
            StringAssert.Contains("notebook", StateHints.For(GameState.Investigating));
        }
    }
}
