using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Core
{
    /// <summary>
    /// What carries over between runs: Renown, recognised insights, purchased unlocks and a few records. Saved as
    /// JSON with JsonUtility (see ProfileService). Ids are the definitions' stable string Ids. Read-only outside Core.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        /// <summary>The save format version written by this build.</summary>
        public const int CurrentVersion = 1;

        [SerializeField] private int version = CurrentVersion;
        [SerializeField] private int renown;
        [SerializeField] private List<string> recognisedInsightIds = new List<string>();
        [SerializeField] private List<string> purchasedUnlockIds = new List<string>();
        [SerializeField] private int runsPlayed;
        [SerializeField] private int runsWon;
        [SerializeField] private int bestPatronsServed;

        public int Version => version;
        public int Renown => renown;
        public IReadOnlyList<string> RecognisedInsightIds => recognisedInsightIds;
        public IReadOnlyList<string> PurchasedUnlockIds => purchasedUnlockIds;
        public int RunsPlayed => runsPlayed;
        public int RunsWon => runsWon;
        public int BestPatronsServed => bestPatronsServed;

        public bool IsRecognised(string insightId) => !string.IsNullOrEmpty(insightId) && recognisedInsightIds.Contains(insightId);
        public bool HasPurchased(string unlockId) => !string.IsNullOrEmpty(unlockId) && purchasedUnlockIds.Contains(unlockId);

        /// <summary>Adds a finished run: Renown, recognised insights, and the run records.</summary>
        internal void RecordRun(RunSummary summary)
        {
            renown = (int)Math.Min(int.MaxValue, (long)renown + Math.Max(0, summary.RenownEarned));
            foreach (var id in summary.InsightIdsUnlocked)
                if (!string.IsNullOrEmpty(id) && !recognisedInsightIds.Contains(id)) recognisedInsightIds.Add(id);
            runsPlayed++;
            if (summary.Won) runsWon++;
            bestPatronsServed = Math.Max(bestPatronsServed, summary.PatronsServed);
        }

        /// <summary>Spends Renown on an unlock. False (and no change) if it is already owned or unaffordable.</summary>
        internal bool TryPurchase(string unlockId, int cost)
        {
            if (string.IsNullOrEmpty(unlockId) || HasPurchased(unlockId) || cost < 0 || cost > renown) return false;
            renown -= cost;
            purchasedUnlockIds.Add(unlockId);
            return true;
        }

        /// <summary>Repairs what JsonUtility can leave behind (missing lists, negative numbers, duplicates).</summary>
        internal void Sanitise()
        {
            recognisedInsightIds = Clean(recognisedInsightIds);
            purchasedUnlockIds = Clean(purchasedUnlockIds);
            renown = Math.Max(0, renown);
            runsPlayed = Math.Max(0, runsPlayed);
            runsWon = Math.Max(0, Math.Min(runsWon, runsPlayed));
            bestPatronsServed = Math.Max(0, bestPatronsServed);
            version = CurrentVersion;
        }

        static List<string> Clean(List<string> ids)
        {
            var result = new List<string>();
            if (ids != null)
                foreach (var id in ids)
                    if (!string.IsNullOrEmpty(id) && !result.Contains(id)) result.Add(id);
            return result;
        }
    }
}
