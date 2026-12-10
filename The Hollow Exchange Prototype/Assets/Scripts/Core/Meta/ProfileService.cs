using System;
using UnityEngine;

namespace HollowExchange.Core
{
    /// <summary>
    /// Owns the player profile: loads it from a save store, changes it, and saves it as JSON (JsonUtility).
    /// Nothing here throws on bad or missing data; Load falls back to a fresh profile and says why. Plain C#.
    /// </summary>
    public sealed class ProfileService
    {
        readonly ISaveStore store;

        /// <summary>Raised after the profile changes (a run is recorded or an unlock is bought).</summary>
        public event Action<PlayerProfile> OnProfileChanged;

        /// <summary>Starts with a fresh profile. Call Load to read the saved one.</summary>
        public ProfileService(ISaveStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            Profile = new PlayerProfile();
        }

        public PlayerProfile Profile { get; private set; }

        /// <summary>False if the last save could not be written. True before any save.</summary>
        public bool LastSaveSucceeded { get; private set; } = true;

        /// <summary>Reads the saved profile, or uses a fresh one if there is none or it is corrupt.</summary>
        public ProfileLoadStatus Load()
        {
            if (!store.TryRead(out string text) || string.IsNullOrWhiteSpace(text))
            {
                Profile = new PlayerProfile();
                return ProfileLoadStatus.NotFound;
            }

            PlayerProfile loaded;
            try
            {
                loaded = JsonUtility.FromJson<PlayerProfile>(text);
            }
            catch (ArgumentException)
            {
                loaded = null;
            }

            if (loaded == null)
            {
                Profile = new PlayerProfile();
                return ProfileLoadStatus.Corrupt;
            }

            loaded.Sanitise();
            Profile = loaded;
            return ProfileLoadStatus.Loaded;
        }

        /// <summary>Writes the profile. Returns false (and sets LastSaveSucceeded) if the store refused.</summary>
        public bool Save()
        {
            LastSaveSucceeded = store.TryWrite(JsonUtility.ToJson(Profile, true));
            return LastSaveSucceeded;
        }

        /// <summary>Adds a finished run to the profile and saves it.</summary>
        internal void RecordRun(RunSummary summary)
        {
            if (summary == null) return;
            Profile.RecordRun(summary);
            Save();
            OnProfileChanged?.Invoke(Profile);
        }

        /// <summary>Spends Renown on an unlock and saves. False (and no change) if it is owned or unaffordable.</summary>
        internal bool TryPurchase(string unlockId, int cost)
        {
            if (!Profile.TryPurchase(unlockId, cost)) return false;
            Save();
            OnProfileChanged?.Invoke(Profile);
            return true;
        }
    }
}
