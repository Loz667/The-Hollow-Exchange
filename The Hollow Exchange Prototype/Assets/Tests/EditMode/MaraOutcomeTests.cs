using NUnit.Framework;
using HollowExchange.Core;

namespace HollowExchange.Tests
{
    /// <summary>Mara's commission played end to end on the seed content, one test per outcome tier.</summary>
    public class MaraOutcomeTests : SeedTestBase
    {
        [Test]
        public void ReinforcedShieldIsAPartialFailure()
        {
            var run = StartRun();
            StartCommission(run); // no investigation: craft with the starting stock

            var report = CraftAndDeliver(run, Seed.ReinforcedShield);

            Assert.AreEqual(30, report.Score);
            Assert.AreEqual("Partial Failure", report.TierName);
            Assert.AreEqual(-1, run.Session.Reputation.Value);
            Assert.AreEqual(140, run.Session.Economy.Gold); // 80 + 60 base reward (no bonus)
            Assert.AreEqual(EvidenceStatus.Confirmed, run.Session.Knowledge.GetStatus(Seed.MetalEatingClue));
            Assert.IsTrue(run.Commissions.Complete().Success);
            Assert.IsTrue(run.Commissions.IsRunComplete);
        }

        [Test]
        public void NeutralisingShieldIsASuccess()
        {
            var run = StartRun();
            StartCommission(run);
            UnlockChemicalDamage(run);
            Assert.IsTrue(run.Session.Supplier.Buy(Seed.NeutralisingExtract, 1).Success);
            Assert.AreEqual(65, run.Session.Economy.Gold);

            var report = CraftAndDeliver(run, Seed.NeutralisingShield);

            Assert.AreEqual(62, report.Score);
            Assert.AreEqual("Success", report.TierName);
            Assert.AreEqual(1, run.Session.Reputation.Value);
            Assert.AreEqual(125, run.Session.Economy.Gold); // 65 + 60
            Assert.AreEqual(0, report.NewEvidence.Count);
            Assert.IsFalse(run.Session.Knowledge.HasEvidence(Seed.MetalEatingClue));
            Assert.IsFalse(run.Session.Knowledge.HasEvidence(Seed.BlueMineralSample));
        }

        [Test]
        public void ReactiveShieldIsAStrongSuccess()
        {
            var run = StartRun();
            StartCommission(run);
            UnlockChemicalDamage(run);
            run.Session.Knowledge.CollectEvidence(Seed.BlueResidue);
            Assert.IsTrue(run.Session.Supplier.Buy(Seed.NeutralisingExtract, 1).Success);
            Assert.IsTrue(run.Session.Supplier.Buy(Seed.BlueMineral, 1).Success);
            Assert.AreEqual(40, run.Session.Economy.Gold);

            var report = CraftAndDeliver(run, Seed.ReactiveShield);

            Assert.AreEqual(88, report.Score);
            Assert.AreEqual("Strong Success", report.TierName);
            Assert.AreEqual(2, run.Session.Reputation.Value);
            Assert.AreEqual(120, run.Session.Economy.Gold); // 40 + 60 base + 20 bonus
            Assert.AreEqual(EvidenceStatus.Confirmed, run.Session.Knowledge.GetStatus(Seed.BlueMineralSample));
            Assert.IsTrue(run.Commissions.Complete().Success);
        }

        [Test]
        public void RunFactoryBuildsTheRunFromTheSeedSetup()
        {
            var run = GameRunFactory.Create(Seed.RunSetup, 1);

            Assert.AreEqual(GameState.Boot, run.Session.StateMachine.Current);
            Assert.AreEqual(80, run.Session.Economy.Gold);
            Assert.AreEqual(1, run.Session.Inventory.Count(Seed.Iron));
            Assert.AreEqual(4, run.Session.Supplier.Catalogue.Count);
            Assert.AreEqual(1, run.Session.TotalNights);
            Assert.AreSame(Seed.CorrodedShield, run.Commissions.NextCommission);
        }

        [Test]
        public void RunFactoryWithoutASetupBuildsAnEmptyRun()
        {
            var run = GameRunFactory.Create(null);

            Assert.AreEqual(0, run.Session.Economy.Gold);
            Assert.AreEqual(0, run.Session.Inventory.GetAll().Count);
            Assert.AreEqual(0, run.Session.Supplier.Catalogue.Count);
            Assert.IsNull(run.Commissions.NextCommission);
        }
    }
}
