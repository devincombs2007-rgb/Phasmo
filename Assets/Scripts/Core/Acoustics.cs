using System;

namespace Phasmo.Core
{
    /// <summary>The kinds of place that sound different from each other.</summary>
    public enum Space { Open, Porch, Small, Room, Hall, Tiled, Padded, Stairs, Cellar, Barn, Van, Hideout }

    /// <summary>
    /// How one space answers a sound. The first ten numbers are what Unity's reverb zone takes (levels in millibels,
    /// times in seconds); Wet is how much echo a teammate's voice gets, which is mixed by <see cref="VoiceReverb"/>.
    /// </summary>
    public struct Tone
    {
        public float Room, RoomHF, Decay, DecayHF, Reflections, ReflectionsDelay, Reverb, ReverbDelay, Diffusion, Density, Wet;
        public Tone(float room, float roomHF, float decay, float decayHF, float reflections, float reflectionsDelay, float reverb, float reverbDelay, float diffusion, float density, float wet)
        { Room = room; RoomHF = roomHF; Decay = decay; DecayHF = decayHF; Reflections = reflections; ReflectionsDelay = reflectionsDelay; Reverb = reverb; ReverbDelay = reverbDelay; Diffusion = diffusion; Density = density; Wet = wet; }

        public static Tone Lerp(Tone a, Tone b, float t)
        {
            t = t < 0 ? 0 : t > 1 ? 1 : t; float L(float x, float y) => x + (y - x) * t;
            return new Tone(L(a.Room, b.Room), L(a.RoomHF, b.RoomHF), L(a.Decay, b.Decay), L(a.DecayHF, b.DecayHF), L(a.Reflections, b.Reflections), L(a.ReflectionsDelay, b.ReflectionsDelay),
                L(a.Reverb, b.Reverb), L(a.ReverbDelay, b.ReverbDelay), L(a.Diffusion, b.Diffusion), L(a.Density, b.Density), L(a.Wet, b.Wet));
        }
    }

    /// <summary>Which space a spot is in, and what that space sounds like.</summary>
    public static class Acoustics
    {
        /// <summary>The farm's barn: walls and a roof, but no room in the layout file.</summary>
        public static bool Barn(float x, float z) => x > -20 && x < -11 && z > -3 && z < 10;

        public static Space At(House h, float x, float y, float z)
        {
            var r = h.RoomAt(x, y, z);
            if (r == null) return h.Farm && Barn(x, z) ? Space.Barn : JobSetup.Roofed(h, x, z) ? Space.Porch : Space.Open;
            if (r.below) return r.passage ? Space.Stairs : Space.Cellar;
            string wall = r.wall ?? "", floor = r.floor ?? "";
            if (wall.Contains("padding")) return Space.Padded;
            if (wall.Contains("tile")) return Space.Tiled;
            float w = r.x1 - r.x0, d = r.z1 - r.z0;
            if (Math.Max(w, d) >= 2.5f * Math.Min(w, d)) return Space.Hall;     // the ward's long corridor rings as a hall
            if (floor == "ward_tile") return Space.Tiled;
            return w * d < 12 ? Space.Small : Space.Room;
        }

        //                                    room     hf     dec   hfr   refl   delay   rev   delay  diff  dens  wet
        static readonly Tone[] Tones =
        {
            new Tone(-10000, -10000, .1f, .5f, -10000, 0, -10000, 0, 100, 100, 0),            // Open: night air gives nothing back
            new Tone(-2600, -800, .35f, .8f, -2000, .006f, -900, .008f, 100, 100, .03f),        // Porch
            new Tone(-1500, -900, .45f, .6f, -1300, .003f, -200, .004f, 100, 80, .09f),         // Small: pantry-sized rooms
            new Tone(-1600, -1200, .65f, .55f, -1500, .005f, -100, .008f, 100, 100, .10f),      // Room: furnished and papered
            new Tone(-1100, -500, 1.25f, .65f, -1100, .009f, 250, .014f, 100, 100, .18f),       // Hall: long and bare
            new Tone(-900, -300, 1.6f, .75f, -500, .008f, 600, .012f, 100, 70, .24f),           // Tiled: bathrooms, the morgue
            new Tone(-2800, -4000, .18f, .1f, -2000, .001f, -700, .002f, 100, 100, 0),          // Padded: dead
            new Tone(-900, -500, 1.5f, .6f, -600, .01f, 300, .015f, 90, 90, .22f),              // Stairs: stone well
            new Tone(-800, -600, 2.4f, .6f, -700, .014f, 250, .022f, 100, 100, .32f),           // Cellar: stone, long and dark
            new Tone(-1200, -900, 1.7f, .6f, -1400, .022f, 100, .03f, 80, 60, .18f),            // Barn: big, boards and hay
            new Tone(-1300, -300, .25f, .8f, -600, .001f, -200, .002f, 60, 60, .10f),           // Van: a tin box
            new Tone(-1500, -700, .8f, .6f, -1200, .008f, 0, .012f, 100, 100, .12f),            // Hideout
        };

        public static Tone Of(Space s) => Tones[(int)s < 0 || (int)s >= Tones.Length ? 0 : (int)s];

        /// <summary>The tone for one spot: a bigger room of the same kind rings a bit longer.</summary>
        public static Tone Of(House h, float x, float y, float z)
        {
            var s = At(h, x, y, z); var t = Of(s); var r = h.RoomAt(x, y, z);
            if (r != null && (s == Space.Room || s == Space.Hall || s == Space.Tiled || s == Space.Small))
                t.Decay *= Math.Max(.75f, Math.Min(1.35f, (float)Math.Sqrt((r.x1 - r.x0) * (r.z1 - r.z0) / 22)));
            return t;
        }

        /// <summary>
        /// How much of a sound goes into the reverb (Unity's reverbZoneMix, 0 to 1.1). The reverb heard is the listener's
        /// room, so a sound made somewhere else sends less of itself, and a far one more than a near one.
        /// </summary>
        public static float Send(bool sameRoom, float distance)
        {
            float far = Math.Max(0, Math.Min(1, distance / 12));
            return (sameRoom ? 1 : .55f) * (.8f + .3f * far);
        }
    }
}
