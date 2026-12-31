using System;
namespace Phasmo.Core
{
    /// <summary>A thumbstick's dead zone: small wobbles count for nothing, and the rest of the travel still covers the whole range.</summary>
    public static class Stick
    {
        /// <summary>A worn stick may never quite reach the edge, so full tilt starts a little before it.</summary>
        public const float Outer = .925f;

        public static void Shape(float x, float y, float dead, out float outX, out float outY)
        {
            outX = outY = 0;
            float m = (float)Math.Sqrt(x * x + y * y);
            if (!(m > dead) || float.IsInfinity(m)) return;        // also throws out anything that isn't a number
            dead = Math.Max(0, Math.Min(Outer - .05f, dead));
            float k = Math.Min(1, (m - dead) / (Outer - dead)) / m;
            outX = x * k; outY = y * k;
        }
    }
}
