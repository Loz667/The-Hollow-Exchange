using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The colours of the screen flashes and how a flash fades. Plain C#.</summary>
    public static class FeedbackColours
    {
        public static readonly Color InsightUnlocked = new Color(0.3f, 0.9f, 0.4f);
        public static readonly Color GoldEarned = new Color(1f, 0.82f, 0.2f);
        public static readonly Color GoldSpent = new Color(0.7f, 0.25f, 0.2f);
        public static readonly Color Triumph = new Color(1f, 0.95f, 0.45f);
        public static readonly Color Survived = new Color(0.95f, 0.6f, 0.2f);
        public static readonly Color Died = new Color(0.85f, 0.1f, 0.1f);
        public static readonly Color Retreated = new Color(0.4f, 0.55f, 0.85f);

        /// <summary>The flash for a patron's outcome in the Raven Report.</summary>
        public static Color ForOutcome(PatronOutcome outcome)
        {
            switch (outcome)
            {
                case PatronOutcome.Triumph: return Triumph;
                case PatronOutcome.Died: return Died;
                case PatronOutcome.Retreated: return Retreated;
                default: return Survived;
            }
        }

        /// <summary>The flash's opacity: starts at peak and fades linearly to 0 at duration (0 outside it).</summary>
        public static float Alpha(float elapsed, float duration, float peak)
        {
            if (duration <= 0f || elapsed < 0f || elapsed >= duration) return 0f;
            return peak * (1f - elapsed / duration);
        }
    }
}
