using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The HUD (IMGUI, top right): night, gold, deaths and seed during a run, Renown at the hub, and a one-line hint for the state.</summary>
    public sealed class ShopHud : MonoBehaviour
    {
        const float Width = 460f;

        [SerializeField] GameManager game;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
        }

        void OnGUI()
        {
            if (game == null || game.StateMachine == null) return;
            var state = game.StateMachine.Current;
            var session = game.Session;

            string stats;
            if (session != null && state != GameState.MetaHub)
            {
                var run = session.State;
                stats = "Night " + run.NightNumber + "/" + run.Definition.PatronCount + "    Gold " + session.Economy.Gold +
                        "    Deaths " + run.Deaths + "/" + run.Definition.MaxPatronDeaths + "    Seed " + session.Seed;
            }
            else
            {
                stats = "Renown " + (game.Profiles != null ? game.Profiles.Profile.Renown : 0);
            }

            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 13 };
            GUI.Box(new Rect(Screen.width - Width - 16f, 12f, Width, 50f), stats + "\n" + StateHints.For(state), style);
        }
    }
}
