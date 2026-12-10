using UnityEngine;

namespace HollowExchange.Core
{
    /// <summary>
    /// Thin bootstrap MonoBehaviour and, later, the composition root: it will build the services and pass them
    /// around. For now it creates the state machine and moves it from Boot to MetaHub.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        /// <summary>The game's state machine. Null until Awake has run.</summary>
        public GameStateMachine StateMachine { get; private set; }

        void Awake()
        {
            Debug.Log("[HollowExchange] GameManager booted. Run services arrive in later phases.");

            StateMachine = new GameStateMachine();
            StateMachine.OnStateChanged += LogStateChange;
            StateMachine.TryTransition(GameState.MetaHub);
        }

        void OnDestroy()
        {
            if (StateMachine != null) StateMachine.OnStateChanged -= LogStateChange;
        }

        static void LogStateChange(GameState from, GameState to)
        {
            Debug.Log("[HollowExchange] State: " + from + " -> " + to);
        }
    }
}
