using System.Collections.Generic;
using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Base for the shop's IMGUI panels. Only one is open at a time; while one is open the player cannot move and
    /// Pause closes it. A panel closes itself when it can no longer open (for example the state moved on). Panels
    /// hold no rules: they call ShopFlow, ShopInvestigation or public service API.
    ///
    /// Laid out on the 1920 x 1080 reference screen (ShopGui). A plain panel is a box on the right; a panel with a
    /// Book look is drawn as an open book in the middle of the screen, with DrawContents on the left page and
    /// DrawRightPage, the message and the buttons on the right page.
    /// </summary>
    public abstract class ShopPanel : MonoBehaviour
    {
        const float PlainWidth = 760f;
        const float BookWidth = 1560f;
        const float BookHeight = 900f;
        static readonly List<ShopPanel> OpenPanels = new List<ShopPanel>();

        [SerializeField] GameManager game;
        [SerializeField] PlayerMover mover;
        [SerializeField] ShopInput input;

        Vector2 scroll, rightScroll;
        GUIStyle wrap, bold;
        BookStyle book;
        bool couldOpen;

        /// <summary>The last message from an action in this panel.</summary>
        protected string Message { get; set; } = string.Empty;

        protected GameManager Game => game;

        protected RunSession Session => game != null ? game.Session : null;

        public bool IsOpen { get; private set; }

        protected abstract string Title { get; }

        /// <summary>Null for a plain panel; otherwise the book it is drawn as.</summary>
        protected virtual BookLook? Book => null;

        /// <summary>The heading of a book's right page, or null for none.</summary>
        protected virtual string RightPageTitle => null;

        /// <summary>True when the panel has something to show now.</summary>
        public virtual bool CanOpen => Session != null;

        /// <summary>True for panels that open by themselves the moment they can (night end, run end).</summary>
        protected virtual bool OpensItself => false;

        /// <summary>The book's styles while drawing a book panel, otherwise null.</summary>
        protected BookStyle Style => book;

        /// <summary>
        /// True for a close-up view drawn over the 3D scene (DrawOverlay) instead of a box or book. Such views also
        /// take the Interact press (InteractionDriver leaves it to them).
        /// </summary>
        protected virtual bool IsOverlay => false;

        /// <summary>True while an open panel takes the Interact press itself (a close-up view).</summary>
        public static bool TakesInteract
        {
            get
            {
                foreach (var panel in OpenPanels) if (panel.IsOverlay) return true;
                return false;
            }
        }

        /// <summary>The shop's input (close-up views read the pointer and sticks from it).</summary>
        protected ShopInput Controls => input;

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
            scroll = rightScroll = Vector2.zero;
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

        /// <summary>True while any shop panel is open.</summary>
        public static bool AnyOpen => OpenPanels.Count > 0;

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
            var matrix = ShopGui.Begin();
            try
            {
                if (IsOverlay) DrawOverlay();
                else if (Book.HasValue) DrawAsBook(Book.Value);
                else DrawPlain();
            }
            finally
            {
                if (book != null) book.Restore();
                book = null;
                ShopGui.End(matrix);
            }
        }

        void DrawPlain()
        {
            wrap = wrap ?? new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            bold = bold ?? new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = ShopGui.HeadingSize, wordWrap = true };
            wrap.fontSize = ShopGui.BodySize;

            float height = Mathf.Min(860f, ShopGui.Height - 240f);
            var area = new Rect(ShopGui.Width - PlainWidth - 24f, 130f, PlainWidth, height);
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

        void DrawAsBook(BookLook look)
        {
            book = BookStyle.Get(look);
            float width = Mathf.Min(BookWidth, ShopGui.Width - 60f);
            float height = Mathf.Min(BookHeight, ShopGui.Height - 130f);
            var area = new Rect((ShopGui.Width - width) * 0.5f, (ShopGui.Height - height) * 0.5f + 30f, width, height);
            book.DrawBook(area, out var left, out var right);
            book.Apply();

            GUILayout.BeginArea(left);
            GUILayout.Label(Title, book.Title);
            book.Rule();
            GUILayout.Space(8);
            scroll = GUILayout.BeginScrollView(scroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            DrawContents();
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUILayout.BeginArea(right);
            if (!string.IsNullOrEmpty(RightPageTitle))
            {
                GUILayout.Label(RightPageTitle, book.Heading);
                book.Rule();
                GUILayout.Space(6);
            }
            rightScroll = GUILayout.BeginScrollView(rightScroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            DrawRightPage();
            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(Message))
            {
                GUILayout.Space(6);
                GUILayout.Label(Message, book.Label);
            }
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            DrawButtons();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close (Esc)")) Close();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>The panel's body, inside a scroll view (a book's left page).</summary>
        protected abstract void DrawContents();

        /// <summary>A book's right page, above the message and buttons. Unused by plain panels.</summary>
        protected virtual void DrawRightPage() { }

        /// <summary>A close-up view's GUI over the 3D scene (reference coordinates). Only when IsOverlay.</summary>
        protected virtual void DrawOverlay() { }

        /// <summary>Extra buttons drawn left of Close, below the body.</summary>
        protected virtual void DrawButtons() { }

        protected void Text(string text)
        {
            if (book != null) GUILayout.Label(text, book.Label);
            else GUILayout.Label(text, wrap);
        }

        /// <summary>Secondary text: a note or a hint.</summary>
        protected void Note(string text)
        {
            if (book != null) GUILayout.Label(text, book.Faded);
            else GUILayout.Label(text, wrap);
        }

        protected void Heading(string text)
        {
            GUILayout.Space(10);
            if (book != null) GUILayout.Label(text, book.Heading);
            else GUILayout.Label(text, bold);
        }
    }
}
