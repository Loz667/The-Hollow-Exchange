using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Everything that changes during one run: the seed and its random streams, the night, gold, the boon and
    /// unlock modifiers, and the history of patron results. Deaths and patrons served are counted from the
    /// history so they can never disagree with it. Plain C#. Read-only outside Core.
    /// </summary>
    public sealed class RunState
    {
        readonly List<PatronResult> history = new List<PatronResult>();

        /// <param name="startingGold">Overrides the run's starting gold (unlocks can add to it). Null uses the definition's value.</param>
        public RunState(RunDefinition definition, int seed, IRandomStreams streams, int? startingGold = null)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (streams == null) throw new ArgumentNullException(nameof(streams));

            Definition = definition;
            Seed = seed;
            Streams = streams;
            Gold = startingGold ?? definition.StartingGold;
            Modifiers = new RunModifiers();
        }

        /// <summary>Creates a run whose random streams are derived from the seed.</summary>
        public static RunState Create(RunDefinition definition, int seed, int? startingGold = null)
        {
            return new RunState(definition, seed, new SeededRandomStreams(seed), startingGold);
        }

        public RunDefinition Definition { get; }
        public int Seed { get; }

        /// <summary>The run's random streams. The same seed gives the same streams.</summary>
        public IRandomStreams Streams { get; }

        public RunModifiers Modifiers { get; }

        /// <summary>Current gold. Phase 4's Economy is the only code that changes it.</summary>
        public int Gold { get; internal set; }

        /// <summary>0 for the first night. One patron comes each night: a new one or one returning.</summary>
        public int NightIndex { get; private set; }

        /// <summary>1 for the first night (for display).</summary>
        public int NightNumber => NightIndex + 1;

        /// <summary>Finished patrons only (cleared or died). A patron who turned back is not here until they finish.</summary>
        public IReadOnlyList<PatronResult> History => history;

        /// <summary>Patrons whose descent is over (cleared or died).</summary>
        public int PatronsServed => history.Count;

        /// <summary>How many times a patron has turned back this run.</summary>
        public int Retreats { get; private set; }
        public int PatronsSurvived => Count(r => r.Outcome != PatronOutcome.Died);
        public int Triumphs => Count(r => r.Outcome == PatronOutcome.Triumph);
        public int Discoveries => Count(r => r.DiscoveryGranted);
        public int Deaths => Count(r => r.Outcome == PatronOutcome.Died);

        /// <summary>Deaths left before the run is lost. Never below 0.</summary>
        public int LivesRemaining => Math.Max(0, Definition.MaxPatronDeaths - Deaths);

        public int PatronsRemaining => Math.Max(0, Definition.PatronCount - PatronsServed);
        public bool AllPatronsServed => PatronsServed >= Definition.PatronCount;

        public event Action<int> OnNightChanged;
        public event Action<PatronResult> OnPatronResultRecorded;

        internal void AdvanceNight()
        {
            NightIndex++;
            OnNightChanged?.Invoke(NightIndex);
        }

        internal void RecordRetreat()
        {
            Retreats++;
        }

        /// <summary>Adds a finished patron to the history. A null result is ignored.</summary>
        internal void RecordPatronResult(PatronResult result)
        {
            if (result == null) return;
            history.Add(result);
            OnPatronResultRecorded?.Invoke(result);
        }

        int Count(Func<PatronResult, bool> predicate)
        {
            int total = 0;
            foreach (var result in history)
                if (predicate(result)) total++;
            return total;
        }
    }
}
