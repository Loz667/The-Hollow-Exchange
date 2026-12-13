using System;
using System.Collections.Generic;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Brings one patron per night. On entering NightStart it draws a template (PatronDraw stream, no immediate
    /// repeat) and generates the encounter (EvidenceGeneration stream) for the run's current night. A night is only
    /// generated once, so re-entering NightStart on the same night keeps the same patron. Plain C#.
    /// </summary>
    public sealed class PatronService : IDisposable
    {
        readonly RunState state;
        readonly GameStateMachine stateMachine;
        readonly List<PatronTemplate> pool;
        readonly List<PatronInstance> arrivals = new List<PatronInstance>();

        /// <summary>Raised after a new patron arrives, with the new encounter.</summary>
        public event Action<Encounter> OnPatronArrived;

        /// <param name="pool">The templates to draw from. Null uses the run's InitialPatronPool; Phase 10 unlocks pass
        /// a larger pool.</param>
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

        /// <summary>Every patron that has arrived this run, in order.</summary>
        public IReadOnlyList<PatronInstance> Arrivals => arrivals;

        /// <summary>The templates patrons are drawn from.</summary>
        public IReadOnlyList<PatronTemplate> Pool => pool;

        /// <summary>Draws and generates tonight's patron. Normally triggered by NightStart.</summary>
        internal void BeginNight()
        {
            int night = state.NightIndex;
            if (Current != null && Current.Patron.NightIndex == night) return;

            var previous = arrivals.Count > 0 ? arrivals[arrivals.Count - 1].Template : null;
            var template = PatronDraw.Draw(pool, previous, state.Streams.Get(RandomPurpose.PatronDraw));
            var encounter = EncounterGenerator.Generate(template, night, state.Definition.NoiseEvidence,
                state.Streams.Get(RandomPurpose.EvidenceGeneration));

            Current = encounter;
            if (encounter == null) return;

            arrivals.Add(encounter.Patron);
            OnPatronArrived?.Invoke(encounter);
        }

        void HandleStateChanged(GameState from, GameState to)
        {
            if (to == GameState.NightStart) BeginNight();
        }
    }
}
