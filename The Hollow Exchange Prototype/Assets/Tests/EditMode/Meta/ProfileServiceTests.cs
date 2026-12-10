using System;
using System.IO;
using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>Phase 10: the player profile, JSON save and load, and the file store (in a temporary folder).</summary>
    public sealed class ProfileServiceTests
    {
        internal static RunSummary Summary(RunOutcome outcome, int renown, int patronsServed, params string[] insightIds)
        {
            return new RunSummary(outcome, 1, patronsServed, patronsServed, patronsServed, 0, 0, 0, 0, renown, insightIds);
        }

        [Test]
        public void NewService_HasAFreshProfile()
        {
            var profile = new ProfileService(new MemorySaveStore()).Profile;

            Assert.AreEqual(0, profile.Renown);
            Assert.IsEmpty(profile.RecognisedInsightIds);
            Assert.IsEmpty(profile.PurchasedUnlockIds);
            Assert.AreEqual(0, profile.RunsPlayed);
            Assert.AreEqual(PlayerProfile.CurrentVersion, profile.Version);
        }

        [Test]
        public void Load_NothingSaved_IsNotFound()
        {
            var service = new ProfileService(new MemorySaveStore());
            Assert.AreEqual(ProfileLoadStatus.NotFound, service.Load());
            Assert.AreEqual(0, service.Profile.Renown);
        }

        [Test]
        public void SaveThenLoad_RoundTripsEveryField()
        {
            var store = new MemorySaveStore();
            var original = new ProfileService(store);
            original.RecordRun(Summary(RunOutcome.Victory, 12, 3, "chemical_damage", "resonant_instability"));
            original.RecordRun(Summary(RunOutcome.DefeatByDeaths, 2, 1));
            Assert.IsTrue(original.TryPurchase("veteran_shopkeeper", 5));

            var loaded = new ProfileService(store);
            Assert.AreEqual(ProfileLoadStatus.Loaded, loaded.Load());

            var p = loaded.Profile;
            Assert.AreEqual(9, p.Renown);
            CollectionAssert.AreEqual(new[] { "chemical_damage", "resonant_instability" }, p.RecognisedInsightIds);
            CollectionAssert.AreEqual(new[] { "veteran_shopkeeper" }, p.PurchasedUnlockIds);
            Assert.AreEqual(2, p.RunsPlayed);
            Assert.AreEqual(1, p.RunsWon);
            Assert.AreEqual(3, p.BestPatronsServed);
        }

        [Test]
        public void Load_CorruptText_UsesAFreshProfile()
        {
            var service = new ProfileService(new MemorySaveStore { Text = "this is not { json" });

            Assert.AreEqual(ProfileLoadStatus.Corrupt, service.Load());
            Assert.AreEqual(0, service.Profile.Renown);
        }

        [Test]
        public void Load_EmptyObject_GivesEmptyLists()
        {
            var service = new ProfileService(new MemorySaveStore { Text = "{}" });

            Assert.AreEqual(ProfileLoadStatus.Loaded, service.Load());
            Assert.IsNotNull(service.Profile.RecognisedInsightIds);
            Assert.IsEmpty(service.Profile.PurchasedUnlockIds);
        }

        [Test]
        public void Load_RepairsBadValues()
        {
            var json = "{\"version\":0,\"renown\":-5,\"recognisedInsightIds\":[\"a\",\"a\",\"\"],\"runsPlayed\":2,\"runsWon\":5}";
            var service = new ProfileService(new MemorySaveStore { Text = json });

            service.Load();

            Assert.AreEqual(0, service.Profile.Renown);
            CollectionAssert.AreEqual(new[] { "a" }, service.Profile.RecognisedInsightIds);
            Assert.AreEqual(2, service.Profile.RunsWon);
            Assert.AreEqual(PlayerProfile.CurrentVersion, service.Profile.Version);
        }

        [Test]
        public void Save_StoreRefuses_IsReported()
        {
            var service = new ProfileService(new MemorySaveStore { RefuseWrites = true });

            Assert.IsFalse(service.Save());
            Assert.IsFalse(service.LastSaveSucceeded);
        }

        [Test]
        public void RecordRun_UpdatesTheProfileSavesAndRaisesTheEvent()
        {
            var store = new MemorySaveStore();
            var service = new ProfileService(store);
            int raised = 0;
            service.OnProfileChanged += p => raised++;

            service.RecordRun(Summary(RunOutcome.Victory, 8, 3, "chemical_damage"));
            service.RecordRun(Summary(RunOutcome.Bankruptcy, 0, 1, "chemical_damage"));

            Assert.AreEqual(8, service.Profile.Renown);
            CollectionAssert.AreEqual(new[] { "chemical_damage" }, service.Profile.RecognisedInsightIds);
            Assert.AreEqual(2, service.Profile.RunsPlayed);
            Assert.AreEqual(1, service.Profile.RunsWon);
            Assert.AreEqual(3, service.Profile.BestPatronsServed);
            Assert.AreEqual(2, store.Writes);
            Assert.AreEqual(2, raised);
        }

        [Test]
        public void TryPurchase_SpendsRenownOnce()
        {
            var service = new ProfileService(new MemorySaveStore());
            service.RecordRun(Summary(RunOutcome.Victory, 6, 3));

            Assert.IsFalse(service.TryPurchase("expensive", 7));
            Assert.IsTrue(service.TryPurchase("cheap", 5));
            Assert.IsFalse(service.TryPurchase("cheap", 0), "Already owned.");
            Assert.AreEqual(1, service.Profile.Renown);
        }

        [Test]
        public void FileSaveStore_WritesAndReadsAFile()
        {
            string folder = Path.Combine(Path.GetTempPath(), "HollowExchangeTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new FileSaveStore(Path.Combine(folder, "sub", FileSaveStore.DefaultFileName));
                Assert.IsFalse(store.TryRead(out _), "Nothing is saved yet.");

                var service = new ProfileService(store);
                service.RecordRun(Summary(RunOutcome.Victory, 4, 2, "x"));
                Assert.IsTrue(service.LastSaveSucceeded);
                Assert.IsTrue(File.Exists(store.FilePath));
                Assert.IsFalse(File.Exists(store.FilePath + ".tmp"));

                service.RecordRun(Summary(RunOutcome.Victory, 1, 2));
                var reloaded = new ProfileService(store);
                Assert.AreEqual(ProfileLoadStatus.Loaded, reloaded.Load());
                Assert.AreEqual(5, reloaded.Profile.Renown);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void FileSaveStore_NeedsAPath()
        {
            Assert.Throws<ArgumentException>(() => new FileSaveStore(" "));
            Assert.Throws<ArgumentNullException>(() => new ProfileService(null));
        }
    }
}
