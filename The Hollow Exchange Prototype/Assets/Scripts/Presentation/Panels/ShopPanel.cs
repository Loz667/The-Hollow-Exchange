using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Base for the shop's IMGUI panels. Only one is open at a time; while one is open the player cannot move and
    /// Pause closes it. A panel closes itself when it can no longer open (for example the state moved on). Panels
    /// hold no rules: they call ShopFlow, ShopInvestigation or public service API.
    /// </summary>
    public abstract class ShopPanel : MonoBehaviour
    {
        const float Width = 480f;
        static readonly List<ShopPanel> OpenPanels = new List<ShopPanel>();

        [SerializeField] GameManager game;
        [SerializeField] PlayerMover mover;
        [SerializeField] ShopInput input;

        Vector2 scroll;
        GUIStyle wrap, bold;
        bool couldOpen;

        /// <summary>The last message from an action in this panel.</summary>
        protected string Message { get; set; } = string.Empty;

        protected GameManager Game => game;

        protected RunSession Session => game != null ? game.Session : null;

        public bool IsOpen { get; private set; }

        protected abstract string Title { get; }

        /// <summary>True when the panel has something to show now.</summary>
        public virtual bool CanOpen => Session != null;

        /// <summary>True for panels that open by themselves the moment they can (night end, run end).</summary>
        protected virtual bool OpensItself => false;

        protected virtual void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (mover == null) mover = FindFirstObjectByType<PlayerMover>();
            if (input == null) input = FindFirstObjectByType<ShopInput>();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || !CanOpen) return;
            foreach (var other in OpenPanels.ToArray()) other.Close();
            IsOpen = true;
            OpenPanels.Add(this);
            Message = string.Empty;
            scroll = Vector2.zero;
            if (mover != null) mover.enabled = false;
            if (input != null) input.SetModal(this, Close);
            OnOpened();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OpenPanels.Remove(this);
            if (OpenPanels.Count == 0 && mover != null) mover.enabled = true;
            if (input != null) input.ClearModal(this);
            OnClosed();
        }

        protected virtual void OnOpened() { }

        protected virtual void OnClosed() { }

        protected virtual void Update()
        {
            bool canOpen = CanOpen;
            if (IsOpen && !canOpen) Close();
            if (OpensItself && canOpen && !couldOpen) Open();
            couldOpen = canOpen;
        }

        void OnDisable() => Close();

        void OnGUI()
        {
            if (!IsOpen) return;
            wrap = wrap ?? new GUIStyle(GUI.skin.label) { wordWrap = true };
            bold = bold ?? new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15, wordWrap = true };

            var area = new Rect(Screen.width - Width - 16f, 70f, Width, Mathf.Min(600f, Screen.height - 160f));
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(Title, bold);
            scroll = GUILayout.BeginScrollView(scroll);
            DrawContents();
            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(Message)) GUILayout.Label(Message, wrap);
            GUILayout.BeginHorizontal();
            DrawButtons();
            if (GUILayout.Button("Close (Esc)")) Close();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>The panel's body, inside a scroll view.</summary>
        protected abstract void DrawContents();

        /// <summary>Extra buttons drawn left of Close, below the body.</summary>
        protected virtual void DrawButtons() { }

        protected void Text(string text) => GUILayout.Label(text, wrap);

        protected void Heading(string text)
        {
            GUILayout.Space(6);
            GUILayout.Label(text, bold);
        }
    }
}
