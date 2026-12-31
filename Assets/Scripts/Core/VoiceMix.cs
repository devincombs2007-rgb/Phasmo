using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
namespace Phasmo.Core
{
    /// <summary>How loud you want each person. Kept by name, so it still holds when they drop out and come back.</summary>
    public sealed class VoiceMix
    {
        /// <summary>Voices the ghost has borrowed are sent under these ids, so whoever you turned down stays turned down.</summary>
        public const int Borrowed = 200, Most = 64;
        static readonly float[] Levels = { 0, .35f, .65f, 1 };
        static readonly string[] Names = { "Muted", "Quiet", "Lower", "Full" };
        const int Full = 3;
        // Only people who are not at full, oldest first.
        readonly List<(string name, int step)> turned = new List<(string, int)>();

        public static int Owner(int who) => who >= Borrowed && who < Borrowed + Net.MaxPlayers ? who - Borrowed : who;
        int At(string name) { foreach (var t in turned) if (t.name == name) return t.step; return Full; }
        public float Level(string name) => Levels[At(name)];
        public string Label(string name) => Names[At(name)];
        /// <summary>One press along. It goes round, so a single press on someone at full mutes them.</summary>
        public void Turn(string name, int dir) => Set(name, (At(name) + Math.Sign(dir) + Levels.Length) % Levels.Length);
        void Set(string name, int step)
        {
            if (string.IsNullOrEmpty(name)) return;
            turned.RemoveAll(t => t.name == name); if (step != Full) turned.Add((name, step));
            if (turned.Count > Most) turned.RemoveAt(0);
        }

        public string ToText()
        {
            var b = new StringBuilder();
            foreach (var t in turned) b.Append(t.step).Append('\t').Append(t.name).Append('\n');
            return b.ToString();
        }
        /// <summary>Broken lines are skipped, so a damaged save only loses what was damaged.</summary>
        public static VoiceMix Parse(string text)
        {
            var mix = new VoiceMix();
            foreach (var line in (text ?? "").Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab > 0 && int.TryParse(line.Substring(0, tab), NumberStyles.None, CultureInfo.InvariantCulture, out int step) && step < Levels.Length) mix.Set(line.Substring(tab + 1), step);
            }
            return mix;
        }
    }
}
