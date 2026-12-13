using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The pause menu: Pause (Esc or Start) opens it when no other panel is open. Time stops while it is open.
    /// Resume, How to play and Quit.
    /// </summary>
    public sealed class PauseMenu : ShopPanel
    {
        [SerializeField] ShopInput pauseInput;
        [SerializeField] HelpPanel help;

        protected override string Title => "Paused";

        public override bool CanOpen => true;

        protected override void Awake()
        {
            base.Awake();
            if (pauseInput == null) pauseInput = FindFirstObjectByType<ShopInput>();
            if (help == null) help = FindFirstObjectByType<HelpPanel>();
        }

        void OnEnable()
        {
            if (pauseInput != null) pauseInput.OnPause += Open;
        }

        void OnDestroy()
        {
            if (pauseInput != null) pauseInput.OnPause -= Open;
            Time.timeScale = 1f;
        }

        protected override void OnOpened() => Time.timeScale = 0f;

        protected override void OnClosed() => Time.timeScale = 1f;

        protected override void DrawContents()
        {
            Text("The shop waits for you.");
            if (GUILayout.Button("Resume")) Close();
            if (help != null && GUILayout.Button("How to play")) help.Open();
            if (GUILayout.Button("Quit")) Quit();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
