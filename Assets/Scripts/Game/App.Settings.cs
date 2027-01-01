using System;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Phasmo
{
    /// <summary>The settings pages, the brightness screen, and how subtitles are drawn.</summary>
    public partial class App
    {
        bool calibrating;
        static readonly string[] Tabs = { "Controls", "Sticks", "Sound", "Microphone", "Picture", "Accessibility", "Game", "Voice chat" }, SubSizes = { "Standard", "Large", "Largest" }, SubBacks = { "None", "Shaded", "Solid" };
        static readonly int[] SubPixels = { 30, 38, 46 };

        void BrightnessRow()
        {
            Slider("Brightness", Prefs.S.Brightness, Settings.BrightMin, Settings.BrightMax, .1f, v => Prefs.S.Brightness = v, BrightnessText(), "Press A to set it while looking at the house.");
            rows[rows.Count - 1].Go = () => { calibrating = true; pageT = 0; };
        }
        static string BrightnessText() => (Prefs.S.Brightness > .05f ? "+" : "") + Prefs.S.Brightness.ToString("0.0");
        void SubtitleRow() => Choose("Subtitles", Prefs.S.Subtitles == 0 ? "Off" : Prefs.S.Subtitles == 1 ? "Voices" : "Voices and sounds", d => { Prefs.S.Subtitles = (Prefs.S.Subtitles + d + 3) % 3; Changed(); }, "Voices covers the ghost and its radio. Sounds adds knocks, steps and doors, and which way they came from.");
        void ColourRow() => Toggle("Colour-blind colours", Prefs.S.ColourSafe, v => Prefs.S.ColourSafe = v, "Swaps the red and green on screen for orange and blue.");
        void CharacterRow() { int n = Cast.Models.Length; Choose("Character", Cast.Labels[Cast.Clamp(Prefs.S.Character)], d => { Prefs.S.Character = (Cast.Clamp(Prefs.S.Character) + d + n) % n; Changed(); }, "Who the others see, and whose voice you have."); }
        void MicRow() => Slider("Mic sensitivity", Prefs.S.Mic, Settings.MicMin, Settings.MicMax, .25f, v => Prefs.S.Mic = v, Prefs.S.Mic.ToString("0.00") + "x", "Talk normally. The bar should reach about halfway. Past the mark, the ghost takes notice.");

        void SettingsRows()
        {
            var s = Prefs.S;
            switch (tab)
            {
                case 0:
                    Slider("Look speed, sideways", s.LookX, Settings.LookMin, Settings.LookMax, .1f, v => s.LookX = v, s.LookX.ToString("0.0"));
                    Slider("Look speed, up and down", s.LookY, Settings.LookMin, Settings.LookMax, .1f, v => s.LookY = v, s.LookY.ToString("0.0"));
                    Toggle("Invert up and down", s.InvertY, v => s.InvertY = v);
                    Toggle("Invert left and right", s.InvertX, v => s.InvertX = v);
                    Toggle("Running", s.RunToggle, v => s.RunToggle = v, "Hold the stick in, or press it once and keep moving.", "Press once", "Hold");
                    Toggle("Controller vibration", s.Vibration, v => { s.Vibration = v; if (v) Pad.Rumble(.4f, .4f, .25f); else Pad.Quiet(); }); break;
                case 1:
                    Slider("Move stick dead zone", s.LeftDead, Settings.DeadMin, Settings.DeadMax, Settings.DeadStep, v => s.LeftDead = v, Percent(s.LeftDead), "Let go of the stick. If the dot sits outside the shaded middle, raise this until you stop drifting.");
                    Slider("Look stick dead zone", s.RightDead, Settings.DeadMin, Settings.DeadMax, Settings.DeadStep, v => s.RightDead = v, Percent(s.RightDead), "Raise it if the view creeps by itself. Lower it for finer aim."); break;
                case 2:
                    Slider("Overall volume", s.Master, 0, 1, .1f, v => s.Master = v, Percent(s.Master));
                    Slider("Effects", s.Effects, 0, 1, .1f, v => s.Effects = v, Percent(s.Effects), "Footsteps, doors, the ghost, your tools and these menus.");
                    Slider("Atmosphere", s.Ambience, 0, 1, .1f, v => s.Ambience = v, Percent(s.Ambience), "Music, wind, crickets and the sounds of an old house.");
                    Slider("Other players", s.Voices, 0, 1, .1f, v => s.Voices = v, Percent(s.Voices));
                    Toggle("Characters talk", s.HisVoice, v => s.HisVoice = v, "Short spoken lines, yours and your crew's."); break;
                case 3:
                    Toggle("Use the microphone", s.MicOn, v => { s.MicOn = v; if (!v) VoiceChat.I.Monitor = false; }, "Off, the game ignores your mic: neither the crew nor the ghost hears you. To mute only the crew, use Voice chat.", "On", "Off");
                    MicRow();
                    Choose("Hear myself", VoiceChat.I.Monitor ? "On" : "Off", d => VoiceChat.I.Monitor = s.MicOn && !VoiceChat.I.Monitor, "Plays your mic back so you can check it. Use a headset."); break;
                case 4:
                    BrightnessRow();
                    Toggle("Graphics", Gfx.Best, v => Gfx.Quality(v), "Best keeps bounced light at 1440p. Smoother drops it and runs at 1080p.", "Best", "Smoother");
                    Slider("Field of view", s.Fov, Settings.FovMin, Settings.FovMax, 1, v => s.Fov = v, s.Fov.ToString("0")); break;
                case 5:
                    SubtitleRow();
                    Choose("Subtitle size", SubSizes[s.SubSize], d => { s.SubSize = (s.SubSize + d + SubSizes.Length) % SubSizes.Length; Changed(); });
                    Choose("Subtitle background", SubBacks[s.SubBack], d => { s.SubBack = (s.SubBack + d + SubBacks.Length) % SubBacks.Length; Changed(); });
                    ColourRow();
                    Slider("Head bob", s.Bob, 0, 1, .25f, v => s.Bob = v, Percent(s.Bob), "Turn this down if walking makes you queasy.");
                    Toggle("Motion blur", s.MotionBlur, v => s.MotionBlur = v); break;
                case 6:
                    // A name is sent when you host or join, so it can only be changed beforehand.
                    if (page == Page.Title) Add("Name", () => OpenKeys("Your name", KeyGrid.Name(playerName), Rename)).Value = playerName;
                    bool seen = PlayerPrefs.GetInt("tutorial", 0) != 0;
                    Choose("Tutorial tips", seen ? "Off" : "On next job", d => { if (seen) { PlayerPrefs.SetInt("tutorial", 0); PlayerPrefs.Save(); } else TutorialSeen(); }, "The short instructions shown during a job."); break;
                case VoiceTab: VoiceRows(); break;
            }
        }
        void ResetTab()
        {
            var s = Prefs.S; var d = new Settings();
            switch (tab)
            {
                case 0: s.LookX = d.LookX; s.LookY = d.LookY; s.InvertY = d.InvertY; s.InvertX = d.InvertX; s.RunToggle = d.RunToggle; s.Vibration = d.Vibration; break;
                case 1: s.LeftDead = d.LeftDead; s.RightDead = d.RightDead; break;
                case 2: s.Master = d.Master; s.Effects = d.Effects; s.Ambience = d.Ambience; s.Voices = d.Voices; s.HisVoice = d.HisVoice; break;
                case 3: s.MicOn = d.MicOn; s.Mic = d.Mic; VoiceChat.I.Monitor = false; break;
                case 4: s.Brightness = d.Brightness; s.Fov = d.Fov; if (!Gfx.Best) Gfx.Quality(true); break;
                case 5: s.Subtitles = d.Subtitles; s.SubSize = d.SubSize; s.SubBack = d.SubBack; s.ColourSafe = d.ColourSafe; s.Bob = d.Bob; s.MotionBlur = d.MotionBlur; break;
                default: return;
            }
            Changed(); Toast(Tabs[tab] + " settings put back.");
        }

        void DrawSettings()
        {
            Fill(); int at = Focused(sub);
            // The right of the screen is left clear so changes can be judged against the house.
            Ui.Shade(1800, .93f); Ui.Text("Settings", 130, 70, 700, 60, Ui.Bone);
            float x = 130 + Ui.Glyph("LB", 130, 196) + 26;
            for (int i = 0; i < Tabs.Length; i++) { float w = Ui.Width(Tabs[i], 30); Ui.Text(Tabs[i], x, 178, w + 20, 30, i == tab ? Ui.Bone : Ui.Dim); if (i == tab) Ui.Box(x, 222, w, 4, Ui.Red); x += w + 34; }
            Ui.Glyph("RB", x, 196);
            DrawRows(130, 290, rows.Count > 5 ? 82 : 90, 34, at, 560);
            if (tab == 1) { Stick(1230, 480, "Move", Gamepad.current?.leftStick.ReadUnprocessedValue() ?? Vector2.zero, Prefs.S.LeftDead); Stick(1640, 480, "Look", Gamepad.current?.rightStick.ReadUnprocessedValue() ?? Vector2.zero, Prefs.S.RightDead); }
            if (tab == 3) Meter(130, 620, 520);
            if (tab == 5 && Prefs.S.Subtitles > 0) CaptionLine("Radio: \"behind you\"", 850, 1, true);
            Ui.Text(Help(at) ?? "", 130, 868, 1000, 28, Ui.Dim);
            if (tab == VoiceTab) Ui.Hints(130, Ui.HintLine, ("A", "Change"), ("B", "Back")); // nothing on that page to reset
            else Ui.Hints(130, Ui.HintLine, ("A", "Change"), ("Y", "Reset page"), ("B", "Back"));
        }
        /// <summary>A live picture of one stick: the shaded middle is ignored.</summary>
        void Stick(float x, float y, string name, Vector2 raw, float dead)
        {
            const float r = 160; bool counts = raw.magnitude > dead;
            Ui.Disc(x, y, r * 2 + 6, Ui.Faint); Ui.Disc(x, y, r * 2, new Color(.04f, .03f, .03f, .92f)); Ui.Disc(x, y, r * 2 * dead, new Color(Ui.Red.r, Ui.Red.g, Ui.Red.b, .6f));
            Ui.Disc(x + Mathf.Clamp(raw.x, -1, 1) * r, y - Mathf.Clamp(raw.y, -1, 1) * r, 26, counts ? Ui.Green : Ui.Bone);
            Ui.Text(name, x - r, y + r + 16, r * 2, 30, Ui.Bone, null, TextAnchor.UpperCenter); Ui.Text(counts ? "moving" : "still", x - r, y + r + 56, r * 2, 26, counts ? Ui.Green : Ui.Dim, null, TextAnchor.UpperCenter);
        }

        // ---------- brightness ----------
        void CalibrateInput(Nav nav)
        {
            if (nav.Left || nav.Right) { Prefs.S.Brightness = Settings.Step(Prefs.S.Brightness, nav.Left ? -1 : 1, .1f, Settings.BrightMin, Settings.BrightMax); Changed(); AdjustSound(); }
            else if (nav.Y) { Prefs.S.Brightness = 0; Changed(); AdjustSound(); }
            else if (nav.Back || (nav.Ok || nav.Start) && pageT > .2f) { calibrating = false; freed = Time.frameCount; pageT = 0; BackSound(); }
        }
        void DrawCalibrate()
        {
            Ui.Box(Ui.Left, 740, Ui.Right - Ui.Left, Ui.Bottom - 740, new Color(0, 0, 0, .84f)); Ui.Box(Ui.Left, 740, Ui.Right - Ui.Left, 3, Ui.Red);
            Ui.Text("Brightness", 130, 766, 600, 44, Ui.Bone);
            Ui.Text("Look at the darkest corners. Raise it until you can only just make out shapes there.", 130, 832, 1650, 28, Ui.Dim);
            Ui.Bar(130, 900, 900, 10, (Prefs.S.Brightness - Settings.BrightMin) / (Settings.BrightMax - Settings.BrightMin), Ui.Bone); Ui.Text(BrightnessText(), 1060, 888, 200, 30, Ui.Bone);
            Ui.Hints(130, 968, ("D-pad", "Adjust"), ("Y", "Default"), ("B", "Done"));
        }

        // ---------- subtitles ----------
        /// <summary>One subtitle sitting on <paramref name="bottom"/>, at the size and backing the player chose. Returns its height.</summary>
        float CaptionLine(string s, float bottom, float alpha, bool voice)
        {
            int size = SubPixels[Prefs.S.SubSize]; float w = Mathf.Min(1500, Ui.Width(s, size) + 48), h = Ui.Height(s, w - 40, size) + 14, top = bottom - h;
            if (Prefs.S.SubBack > 0) Ui.Box(960 - w / 2, top, w, h, new Color(0, 0, 0, (Prefs.S.SubBack == 2 ? 1 : .7f) * alpha));
            Ui.Text(s, 960 - w / 2 + 20, top + 7, w - 40, size, new Color(Ui.Bone.r, Ui.Bone.g, Ui.Bone.b, voice ? alpha : alpha * .84f), null, TextAnchor.UpperCenter);
            return h;
        }
        /// <summary>The newest lowest, older ones stacked above.</summary>
        void Subtitles(float bottom)
        {
            var lines = Captions.Log.Lines;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i]; var s = l.Voice ? l.Text : "[" + l.Text + "]"; if (l.Side.Length > 0) s += "  (" + l.Side + ")";
                bottom -= CaptionLine(s, bottom, Mathf.Clamp01(l.Left * 2), l.Voice) + 6;
            }
        }
    }
}
