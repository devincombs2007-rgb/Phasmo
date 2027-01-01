using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>What to ask of the console this time, going by how the last start went. No engine in here, so it can be tested.</summary>
    public sealed class StartPlan
    {
        public const string Skin = "skin", Contact = "contact shadows", Shade = "ambient shadow", Fog = "volumetric fog",
            Reflections = "screen reflections", Bounce = "bounced light", Mirrors = "room mirrors";
        /// <summary>The heavy parts of the picture, in the order they are switched on once the house is standing.</summary>
        public static readonly string[] Parts = { Skin, Contact, Shade, Fog, Reflections, Bounce, Mirrors };

        /// <summary>0 for the full picture, 1 for half-size surfaces and no bounced light, 2 for everything heavy left off.</summary>
        public int Safe;
        /// <summary>Parts that were being switched on when the game was closed.</summary>
        public readonly List<string> Off = new List<string>();

        /// <param name="closed">The last start never settled down.</param>
        /// <param name="during">The part that was being switched on at that moment, or empty.</param>
        public static StartPlan Next(int safe, string off, bool closed, string during)
        {
            var p = new StartPlan { Safe = safe < 0 ? 0 : safe > 2 ? 2 : safe };
            foreach (var part in (off ?? "").Split(',')) if (part.Length > 0) p.Off.Add(part);
            if (!closed) return p;
            // The first time, only what was being switched on is left off. Twice in a row asks as little as it can.
            bool again = p.Safe > 0 || p.Off.Count > 0, blamed = !string.IsNullOrEmpty(during);
            if (blamed && !p.Off.Contains(during)) p.Off.Add(during);
            if (again) p.Safe = 2; else if (!blamed) p.Safe = 1;
            return p;
        }

        public string Saved => string.Join(",", Off);
        public bool Allows(string part) => Safe < 2 && !Off.Contains(part) && !(Safe == 1 && (part == Reflections || part == Bounce));

        /// <summary>One line for the trouble screens.</summary>
        public string Describe()
        {
            if (Safe == 0 && Off.Count == 0) return "full picture";
            var s = Safe == 2 ? "lightest start" : Safe == 1 ? "lighter start (half-size surfaces)" : "full picture";
            return Safe < 2 && Off.Count > 0 ? s + " without " + string.Join(", ", Off) : s;
        }
    }
}
