using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// How far one patron has got into the Hollow. The rooms are fixed on the first descent; rooms already passed
    /// stay passed, so a returning patron starts at the room that turned them back. Immutable: each descent makes a
    /// new one.
    /// </summary>
    public sealed class DescentProgress
    {
        readonly HazardDefinition[] rooms;
        readonly bool[] causeRooms;

        internal DescentProgress(HazardDefinition[] rooms, bool[] causeRooms, int roomsCleared, int resolve, int retreats,
            HazardDefinition stoppedAt)
        {
            this.rooms = rooms;
            this.causeRooms = causeRooms;
            RoomsCleared = roomsCleared;
            Resolve = resolve;
            Retreats = retreats;
            StoppedAt = stoppedAt;
        }

        /// <summary>Every room of this patron's descent, in order.</summary>
        public IReadOnlyList<HazardDefinition> Rooms => rooms;

        public int TotalRooms => rooms.Length;

        /// <summary>Rooms passed so far, counted from the first room.</summary>
        public int RoomsCleared { get; }

        /// <summary>The patron's Resolve now. Each failed room costs 1.</summary>
        public int Resolve { get; }

        /// <summary>How many times the patron has turned back.</summary>
        public int Retreats { get; }

        /// <summary>The room that turned the patron back on the latest descent, or null.</summary>
        public HazardDefinition StoppedAt { get; }

        public bool IsComplete => RoomsCleared >= rooms.Length;

        /// <summary>True for the cause's two rooms, where the knowledge bonus applies.</summary>
        public bool IsCauseRoom(int index) => index >= 0 && index < causeRooms.Length && causeRooms[index];

        /// <summary>The rooms not passed yet, in order.</summary>
        public IReadOnlyList<HazardDefinition> RemainingRooms
        {
            get
            {
                var remaining = new List<HazardDefinition>();
                for (int i = RoomsCleared; i < rooms.Length; i++) remaining.Add(rooms[i]);
                return remaining;
            }
        }

        internal DescentProgress After(int roomsCleared, int resolve, int retreats, HazardDefinition stoppedAt)
        {
            return new DescentProgress(rooms, causeRooms, roomsCleared, resolve, retreats, stoppedAt);
        }
    }
}
