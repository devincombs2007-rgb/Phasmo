using System;
using System.IO;
using System.Linq;
using Phasmo.Core;

static class AnimTests
{
    public static void Run(Action<bool, string> ok)
    {
        var dir = AppContext.BaseDirectory; while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets", "Resources"))) dir = Path.GetDirectoryName(dir);
        if (dir == null) { ok(false, "can't find the models"); return; }
        Dam Read(string name) => Dam.Read(File.ReadAllBytes(Path.Combine(dir, "Assets", "Resources", "Models", name + ".bytes")));

        // the clips the game asks for by name, and the gaits' ground speeds
        var needs = new (string model, string[] clips)[] {
            ("hunter", new[] { "idle", "walk", "run", "crouch", "sneak", "turn", "look", "die", "diefront", "hold", "holdhigh", "holdside", "holdcam", "holdbook" }),
            ("ghost", new[] { "stand", "walk", "run", "crawl", "kill", "point", "peer" }),
            ("ghostm", new[] { "stand", "walk", "run", "crawl", "kill", "point", "peer" }),
            ("ghostt", new[] { "stand", "walk", "run", "crawl", "kill", "point", "peer" }) };
        foreach (var (model, clips) in needs)
        {
            var d = Read(model);
            foreach (var name in clips) ok(d.Clips.Any(c => c.Name == name), model + " has " + name);
            ok(d.Clips.All(c => c.Frames > 0 && c.Keys.Length == c.Frames * d.Bones.Length * 7 && c.Keys.All(float.IsFinite)), model + " keys are whole");
            foreach (var c in d.Clips)
            {
                float v = Gaits.GroundSpeed(d, c);
                if (c.Name == "walk") ok(v > .9f && v < 1.6f, $"{model} walks at {v:0.00} m/s");
                else if (c.Name == "run") ok(v > 1.8f && v < 3.2f, $"{model} runs at {v:0.00} m/s");
                else if (c.Name == "sneak" || c.Name == "crawl") ok(v > .6f && v < 1.4f, $"{model} {c.Name}s at {v:0.00} m/s");
                else if (c.Name == "idle" || c.Name == "stand" || c.Name == "crouch") ok(v == 0, $"{model} {c.Name} stays put ({v:0.00})");
            }
        }

        // nobody gets up again after dying, and they end up lying down
        var hunter = Read("hunter"); int head = Array.FindIndex(hunter.Bones, b => b.Name == "head");
        foreach (var name in new[] { "die", "diefront" })
        {
            var c = hunter.Clips.FirstOrDefault(x => x.Name == name); if (c == null || head < 0) continue;
            Gaits.Where(hunter, c, 0, head, out float up, out _); Gaits.Where(hunter, c, c.Frames - 1, head, out float down, out _);
            ok(!c.Loop && up > 1.3f && down < .5f, $"{name} goes down and stays ({up:0.00} to {down:0.00})");
        }

        ok(!Gaits.Running(false, 2.2f, 2.3f) && Gaits.Running(true, 2.2f, 2.3f) && !Gaits.Running(true, 1.9f, 2.3f), "walk and run don't flicker");

        // doors
        var door = new Swing(); float most = 0, t = 0;
        while (!door.Resting(1) && t < 3) { float before = door.At; door.Step(1, 1f / 60, false); most = Math.Max(most, door.At - before); t += 1f / 60; ok(door.At >= before - .001f && door.At <= 1.02f, "a door opens one way"); }
        ok(door.Resting(1) && t > .4f && t < 1.6f && most < .06f, $"a door eases open ({t:0.00}s)");
        float bang = 0; t = 0; while (!door.Resting(0) && t < 3) { bang = Math.Max(bang, door.Step(0, 1f / 60, true)); t += 1f / 60; ok(door.At >= 0, "a door stops at the frame"); }
        ok(door.Resting(0) && bang > 3 && t < .8f, $"a slammed door bangs shut ({t:0.00}s, {bang:0.0})");
        door.Snap(.5f); door.Step(.53f, 1, false); ok(door.At > .5f && door.At < .54f, "a long frame doesn't fling it");
    }
}
