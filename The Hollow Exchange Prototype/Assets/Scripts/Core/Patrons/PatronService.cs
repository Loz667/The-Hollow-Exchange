using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Brings one patron per night, on entering NightStart: a new patron, or one who turned back in the Hollow on an
    /// earlier night and returns (same cause and evidence, a new visit). A night is only generated once, so
    /// re-entering NightStart on the same night keeps the same patron. Plain C#.
    ///
    /// Each night, in order:
    /// 1. Once the run's PatronCount new patrons have arrived, no more come: the patron who has waited longest returns
    ///    (no draw).
    /// 2. Otherwise, if a waiting patron turned back at least MinNightsAway nights ago, one PatronDraw draw
    ///    NextInt(0, 2): the longest-waiting of them returns if it is 0, or regardless once they have waited
    ///    ForcedReturnNights.
    /// 3. Otherwise a new patron: PatronDraw over the pool minus waiting templates (the whole pool if that leaves
    ///    none) with no immediate repeat, then the encounter from the EvidenceGeneration stream.
    /// </summary>
    public sealed class PatronService : IDisposable
    {
        /// <summary>A patron who turned back on night n can return from night n + MinNightsAway.</summary>
        public const int MinNightsAway = 2;

        /// <summary>A patron who turned back on night n always returns by night n + ForcedReturnNights.</summary>
        public const int ForcedReturnNights = 3;

        readonly RunState state;
        readonly GameStateMachine stateMachine;
        readonly List<PatronTemplate> pool;
        readonly List<PatronInstance> arrivals = new List<PatronInstance>();
        readonly Dictionary<PatronInstance, Encounter> encounters = new Dictionary<PatronInstance, Encounter>();
        int currentNight = -1;
        PatronTemplate lastTemplate;

        /// <summary>Raised after a patron arrives (new or returning), with tonight's encounter.</summary>
        public event Action<Encounter> OnPatronArrived;

        /// <param name="pool">The templates to draw from. Null uses the run's InitialPatronPool; unlocks pass a
        /// larger pool.</param>
        public PatronService(RunState state, GameStateMachine stateMachine, IEnumerable<PatronTemplate> pool = null)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));

            this.pool = new List<PatronTemplate>(pool ?? state.Definition.InitialPatronPool);
            stateMachine.OnStateChanged += HandleStateChanged;
        }

        /// <summary>Stops listening to the state machine, so a finished run brings no more patrons.</summary>
        public void Dispose()
        {
            stateMachine.OnStateChanged -= HandleStateChanged;
        }

        /// <summary>Tonight's encounter, or null before the first night (or if the pool has no usable patron).</summary>
        public Encounter Current { get; private set; }

        /// <summary>Every new patron that has arrived this run, in order (returns are not added again).</summary>
        public IReadOnlyList<PatronInstance> Arrivals => arrivals;

        /// <summary>The templates patrons are drawn from.</summary>
        public IReadOnlyList<PatronTemplate> Pool => pool;

        /// <summary>Patrons who turned back and have not returned yet, longest-waiting first.</summary>
        public IReadOnlyList<PatronInstance> Waiting
        {
            get
            {
                var waiting = new List<PatronInstance>();
                foreach (var patron in arrivals)
                    if (patron.IsWaitingToReturn) waiting.Add(patron);
                waiting.Sort((a, b) => a.RetreatedOnNight.CompareTo(b.RetreatedOnNight));
                return waiting;
            }
        }

        /// <summary>Brings tonight's patron. Normally triggered by NightStart.</summary>
        internal void BeginNight()
        {
            int night = state.NightIndex;
            if (currentNight == night) return;
            currentNight = night;

            var encounter = ReturningPatron(night) ?? NewPatron(night);
            Current = encounter;
            if (encounter == null) return;

            lastTemplate = encounter.Patron.Template;
            OnPatronArrived?.Invoke(encounter);
        }

        Encounter ReturningPatron(int night)
        {
            var waiting = Waiting;
            if (waiting.Count == 0) return null;

            if (arrivals.Count >= state.Definition.PatronCount) return Return(waiting[0]);

            PatronInstance ready = null;
            foreach (var patron in waiting)
                if (night - patron.RetreatedOnNight >= MinNightsAway) { ready = patron; break; }
            if (ready == null) return null;

            bool drawn = state.Streams.Get(RandomPurpose.PatronDraw).NextInt(0, 2) == 0;
            bool forced = night - ready.RetreatedOnNight >= ForcedReturnNights;
            return drawn || forced ? Return(ready) : null;
        }

        Encounter Return(PatronInstance patron)
        {
            patron.Visits++;
            patron.Fate = null;
            var encounter = encounters[patron].ForReturnVisit(patron.Visits);
            encounters[patron] = encounter;
            return encounter;
        }

        Encounter NewPatron(int night)
        {
            if (arrivals.Count >= state.Definition.PatronCount) return null;

            var candidates = new List<PatronTemplate>();
            foreach (var template in pool)
                if (template != null && !IsWaiting(template)) candidates.Add(template);
            if (candidates.Count == 0) candidates.AddRange(pool);

            var chosen = PatronDraw.Draw(candidates, lastTemplate, state.Streams.Get(RandomPurpose.PatronDraw));
            var encounter = EncounterGenerator.Generate(chosen, night, state.Definition.NoiseEvidence,
                state.Streams.Get(RandomPurpose.EvidenceGeneration));
            if (encounter == null) return null;

            arrivals.Add(encounter.Patron);
            encounters[encounter.Patron] = encounter;
            return encounter;
        }

        bool IsWaiting(PatronTemplate template)
        {
            foreach (var patron in arrivals)
                if (patron.Template == template && patron.IsWaitingToReturn) return true;
            return false;
        }

        void HandleStateChanged(GameState from, GameState to)
        {
            if (to == GameState.NightStart) BeginNight();
        }
    }
}
