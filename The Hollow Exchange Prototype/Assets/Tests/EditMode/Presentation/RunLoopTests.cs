using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>The flash colours and fade, the text that tells a clue's signs, and the hints that guide a first-time player.</summary>
    public sealed class RunLoopTests
    {
        [Test]
        public void FeedbackColours_EachOutcomeHasItsOwnColour()
        {
            Assert.AreEqual(FeedbackColours.Triumph, FeedbackColours.ForOutcome(PatronOutcome.Triumph));
            Assert.AreEqual(FeedbackColours.Survived, FeedbackColours.ForOutcome(PatronOutcome.Survived));
            Assert.AreEqual(FeedbackColours.Died, FeedbackColours.ForOutcome(PatronOutcome.Died));
            Assert.AreEqual(FeedbackColours.Retreated, FeedbackColours.ForOutcome(PatronOutcome.Retreated));
            Assert.AreNotEqual(FeedbackColours.Triumph, FeedbackColours.Died);
            Assert.AreNotEqual(FeedbackColours.Retreated, FeedbackColours.Died);
            Assert.AreNotEqual(FeedbackColours.GoldEarned, FeedbackColours.GoldSpent);
        }

        [Test]
        public void FeedbackColours_Alpha_FadesFromPeakToNothing()
        {
            Assert.AreEqual(0.3f, FeedbackColours.Alpha(0f, 0.5f, 0.3f), 0.0001f);
            Assert.AreEqual(0.15f, FeedbackColours.Alpha(0.25f, 0.5f, 0.3f), 0.0001f);
            Assert.AreEqual(0f, FeedbackColours.Alpha(0.5f, 0.5f, 0.3f));
            Assert.AreEqual(0f, FeedbackColours.Alpha(-0.1f, 0.5f, 0.3f), "Before a flash starts.");
            Assert.AreEqual(0f, FeedbackColours.Alpha(float.PositiveInfinity, 0.5f, 0.3f), "No flash yet.");
            Assert.AreEqual(0f, FeedbackColours.Alpha(0f, 0f, 0.3f));
        }

        [Test]
        public void StateHints_HubAndRunEnd_PointToTheLedger_NotTheHarnessOrTheNotebookDesk()
        {
            StringAssert.Contains("ledger", StateHints.For(GameState.MetaHub));
            StringAssert.Contains("ledger", StateHints.For(GameState.RunEnd));
            StringAssert.Contains("Tab", StateHints.For(GameState.Investigating));
            foreach (GameState state in System.Enum.GetValues(typeof(GameState)))
            {
                StringAssert.DoesNotContain("harness", StateHints.For(state), state.ToString());
                StringAssert.DoesNotContain("notebook desk", StateHints.For(state), state.ToString());
            }
        }

        [Test]
        public void SignsOf_NamesEveryTag_OrSaysThereIsNoSign()
        {
            var chemical = ScriptableObject.CreateInstance<TagDefinition>();
            chemical.Setup("chemical", "Chemical", "x");
            var blue = ScriptableObject.CreateInstance<TagDefinition>();
            blue.Setup("blue", "Blue", "x");
            var clue = ScriptableObject.CreateInstance<EvidenceDefinition>();
            clue.Setup("residue", "Blue Residue", "x", new[] { chemical, blue }, EvidenceSource.Inspection);
            var noise = ScriptableObject.CreateInstance<EvidenceDefinition>();
            noise.Setup("mud", "Mud", "x", new TagDefinition[0], EvidenceSource.Inspection, noise: true);

            Assert.AreEqual("It shows signs of Chemical and Blue", ShopText.SignsOf(clue));
            Assert.AreEqual("It shows no sign worth following", ShopText.SignsOf(noise));
        }
    }
}
