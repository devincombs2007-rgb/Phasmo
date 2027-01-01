using System;
using System.Collections.Generic;
namespace Phasmo.Core
{
    /// <summary>Which sounds get words on screen, and what the words are.</summary>
    public static class CaptionText
    {
        /// <param name="scare">A sound only this player hears, such as footsteps behind them.</param>
        /// <param name="voice">True for speech, which shows even when sound captions are off.</param>
        public static string For(string clip, bool scare, out bool voice)
        {
            voice = false;
            if (string.IsNullOrEmpty(clip)) return null;
            if (clip.StartsWith("say_", StringComparison.Ordinal))
            {
                var word = clip.Substring(4);
                if (word.Length > 2 && word[1] == '_') word = word.Substring(2);
                voice = true;
                return "Radio: \"" + (Noise(word) ?? word.Replace('_', ' ')) + "\"";
            }
            if (clip.StartsWith("ghost_", StringComparison.Ordinal)) { voice = true; return "Something laughing"; }
            if (clip.StartsWith("whisper", StringComparison.Ordinal)) { voice = true; return "Whispering"; }
            if (clip.StartsWith("amb_thunder", StringComparison.Ordinal)) return "Thunder";
            if (clip.StartsWith("ghoststep", StringComparison.Ordinal)) return "Heavy footsteps";
            if (clip.StartsWith("step", StringComparison.Ordinal)) return scare ? "Footsteps" : null;
            if (clip.StartsWith("hell_scream", StringComparison.Ordinal)) return "Screams, far below";
            switch (clip)
            {
                case "veil_sigh": return "A gentle breath";
                case "veil_stir": return "Something stirs, gently";
                case "veil_other": voice = true; return "A second voice";
                case "cry": voice = true; return "Someone crying";
                case "hum": voice = true; return "Humming";
                case "scream": voice = true; return "Screaming";
                case "breath": return "Breathing";
                case "knock": return "Knocking";
                case "slam": return "A door slams";
                case "creak": return "Something creaks";
                case "crash": return "Something breaks";
                case "thud": return "A heavy thud";
                case "tap": return "Running water";
                case "scribble": return "Pencil scratching";
                case "riser": return "A rising drone";
                case "beep5": return "EMF reader at five";
                case "breaker": return "The breaker throws";
                case "hell_open": return "The floor tears open";
                case "hell_shut": return "Something slams shut";
                case "demon_roar": return "A demon roars";
                case "demon_step": return "Heavy footsteps";
                case "demon_burn": return "It screeches";
                case "board_scrape": return "Wood scraping";
                case "board_slam": return "The board slams";
                default: return null;
            }
        }

        static string Noise(string word) => word == "laugh" ? "(laughing)" : word == "breath" ? "(breathing)" : word == "sob" ? "(sobbing)" : word == "growl" ? "(growling)" : null;
        /// <summary>Where a sound is, given its angle from where you face. Positive is to the right.</summary>
        public static string Side(float degrees)
        {
            if (float.IsNaN(degrees) || float.IsInfinity(degrees)) return "";
            float a = degrees % 360; if (a > 180) a -= 360; if (a < -180) a += 360;
            return Math.Abs(a) < 35 ? "" : Math.Abs(a) > 135 ? "behind" : a > 0 ? "right" : "left";
        }
    }

    /// <summary>The few captions on screen right now.</summary>
    public sealed class CaptionLog
    {
        public const int Most = 3;
        public struct Line { public string Text, Side; public bool Voice; public float Left; }
        readonly List<Line> lines = new List<Line>(Most + 1);
        public IReadOnlyList<Line> Lines => lines;

        /// <summary>A repeat of a line already showing keeps it up instead of stacking.</summary>
        public void Add(string text, string side, bool voice, float seconds = 2.8f)
        {
            if (string.IsNullOrEmpty(text) || !(seconds > 0)) return;
            var line = new Line { Text = text, Side = side ?? "", Voice = voice, Left = seconds };
            for (int i = 0; i < lines.Count; i++) if (lines[i].Text == text) { lines[i] = line; return; }
            lines.Add(line);
            if (lines.Count <= Most) return;
            // Words matter most, so the oldest plain sound makes room first. A warning that it's hunting outlasts both.
            int drop = lines.FindIndex(l => !l.Voice && !Danger(l.Text));
            if (drop < 0) drop = lines.FindIndex(l => !Danger(l.Text));
            lines.RemoveAt(drop < 0 ? 0 : drop);
        }
        static bool Danger(string text) => text == "A demon roars" || text == "The floor tears open" || text == "A rising drone" || text == "Screaming" || text == "Heavy footsteps";
        public void Tick(float dt)
        {
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i]; l.Left -= dt;
                if (l.Left <= 0) lines.RemoveAt(i); else lines[i] = l;
            }
        }
        public void Clear() => lines.Clear();
    }
}
