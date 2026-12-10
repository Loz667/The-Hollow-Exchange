using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// How a patron's descent went and why. Built by DescentSimulator and applied by DescentService. The cause is
    /// internal (Core only), like Encounter.Cause; the rooms and the summary are what the player sees. Immutable.
    /// </summary>
    public sealed class RavenReport
    {
        readonly RoomResult[] rooms;
        readonly EvidenceDefinition[] clueEvidence;

        internal RavenReport(PatronTemplate patron, CauseDefinition cause, CraftedItem item, int patronIndex,
            bool causeDiagnosed, int startingResolve, PatronOutcome outcome, RoomResult[] rooms, int goldEarned,
            int renownContribution, bool discoveryGranted, EvidenceDefinition[] clueEvidence, string summary)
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
        }

        public PatronTemplate Patron { get; }
        internal CauseDefinition Cause { get; }
        public CraftedItem Item { get; }

        /// <summary>0 for the run's first patron; scales the thresholds.</summary>
        public int PatronIndex { get; }

        /// <summary>True if the knowledge bonus applied, because the ledger held the cause's diagnosis insight.</summary>
        public bool CauseDiagnosed { get; }

        public int StartingResolve { get; }
        public PatronOutcome Outcome { get; }

        /// <summary>The rooms entered, in order. A Died descent stops at the room where Resolve reached 0.</summary>
        public IReadOnlyList<RoomResult> Rooms => rooms;

        public int FinalResolve => rooms.Length > 0 ? rooms[rooms.Length - 1].ResolveAfter : StartingResolve;

        /// <summary>Triumph: BaseReward + TriumphBonusReward. Survived: BaseReward x SurvivedRewardFraction (halves up). Died: 0.</summary>
        public int GoldEarned { get; }

        /// <summary>This patron's Renown at run end: survived (Triumph included) + Triumph + Discovery awards.</summary>
        public int RenownContribution { get; }

        /// <summary>True on a Triumph with an item carrying the cause's DiscoveryRequiresTag.</summary>
        public bool DiscoveryGranted { get; }

        /// <summary>Evidence granted to the ledger: the FailureClue if not a Triumph, the DiscoveryEvidence on a Discovery.</summary>
        public IReadOnlyList<EvidenceDefinition> ClueEvidence => clueEvidence;

        /// <summary>Plain text that explains the outcome, one line per failed room.</summary>
        public string Summary { get; }
    }
}
