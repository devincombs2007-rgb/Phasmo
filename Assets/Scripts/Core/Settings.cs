using System;
using System.Globalization;
using System.Text;
namespace Phasmo.Core
{
    /// <summary>Everything the player can tune. Kept as one line of text so it can be saved anywhere.</summary>
    public sealed class Settings
    {
        public float LookX = 1, LookY = 1, Master = 1, Effects = 1, Ambience = 1, Voices = 1, Mic = 1, Brightness, Fov = 66, Bob = 1;
        public bool InvertY, RunToggle, Vibration = true, MotionBlur = true, HisVoice;
        public int Character;   // which of Cast.Models you are   // off until he has a voice that sounds like a person
        /// <summary>0 off, 1 voices, 2 voices and sounds.</summary>
        public int Subtitles = 1;
        public bool InvertX, MicOn = true;
        /// <summary>Easier to tell apart for red-green colour blindness.</summary>
        public bool ColourSafe;
        /// <summary>How far each stick has to move before it counts. 0.125 is what the console's input does by itself.</summary>
        public float LeftDead = DeadDefault, RightDead = DeadDefault;
        /// <summary>Subtitle size 0 to 2, and the strip behind them: 0 none, 1 see-through, 2 solid.</summary>
        public int SubSize, SubBack = 1;

        public const float LookMin = .3f, LookMax = 3, MicMin = .5f, MicMax = 4, BrightMin = -.6f, BrightMax = 1, FovMin = 55, FovMax = 80;

        public const float DeadMin = .05f, DeadMax = .4f, DeadDefault = .125f, DeadStep = .025f;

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
            LeftDead = Fit(LeftDead, DeadMin, DeadMax, DeadDefault); RightDead = Fit(RightDead, DeadMin, DeadMax, DeadDefault);
            SubSize = SubSize < 0 ? 0 : SubSize > 2 ? 2 : SubSize; SubBack = SubBack < 0 ? 0 : SubBack > 2 ? 2 : SubBack;
        }

        public string ToText()
        {
            var b = new StringBuilder();
            void F(string k, float v) => b.Append(k).Append('=').Append(v.ToString("0.###", CultureInfo.InvariantCulture)).Append(';');
            void B(string k, bool v) => F(k, v ? 1 : 0);
            F("lookx", LookX); F("looky", LookY); B("invert", InvertY); B("runtoggle", RunToggle); B("vibration", Vibration);
            F("master", Master); F("effects", Effects); F("ambience", Ambience); F("voices", Voices); F("subtitles", Subtitles);
            F("mic", Mic); F("brightness", Brightness); F("fov", Fov); F("bob", Bob); B("blur", MotionBlur); B("hisvoice", HisVoice); F("character", Character);
            B("invertx", InvertX); B("micon", MicOn); B("coloursafe", ColourSafe); F("leftdead", LeftDead); F("rightdead", RightDead); F("subsize", SubSize); F("subback", SubBack);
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
                    case "hisvoice": s.HisVoice = v != 0; break;
                    case "character": s.Character = Cast.Clamp((int)v); break;
                    case "invertx": s.InvertX = v != 0; break;
                    case "micon": s.MicOn = v != 0; break;
                    case "coloursafe": s.ColourSafe = v != 0; break;
                    case "leftdead": s.LeftDead = v; break;
                    case "rightdead": s.RightDead = v; break;
                    case "subsize": s.SubSize = (int)Math.Max(0, Math.Min(2, v)); break;
                    case "subback": s.SubBack = (int)Math.Max(0, Math.Min(2, v)); break;
                }
            }
            s.Clamp();
            return s;
        }
    }
}
