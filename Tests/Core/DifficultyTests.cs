using System;
using System.Collections.Generic;
using Phasmo.Core;

static class DifficultyTests
{
    public static void Run(Action<bool, string> ok)
    {
        var names = new HashSet<string>();
        float previous = 0;
        foreach (var preset in Difficulty.Presets)
        {
            ok(names.Add(preset.Name) && preset.Name != "Custom", "distinct preset name");
            ok(Difficulty.Load(preset.Save()) == preset, preset.Name + " restores the preset");
            var custom = new Difficulty(preset.SanityDrainPercent, preset.GraceSeconds, preset.HuntSeconds,
                preset.GhostSpeedPercent, preset.HiddenEvidence, preset.FuseStartsOn, preset.SetupSeconds, preset.DeathCam);
            ok(preset.RewardMultiplier > previous && preset.RewardMultiplier == custom.RewardMultiplier,
                preset.Name + " increases pay using only its settings");
            previous = preset.RewardMultiplier;
        }
        ok(names.Count == 4, "four presets");

        var baseline = new Difficulty();
        ok(baseline.RewardMultiplier == 2f, "default contract pays double");
        foreach (var harder in new[] {
            new Difficulty(sanityDrainPercent: 101), new Difficulty(graceSeconds: 3),
            new Difficulty(huntSeconds: 35), new Difficulty(ghostSpeedPercent: 101),
            new Difficulty(hiddenEvidence: 1), new Difficulty(fuseStartsOn: false),
            new Difficulty(setupSeconds: 84), new Difficulty(deathCam: false) })
            ok(harder.RewardMultiplier > baseline.RewardMultiplier, "pays more for " + harder.Save());

        const int low = int.MinValue, high = int.MaxValue;
        var easy = new Difficulty(low, high, low, low, low, true, high, true);
        var hard = new Difficulty(high, low, high, high, high, false, low, false);
        ok(easy.Save() == "1|50|10|10|75|0|1|240|1" && easy.RewardMultiplier == .75f, "minimum risk after clamping");
        ok(hard.Save() == "1|250|0|90|175|3|0|0|0" && hard.RewardMultiplier == 6.63f, "maximum risk after clamping");
        var loaded = Difficulty.Load("1|999|-3|100|200|8|0|-1|0");
        ok(loaded.Save() == hard.Save() && loaded.RewardMultiplier == hard.RewardMultiplier, "load clamps before scoring");

        var odd = new Difficulty(137, 2, 51, 123, 1, false, 48, true);
        var copy = Difficulty.Load(odd.Save());
        ok(copy.Name == "Custom" && copy.SanityDrainPercent == 137 && copy.GraceSeconds == 2
            && copy.HuntSeconds == 51 && copy.GhostSpeedPercent == 123 && copy.HiddenEvidence == 1
            && !copy.FuseStartsOn && copy.SetupSeconds == 48 && copy.DeathCam
            && copy.RewardMultiplier == odd.RewardMultiplier, "custom settings round-trip");
        var rules = copy.ToRules();
        ok(rules.Name == "Custom" && rules.DrainRate == 1.37f && rules.Grace == 48
            && rules.HuntLength == 51 && rules.Pay == copy.RewardMultiplier, "map setup to the opening safe period");
        rules.Pay = 0;
        ok(copy.ToRules().Pay == odd.RewardMultiplier, "each contract gets independent rules");

        foreach (var bad in new[] { null, "", "1", "1|P4", "1|P/", "2|P1", "1|1", odd.Save() + "|9999",
            "1|100|4|34|100|0|1|85", "1|100|4|34|100|0|2|85|1", "1|100|4|34|100|0|1|85|x",
            "1|NaN|4|34|100|0|1|85|1", "1|2147483648|4|34|100|0|1|85|1", new string('|', 10000) })
            ok(Difficulty.Load(bad) == Difficulty.Presets[0], "invalid save returns the first preset");
    }
}
