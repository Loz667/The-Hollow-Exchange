using UnityEngine;
using HollowExchange.Data;

namespace HollowExchange.Core
{
    /// <summary>
    /// Thin bootstrap MonoBehaviour and composition root. It asks GameRunFactory to build the run from
    /// the run setup and moves the game from Boot to ShopIdle.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int totalNights = 1;
        [SerializeField] private RunSetupDefinition runSetup;

        /// <summary>The running session. Null until Awake has run.</summary>
        public GameSession Session { get; private set; }

        /// <summary>Drives the commission loop. Null until Awake has run.</summary>
        public CommissionService Commissions { get; private set; }

        void Awake()
        {
            if (runSetup == null)
                Debug.Log("[HollowExchange] No RunSetupDefinition assigned; starting with 0 gold, no stock, no commissions. Run Hollow Exchange > Phase 8 > Create Seed Content.");

            var run = GameRunFactory.Create(runSetup, totalNights);
            Session = run.Session;
            Commissions = run.Commissions;

            Debug.Log("[HollowExchange] Run started: " + Session.Economy.Gold + " gold, "
                + Session.Inventory.GetAll().Count + " ingredient types in stock, supplier sells "
                + Session.Supplier.Catalogue.Count + " ingredients, "
                + Session.Knowledge.GetUnlockedRecipes().Count + " recipes available, "
                + (Commissions.NextCommission != null ? "first customer waiting" : "no commissions") + ".");

            Session.StateMachine.OnStateChanged += LogStateChange;
            Session.StateMachine.TryTransition(GameState.ShopIdle);
        }

        void OnDestroy()
        {
            if (Session != null) Session.StateMachine.OnStateChanged -= LogStateChange;
        }

        static void LogStateChange(GameState from, GameState to)
        {
            Debug.Log("[HollowExchange] State: " + from + " -> " + to);
        }
    }
}
