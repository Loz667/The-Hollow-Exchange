using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// How one descent went and why. Built by DescentSimulator and applied by DescentService. The cause is internal
    /// (Core only), like Encounter.Cause; the rooms and the summary are what the player sees. Immutable.
    /// </summary>
    public sealed class RavenReport
    {
        readonly RoomResult[] rooms;
        readonly EvidenceDefinition[] clueEvidence;

        internal RavenReport(PatronTemplate patron, CauseDefinition cause, CraftedItem item, int patronIndex,
            bool causeDiagnosed, int startingResolve, PatronOutcome outcome, RoomResult[] rooms, int goldEarned,
            int renownContribution, bool discoveryGranted, EvidenceDefinition[] clueEvidence, string summary,
            int roomsClearedBefore, DescentProgress progress)
        {
            Patron = patron;
            Cause = cause;
            Item = item;
            PatronIndex = patronIndex;
            CauseDiagnosed = causeDiagnosed;
            StartingResolve = startingResolve;
            Outcome = outcome;
            this.rooms = rooms;
            GoldEarned = goldEarned;
            RenownContribution = renownContribution;
            DiscoveryGranted = discoveryGranted;
            this.clueEvidence = clueEvidence;
            Summary = summary;
            RoomsClearedBefore = roomsClearedBefore;
            Progress = progress;
        }

        public PatronTemplate Patron { get; }
        internal CauseDefinition Cause { get; }
        public CraftedItem Item { get; }

        /// <summary>The depth that scaled the thresholds: patrons the run had finished before this descent.</summary>
        public int PatronIndex { get; }

        /// <summary>True if the knowledge bonus applied, because the ledger held the cause's diagnosis insight.</summary>
        public bool CauseDiagnosed { get; }

        /// <summary>The Resolve the patron set out with on this descent.</summary>
        public int StartingResolve { get; }

        public PatronOutcome Outcome { get; }

        /// <summary>The rooms entered on this descent, in order. It stops at the first failed room.</summary>
        public IReadOnlyList<RoomResult> Rooms => rooms;

        public int FinalResolve => rooms.Length > 0 ? rooms[rooms.Length - 1].ResolveAfter : StartingResolve;

        /// <summary>Rooms already passed on earlier descents; this descent started after them.</summary>
        public int RoomsClearedBefore { get; }

        /// <summary>The patron's progress after this descent (rooms passed, Resolve, what is still ahead).</summary>
        public DescentProgress Progress { get; }

        /// <summary>True when the patron turned back and will return on a later night.</summary>
        public bool WillReturn => Outcome == PatronOutcome.Retreated;

        /// <summary>Triumph: BaseReward + TriumphBonusReward. Survived: BaseReward x SurvivedRewardFraction (halves up). Otherwise 0.</summary>
        public int GoldEarned { get; }

        /// <summary>This patron's Renown at run end: cleared (Triumph or Survived) + Triumph + Discovery awards.</summary>
        public int RenownContribution { get; }

        /// <summary>True when every room was passed with an item carrying the cause's DiscoveryRequiresTag.</summary>
        public bool DiscoveryGranted { get; }

        /// <summary>Evidence granted to the ledger: the FailureClue when a room was failed, the DiscoveryEvidence on a Discovery.</summary>
        public IReadOnlyList<EvidenceDefinition> ClueEvidence => clueEvidence;

        /// <summary>Plain text that explains the outcome, one line per failed room, and what is still ahead.</summary>
        public string Summary { get; }
    }
}
