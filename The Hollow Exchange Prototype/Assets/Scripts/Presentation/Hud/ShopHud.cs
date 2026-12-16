using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The HUD (IMGUI, top right): night, patrons finished, gold and deaths during a run, Renown at the hub, a one-line
    /// hint for the state, and the Notebook button. Tab (or the gamepad's north button) also opens the notebook.
    /// </summary>
    public sealed class ShopHud : MonoBehaviour
    {
        const float Width = 760f;

        [SerializeField] GameManager game;
        [SerializeField] NotebookPanel notebook;
        [SerializeField] ShopInput input;

        GUIStyle style;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (notebook == null) notebook = FindFirstObjectByType<NotebookPanel>();
            if (input == null) input = FindFirstObjectByType<ShopInput>();
        }

        void OnEnable()
        {
            if (input != null) input.OnNotebook += ToggleNotebook;
        }

        void OnDisable()
        {
            if (input != null) input.OnNotebook -= ToggleNotebook;
        }

        void ToggleNotebook()
        {
            if (notebook != null && (notebook.IsOpen || notebook.CanOpen)) notebook.Toggle();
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
                stats = "Night " + run.NightNumber + "    Patrons finished " + run.PatronsServed + "/" + run.Definition.PatronCount +
                        "    Gold " + session.Economy.Gold + "    Deaths " + run.Deaths + "/" + run.Definition.MaxPatronDeaths;
            }
            else
            {
                stats = "Renown " + (game.Profiles != null ? game.Profiles.Profile.Renown : 0);
            }

            var matrix = ShopGui.Begin();
            style = style ?? new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            style.fontSize = ShopGui.BodySize;
            string text = stats + "\n" + StateHints.For(state);
            float height = style.CalcHeight(new GUIContent(text), Width) + 8f;
            GUI.Box(new Rect(ShopGui.Width - Width - 24f, 18f, Width, height), text, style);

            if (notebook != null && notebook.CanOpen && !ShopPanel.AnyOpen &&
                GUI.Button(new Rect(24f, 18f, 260f, 56f), "Notebook (Tab)"))
                notebook.Open();
            ShopGui.End(matrix);
        }
    }
}
