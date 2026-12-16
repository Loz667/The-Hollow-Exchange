using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The raven: after the patron leaves, the screen fades through the night and the raven (a small cube) is on the
    /// perch when it clears. HasLanded opens the raven window. Shown during RavenReport and BoonPick.
    /// </summary>
    public sealed class RavenPresenter : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] Transform raven;
        [SerializeField] float leaveSeconds = 1.5f;
        [SerializeField] float fadeSeconds = 2f;

        RavenReport shown;
        float sentAt = float.NegativeInfinity;
        Vector3 perch;
        GUIStyle caption;

        /// <summary>True once the raven is on the perch for tonight's report.</summary>
        public bool HasLanded { get; private set; }

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (raven == null) return;
            perch = raven.position;
            raven.gameObject.SetActive(false);
        }

        bool AfterSend
        {
            get
            {
                var session = game != null ? game.Session : null;
                return session != null &&
                       (session.CurrentState == GameState.RavenReport || session.CurrentState == GameState.BoonPick);
            }
        }

        float Elapsed => Time.time - sentAt;

        void Update()
        {
            bool after = AfterSend;
            var report = after ? game.Session.Descent.LastReport : null;
            if (report != null && report != shown)
            {
                shown = report;
                sentAt = Time.time;
            }

            HasLanded = after && report != null && Elapsed >= leaveSeconds + fadeSeconds * 0.5f;
            if (raven == null) return;
            raven.gameObject.SetActive(HasLanded);
            if (HasLanded) raven.position = perch + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.03f);
        }

        void OnGUI()
        {
            if (!AfterSend) return;
            float t = (Elapsed - leaveSeconds) / fadeSeconds;
            if (t <= 0f || t >= 1f) return;

            float alpha = 1f - Mathf.Abs(t * 2f - 1f);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            var matrix = ShopGui.Begin();
            caption = caption ?? new GUIStyle(GUI.skin.label) { fontSize = ShopGui.TitleSize, alignment = TextAnchor.MiddleCenter };
            GUI.Label(ShopGui.FullScreen, t < 0.5f ? "The night passes..." : "Morning.", caption);
            ShopGui.End(matrix);
            GUI.color = previous;
        }
    }
}
