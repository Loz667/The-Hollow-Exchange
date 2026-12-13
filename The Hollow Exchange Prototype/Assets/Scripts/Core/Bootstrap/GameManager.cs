using System;
using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// The composition root. Creates the state machine, loads the player profile, builds the unlock service and
    /// starts runs as RunSession objects (disposing the previous one). Holds no game rules: a UI (the debug harness,
    /// later the shop) calls the session's steps. Without a RunDefinition assigned it still boots to MetaHub and
    /// reports the problem through ConfigurationError.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField, Tooltip("The run's content. Generated in Phase 12 (seed content).")]
        RunDefinition runDefinition;

        [SerializeField, Tooltip("Log every state change to the console.")]
        bool logStateChanges = true;

        readonly System.Random seedPicker = new System.Random();

        /// <summary>The game's state machine. Null until Awake has run.</summary>
        public GameStateMachine StateMachine { get; private set; }

        public ProfileService Profiles { get; private set; }
        public UnlockService Unlocks { get; private set; }

        /// <summary>The current run, or null at the hub before the first run.</summary>
        public RunSession Session { get; private set; }

        public RunDefinition RunDefinition => runDefinition;

        /// <summary>The seed of the latest run started, or null if none was started.</summary>
        public int? LastSeed { get; private set; }

        /// <summary>Why runs cannot start, or empty when they can.</summary>
        public string ConfigurationError { get; private set; } = string.Empty;

        public bool CanStartRun => string.IsNullOrEmpty(ConfigurationError) && StateMachine?.Current == GameState.MetaHub;

        /// <summary>Raised after a new run's session has been built and its first night has begun.</summary>
        public event Action<RunSession> OnRunStarted;

        void Awake()
        {
            StateMachine = new GameStateMachine();
            if (logStateChanges) StateMachine.OnStateChanged += LogStateChange;

            Profiles = new ProfileService(new FileSaveStore());
            var load = Profiles.Load();
            Debug.Log("[HollowExchange] Profile: " + load + " (" + Profiles.Profile.Renown + " Renown).");

            if (runDefinition == null)
            {
                ConfigurationError = "No RunDefinition is assigned to the GameManager. Create the seed content " +
                                     "(Phase 12) and assign it in the Inspector.";
                Debug.LogWarning("[HollowExchange] " + ConfigurationError);
            }
            else
            {
                Unlocks = new UnlockService(runDefinition, Profiles);
            }

            StateMachine.TryTransition(GameState.MetaHub);
        }

        void OnDestroy()
        {
            Session?.Dispose();
            if (StateMachine != null) StateMachine.OnStateChanged -= LogStateChange;
        }

        /// <summary>Starts a run with a new random seed.</summary>
        public StepResult StartRandomRun() => StartRun(seedPicker.Next(1, int.MaxValue));

        /// <summary>Starts a run again with the latest seed.</summary>
        public StepResult ReplayLastSeed()
        {
            return LastSeed.HasValue ? StartRun(LastSeed.Value) : StepResult.Fail("No run has been played yet.");
        }

        /// <summary>Builds a new run from the profile's unlocks and starts its first night. Only at the hub.</summary>
        public StepResult StartRun(int seed)
        {
            if (!string.IsNullOrEmpty(ConfigurationError)) return StepResult.Fail(ConfigurationError);
            if (StateMachine.Current != GameState.MetaHub)
                return StepResult.Fail("Runs start from the hub; the game is in " + StateMachine.Current + ".");

            Session?.Dispose();
            Session = new RunSession(runDefinition, Unlocks.BuildRunStart(), seed, StateMachine, Profiles);
            LastSeed = seed;

            var begun = Session.Begin();
            if (begun.Success) OnRunStarted?.Invoke(Session);
            return begun;
        }

        /// <summary>Returns to the hub once the run has reached RunEnd.</summary>
        public StepResult ReturnToHub()
        {
            if (Session == null) return StepResult.Fail("No run is in progress.");
            var result = Session.ReturnToHub();
            if (result.Success) Session.Dispose();
            return result;
        }

        static void LogStateChange(GameState from, GameState to)
        {
            Debug.Log("[HollowExchange] State: " + from + " -> " + to);
        }
    }
}
