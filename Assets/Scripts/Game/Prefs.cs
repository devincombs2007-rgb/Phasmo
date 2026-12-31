using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The player's settings: loaded once, saved when a menu closes, applied straight away.</summary>
    public static class Prefs
    {
        public static Settings S = new Settings();
        public static void Load()
        {
            var text = PlayerPrefs.GetString("settings", ""); S = Settings.Parse(text);
            if (text.Length == 0) { S.LookX = S.LookY = PlayerPrefs.GetFloat("sens", 1); S.Mic = PlayerPrefs.GetFloat("micgain", 1); S.Clamp(); }   // what older builds saved
        }
        /// <summary>Written at once, because the console can close an app without warning.</summary>
        public static void Save() { PlayerPrefs.SetString("settings", S.ToText()); PlayerPrefs.Save(); }
        public static void Apply()
        {
            AudioListener.volume = S.Master; Gfx.Brightness = S.Brightness; Gfx.Blur(S.MotionBlur); Ui.Palette(S.ColourSafe);
            if (App.I != null && App.I.Cam != null) App.I.Cam.fieldOfView = S.Fov;
            if (VoiceChat.I != null) VoiceChat.I.Gain = S.Mic;
        }
        public static float Volume(Cue c) => c == Cue.Voice || c == Cue.Radio ? S.Voices : c == Cue.Ambience || c == Cue.Music ? S.Ambience : S.Effects;
    }

    /// <summary>Words on screen for what can be heard.</summary>
    public static class Captions
    {
        public static readonly CaptionLog Log = new CaptionLog();
        public static void Sound(string clip, Vector3 at, float range, bool flat)
        {
            if (Prefs.S.Subtitles == 0 || App.I == null || !App.I.Cam) return;
            if (flat && clip != "riser" && clip != "scream" && !clip.StartsWith("amb_thunder")) return;   // the rest of the flat sounds are menus and stingers
            var text = CaptionText.For(clip, Mix.Private, out bool voice); if (text == null || !voice && Prefs.S.Subtitles < 2) return;
            string side = "";
            if (!flat)
            {
                var cam = App.I.Cam.transform; var d = at - cam.position; if (d.magnitude > range * 1.3f) return;
                if (d.magnitude > .8f) side = CaptionText.Side(Mathf.Atan2(Vector3.Dot(d, cam.right), Vector3.Dot(d, cam.forward)) * Mathf.Rad2Deg);
            }
            Log.Add(text, side, voice);
        }
        /// <summary>Shows that the game understood you.</summary>
        public static void Said(string words) { if (Prefs.S.Subtitles > 0) Log.Add("You: \"" + words + "\"", "", true); }
    }
}
