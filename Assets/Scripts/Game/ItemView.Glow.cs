using Phasmo.Core;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace Phasmo
{
    /// <summary>
    /// Every screen and little lamp on the gear throws its own light: on the hand holding it, on the face behind it,
    /// on whatever is near. Everyone sees it, because it follows the same on/off the host sends everyone.
    /// None of these cast shadows, so they cost next to nothing.
    /// </summary>
    public partial class ItemView
    {
        Light spill; Renderer[] lamps; Material[][] litMats, darkMats; bool dark; float burnt = 99;
        /// <summary>The light its screen or lamp is throwing just now. Null if it has none.</summary>
        public Light Spill => spill;
        /// <summary>A candle's or lighter's flame light, and the UV lamp's beam. Their shadows are rationed, see FakeLight.</summary>
        public Light Flame => it.Kind == Gear.Candle || it.Kind == Gear.Lighter ? glow : null;
        public Light Violet => it.Kind == Gear.Uv ? glow : null;
        public float FlameReach => it.Kind == Gear.Candle ? 5 : 2.8f;

        // Where the light sits, in the thing's own space: off the screen, on the side its holder is.
        static Vector3 SpillAt(Gear g)
        {
            switch (g)
            {
                case Gear.Emf: return new Vector3(0, .09f, -.02f);
                case Gear.Thermometer: return new Vector3(0, .06f, -.11f);
                case Gear.Radio: return new Vector3(0, .10f, -.02f);
                case Gear.Camcorder: return new Vector3(-.03f, .05f, -.13f);
                case Gear.Photo: return new Vector3(-.018f, .02f, -.08f);
                case Gear.Uv: return new Vector3(0, .055f, .07f);
                case Gear.Motion: return new Vector3(0, .09f, .03f);
                case Gear.Listener: return new Vector3(-.012f, .16f, 0);
                case Gear.Smoke: return new Vector3(0, .09f, 0);
                default: return new Vector3(0, .09f, .03f);
            }
        }

        void Kindle()
        {
            switch (it.Kind)
            {
                case Gear.Emf: case Gear.Thermometer: case Gear.Radio: case Gear.Camcorder: case Gear.Photo: case Gear.Uv:
                case Gear.Motion: case Gear.Listener: case Gear.Tripod: case Gear.Smoke: break;
                default: return;
            }
            var g = new GameObject("spill"); g.transform.SetParent(it.Kind == Gear.Tripod && head ? head : transform, false); g.transform.localPosition = SpillAt(it.Kind);
            spill = Gfx.Lamp(g, LightType.Point, new Color(1, 1, 1), 0, 1, false, .03f, 0); spill.enabled = false;

            // Glass that is drawn glowing has to go dark when the thing is off.
            var glowing = it.Kind == Gear.Radio ? "lcd" : it.Kind == Gear.Uv ? "uv_glass" : it.Kind == Gear.Thermometer ? "led_red" : null;
            if (glowing == null) return; var on = Art.Mat(glowing); var off = Art.Mat(it.Kind == Gear.Thermometer ? "red_plastic" : "screen");
            lamps = GetComponentsInChildren<Renderer>(true); litMats = new Material[lamps.Length][]; darkMats = new Material[lamps.Length][];
            for (int r = 0; r < lamps.Length; r++)
            {
                var mats = lamps[r].sharedMaterials; int at = System.Array.IndexOf(mats, on); if (at < 0) continue;
                litMats[r] = mats; darkMats[r] = (Material[])mats.Clone(); for (int k = at; k < mats.Length; k++) if (mats[k] == on) darkMats[r][k] = off;
            }
        }

        /// <summary>The glass itself: lit while it's on, dead while it isn't.</summary>
        void Glass(bool off)
        {
            if (lamps == null || dark == off) return; dark = off;
            for (int r = 0; r < lamps.Length; r++) if (litMats[r] != null) lamps[r].sharedMaterials = off ? darkMats[r] : litMats[r];
        }

        void Set(Lum l, float dim = 1)
        {
            if (l.Power * dim <= .0001f) { spill.enabled = false; return; }
            spill.color = new Color(l.R, l.G, l.B); spill.range = l.Range; Gfx.Power(spill, l.Power * dim); spill.enabled = true;
        }

        /// <summary>Every frame, after the thing has decided what it is showing.</summary>
        void Shine(float dt, Match m, bool wild)
        {
            if (it.Kind == Gear.Smoke) burnt += dt;
            Glass(!it.On);
            if (spill == null) return;
            var cam = Camera.main; bool far = cam && (transform.position - cam.transform.position).sqrMagnitude > LightBook.GlowSight * LightBook.GlowSight;
            if (Stowed || far) { spill.enabled = false; return; }
            float flick = wild ? Mathf.PerlinNoise(Time.time * 19, it.Id + .3f) > .5f ? 1 : .15f : 1;
            switch (it.Kind)
            {
                case Gear.Emf: if (it.On) Set(LightBook.Emf(EmfNow), flick); else spill.enabled = false; break;
                case Gear.Thermometer: if (it.On) Set(LightBook.Thermometer(Alarm), flick); else spill.enabled = false; break;
                case Gear.Radio: if (it.On) Set(LightBook.Radio(Alarm), flick); else spill.enabled = false; break;
                // Your own viewfinder is what you're looking through; lighting the room with it would only blind the night vision.
                case Gear.Camcorder: if (it.On && !(it.Holder == m.MeId && App.I.NightVision)) Set(LightBook.Camcorder, flick); else spill.enabled = false; break;
                case Gear.Photo: if (it.Holder >= 0) Set(LightBook.Photo); else spill.enabled = false; break;
                case Gear.Uv: if (it.On && (!glow || glow.enabled)) Set(LightBook.UvSpill); else spill.enabled = false; break;
                case Gear.Motion: if (led.activeSelf) Set(LightBook.MotionTrip); else if (idle.activeSelf) Set(LightBook.SensorIdle); else spill.enabled = false; break;
                case Gear.Listener: if (led.activeSelf) Set(LightBook.Listener); else spill.enabled = false; break;
                case Gear.Tripod: if (led.activeSelf) Set(LightBook.Record); else if (it.On) Set(LightBook.CameraHead); else spill.enabled = false; break;
                case Gear.Smoke:
                    var coal = LightBook.Ember(burnt); if (burnt < 30) Set(coal, .65f + .5f * Mathf.PerlinNoise(Time.time * 8, it.Id)); else spill.enabled = false; break;
            }
        }
    }
}
