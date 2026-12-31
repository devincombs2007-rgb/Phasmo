using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    public enum Subject { Nothing, Ghost, Body, Handprint, Footprint, Salt, Writing, Ward }

    /// <summary>One thing the camera could have caught.</summary>
    public struct Sighting { public Subject What; public float Distance, OffCentre; public Sighting(Subject what, float distance, float offCentre) { What = what; Distance = distance; OffCentre = offCentre; } }

    /// <summary>The crew's pictures: what each one shows, how good it is and what it pays.</summary>
    public sealed class PhotoBook
    {
        public const int Film = 10;
        public struct Shot { public Subject What; public int Stars, Pay, Player; }
        readonly List<Shot> shots = new List<Shot>();
        public IReadOnlyList<Shot> Shots => shots;
        public int Left => Film - shots.Count;
        public int Total { get; private set; }

        public static string Title(Subject s) => s switch
        {
            Subject.Ghost => "The ghost", Subject.Body => "Remains", Subject.Handprint => "Handprint",
            Subject.Footprint => "Footprint", Subject.Salt => "Tracked salt", Subject.Writing => "Ghost writing",
            Subject.Ward => "Burnt ward", _ => "Nothing"
        };

        /// <summary>Close and centred is three stars. 0 means it isn't really in the picture.</summary>
        public static int Stars(float distance, float offCentre)
        {
            if (!(distance >= 0) || !(offCentre >= 0) || distance > 11 || offCentre > 34) return 0;
            if (distance <= 3.2f && offCentre <= 13) return 3;
            if (distance <= 6 && offCentre <= 23) return 2;
            return 1;
        }
        static int Value(Subject s, int stars)
        {
            if (stars < 1) return 0;
            int[] v = s == Subject.Ghost ? new[] { 14, 22, 36 } : s == Subject.Body ? new[] { 8, 12, 18 } : s == Subject.Nothing ? new[] { 0, 0, 0 } : new[] { 5, 8, 13 };
            return v[Math.Min(3, stars) - 1];
        }
        /// <summary>The best thing in the frame: the one worth the most.</summary>
        public static Sighting Best(IEnumerable<Sighting> seen)
        {
            var best = default(Sighting); int top = 0, stars = 0;
            foreach (var s in seen)
            {
                int n = Stars(s.Distance, s.OffCentre), v = Value(s.What, n);
                if (v > top || v == top && n > stars) { top = v; stars = n; best = s; }
            }
            return best;
        }
        /// <summary>The first picture of a thing pays in full, the second half, after that nothing.</summary>
        public bool Add(Subject what, int stars, int player, out Shot shot)
        {
            shot = default; if (Left <= 0 || (uint)what > (uint)Subject.Ward) return false;
            stars = what == Subject.Nothing ? 0 : Math.Max(0, Math.Min(3, stars)); if (stars == 0) what = Subject.Nothing;
            int before = 0; foreach (var s in shots) if (s.What == what) before++;
            int pay = Value(what, stars); if (before == 1) pay /= 2; else if (before > 1) pay = 0;
            shot = new Shot { What = what, Stars = stars, Pay = pay, Player = player }; shots.Add(shot); Total += pay; return true;
        }
    }
}
