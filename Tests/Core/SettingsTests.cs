using System;
using System.Globalization;
using System.Threading;
using Phasmo.Core;
static class SettingsTests
{
    public static void Run(Action<bool, string> ok)
    {
        var a = new Settings { LookX = 1.7f, LookY = .6f, InvertY = true, RunToggle = true, Vibration = false, Master = .8f, Effects = .7f, Ambience = .2f, Voices = 0, Subtitles = 2, Mic = 2.25f, Brightness = -.3f, Fov = 75, Bob = .5f, MotionBlur = false };
        var b = Settings.Parse(a.ToText());
        ok(a.ToText() == b.ToText() && b.InvertY && b.RunToggle && !b.Vibration && !b.MotionBlur && b.Voices == 0 && b.Subtitles == 2, "settings round trip");
        var was = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE") { NumberFormat = { NumberDecimalSeparator = "," } };
            ok(Math.Abs(Settings.Parse(a.ToText()).Mic - 2.25f) < .001f && a.ToText().Contains("mic=2.25"), "settings ignore the console's number format");
        }
        finally { Thread.CurrentThread.CurrentCulture = was; }
        var d = new Settings();
        ok(Settings.Parse(null).ToText() == d.ToText() && Settings.Parse("").ToText() == d.ToText(), "no save means defaults");
        ok(Settings.Parse("rubbish;=4;mic=;fov=abc;unknown=2;bob=NaN;lookx=Infinity").ToText() == d.ToText(), "damaged save falls back");
        var c = Settings.Parse("lookx=99;master=-4;fov=10;subtitles=9;brightness=50");
        ok(c.LookX == Settings.LookMax && c.Master == 0 && c.Fov == Settings.FovMin && c.Subtitles == 2 && c.Brightness == Settings.BrightMax, "out of range values clamp");
        float v = 1; for (int i = 0; i < 40; i++) v = Settings.Step(v, 1, .1f, 0, 3); for (int i = 0; i < 20; i++) v = Settings.Step(v, -1, .1f, 0, 3);
        ok(Math.Abs(v - 1) < .0001f, "stepping does not drift");
        ok(Settings.Step(0, -1, .1f, 0, 1) == 0 && Settings.Step(1, 1, .1f, 0, 1) == 1, "stepping stops at the ends");
    }
}
