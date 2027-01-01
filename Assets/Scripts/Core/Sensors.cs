using System;

namespace Phasmo.Core
{
    /// <summary>What the placed gear can pick up.</summary>
    public static class Sensors
    {
        public const float MotionRange = 4.2f, MotionHalfAngle = 42, HearRange = 7.5f;

        /// <summary>Is the target inside a motion sensor's cone? Yaw is in degrees, 0 looks toward +z.</summary>
        public static bool InBeam(P sensor, float yaw, P target)
        {
            float dx = target.x - sensor.x, dz = target.z - sensor.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > MotionRange) return false; if (d < .25f) return true;
            double r = yaw * Math.PI / 180; float dot = (float)((dx * Math.Sin(r) + dz * Math.Cos(r)) / d);
            return dot >= (float)Math.Cos(MotionHalfAngle * Math.PI / 180);
        }

        static float Noise(Act a) => a switch
        {
            Act.StartHunt => 1, Act.Cry => 1, Act.Kill => 1, Act.Throw => .9f, Act.Knock => .85f, Act.Repelled => .8f,
            Act.Rap => .85f, Act.Hum => .65f, Act.DoorMove => .6f, Act.Footsteps => .55f, Act.SaltStep => .4f, Act.TapOn => .35f,
            Act.Whisper => .3f, Act.LightFlip => .2f, Act.Turn => 1, Act.Overhead => .65f, Act.Coax => .6f, Act.DoorEase => .45f, Act.Latch => .4f, _ => 0
        };
        /// <summary>0..1 at the listening post. Walls in the way take most of it.</summary>
        public static float Loudness(Act a, float distance, bool sameRoom)
        {
            if (!(distance >= 0) || distance >= HearRange) return 0;
            return Noise(a) * (1 - distance / HearRange) * (sameRoom ? 1 : .45f);
        }
    }

    /// <summary>The van's activity meter: how busy the house has been lately, 0 to 10.</summary>
    public sealed class ActivityMeter
    {
        public const int Samples = 24; public const float Every = 4;
        float level, peak, t;
        public readonly float[] History = new float[Samples];
        public int Level => (int)Math.Round(Math.Min(10, level));

        static float Weight(Act a) => a switch
        {
            Act.StartHunt => 10, Act.Kill => 10, Act.Show => 7, Act.Writing => 5, Act.Cry => 5, Act.Throw => 4.5f,
            Act.DoorMove => 3.5f, Act.PowerCut => 4, Act.Speak => 3.5f, Act.Knock => 3, Act.Rap => 3, Act.CandleOut => 3, Act.Hum => 4,
            Act.SaltStep => 3, Act.LightFlip => 2.5f, Act.Footsteps => 2, Act.TapOn => 2, Act.Whisper => 1.5f, Act.Turn => 6, Act.Overhead => 3, Act.DoorEase => 2.5f, Act.Latch => 2.5f, _ => 0
        };
        public void Add(Act a) { float w = Weight(a); if (w <= 0) return; level = Math.Min(10, Math.Max(level, w) + w * .25f); peak = Math.Max(peak, level); }
        public void Tick(float dt)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            level = Math.Max(0, level - dt * .22f); t += dt;
            while (t >= Every) { t -= Every; Array.Copy(History, 1, History, 0, Samples - 1); History[Samples - 1] = Math.Max(peak, level); peak = level; }
        }
    }
}
