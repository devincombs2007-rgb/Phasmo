using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// Everything about the farm that isn't the ghost: the clutter, the things that stir in the wind, the small lights and
    /// the noises of an old place. It is set dressing, run separately on every machine, and none of it counts as evidence.
    /// </summary>
    public partial class Homestead : MonoBehaviour
    {
        class Sway { public Transform T; public float X, XGust, Z, ZGust, Speed, Lean, Phase; }
        class Glow { public Light L; public Renderer Bulb; public float Power, Waver, Seed, Near; public bool Mains; }
        class Droning { public Hum Def; public Vector3 At; public AudioSource Src; public AudioLowPassFilter Low; public float Vol; }
        class Drape { public Transform T; public float In, Yaw, Phase; }

        const float Sill = 2.27f;                                      // curtain rod height
        static readonly Vector3[][] RatRuns =
        {
            new[] { new Vector3(11.2f, .02f, 4.66f), new Vector3(13.2f, .02f, 4.66f) },       // utility
            new[] { new Vector3(4.5f, .02f, 10.86f), new Vector3(1.0f, .02f, 10.86f) },       // kitchen
            new[] { new Vector3(3.53f, -3.18f, 18.2f), new Vector3(3.53f, -3.18f, 21.0f) },   // cellar, behind the mirror
            new[] { new Vector3(-18.5f, .03f, 9.6f), new Vector3(-12.7f, .03f, 9.6f) },       // barn
        };

        World w; Nightlife night; float gust, turn, clock, muffleT;
        readonly List<Sway> swaying = new List<Sway>(); readonly List<Glow> glows = new List<Glow>(); readonly List<Droning> drones = new List<Droning>(); readonly List<Drape> drapes = new List<Drape>();
        Transform barnDoor, rotor, mobile, rat; AudioSource draught; AudioLowPassFilter draughtLow; float draughtVol, spin, doorYaw = -50;
        float rockWait = 70, rockAmp, rockTime; Quaternion chairRest; Vector3[] run; float runT, ratWait = 45;

        /// <summary>The footfall for whatever is under this spot tonight: boards, rug, stone, snow, mud and the rest.</summary>
        public static string Step(Vector3 at)
        {
            var w = World.I; var m = Match.I; bool out_ = m != null && m.Running; if (w == null) return Footing.Clip(Surface.Wood, 0);
            var s = Skies.InVan(w, at) ? Surface.Metal : Footing.Underfoot(w.House, at.x, at.z, at.y, out_ && Footing.Snowing(m.OutdoorC), out_ ? m.Rain : 0);
            return Footing.Clip(s, Random.Range(0, Footing.Variants));
        }

        public static void Create(World world)
        {
            var h = world.gameObject.AddComponent<Homestead>(); h.w = world; h.night = new Nightlife(Random.Range(0, 100000), h.OwnStirs());
            h.Furnish(); h.Hang(); h.Lamps(); h.Voices(); if (world.Rocker) h.chairRest = world.Rocker.localRotation;
            var longcase = world.Pieces.Find(t => t && t.name == "clock"); if (longcase) longcase.gameObject.AddComponent<Longcase>();
        }

        void Furnish()
        {
            var house = w.House;
            foreach (var p in house.props)
            {
                var t = Art.Make(p.kind, transform, new Vector3(p.x, p.y, p.z), p.rot).transform;
                switch (p.kind)
                {
                    case "tyreswing": Swing(t, 1.5f, 5, .6f, 2, 1.7f); break;
                    case "porchswing": Swing(t, .8f, 4.5f, 0, 0, 2.1f); break;
                    case "linen": Swing(t, 3, 9, 0, 0, 1.9f, 14); break;
                    case "barnlantern": Swing(t, .5f, 2.2f, .4f, 2, 2.4f); BarnLight(t); break;
                    case "hookchain": Swing(t, .5f, 1.6f, .4f, 1.2f, 2.9f); break;
                    case "porchlamp": PorchLight(t); break;
                    case "barndoor": barnDoor = t; t.gameObject.layer = World.SolidLayer; t.gameObject.AddComponent<BoxCollider>(); break;
                    case "rotor": rotor = t; break;
                    case "mobile": mobile = t; break;
                }
            }
            foreach (var b in house.blocks)
            {
                var c = new GameObject("block").AddComponent<BoxCollider>(); c.gameObject.layer = World.SolidLayer; c.transform.SetParent(transform, false); c.transform.position = new Vector3(b.x, b.y, b.z); c.size = new Vector3(b.sx, b.sy, b.sz);
            }
            rat = Art.Make("rat", transform).transform; rat.gameObject.SetActive(false);
            if (!house.Bounded) return;
            var e = house.bounds; float cx = (e.x0 + e.x1) / 2, cz = (e.z0 + e.z1) / 2, wide = e.x1 - e.x0 + 2, deep = e.z1 - e.z0 + 2;
            Edge(cx, e.z0 - .5f, wide, 1); Edge(cx, e.z1 + .5f, wide, 1); Edge(e.x0 - .5f, cz, 1, deep); Edge(e.x1 + .5f, cz, 1, deep);
        }

        /// <summary>
        /// One side of the wall round the map. It is on the layer that sight and aim pass through, so it stops feet
        /// and nothing else: your torch, your hands and the ghost's eyes don't know it is there.
        /// </summary>
        void Edge(float x, float z, float sx, float sz)
        {
            var c = new GameObject("edge").AddComponent<BoxCollider>(); c.gameObject.layer = World.EdgeLayer; c.transform.SetParent(transform, false); c.transform.position = new Vector3(x, 1.5f, z); c.size = new Vector3(sx, 7, sz);
        }

        void Swing(Transform t, float x, float xGust, float z, float zGust, float speed, float lean = 0) => swaying.Add(new Sway { T = t, X = x, XGust = xGust, Z = z, ZGust = zGust, Speed = speed, Lean = lean, Phase = swaying.Count * 1.7f });

        /// <summary>Two curtains to a window, hanging just inside the wall.</summary>
        void Hang()
        {
            var house = w.House;
            foreach (var win in house.windows)
            {
                if (win.bare) continue;
                bool x = win.axis == "x"; float line = x ? win.z : win.x, middle = x ? win.x : win.z, inward = line < 1 ? 1 : -1, wide = win.width * .33f, off = line + inward * (house.wall / 2 + .07f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float u = middle + s * (win.width / 2 + .16f - wide / 2);
                    var t = Art.Make("curtain", transform, x ? new Vector3(u, Sill, off) : new Vector3(off, Sill, u), x ? 0 : 90).transform; t.localScale = new Vector3(wide, 1, 1);
                    drapes.Add(new Drape { T = t, In = inward, Yaw = x ? 0 : 90, Phase = drapes.Count * 2.3f });
                }
            }
        }

        Glow Kindle(Transform parent, Vector3 at, LightType type, Color c, float power, float range, bool mains, float waver, float near, float haze, bool bulb)
        {
            var g = new GameObject("glow"); g.transform.SetParent(parent, false); g.transform.localPosition = at;
            var glow = new Glow { L = Gfx.Lamp(g, type, c, power, range, near > 0, .04f, haze), Power = power, Mains = mains, Waver = waver, Near = near, Seed = glows.Count * 3.1f };
            if (bulb)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(b.GetComponent<Collider>()); b.transform.SetParent(g.transform, false); b.transform.localScale = Vector3.one * .035f;
                glow.Bulb = b.GetComponent<Renderer>(); glow.Bulb.sharedMaterial = Art.Mat("bulb"); glow.Bulb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            glows.Add(glow); return glow;
        }

        void PorchLight(Transform lantern)
        {
            // A wide cone aimed out and down, so nothing leaks back through the wall into the hall.
            var glow = Kindle(lantern, new Vector3(0, -.07f, -.22f), LightType.Spot, new Color(1, .7f, .4f), 2.7f, 9, true, .12f, 0, .7f, true);
            glow.L.transform.localRotation = Quaternion.Euler(32, 180, 0); glow.L.spotAngle = 150; glow.L.innerSpotAngle = 60;
        }

        void BarnLight(Transform lantern)
        {
            lantern.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;       // or its own glass blacks out the barn
            Kindle(lantern, new Vector3(0, -1.2f, 0), LightType.Point, new Color(1, .6f, .28f), 2.8f, 10, false, .28f, 16, .8f, true);
        }

        void Lamps()
        {
            if (!w.House.Farm) { OwnLamps(); VanLamps(); return; }
            Kindle(transform, new Vector3(12.3f, .35f, 10.8f), LightType.Point, new Color(1, .52f, .36f), .14f, 2.8f, true, .08f, 0, .3f, true);    // nursery night light
            Kindle(transform, new Vector3(.62f, .22f, 4.05f), LightType.Point, new Color(1, .32f, .08f), .22f, 3.2f, false, .7f, 0, .4f, false);   // what's left of a fire
            VanLamps();
        }

        void VanLamps()
        {
            Kindle(w.Van, new Vector3(0, 2.65f, -.9f), LightType.Point, new Color(1, .87f, .68f), 1.1f, 3.8f, false, 0, 20, .2f, false);           // the van's ceiling strip
            Kindle(w.Van, new Vector3(0, 2.65f, 1.1f), LightType.Point, new Color(1, .87f, .68f), 1.1f, 3.8f, false, 0, 20, .2f, false);           // the van's ceiling strip
            SmallLights();
        }

        /// <summary>Everything else that is drawn glowing: the truck's screens, marker lamps and headlamps, and the heater's pilot flame.</summary>
        void SmallLights()
        {
            Kindle(w.Van, new Vector3(0, 1.92f, 1.8f), LightType.Point, new Color(.5f, 1, .58f), .09f, 1.9f, false, .12f, 0, 0, false);            // the screens over the desk
            for (int s = -1; s <= 1; s += 2)
            {
                Kindle(w.Van, new Vector3(s * 1.29f, 2.74f, -2.56f), LightType.Point, new Color(1, .07f, .04f), .05f, 1.8f, false, 0, 0, 0, false);    // marker lamps
                Kindle(w.Van, new Vector3(s * .9f, 1.02f, 3.86f), LightType.Point, new Color(1, .86f, .62f), .10f, 2.2f, false, 0, 0, .25f, false);    // headlamps, left on side
            }
            foreach (var f in w.House.furniture)
                if (f.kind == "heater") Kindle(transform, w.OnFloor(f.x, f.z) + Quaternion.Euler(0, f.rot, 0) * new Vector3(.05f, .4f, .32f), LightType.Point, new Color(1, .3f, .06f), .035f, 1.3f, false, .45f, 0, 0, false);
        }

        void Voices()
        {
            foreach (var d in OwnHums())
            {
                var g = new GameObject("hum " + d.Clip); g.transform.SetParent(transform, false); g.transform.position = new Vector3(d.X, d.Y, d.Z);
                var src = Art.Loop(g, d.Clip, 0, false, d.Range); var low = g.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = 22000;
                drones.Add(new Droning { Def = d, At = g.transform.position, Src = src, Low = low });
            }
            var a = new GameObject("draught"); a.transform.SetParent(transform, false); draught = Art.Loop(a, "amb_draught", 0, false, 4.5f); draughtLow = a.AddComponent<AudioLowPassFilter>(); draughtLow.cutoffFrequency = 22000;
        }

        void Update()
        {
            float dt = Time.deltaTime; var cam = Camera.main; if (cam == null) return; var ear = cam.transform.position; var m = Match.I; bool calm = !(m != null && (m.Hunted || m.Rising)) && w.Hush > .6f;
            gust = Mathf.PerlinNoise(Time.time * .09f, .37f) + w.Gale * .55f; clock += dt;
            Breeze(dt); Shine(dt, ear); Sound(dt, ear);
            Rock(dt, cam, calm); Scurry(dt, ear, calm);
            if (night.Tick(dt, ear.x, ear.z, calm, out var s)) Art.Play(s.Clip, new Vector3(s.From.X, s.From.Y, s.From.Z), s.From.Volume, s.From.Range, s.Pitch);
        }

        /// <summary>The wind, on everything that hangs or turns.</summary>
        void Breeze(float dt)
        {
            float g = gust * gust;
            foreach (var s in swaying)
            {
                float a = Mathf.Sin(clock * s.Speed + s.Phase), b = Mathf.Sin(clock * s.Speed * .63f + s.Phase * 2);
                s.T.localRotation = Quaternion.Euler(a * (s.X + s.XGust * g) + s.Lean * g, 0, b * (s.Z + s.ZGust * g));
            }
            if (rotor) { spin = Mathf.Repeat(spin + dt * (6 + g * 170), 360); rotor.localRotation = Quaternion.Euler(0, 0, spin); }
            if (barnDoor) { doorYaw = Mathf.MoveTowards(doorYaw, -50 + (gust - .5f) * 55 + Mathf.Sin(clock * 1.3f) * 4 * g, dt * 12); barnDoor.localRotation = Quaternion.Euler(0, doorYaw, 0); }
            if (mobile) { turn += dt * (5 + Mathf.Sin(clock * .21f) * 9); mobile.localRotation = Quaternion.Euler(0, Mathf.Repeat(turn, 360), Mathf.Sin(clock * 1.1f) * 2); }
            foreach (var d in drapes) d.T.localRotation = Quaternion.Euler(-d.In * (.3f + g * 2.8f) * (1 + Mathf.Sin(clock * 1.25f + d.Phase)), d.Yaw, 0);
        }

        void Shine(float dt, Vector3 ear)
        {
            foreach (var l in glows)
            {
                var at = l.L.transform.position; float far = Vector3.Distance(at, ear); bool on = (!l.Mains || w.Power) && far < 45; l.L.enabled = on; if (l.Bulb) l.Bulb.enabled = !l.Mains || w.Power; if (!on) continue;
                Gfx.Power(l.L, l.Power * (1 - l.Waver * Mathf.PerlinNoise(clock * 7, l.Seed)));
                if (l.Near > 0) l.L.shadows = far < l.Near ? LightShadows.Soft : LightShadows.None;
            }
        }

        float Level(float vol, float want, float dt) => Mathf.MoveTowards(vol, want, dt * 1.5f);

        void Set(AudioSource s, float vol) { s.volume = vol; if (vol > .002f) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop(); }

        void Sound(float dt, Vector3 ear)
        {
            float duck = w.Hush * Mix.Gain(Cue.Ambience); bool check = (muffleT += dt) > .2f; if (check) muffleT = 0;
            foreach (var d in drones)
            {
                // Unity stops fading past the maximum distance, so fade to nothing here and stop the source.
                float reach = d.Def.Range * 2, fade = Mathf.Clamp01((reach - Vector3.Distance(d.At, ear)) / d.Def.Range);
                d.Vol = Level(d.Vol, d.Def.Mains && !w.Power ? 0 : d.Def.Volume * fade * duck, dt); Set(d.Src, d.Vol);
                if (check && d.Vol > .002f) { d.Low.cutoffFrequency = Mathf.Lerp(d.Low.cutoffFrequency, Art.Muffle(d.At, d.Def.Range), .6f); d.Src.reverbZoneMix = Soundscape.Send(d.At); }
            }
            // The wind whistles in through whichever window is closest.
            var house = w.House; float best = 1e9f; var at = Vector3.zero;
            foreach (var win in house.windows) { var p = new Vector3(win.x, 1.6f, win.z); float q = (p - ear).sqrMagnitude; if (q < best) { best = q; at = p; } }
            var here = w.Here(ear); bool inside = here != null && !here.below; float near = Mathf.Clamp01((6 - Mathf.Sqrt(best)) / 3);
            draughtVol = Level(draughtVol, inside ? (.12f + gust * gust * .5f) * near * duck : 0, dt); if (draughtVol > .002f) draught.transform.position = at; Set(draught, draughtVol);
        }

        /// <summary>The nursery chair rocks while nobody is looking at it, and is still slowing down when you do.</summary>
        void Rock(float dt, Camera cam, bool calm)
        {
            var chair = w.Rocker; if (!chair) return; var to = chair.position + Vector3.up * .6f - cam.transform.position; bool looking = Vector3.Angle(cam.transform.forward, to) < 50;
            if (rockTime <= 0 && rockAmp <= 0)
            {
                rockWait -= dt; if (rockWait > 0 || !calm || looking || to.magnitude > 9) return;
                rockWait = Random.Range(90, 200); rockTime = Random.Range(8, 14); Art.Play("amb_creak0", chair.position + Vector3.up * .3f, .45f, 9, .8f);
            }
            var seat = chair.position + Vector3.up * .9f; // a hit right at the chair is its own box
            bool stop = looking && (!Physics.Linecast(cam.transform.position, seat, out var hit, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore) || (hit.point - seat).sqrMagnitude < .5f);
            if (stop) rockTime = 0; else rockTime -= dt;
            rockAmp = Mathf.MoveTowards(rockAmp, rockTime > 0 ? 7 : 0, dt * (rockTime > 0 ? 5 : 3.5f));
            chair.localRotation = chairRest * Quaternion.Euler(Mathf.Sin(clock * 3.1f) * rockAmp, 0, 0);
        }

        /// <summary>Now and then something small runs along a wall.</summary>
        void Scurry(float dt, Vector3 ear, bool calm)
        {
            if (run == null)
            {
                ratWait -= dt; if (ratWait > 0 || !calm) return;
                foreach (var r in Runs) if (Vector3.Distance((r[0] + r[1]) / 2, ear) < 7) { run = r; runT = 0; break; }
                if (run == null) { ratWait = 5; return; }
                var d = run[1] - run[0]; rat.position = run[0]; rat.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); rat.gameObject.SetActive(true);
                Art.Play(Random.value < .5f ? "amb_rat0" : "amb_rat1", run[0], .4f, 7, Random.Range(.9f, 1.15f));
                return;
            }
            runT += dt * 2.2f / Vector3.Distance(run[0], run[1]);
            if (runT >= 1) { rat.gameObject.SetActive(false); run = null; ratWait = Random.Range(50, 130); return; }
            rat.position = Vector3.Lerp(run[0], run[1], runT) + Vector3.up * (Mathf.Abs(Mathf.Sin(clock * 24)) * .012f);
        }
    }
}
