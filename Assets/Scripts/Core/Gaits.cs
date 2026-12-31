using System;
using System.Collections.Generic;
namespace Phasmo.Core
{
    /// <summary>The arithmetic of moving things: how fast a walk covers ground, and how a door swings.</summary>
    public static class Gaits
    {
        static readonly string[] Planted = { "L Toe0", "R Toe0", "L Finger2", "R Finger2" };

        /// <summary>
        /// How fast a clip walks, in metres a second: whichever toe (or, crawling, finger) is lowest is the one on the floor,
        /// and the body goes forward as fast as that one goes back. Play the clip at your speed divided by this and feet don't slide.
        /// Zero for anything that stands still.
        /// </summary>
        public static float GroundSpeed(Dam d, Dam.Clip c)
        {
            if (c.Frames < 4 || !c.Loop) return 0;
            var tips = new List<int>(); foreach (var name in Planted) for (int b = 0; b < d.Bones.Length; b++) if (d.Bones[b].Name == name) tips.Add(b);
            if (tips.Count == 0) return 0;
            var at = new float[c.Frames, tips.Count, 2];                                  // height, forward
            for (int f = 0; f < c.Frames; f++) for (int i = 0; i < tips.Count; i++) { Where(d, c, f, tips[i], out float y, out float z); at[f, i, 0] = y; at[f, i, 1] = z; }
            var speed = new float[c.Frames];
            for (int f = 0; f < c.Frames; f++)
            {
                int n = (f + 1) % c.Frames, low = 0; for (int i = 1; i < tips.Count; i++) if (at[f, i, 0] + at[n, i, 0] < at[f, low, 0] + at[n, low, 0]) low = i;
                speed[f] = (at[f, low, 1] - at[n, low, 1]) * 30;
            }
            Array.Sort(speed); float middle = (speed[(c.Frames - 1) / 2] + speed[c.Frames / 2]) / 2;
            return middle > .15f ? middle : 0;
        }

        /// <summary>Where a bone's head is in one frame, from the feet: up and forward.</summary>
        public static void Where(Dam d, Dam.Clip c, int frame, int bone, out float y, out float z)
        {
            var k = c.Keys; int n = d.Bones.Length; float px = 0, py = 0, pz = 0;
            for (int b = bone; b >= 0; b = d.Bones[b].Parent)
            {
                if (b != bone)
                {
                    int i = (frame * n + b) * 7; float qx = k[i + 3], qy = k[i + 4], qz = k[i + 5], qw = k[i + 6];
                    float tx = 2 * (qy * pz - qz * py), ty = 2 * (qz * px - qx * pz), tz = 2 * (qx * py - qy * px);
                    float rx = px + qw * tx + (qy * tz - qz * ty), ry = py + qw * ty + (qz * tx - qx * tz), rz = pz + qw * tz + (qx * ty - qy * tx);
                    px = rx; py = ry; pz = rz;
                }
                int j = (frame * n + b) * 7; px += k[j]; py += k[j + 1]; pz += k[j + 2];
            }
            y = py; z = pz;
        }

        /// <summary>Walking or running, with a margin so someone at the boundary doesn't flicker between the two.</summary>
        public static bool Running(bool was, float speed, float above) => speed > (was ? above * .85f : above);
    }

    /// <summary>
    /// Something on hinges, 0 shut to 1 open, chasing where it has been told to be. It takes a moment to get going, settles
    /// softly, and if it reaches the frame fast enough it knocks back off it.
    /// </summary>
    public struct Swing
    {
        public float At, Speed;
        public bool Resting(float target) => Speed == 0 && At == target;
        public void Snap(float target) { At = target; Speed = 0; }

        /// <summary>One frame. A slam drives it instead of letting it drift. Returns how hard it hit the frame, or 0.</summary>
        public float Step(float target, float dt, bool slam)
        {
            float hit = 0;
            for (float left = Math.Min(dt, .1f); left > 1e-5f; left -= 1f / 120)
            {
                float h = Math.Min(left, 1f / 120), gap = target - At;
                if (slam && gap != 0) Speed += Math.Sign(gap) * 34 * h;                     // thrown: it only gets faster
                else Speed += (gap * 64 - Speed * 15) * h;                                  // pushed: eases away and eases in
                float next = At + Speed * h;
                if (next <= 0 && target <= .001f)
                {
                    if (-Speed > 1.2f) { hit = Math.Max(hit, -Speed); next = 0; Speed = -Speed * .14f; }
                    else { next = 0; Speed = 0; }
                }
                else if (slam && (gap > 0 ? next >= target : next <= target)) { hit = Math.Max(hit, Math.Abs(Speed)); next = target; Speed = 0; slam = false; }
                At = next;
                if (Math.Abs(target - At) < .002f && Math.Abs(Speed) < .02f) { Snap(target); break; }
            }
            return hit;
        }
    }
}
