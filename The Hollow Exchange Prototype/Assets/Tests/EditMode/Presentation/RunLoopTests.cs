using NUnit.Framework;
using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Presentation;

namespace HollowExchange.Tests
{
    /// <summary>Phase 16: the hub's seed field, the flash colours and fade, and the hints that guide a first-time player.</summary>
    public sealed class RunLoopTests
    {
        [TestCase(null, "")]
        [TestCase("", "")]
        [TestCase("12345", "12345")]
        [TestCase("12a3-4 5", "12345")]
        [TestCase("1234567890123", "123456789")]
        public void SeedInput_Filter_KeepsAtMostNineDigits(string text, string expected)
        {
            Assert.AreEqual(expected, SeedInput.Filter(text));
        }

        [TestCase("42", true, 42)]
        [TestCase("999999999", true, 999999999)]
        [TestCase("0", false, 0)]
        [TestCase("000", false, 0)]
        [TestCase("", false, 0)]
        [TestCase("4e2", false, 0)]
        [TestCase("1234567890", false, 0)]
        public void SeedInput_TryParse_AcceptsWholeSeedsFromOne(string text, bool ok, int seed)
        {
            Assert.AreEqual(ok, SeedInput.TryParse(text, out int parsed));
            Assert.AreEqual(seed, parsed);
        }

        [Test]
        public void FeedbackColours_EachOutcomeHasItsOwnColour()
        {
            Assert.AreEqual(FeedbackColours.Triumph, FeedbackColours.ForOutcome(PatronOutcome.Triumph));
            Assert.AreEqual(FeedbackColours.Survived, FeedbackColours.ForOutcome(PatronOutcome.Survived));
            Assert.AreEqual(FeedbackColours.Died, FeedbackColours.ForOutcome(PatronOutcome.Died));
            Assert.AreNotEqual(FeedbackColours.Triumph, FeedbackColours.Died);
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
        public void StateHints_HubAndRunEnd_PointToTheLedgerDesk_NotTheHarness()
        {
            StringAssert.Contains("ledger desk", StateHints.For(GameState.MetaHub));
            StringAssert.Contains("ledger desk", StateHints.For(GameState.RunEnd));
            foreach (GameState state in System.Enum.GetValues(typeof(GameState)))
                StringAssert.DoesNotContain("harness", StateHints.For(state), state.ToString());
        }
    }
}
