using UnityEngine;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// A short full-screen colour tint as feedback (no audio): green when an insight unlocks, gold when gold is
    /// earned, dim red when it is spent, and the outcome colour when the Raven Report is opened. Follows the current
    /// run's events and lets go of them when the run is replaced.
    /// </summary>
    public sealed class FeedbackFlash : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] float duration = 0.45f;
        [SerializeField] float peakAlpha = 0.3f;

        RunSession watched;
        Color color;
        float startedAt = float.NegativeInfinity;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
        }

        /// <summary>Starts a flash of this colour, replacing any flash in progress.</summary>
        public void Flash(Color flashColor)
        {
            color = flashColor;
            startedAt = Time.unscaledTime;
        }

        void Update()
        {
            var session = game != null ? game.Session : null;
            if (session == watched) return;
            Unwatch();
            watched = session;
            if (watched == null) return;
            watched.Ledger.OnInsightUnlocked += HandleInsight;
            watched.Economy.OnTransactionRecorded += HandleGold;
        }

        void OnDestroy() => Unwatch();

        void Unwatch()
        {
            if (watched == null) return;
            watched.Ledger.OnInsightUnlocked -= HandleInsight;
            watched.Economy.OnTransactionRecorded -= HandleGold;
            watched = null;
        }

        void HandleInsight(InsightDefinition insight) => Flash(FeedbackColours.InsightUnlocked);

        void HandleGold(GoldTransaction transaction)
        {
            if (transaction.Amount != 0) Flash(transaction.IsIncome ? FeedbackColours.GoldEarned : FeedbackColours.GoldSpent);
        }

        void OnGUI()
        {
            float alpha = FeedbackColours.Alpha(Time.unscaledTime - startedAt, duration, peakAlpha);
            if (alpha <= 0f) return;
            var previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
