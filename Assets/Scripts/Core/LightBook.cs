using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>One small light: its colour, how bright and how far it reaches.</summary>
    public struct Lum
    {
        public readonly float R, G, B, Power, Range;
        public Lum(float r, float g, float b, float power, float range) { R = r; G = g; B = b; Power = power; Range = range; }
        public Lum At(float power) => new Lum(R, G, B, power, Range);
    }

    /// <summary>
    /// The numbers behind every glow in the game: what each screen and lamp throws, the colour of each surface for the
    /// faked bounced light, and which flames can afford to cast shadows. Kept small on purpose: the dark has to stay dark.
    /// </summary>
    public static class LightBook
    {
        // ---------- what the gear throws ----------
        /// <summary>The EMF reader is lit by its highest lamp: a green pilot, amber at three, red at five.</summary>
        public static Lum Emf(int level) =>
            level >= 5 ? new Lum(1, .10f, .06f, .060f, 1.8f) :
            level >= 3 ? new Lum(1, .66f, .12f, .024f + .007f * (level - 3), 1.5f) :
            new Lum(.22f, 1, .32f, level == 2 ? .020f : .010f, 1.2f);
        /// <summary>The same colours as the lettering on the two screens.</summary>
        public static Lum Thermometer(bool cold) => cold ? new Lum(.45f, .75f, 1, .034f, 1.4f) : new Lum(.50f, 1, .58f, .024f, 1.2f);
        public static Lum Radio(bool said) => said ? new Lum(1, .32f, .22f, .048f, 1.6f) : new Lum(.50f, 1, .58f, .024f, 1.2f);
        public static readonly Lum Camcorder = new Lum(.55f, .78f, 1, .042f, 1.6f), CameraHead = new Lum(.55f, .78f, 1, .014f, 1.0f);
        public static readonly Lum Photo = new Lum(.55f, 1, .62f, .008f, .8f);
        /// <summary>What leaks back off the UV lamp onto your hands and face.</summary>
        public static readonly Lum UvSpill = new Lum(.42f, .14f, 1, .16f, 1.9f);
        public static readonly Lum MotionTrip = new Lum(1, .06f, .04f, .075f, 2.2f), SensorIdle = new Lum(.2f, 1, .3f, .010f, .8f);
        public static readonly Lum Listener = new Lum(.2f, 1, .3f, .022f, 1.2f), Record = new Lum(1, .05f, .03f, .018f, 1.1f);
        public static readonly Lum Pointer = new Lum(1, .05f, .03f, .005f, .6f);
        /// <summary>A smoke bundle: bright while it pours, then a coal that dies away over half a minute.</summary>
        public static Lum Ember(float since) => new Lum(1, .40f, .10f, since < 6 ? .20f : .20f * Math.Max(0, 1 - (since - 6) / 24) * .35f, 2.2f);

        /// <summary>Lights further from the eye than this are switched off altogether.</summary>
        public const float GlowSight = 18;

        // ---------- shadows for flames ----------
        /// <summary>How many candle and lighter flames may cast shadows at once, and from how near. Each costs six shadow maps.</summary>
        public const int FlameShadows = 2; public const float FlameShadowReach = 9;
        /// <summary>The nearest <paramref name="budget"/> distances inside reach are chosen. Ties go to the earlier one.</summary>
        public static void Nearest(IReadOnlyList<float> distance, bool[] chosen, int budget, float within)
        {
            for (int i = 0; i < distance.Count; i++) chosen[i] = false;
            for (int n = 0; n < budget; n++)
            {
                int best = -1;
                for (int i = 0; i < distance.Count; i++) if (!chosen[i] && distance[i] <= within && (best < 0 || distance[i] < distance[best])) best = i;
                if (best < 0) return; chosen[best] = true;
            }
        }

        // ---------- surfaces ----------
        // Each surface's average colour (linear light), measured from its texture and tint.
        static readonly Dictionary<string, (float r, float g, float b)> albedo = new Dictionary<string, (float, float, float)>
        {
            { "wallpaper_green", (.127f, .138f, .064f) }, { "wallpaper_red", (.195f, .072f, .045f) }, { "wallpaper_blue", (.102f, .111f, .125f) }, { "wallpaper_yellow", (.259f, .161f, .064f) },
            { "wood_floor", (.090f, .036f, .014f) }, { "plaster", (.227f, .162f, .083f) }, { "tile_floor", (.085f, .068f, .040f) }, { "tile", (.302f, .297f, .192f) }, { "concrete", (.091f, .087f, .072f) },
            { "cellar_stone", (.030f, .024f, .018f) }, { "cellar_planks", (.030f, .018f, .010f) }, { "cellar_earth", (.030f, .016f, .007f) },
            { "ward_paint", (.330f, .274f, .185f) }, { "ward_white_tile", (.380f, .393f, .261f) }, { "ward_padding", (.139f, .093f, .035f) }, { "ward_tile", (.049f, .044f, .024f) },
            { "ceiling", (.278f, .205f, .121f) }, { "grass", (.060f, .058f, .016f) }, { "gravel", (.150f, .132f, .095f) }, { "wood", (.085f, .040f, .015f) }
        };
        public static (float r, float g, float b) Albedo(string surface) => surface != null && albedo.TryGetValue(surface, out var c) ? c : (.08f, .065f, .045f);
        public static bool Knows(string surface) => surface != null && albedo.ContainsKey(surface);

        // ---------- bounced light ----------
        /// <summary>
        /// The light a beam throws back off what it lands on, as the strength of one small lamp held just off the spot.
        /// Nothing past ten metres. Dimmer when the screen-space bounce is also running.
        /// </summary>
        public static float Bounce(float beam, float albedoLuma, float distance, bool screenBounce)
        {
            if (distance >= 10 || beam <= 0) return 0;
            float fade = distance < 6 ? 1 : 1 - (distance - 6) / 4;
            return Math.Min(1.1f, beam * albedoLuma * (screenBounce ? .085f : .13f) * fade);
        }
        public static float Luma((float r, float g, float b) c) => c.r * .3f + c.g * .6f + c.b * .1f;
        /// <summary>The colour of light after it has come off a surface, brightest channel at one.</summary>
        public static (float r, float g, float b) Tinted((float r, float g, float b) light, (float r, float g, float b) surface)
        {
            // Half way to the surface's own colour: one bounce tints, it doesn't paint.
            float top = Math.Max(.001f, Math.Max(surface.r, Math.Max(surface.g, surface.b)));
            float r = light.r * (.4f + .6f * surface.r / top), g = light.g * (.4f + .6f * surface.g / top), b = light.b * (.4f + .6f * surface.b / top);
            float most = Math.Max(.001f, Math.Max(r, Math.Max(g, b))); return (r / most, g / most, b / most);
        }
        /// <summary>What a lit room's floor sends back up, as a share of its lamp.</summary>
        public static float RoomFill(float lampPower, float floorLuma) => lampPower * Math.Min(.16f, .035f + floorLuma * .45f);
        /// <summary>Moonlight scattered in through a window. Barely there.</summary>
        public const float MoonSpill = .016f, MoonSpillSight = 9;
    }
}
