using System;
using System.IO;
using Phasmo.Core;
static class CaptionsTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        int said = 0; bool all = true;
        foreach (var f in Directory.GetFiles(root + "/Assets/Resources/Audio", "say_*.wav"))
        {
            var c = CaptionText.For(Path.GetFileNameWithoutExtension(f), false, out bool voice); said++;
            all &= voice && c != null && c.StartsWith("Radio: \"") && !c.Contains("_");
        }
        ok(all && said > 40, "every radio word has a subtitle");
        ok(CaptionText.For("say_f_behind_you", false, out _) == "Radio: \"behind you\"", "words read cleanly");
        ok(CaptionText.For("step2", false, out _) == null && CaptionText.For("step2", true, out _) == "Footsteps", "own steps are silent, stalking steps are not");
        ok(CaptionText.For("ghoststep3", false, out bool v) != null && !v && CaptionText.For("page", false, out _) == null && CaptionText.For(null, false, out _) == null, "sounds sorted");
        ok(CaptionText.Side(0) == "" && CaptionText.Side(90) == "right" && CaptionText.Side(-90) == "left" && CaptionText.Side(180) == "behind" && CaptionText.Side(270) == "left" && CaptionText.Side(float.NaN) == "", "direction");
        var log = new CaptionLog();
        log.Add("Knocking", "left", false); log.Add("Knocking", "right", false); ok(log.Lines.Count == 1 && log.Lines[0].Side == "right", "repeats don't stack");
        log.Add("Radio: \"run\"", "", true); log.Add("A heavy thud", "", false); log.Add("Breathing", "", false);
        ok(log.Lines.Count == 3 && log.Lines[0].Text == "Radio: \"run\"", "speech outlasts plain sounds");
        var loud = new CaptionLog(); loud.Add("Heavy footsteps", "behind", false); loud.Add("Thunder", "", false); loud.Add("Humming", "", true); loud.Add("Radio: \"run\"", "", true); loud.Add("Whispering", "", true);
        ok(loud.Lines.Count == 3 && loud.Lines[0].Text == "Heavy footsteps", "chatter never pushes out a danger sound");
        log.Tick(1); ok(log.Lines.Count == 3, "stays readable"); log.Tick(5); ok(log.Lines.Count == 0, "then clears");
    }
}
