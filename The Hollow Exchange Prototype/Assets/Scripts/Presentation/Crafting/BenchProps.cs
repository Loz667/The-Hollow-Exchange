using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>Colours for ingredients on the bench, so jars and the pieces laid out from them match. Presentation only.</summary>
    public static class BenchProps
    {
        static readonly Color[] Palette =
        {
            new Color(0.55f, 0.56f, 0.6f),  // grey (metal)
            new Color(0.5f, 0.32f, 0.17f),  // brown (leather)
            new Color(0.3f, 0.5f, 0.9f),    // blue
            new Color(0.95f, 0.5f, 0.2f),   // ember
            new Color(0.85f, 0.82f, 0.75f), // pale fur
            new Color(0.35f, 0.25f, 0.15f), // dark wood
            new Color(0.55f, 0.85f, 0.3f),  // green
            new Color(0.75f, 0.6f, 0.3f),   // amber
            new Color(0.6f, 0.35f, 0.6f),
            new Color(0.3f, 0.7f, 0.65f),
        };

        /// <summary>The colour for the ingredient at this place in the bench's jar row.</summary>
        public static Color ColourAt(int index) => Palette[((index % Palette.Length) + Palette.Length) % Palette.Length];
    }
}
