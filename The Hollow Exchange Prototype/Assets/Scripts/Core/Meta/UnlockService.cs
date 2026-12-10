using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// The meta hub's unlocks: lists them, buys them with Renown (saving the profile) and builds the options a new
    /// run starts with. Unlock effects are applied by a switch on EffectType only. Saved Ids that no longer match a
    /// definition in the run are ignored. Plain C#.
    /// </summary>
    public sealed class UnlockService
    {
        readonly RunDefinition run;
        readonly ProfileService profiles;

        public UnlockService(RunDefinition run, ProfileService profiles)
        {
            this.run = run ? run : throw new ArgumentNullException(nameof(run));
            this.profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        }

        /// <summary>Every unlock in the run's roster, in roster order, with whether it is owned and affordable.</summary>
        public IReadOnlyList<UnlockStatus> GetUnlocks()
        {
            var profile = profiles.Profile;
            var result = new List<UnlockStatus>();
            foreach (var unlock in run.Unlocks)
            {
                if (unlock == null) continue;
                bool owned = profile.HasPurchased(unlock.Id);
                result.Add(new UnlockStatus(unlock, owned, !owned && unlock.RenownCost <= profile.Renown));
            }
            return result;
        }

        public bool IsPurchased(UnlockDefinition unlock)
        {
            return unlock != null && profiles.Profile.HasPurchased(unlock.Id);
        }

        /// <summary>Spends the unlock's RenownCost and saves the profile. A refusal changes nothing.</summary>
        public UnlockPurchaseResult Buy(UnlockDefinition unlock)
        {
            if (unlock == null || !IsInRun(unlock))
                return UnlockPurchaseResult.Fail(unlock, UnlockPurchaseFailure.NotInRun, "That unlock is not available.");
            if (IsPurchased(unlock))
                return UnlockPurchaseResult.Fail(unlock, UnlockPurchaseFailure.AlreadyOwned, unlock.DisplayName + " is already unlocked.");
            if (unlock.RenownCost > profiles.Profile.Renown)
                return UnlockPurchaseResult.Fail(unlock, UnlockPurchaseFailure.NotEnoughRenown,
                    "Need " + unlock.RenownCost + " Renown but only have " + profiles.Profile.Renown + ".");

            profiles.TryPurchase(unlock.Id, Math.Max(0, unlock.RenownCost));
            return UnlockPurchaseResult.Bought(unlock);
        }

        /// <summary>Applies the purchased unlocks and the recognised insights to a new run's starting options.</summary>
        public RunStartOptions BuildRunStart()
        {
            long gold = run.StartingGold;
            var boons = Distinct(run.InitialBoonPool);
            var patrons = Distinct(run.InitialPatronPool);

            foreach (var unlock in run.Unlocks)
            {
                if (unlock == null || !IsPurchased(unlock)) continue;
                switch (unlock.EffectType)
                {
                    case UnlockEffectType.StartingGold:
                        gold += Math.Max(0, unlock.Magnitude);
                        break;
                    case UnlockEffectType.AddBoonToPool:
                        AddOnce(boons, unlock.Boon);
                        break;
                    case UnlockEffectType.AddPatronToPool:
                        AddOnce(patrons, unlock.Patron);
                        break;
                }
            }

            var recognised = new List<InsightDefinition>();
            foreach (var insight in run.Insights)
                if (insight != null && profiles.Profile.IsRecognised(insight.Id)) recognised.Add(insight);

            return new RunStartOptions((int)Math.Min(int.MaxValue, Math.Max(0, gold)), boons.ToArray(),
                patrons.ToArray(), recognised.ToArray());
        }

        bool IsInRun(UnlockDefinition unlock)
        {
            foreach (var candidate in run.Unlocks)
                if (candidate == unlock) return true;
            return false;
        }

        static List<T> Distinct<T>(IReadOnlyList<T> items) where T : class
        {
            var result = new List<T>();
            foreach (var item in items) AddOnce(result, item);
            return result;
        }

        static void AddOnce<T>(List<T> list, T item) where T : class
        {
            if (item != null && !list.Contains(item)) list.Add(item);
        }
    }
}
