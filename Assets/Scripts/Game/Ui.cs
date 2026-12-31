using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Phasmo
{
    /// <summary>The few shapes every screen is made of, on a 1920 x 1080 page.</summary>
    public static class Ui
    {
        public static readonly Color Bone = new Color(.86f, .83f, .74f), Dim = new Color(.86f, .83f, .74f, .62f), Faint = new Color(.86f, .83f, .74f, .16f),
            Ink = new Color(.13f, .10f, .08f), Pencil = new Color(.13f, .10f, .08f, .78f), Paper = new Color(.70f, .63f, .49f), Fold = new Color(.42f, .36f, .27f);
        /// <summary>The warning colour and the good colour. See <see cref="Palette"/>.</summary>
        public static Color Red = new Color(.72f, .09f, .06f), Green = new Color(.62f, 1, .66f);
        /// <summary>Red and green look alike to many people, so there is an orange and blue pair to use instead.</summary>
        public static void Palette(bool colourSafe) { Red = colourSafe ? new Color(.92f, .46f, .02f) : new Color(.72f, .09f, .06f); Green = colourSafe ? new Color(.45f, .76f, 1) : new Color(.62f, 1, .66f); }

        /// <summary>A TV can cut off a twentieth of the picture on every side, so words and controls stay inside these.</summary>
        public const float Left = 96, Top = 54, Right = 1824, Bottom = 1026, HintLine = 994;
        /// <summary>Nothing on a television is set smaller than this (Xbox guideline 101, console at 1080p).</summary>
        public const int Smallest = 26;
        /// <summary>Fades words and button pictures as a screen arrives. Panels and shading stay solid, so nothing flashes.</summary>
        public static float Fade = 1;
        static Font type; static GUIStyle st; static Texture2D white, disc, soft, fade; static readonly GUIContent content = new GUIContent("");

        public static void Init(Font typewriter)
        {
            type = typewriter; white = Texture2D.whiteTexture;
            disc = Round(64, d => Mathf.Clamp01((31 - d) * .9f)); soft = Round(64, d => Mathf.Clamp01(1 - d / 31));
            fade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int x = 0; x < 256; x++) fade.SetPixel(x, 0, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, (x - 110) / 145f))); fade.Apply();
        }
        static Texture2D Round(int n, System.Func<float, float> alpha)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, new Color(1, 1, 1, alpha(new Vector2(x - c, y - c).magnitude))); t.Apply(); return t;
        }
        static void Draw(Texture t, float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), t); GUI.color = Color.white; }
        public static void Box(float x, float y, float w, float h, Color c) => Draw(white, x, y, w, h, c);
        public static void Black(float a) => Box(-400, -200, 2720, 1480, new Color(0, 0, 0, a));
        /// <summary>Dark on the left, clear on the right, so the menu reads and the house still shows.</summary>
        public static void Shade(float width, float a) { Box(-400, -200, 401, 1480, new Color(0, 0, 0, a)); Draw(fade, 0, -200, width, 1480, new Color(0, 0, 0, a)); }
        public static void Dot(float x, float y, float size, Color c) => Draw(soft, x - size / 2, y - size / 2, size, size, c);
        /// <summary>A circle with a hard edge.</summary>
        public static void Disc(float x, float y, float size, Color c) => Draw(disc, x - size / 2, y - size / 2, size, size, c);
        /// <summary>Three moving bars beside whoever is talking, so it never rests on colour alone. y is the middle.</summary>
        public static void Speaking(float x, float y, Color c)
        {
            for (int i = 0; i < 3; i++) { float h = 6 + 22 * Mathf.PerlinNoise(Time.unscaledTime * 7, i * 3.7f); Box(x + i * 9, y - h / 2, 5, h, c); }
        }
        public static void Frame(float x, float y, float w, float h, float t, Color c) { Box(x, y, w, t, c); Box(x, y + h - t, w, t, c); Box(x, y + t, t, h - 2 * t, c); Box(x + w - t, y + t, t, h - 2 * t, c); }
        public static void Bar(float x, float y, float w, float h, float value, Color c) { Box(x, y, w, h, Faint); Box(x, y, w * Mathf.Clamp01(value), h, c); }

        static void Style(int size, Font f, TextAnchor a, bool wrap) { if (st == null) st = new GUIStyle(); st.font = f ? f : type; st.fontSize = size < Smallest ? Smallest : size; st.alignment = a; st.wordWrap = wrap; }
        /// <summary>For the Middle anchors, y is the middle of the line rather than its top.</summary>
        public static void Text(string s, float x, float y, float w, int size, Color c, Font f = null, TextAnchor a = TextAnchor.UpperLeft, bool shadow = true)
        {
            Style(size, f, a, true); c.a *= Fade; var r = new Rect(x, y, w, 900); if (a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleLeft) r = new Rect(x, y - 200, w, 400);
            if (shadow) { st.normal.textColor = new Color(0, 0, 0, c.a * .8f); GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), s, st); }
            st.normal.textColor = c; GUI.Label(r, s, st);
        }
        public static void Centre(string s, float y, int size, Color c, Font f = null) => Text(s, 260, y, 1400, size, c, f, TextAnchor.MiddleCenter);
        /// <summary>How tall a wrapped paragraph will be.</summary>
        public static float Height(string s, float w, int size, Font f = null) { Style(size, f, TextAnchor.UpperLeft, true); content.text = s; return st.CalcHeight(content, w); }
        public static float Width(string s, int size, Font f = null) { Style(size, f, TextAnchor.UpperLeft, false); content.text = s; return st.CalcSize(content).x; }
        /// <summary>A paragraph; returns where the next one can start.</summary>
        public static float Para(string s, float x, float y, float w, int size, Color c, Font f = null, bool shadow = true) { Text(s, x, y, w, size, c, f, TextAnchor.UpperLeft, shadow); return y + Height(s, w, size, f); }

        /// <summary>A controller button. Face buttons are round, the rest are tabs. Returns its width.</summary>
        public static float Glyph(string key, float x, float y, float alpha = 1)
        {
            var light = new Color(Bone.r, Bone.g, Bone.b, alpha * Fade); var dark = new Color(.05f, .04f, .03f, alpha);
            float w = GlyphWidth(key);
            if (key.Length == 1) Draw(disc, x, y - 19, 38, 38, light); else Box(x, y - 17, w, 34, light);
            Text(key, x - 10, y + 1, w + 20, Smallest, dark, null, TextAnchor.MiddleCenter, false);
            return w;
        }
        public static float GlyphWidth(string key) => key.Length == 1 ? 38 : Width(key, Smallest) + 20;
        /// <summary>The row of button reminders along the bottom.</summary>
        public static void Hints(float x, float y, params (string key, string what)[] hints)
        {
            foreach (var (key, what) in hints) { x += Glyph(key, x, y) + 12; Text(what, x, y + 1, 600, Smallest, Dim, null, TextAnchor.MiddleLeft); x += Width(what, Smallest) + 36; }
        }
    }

    /// <summary>Menu input from the stick, the d-pad or the arrow keys, with held directions repeating.</summary>
    public struct Nav
    {
        public bool Up, Down, Left, Right, Ok, Back, Prev, Next, X, Y, Start;
        static readonly Repeater up = new Repeater(), down = new Repeater(), left = new Repeater(), right = new Repeater();
        public static Nav Read(float dt)
        {
            var g = Gamepad.current; var k = Keyboard.current; var s = g != null ? g.leftStick.ReadValue() : Vector2.zero; bool tall = Mathf.Abs(s.y) >= Mathf.Abs(s.x);
            return new Nav
            {
                Up = up.Tick(g != null && g.dpad.up.isPressed || tall && s.y > .55f || k != null && k[Key.UpArrow].isPressed, dt),
                Down = down.Tick(g != null && g.dpad.down.isPressed || tall && s.y < -.55f || k != null && k[Key.DownArrow].isPressed, dt),
                Left = left.Tick(g != null && g.dpad.left.isPressed || !tall && s.x < -.55f || k != null && k[Key.LeftArrow].isPressed, dt),
                Right = right.Tick(g != null && g.dpad.right.isPressed || !tall && s.x > .55f || k != null && k[Key.RightArrow].isPressed, dt),
                Ok = Pad.Ok, Back = Pad.Back, Prev = Pad.Torch, Next = Pad.Next, X = Pad.Ask, Y = Pad.Drop, Start = Pad.Menu
            };
        }
    }
}
