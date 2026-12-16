using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>Which book a panel is drawn as.</summary>
    public enum BookLook
    {
        /// <summary>The shop's ledger: a tidy account book in red leather with cream pages.</summary>
        Ledger = 0,

        /// <summary>The notebook: a worn, well-used tome with stained, darkened pages and scuffed leather.</summary>
        Tome = 1
    }

    /// <summary>
    /// Draws a panel as an open book: textures (made in code, no image files), a serif font and ink-coloured styles
    /// for labels, buttons and toggles. Use only inside OnGUI. Apply swaps them into the current GUI skin so panel code
    /// keeps using GUILayout.Label and GUILayout.Button; Restore puts the skin back.
    /// </summary>
    public sealed class BookStyle
    {
        static readonly string[] SerifFonts = { "Georgia", "Book Antiqua", "Palatino Linotype", "Constantia", "Times New Roman" };
        static BookStyle ledger, tome;
        static Font serif;

        Texture2D cover, page, buttonNormal, buttonHover, rule;
        GUIStyle label, heading, title, faded, button, toggle, box;
        GUIStyle savedLabel, savedButton, savedToggle, savedBox;

        public static BookStyle Get(BookLook look)
        {
            if (look == BookLook.Tome) return tome ?? (tome = new BookStyle(true));
            return ledger ?? (ledger = new BookStyle(false));
        }

        public GUIStyle Label => label;
        public GUIStyle Heading => heading;
        public GUIStyle Title => title;

        /// <summary>Lighter ink, for notes and hints.</summary>
        public GUIStyle Faded => faded;

        public Color Ink { get; private set; }

        BookStyle(bool worn)
        {
            Ink = worn ? new Color(0.24f, 0.15f, 0.07f) : new Color(0.17f, 0.09f, 0.05f);
            var fadedInk = worn ? new Color(0.42f, 0.3f, 0.17f) : new Color(0.38f, 0.27f, 0.18f);

            cover = worn ? MakeTomeCover() : MakeLedgerCover();
            page = worn ? MakeTomePage() : MakeLedgerPage();
            buttonNormal = MakeButton(worn ? new Color(0.68f, 0.55f, 0.35f) : new Color(0.86f, 0.79f, 0.63f), Ink);
            buttonHover = MakeButton(worn ? new Color(0.6f, 0.46f, 0.27f) : new Color(0.78f, 0.68f, 0.48f), Ink);
            rule = MakeSolid(new Color(Ink.r, Ink.g, Ink.b, 0.55f));

            var font = SerifFont();
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = ShopGui.BodySize, wordWrap = true, richText = true };
            SetText(label, Ink);
            faded = new GUIStyle(label) { fontStyle = FontStyle.Italic, fontSize = ShopGui.SmallSize };
            SetText(faded, fadedInk);
            heading = new GUIStyle(label) { fontStyle = FontStyle.Bold, fontSize = ShopGui.HeadingSize };
            title = new GUIStyle(label) { fontStyle = FontStyle.Bold, fontSize = ShopGui.TitleSize, alignment = TextAnchor.MiddleCenter };

            button = new GUIStyle(GUI.skin.button)
            {
                font = font, fontSize = ShopGui.BodySize, border = new RectOffset(3, 3, 3, 3),
                padding = new RectOffset(16, 16, 8, 8), richText = true
            };
            button.normal.background = buttonNormal;
            button.hover.background = buttonHover;
            button.active.background = buttonHover;
            button.focused.background = buttonNormal;
            SetText(button, Ink);

            toggle = new GUIStyle(GUI.skin.toggle) { font = font, fontSize = ShopGui.BodySize, wordWrap = true, richText = true };
            SetText(toggle, Ink);
            toggle.onNormal.textColor = toggle.onHover.textColor = toggle.onActive.textColor = Ink;

            box = new GUIStyle(GUI.skin.box) { font = font, fontSize = ShopGui.BodySize, wordWrap = true, richText = true };
            box.normal.background = buttonNormal;
            SetText(box, Ink);
        }

        /// <summary>Draws the cover and two pages filling area and returns the inner rectangles of the two pages.</summary>
        public void DrawBook(Rect area, out Rect left, out Rect right)
        {
            GUI.DrawTexture(area, cover, ScaleMode.StretchToFill);
            const float coverMargin = 22f;
            const float spine = 18f;
            var inner = new Rect(area.x + coverMargin, area.y + coverMargin, area.width - coverMargin * 2f, area.height - coverMargin * 2f);
            float pageWidth = (inner.width - spine) * 0.5f;
            var leftPage = new Rect(inner.x, inner.y, pageWidth, inner.height);
            var rightPage = new Rect(inner.x + pageWidth + spine, inner.y, pageWidth, inner.height);

            GUI.DrawTexture(leftPage, page, ScaleMode.StretchToFill);
            GUI.DrawTexture(rightPage, page, ScaleMode.StretchToFill);

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(inner.x + pageWidth, inner.y, spine, inner.height), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0f, 0f, 0.12f);
            GUI.DrawTexture(new Rect(inner.x + pageWidth - 14f, inner.y, 14f, inner.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rightPage.x, inner.y, 14f, inner.height), Texture2D.whiteTexture);
            GUI.color = previous;

            const float pagePadding = 34f;
            left = new Rect(leftPage.x + pagePadding, leftPage.y + pagePadding, leftPage.width - pagePadding * 2f, leftPage.height - pagePadding * 2f);
            right = new Rect(rightPage.x + pagePadding, rightPage.y + pagePadding, rightPage.width - pagePadding * 2f, rightPage.height - pagePadding * 2f);
        }

        /// <summary>Draws one page with a cover edge filling area and returns the inner rectangle to write on.</summary>
        public Rect DrawPage(Rect area)
        {
            GUI.DrawTexture(area, cover, ScaleMode.StretchToFill);
            const float coverMargin = 14f;
            const float pagePadding = 28f;
            var sheet = new Rect(area.x + coverMargin, area.y + coverMargin, area.width - coverMargin * 2f, area.height - coverMargin * 2f);
            GUI.DrawTexture(sheet, page, ScaleMode.StretchToFill);
            return new Rect(sheet.x + pagePadding, sheet.y + pagePadding, sheet.width - pagePadding * 2f, sheet.height - pagePadding * 2f);
        }

        /// <summary>A thin ink line, for under a title.</summary>
        public void Rule()
        {
            var r = GUILayoutUtility.GetRect(10f, 2f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), rule);
        }

        /// <summary>Puts the book's styles into the current skin, so GUILayout.Label, Button, Toggle and Box use them.</summary>
        public void Apply()
        {
            var skin = GUI.skin;
            savedLabel = skin.label;
            savedButton = skin.button;
            savedToggle = skin.toggle;
            savedBox = skin.box;
            skin.label = label;
            skin.button = button;
            skin.toggle = toggle;
            skin.box = box;
        }

        public void Restore()
        {
            if (savedLabel == null) return;
            var skin = GUI.skin;
            skin.label = savedLabel;
            skin.button = savedButton;
            skin.toggle = savedToggle;
            skin.box = savedBox;
            savedLabel = savedButton = savedToggle = savedBox = null;
        }

        /// <summary>A colour darkened enough to read as ink on the page, as a rich-text hex ("#5a2c10").</summary>
        public static string InkHex(Color color)
        {
            var ink = Color.Lerp(color, new Color(0.15f, 0.08f, 0.03f), 0.45f);
            return "#" + ColorUtility.ToHtmlStringRGB(ink);
        }

        static Font SerifFont()
        {
            if (serif != null) return serif;
            try
            {
                serif = Font.CreateDynamicFontFromOSFont(SerifFonts, ShopGui.BodySize);
            }
            catch (System.Exception)
            {
                serif = null;
            }
            return serif;
        }

        static void SetText(GUIStyle style, Color color)
        {
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
        }

        static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        static Texture2D MakeSolid(Color color)
        {
            var texture = NewTexture(2, 2);
            texture.SetPixels(new[] { color, color, color, color });
            texture.Apply();
            return texture;
        }

        static Texture2D MakeButton(Color fill, Color border)
        {
            const int size = 16;
            var texture = NewTexture(size, size);
            var edge = new Color(border.r, border.g, border.b, 0.8f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool onEdge = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    texture.SetPixel(x, y, onEdge ? edge : fill);
                }
            texture.Apply();
            return texture;
        }

        static Texture2D MakeLedgerPage()
        {
            const int w = 256, h = 384;
            var texture = NewTexture(w, h);
            var paper = new Color(0.96f, 0.92f, 0.81f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = (Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 0.04f;
                    float edge = Edge(x, y, w, h, 0.08f) * 0.12f;
                    texture.SetPixel(x, y, Shade(paper, grain - edge));
                }
            texture.Apply();
            return texture;
        }

        static Texture2D MakeTomePage()
        {
            const int w = 256, h = 384;
            var texture = NewTexture(w, h);
            var paper = new Color(0.84f, 0.73f, 0.52f);
            var stain = new Color(0.55f, 0.38f, 0.18f);
            var rings = new[] { new Vector3(70f, 300f, 38f), new Vector3(190f, 90f, 26f), new Vector3(150f, 220f, 18f) };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float blotch = Mathf.PerlinNoise(x * 0.025f + 11f, y * 0.025f + 7f);
                    float grain = (Mathf.PerlinNoise(x * 0.18f, y * 0.18f) - 0.5f) * 0.08f;
                    var color = Color.Lerp(paper, stain, Mathf.Clamp01((blotch - 0.55f) * 1.2f));

                    foreach (var ring in rings)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(ring.x, ring.y));
                        float band = Mathf.Clamp01(1f - Mathf.Abs(d - ring.z) / 3f);
                        color = Color.Lerp(color, stain, band * 0.35f);
                    }

                    float spot = Mathf.PerlinNoise(x * 0.6f + 3f, y * 0.6f + 5f);
                    if (spot > 0.82f) color = Color.Lerp(color, stain, (spot - 0.82f) * 2.5f);

                    float edge = Edge(x, y, w, h, 0.14f);
                    texture.SetPixel(x, y, Shade(color, grain - edge * 0.38f));
                }
            texture.Apply();
            return texture;
        }

        static Texture2D MakeLedgerCover()
        {
            const int w = 256, h = 192;
            var texture = NewTexture(w, h);
            var leather = new Color(0.36f, 0.08f, 0.07f);
            var gold = new Color(0.78f, 0.62f, 0.25f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = (Mathf.PerlinNoise(x * 0.3f, y * 0.3f) - 0.5f) * 0.08f;
                    int fromEdge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
                    var color = fromEdge == 4 || fromEdge == 5 ? gold : Shade(leather, grain - Edge(x, y, w, h, 0.1f) * 0.15f);
                    texture.SetPixel(x, y, color);
                }
            texture.Apply();
            return texture;
        }

        static Texture2D MakeTomeCover()
        {
            const int w = 256, h = 192;
            var texture = NewTexture(w, h);
            var leather = new Color(0.2f, 0.13f, 0.07f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = (Mathf.PerlinNoise(x * 0.35f, y * 0.35f) - 0.5f) * 0.12f;
                    float wear = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.04f + 20f, y * 0.04f) - 0.5f) * 0.25f;
                    float scratch = Mathf.Abs(Mathf.Sin((x * 0.9f + y * 0.35f) * 0.21f)) > 0.995f ? 0.12f : 0f;
                    float corner = Mathf.Clamp01(1f - Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y)) / 18f) * 0.18f;
                    texture.SetPixel(x, y, Shade(leather, grain + wear + scratch + corner));
                }
            texture.Apply();
            return texture;
        }

        /// <summary>0 in the middle rising to 1 at the edges, over the given fraction of the size.</summary>
        static float Edge(int x, int y, int w, int h, float fraction)
        {
            float dx = Mathf.Min(x, w - 1 - x) / (w * fraction);
            float dy = Mathf.Min(y, h - 1 - y) / (h * fraction);
            return 1f - Mathf.Clamp01(Mathf.Min(dx, dy));
        }

        static Color Shade(Color color, float amount)
        {
            return new Color(Mathf.Clamp01(color.r + amount), Mathf.Clamp01(color.g + amount), Mathf.Clamp01(color.b + amount), 1f);
        }
    }
}
