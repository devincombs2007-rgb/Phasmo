using System;
using System.Collections.Generic;
using System.Globalization;

namespace Phasmo.Core
{
    /// <summary>One fixed set of contract terms, chosen by the host before play.</summary>
    public sealed class Difficulty
    {
        public string Name { get; private set; } = "Custom";
        public int SanityDrainPercent { get; }
        public int GraceSeconds { get; }     // Warning before each hunt.
        public int HuntSeconds { get; }
        public int GhostSpeedPercent { get; }
        public int HiddenEvidence { get; }   // How many of the ghost's three clues to withhold.
        public bool FuseStartsOn { get; }
        public int SetupSeconds { get; }     // One safe period at the start of the contract.
        public bool DeathCam { get; }
        public float RewardMultiplier { get; }

        public static IReadOnlyList<Difficulty> Presets { get; } = Array.AsReadOnly(new[]
        {
            new Difficulty(65, 7, 20, 85, 0, true, 165, true) { Name = "Porch Lamp" },
            new Difficulty() { Name = "Last Ferry" },
            new Difficulty(145, 3, 43, 115, 1, false, 30, true) { Name = "Flooded Ford" },
            new Difficulty(190, 1, 60, 135, 2, false, 0, false) { Name = "Bridge Out" }
        });

        public Difficulty(int sanityDrainPercent = 100, int graceSeconds = 4, int huntSeconds = 34,
            int ghostSpeedPercent = 100, int hiddenEvidence = 0, bool fuseStartsOn = true,
            int setupSeconds = 85, bool deathCam = true)
        {
            SanityDrainPercent = Math.Clamp(sanityDrainPercent, 50, 250);
            GraceSeconds = Math.Clamp(graceSeconds, 0, 10);
            HuntSeconds = Math.Clamp(huntSeconds, 10, 90);
            GhostSpeedPercent = Math.Clamp(ghostSpeedPercent, 75, 175);
            HiddenEvidence = Math.Clamp(hiddenEvidence, 0, 3);
            FuseStartsOn = fuseStartsOn;
            SetupSeconds = Math.Clamp(setupSeconds, 0, 240);
            DeathCam = deathCam;

            // Score in thousandths of base pay. The default earns 2x. Lost clues
            // carry the largest premium because they affect the entire investigation.
            int risk = (SanityDrainPercent - 100) * 4 + (4 - GraceSeconds) * 50
                + (HuntSeconds - 34) * 10 + (GhostSpeedPercent - 100) * 8
                + HiddenEvidence * 750 + (FuseStartsOn ? 0 : 150)
                + (85 - SetupSeconds) * 2 + (DeathCam ? 0 : 100);
            RewardMultiplier = (2000 + risk) / 1000f;
        }

        // Rules.Grace gates the first hunt. GraceSeconds belongs in the warning timer.
        public Rules ToRules() => new Rules
        {
            Name = Name, DrainRate = SanityDrainPercent / 100f, Grace = SetupSeconds,
            HuntLength = HuntSeconds, Pay = RewardMultiplier
        };

        // Version 1 stores a preset slot or all eight custom settings. Never trust saved pay.
        public string Save()
        {
            for (int i = 0; i < Presets.Count; i++)
                if (this == Presets[i]) return FormattableString.Invariant($"1|P{i}");
            return string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}",
                SanityDrainPercent, GraceSeconds, HuntSeconds, GhostSpeedPercent,
                HiddenEvidence, FuseStartsOn ? 1 : 0, SetupSeconds, DeathCam ? 1 : 0);
        }

        public static Difficulty Load(string saved)
        {
            var fallback = Presets[0];
            if (saved == null || saved.Length > 96) return fallback;
            var fields = saved.Split('|');
            if (fields[0] != "1") return fallback;
            if (fields.Length == 2 && fields[1].Length == 2 && fields[1][0] == 'P')
            {
                int slot = fields[1][1] - '0';
                return slot >= 0 && slot < Presets.Count ? Presets[slot] : fallback;
            }
            if (fields.Length != 9 || !Number(fields[1], out int drain) || !Number(fields[2], out int grace)
                || !Number(fields[3], out int hunt) || !Number(fields[4], out int speed)
                || !Number(fields[5], out int hidden) || !Flag(fields[6])
                || !Number(fields[7], out int setup) || !Flag(fields[8])) return fallback;
            return new Difficulty(drain, grace, hunt, speed, hidden, fields[6] == "1", setup, fields[8] == "1");
        }

        static bool Number(string text, out int value) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        static bool Flag(string text) => text == "0" || text == "1";
    }
}
