using System;

namespace Phasmo.Core
{
    /// <summary>
    /// The net and the give of the rim. A rope net on knots: cords pull but barely push, the ball shoves the knots aside and
    /// drags them down with it, and it all snaps back and settles. Only for the eye; the ball's own flight is in HideoutCourt,
    /// so every player's copy can run this from the same balls and see the same swish.
    /// </summary>
    public sealed class HoopSim
    {
        public const int Strings = 12, Rows = 6, Knots = Strings * Rows;
        /// <summary>Width of the net at each row of knots; the bottom is a touch tighter than the ball, so it has to push through.</summary>
        static readonly float[] Radius = { .232f, .192f, .158f, .132f, .115f, .116f };
        static readonly float[] Drop = { .012f, .09f, .175f, .26f, .345f, .42f };
        const float Step = 1f / 480, Cord = .006f;
        public const float StrandRadius = .0032f;
        /// <summary>Where the rim hinges, seen from its middle: at the backboard.</summary>
        public const float Hinge = .40f;

        public readonly H3[] Pos = new H3[Knots];
        readonly H3[] was = new H3[Knots], rest = new H3[Knots];
        /// <summary>Pairs of knots joined by a strand.</summary>
        public readonly int[] Links;
        readonly float[] length;
        /// <summary>How far the front of the rim is bent down, in degrees.</summary>
        public float Bend;
        float bendSpeed, spare;

        public HoopSim()
        {
            var links = new int[(Rows - 1) * Strings * 2 * 2 + Strings * 2]; int n = 0;
            for (int row = 0; row < Rows; row++)
                for (int i = 0; i < Strings; i++)
                {
                    float a = (i + (row & 1) * .5f) * 2 * MathF.PI / Strings;
                    int k = row * Strings + i;
                    rest[k] = HideoutLayout.Rim + new H3(MathF.Cos(a) * Radius[row], -Drop[row], MathF.Sin(a) * Radius[row]);
                    Pos[k] = was[k] = rest[k];
                }
            for (int row = 0; row < Rows - 1; row++)
                for (int i = 0; i < Strings; i++)
                {
                    int k = row * Strings + i, down = (row + 1) * Strings;
                    // the two knots below, half a step either side
                    int a = down + ((row & 1) == 0 ? (i + Strings - 1) % Strings : i), b = down + ((row & 1) == 0 ? i : (i + 1) % Strings);
                    links[n++] = k; links[n++] = a; links[n++] = k; links[n++] = b;
                }
            for (int i = 0; i < Strings; i++) { links[n++] = (Rows - 1) * Strings + i; links[n++] = (Rows - 1) * Strings + (i + 1) % Strings; }
            Links = links; length = new float[links.Length / 2];
            for (int l = 0; l < length.Length; l++) length[l] = (rest[links[l * 2]] - rest[links[l * 2 + 1]]).Length;
        }

        /// <summary>The iron was struck: it gives, then rings back.</summary>
        public void Strike(float strength) => bendSpeed += Math.Min(strength, 8) * 22;

        /// <summary>A point that rides on the rim, bent down with it.</summary>
        public H3 Bent(H3 p)
        {
            float a = Bend * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a);
            var hinge = HideoutLayout.Rim + new H3(Hinge, 0, 0); var d = p - hinge;
            return hinge + new H3(d.X * c - d.Y * s, d.X * s + d.Y * c, d.Z);
        }

        public void Tick(float dt, Ball[] balls)
        {
            if (!(dt > 0)) return; spare = Math.Min(spare + dt, .1f);
            int steps = (int)(spare / Step); if (steps == 0) return; spare -= steps * Step;
            for (int s = 0; s < steps; s++) Sim(Step, balls, (steps - 1 - s) * Step + spare);
        }

        void Sim(float dt, Ball[] balls, float behind)
        {
            // the rim: a stiff, quickly damped spring
            bendSpeed += (-Bend * 3200 - bendSpeed * 14) * dt; Bend = Math.Clamp(Bend + bendSpeed * dt, -5, 6);

            for (int k = 0; k < Knots; k++)
            {
                if (k < Strings) { Pos[k] = was[k] = Bent(rest[k]); continue; }
                var v = (Pos[k] - was[k]) * .993f; was[k] = Pos[k];
                // gravity, and the cord's own wish to hang the way it was tied
                Pos[k] += v + (rest[k] - Pos[k]) * .0022f; Pos[k].Y -= 9.81f * dt * dt;
            }
            for (int pass = 0; pass < 3; pass++)
                for (int l = 0; l < length.Length; l++)
                {
                    int a = Links[l * 2], b = Links[l * 2 + 1]; var d = Pos[b] - Pos[a]; float len = d.Length; if (len < 1e-5f) continue;
                    float give = (len - length[l]) / len; give *= len > length[l] ? .5f : .06f;       // cord: stiff when pulled, soft when pushed
                    float wa = a < Strings ? 0 : b < Strings ? 2 : 1, wb = b < Strings ? 0 : a < Strings ? 2 : 1;
                    Pos[a] += d * (give * wa); Pos[b] -= d * (give * wb);
                }
            if (balls == null) return;
            foreach (var ball in balls)
            {
                if (ball.State != BallState.Loose) continue;
                var centre = ball.Pos - ball.Vel * behind;
                if ((centre - HideoutLayout.Rim).Length > .8f) continue;
                float min = HideoutCourt.Radius + Cord;
                for (int k = Strings; k < Knots; k++)
                {
                    var d = Pos[k] - centre; float len = d.Length; if (len >= min || len < 1e-5f) continue;
                    var n = d * (1 / len); Pos[k] = centre + n * min;
                    // rubbing: the knot is carried along with the leather for a moment
                    var mine = Pos[k] - was[k]; was[k] = Pos[k] - (mine + (ball.Vel * dt - mine) * .12f);
                }
            }
        }

        /// <summary>
        /// The swish, made rather than recorded: a bright rush of cord over leather that falls in pitch, and a second,
        /// smaller flick as the net snaps back. A real recording dropped in as Resources/Audio/swish replaces it.
        /// </summary>
        public static float[] Swish(int rate)
        {
            var data = new float[(int)(rate * .42f)]; uint seed = 2463534242;
            float Noise() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xffff) / 32767.5f - 1; }
            float low = 0, band = 0, peak = 1e-4f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float hz = 2600 + 3800 * MathF.Exp(-t * 9), f = 2 * MathF.Sin(MathF.PI * Math.Min(hz, rate * .24f) / rate);
                float high = Noise() - low - band * .9f; band += f * high; low += f * band;
                float rush = MathF.Min(1, t / .02f) * MathF.Exp(-t * 12);
                float flick = t > .13f ? MathF.Exp(-(t - .13f) * 30) * .5f * MathF.Min(1, (t - .13f) / .006f) : 0;
                float grain = .75f + .25f * MathF.Sin(t * 2 * MathF.PI * 61);
                float v = (band * .8f + high * .2f) * (rush + flick) * grain * MathF.Min(1, (.42f - t) / .05f);
                data[i] = v; peak = Math.Max(peak, Math.Abs(v));
            }
            for (int i = 0; i < data.Length; i++) data[i] *= .8f / peak;
            return data;
        }
    }
}
