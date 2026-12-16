using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// One patron made from a template, from the night they first arrive until their descent is finished. A patron
    /// who turns back in the Hollow (Fate Retreated) keeps their progress and returns on a later night.
    /// </summary>
    public sealed class PatronInstance
    {
        internal PatronInstance(PatronTemplate template, int nightIndex)
        {
            Template = template;
            NightIndex = nightIndex;
            InstanceId = template.Id + "-" + nightIndex;
            Visits = 1;
            RetreatedOnNight = -1;
        }

        /// <summary>Stable Id: the template Id and the night index of the first arrival (e.g. "mara-0").</summary>
        public string InstanceId { get; }

        public PatronTemplate Template { get; }

        /// <summary>The night (0-based) the patron first arrived.</summary>
        public int NightIndex { get; }

        /// <summary>1 on the first visit, 2 on the first return, and so on.</summary>
        public int Visits { get; internal set; }

        /// <summary>What happened on the latest descent, or null until the patron has been sent.</summary>
        public PatronOutcome? Fate { get; internal set; }

        /// <summary>How far the patron has got, or null before the first descent.</summary>
        public DescentProgress Progress { get; internal set; }

        /// <summary>The night the patron last turned back, or -1.</summary>
        public int RetreatedOnNight { get; internal set; }

        /// <summary>True while the patron has turned back and has not come back yet.</summary>
        public bool IsWaitingToReturn => Fate == PatronOutcome.Retreated;

        /// <summary>True once the descent is over for good (Triumph, Survived or Died).</summary>
        public bool IsFinished => Fate.HasValue && Fate.Value != PatronOutcome.Retreated;
    }
}
