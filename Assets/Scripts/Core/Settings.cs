using System;
using System.Globalization;
using System.Text;
namespace Phasmo.Core
{
    /// <summary>Everything the player can tune. Kept as one line of text so it can be saved anywhere.</summary>
    public sealed class Settings
    {
        public float LookX = 1, LookY = 1, Master = 1, Effects = 1, Ambience = 1, Voices = 1, Mic = 1, Brightness, Fov = 66, Bob = 1;
        public bool InvertY, RunToggle, Vibration = true, MotionBlur = true;
        /// <summary>0 off, 1 voices, 2 voices and sounds.</summary>
        public int Subtitles = 1;

        public const float LookMin = .3f, LookMax = 3, MicMin = .5f, MicMax = 4, BrightMin = -.6f, BrightMax = 1, FovMin = 55, FovMax = 80;

        /// <summary>One press left or right. Snaps to the step so repeated presses never drift.</summary>
        public static float Step(float value, int dir, float step, float min, float max)
        {
            double n = Math.Round(value / (double)step) + Math.Sign(dir);
            return Fit((float)(n * step), min, max, value);
        }
        static float Fit(float v, float min, float max, float fallback) => float.IsNaN(v) || float.IsInfinity(v) ? fallback : v < min ? min : v > max ? max : v;

        public void Clamp()
        {
            LookX = Fit(LookX, LookMin, LookMax, 1); LookY = Fit(LookY, LookMin, LookMax, 1);
            Master = Fit(Master, 0, 1, 1); Effects = Fit(Effects, 0, 1, 1); Ambience = Fit(Ambience, 0, 1, 1); Voices = Fit(Voices, 0, 1, 1);
            Mic = Fit(Mic, MicMin, MicMax, 1); Brightness = Fit(Brightness, BrightMin, BrightMax, 0); Fov = Fit(Fov, FovMin, FovMax, 66); Bob = Fit(Bob, 0, 1, 1);
            Subtitles = Subtitles < 0 ? 0 : Subtitles > 2 ? 2 : Subtitles;
        }

        public string ToText()
        {
            var b = new StringBuilder();
            void F(string k, float v) => b.Append(k).Append('=').Append(v.ToString("0.###", CultureInfo.InvariantCulture)).Append(';');
            void B(string k, bool v) => F(k, v ? 1 : 0);
            F("lookx", LookX); F("looky", LookY); B("invert", InvertY); B("runtoggle", RunToggle); B("vibration", Vibration);
            F("master", Master); F("effects", Effects); F("ambience", Ambience); F("voices", Voices); F("subtitles", Subtitles);
            F("mic", Mic); F("brightness", Brightness); F("fov", Fov); F("bob", Bob); B("blur", MotionBlur);
            return b.ToString();
        }

        /// <summary>Unknown or broken entries keep their defaults, so old and damaged saves still load.</summary>
        public static Settings Parse(string text)
        {
            var s = new Settings();
            foreach (var part in (text ?? "").Split(';'))
            {
                int at = part.IndexOf('=');
                if (at <= 0 || !float.TryParse(part.Substring(at + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || float.IsNaN(v) || float.IsInfinity(v)) continue;
                switch (part.Substring(0, at))
                {
                    case "lookx": s.LookX = v; break;
                    case "looky": s.LookY = v; break;
                    case "invert": s.InvertY = v != 0; break;
                    case "runtoggle": s.RunToggle = v != 0; break;
                    case "vibration": s.Vibration = v != 0; break;
                    case "master": s.Master = v; break;
                    case "effects": s.Effects = v; break;
                    case "ambience": s.Ambience = v; break;
                    case "voices": s.Voices = v; break;
                    case "subtitles": s.Subtitles = (int)Math.Max(0, Math.Min(2, v)); break;
                    case "mic": s.Mic = v; break;
                    case "brightness": s.Brightness = v; break;
                    case "fov": s.Fov = v; break;
                    case "bob": s.Bob = v; break;
                    case "blur": s.MotionBlur = v != 0; break;
                }
            }
            s.Clamp();
            return s;
        }
    }
}
