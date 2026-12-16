using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The shop's IMGUI is laid out on a 1920 x 1080 reference screen and scaled to fit the real one, so it keeps its
    /// size on any resolution. Every OnGUI that draws calls Begin first and End last; positions from the camera go
    /// through FromScreen. Font sizes are for the reference screen.
    /// </summary>
    public static class ShopGui
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        public const int BodySize = 24;
        public const int SmallSize = 20;
        public const int HeadingSize = 28;
        public const int TitleSize = 36;

        /// <summary>How many screen pixels one reference pixel covers.</summary>
        public static float Factor => Mathf.Max(0.25f, Mathf.Min(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight));

        /// <summary>The visible width in reference pixels (wider than 1920 on screens wider than 16:9).</summary>
        public static float Width => Screen.width / Factor;

        /// <summary>The visible height in reference pixels.</summary>
        public static float Height => Screen.height / Factor;

        /// <summary>Scales the GUI to the reference screen and sets the default skin's font sizes. Returns the matrix to restore.</summary>
        public static Matrix4x4 Begin()
        {
            var previous = GUI.matrix;
            float f = Factor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(f, f, 1f));
            var skin = GUI.skin;
            skin.label.fontSize = BodySize;
            skin.button.fontSize = BodySize;
            skin.box.fontSize = BodySize;
            skin.toggle.fontSize = BodySize;
            skin.textField.fontSize = BodySize;
            skin.button.padding = new RectOffset(16, 16, 8, 8);
            return previous;
        }

        public static void End(Matrix4x4 previous) => GUI.matrix = previous;

        /// <summary>A camera screen point (pixels, origin bottom left) in reference GUI coordinates (origin top left).</summary>
        public static Vector2 FromScreen(Vector3 screenPoint)
        {
            float f = Factor;
            return new Vector2(screenPoint.x / f, (Screen.height - screenPoint.y) / f);
        }

        /// <summary>
        /// Draws text centred over a world position (call between Begin and End). Returns false if the point is
        /// behind the camera.
        /// </summary>
        public static bool WorldLabel(Camera cam, Vector3 world, string text, GUIStyle style, float width = 360f, float height = 34f)
        {
            if (cam == null) return false;
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z < 0f) return false;
            var p = FromScreen(screen);
            GUI.Label(new Rect(p.x - width * 0.5f, p.y - height * 0.5f, width, height), text, style);
            return true;
        }

        /// <summary>A bold, centred label style with a dark outline-like shadow for text over the 3D scene.</summary>
        public static GUIStyle SceneLabel(int size, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = size, wordWrap = false
            };
            style.normal.textColor = color;
            return style;
        }

        /// <summary>The whole visible screen in reference coordinates.</summary>
        public static Rect FullScreen => new Rect(0f, 0f, Width, Height);
    }
}
