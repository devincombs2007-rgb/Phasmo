using System;

namespace Phasmo.Core
{
    /// <summary>What stands between a sound and your ear.</summary>
    public enum Between { Nothing, Door, Wall, Floor }

    /// <summary>
    /// How a positional sound is coloured beyond Unity's left and right and distance. Stereo can't put a sound behind
    /// you, so behind loses its top end (as your ears do it), walls, doors and floors take more, and distance dulls it.
    /// </summary>
    public static class Hearing
    {
        public const float Open = 22000, Behind = 3800, FarCut = 7000;

        /// <summary>Low-pass and level for one sound.</summary>
        /// <param name="ahead">Cosine of the flat angle between where you face and the sound: 1 ahead, -1 behind.</param>
        /// <param name="important">Ghost steps, warnings, voices and evidence: coloured, but never buried.</param>
        public static void Shape(float ahead, float distance, float range, Between between, bool important, out float cutoff, out float gain)
        {
            if (float.IsNaN(ahead)) ahead = 1;
            float back = Math.Max(0, Math.Min(1, (.1f - ahead) / 1.1f));
            cutoff = Log(Open, Behind, back); gain = 1 - .18f * back;
            cutoff = Math.Min(cutoff, Log(Open, FarCut, Math.Max(0, Math.Min(1, distance / Math.Max(1, range * 2)))));
            switch (between)
            {
                case Between.Door: cutoff = Math.Min(cutoff, 1800); gain *= .72f; break;
                case Between.Wall: cutoff = Math.Min(cutoff, 1000); gain *= .6f; break;
                case Between.Floor: cutoff = Math.Min(cutoff, 650); gain *= .5f; break;
            }
            if (important) { cutoff = Math.Max(cutoff, 1100); gain = Math.Max(gain, .8f); }
        }
        static float Log(float a, float b, float t) => (float)(a * Math.Pow(b / a, t));
    }
}
