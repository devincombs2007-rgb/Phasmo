using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>What you see and hear of the weather: rain, snow, wind, murk and lightning.</summary>
    public class Skies : MonoBehaviour
    {
        const int Drops = 1800, Flakes = 1600; const float Span = 9, Top = 7, Ground = -.42f, Moonlight = .24f;
        Match m; float rain, wind, fog, chill, red, flash = 9, blown; readonly List<(float at, float delay)> thunder = new List<(float, float)>();
        Streaks drops, flakes; AudioSource open, roof;

        public static Skies Create(Match m)
        {
            var g = new GameObject("weather"); g.transform.SetParent(World.I.transform, false); var s = g.AddComponent<Skies>(); s.m = m;
            s.rain = m.Rain; s.wind = m.Gale; s.fog = m.Fog; s.chill = Chill(m.OutdoorC); s.red = m.Sky == WeatherKind.RedSky ? 1 : 0;
            s.drops = Streaks.Create(g.transform, "rain", Drops, new Color(.17f, .20f, .26f, .42f)); s.flakes = Streaks.Create(g.transform, "snow", Flakes, new Color(.34f, .37f, .42f, .75f));
            s.open = Art.Loop(g, "amb_rain", 0, true); s.roof = Art.Loop(g, "amb_rainroof", 0, true); s.open.Play(); s.roof.Play();
            return s;
        }
        static float Chill(float outdoorC) => Mathf.Clamp01((2 - outdoorC) / 10);

        /// <summary>Lightning now; thunder when the sound gets here.</summary>
        public void Strike(float delay) { flash = 0; thunder.Add((Time.time + delay, delay)); }

        void OnDestroy()
        {
            Gfx.Murk = Gfx.Frost = 0; Gfx.SkyFlash(0); Gfx.RedSky(0, 0); drops?.Free(); flakes?.Free();
            var w = World.I; if (w != null) { w.Gale = 0; w.Chirp = 1; if (RenderSettings.sun) Gfx.Power(RenderSettings.sun, Moonlight); }
        }

        void Update()
        {
            var w = World.I; var cam = Camera.main; if (m == null || w == null || !cam) return; float dt = Time.deltaTime; var eye = cam.transform.position;
            rain = Mathf.MoveTowards(rain, m.Rain, dt * .2f); wind = Mathf.MoveTowards(wind, m.Gale, dt * .2f); fog = Mathf.MoveTowards(fog, m.Fog, dt * .1f); chill = Mathf.MoveTowards(chill, Chill(m.OutdoorC), dt * .1f);
            var here = w.Here(eye); bool inside = here != null, under = inside && here.below, roofed = inside || JobSetup.Roofed(w.House, eye.x, eye.z) || InVan(w, eye);

            w.Gale = wind; w.Chirp = Mathf.Clamp01(1 - rain * 1.6f - fog * .4f - chill * 2);
            float gain = Mix.Gain(Cue.Ambience); open.volume = rain * (under ? .02f : inside ? .12f : roofed ? .32f : .62f) * gain; roof.volume = rain * (under ? .08f : roofed ? .5f : 0) * gain;   // earth overhead swallows it
            Gfx.Murk = Mathf.Max(fog, rain * .35f) * (inside ? .2f : 1); Gfx.Frost = chill * (inside ? .35f : 1);

            float bright = Lightning(dt);
            // Wind leans the rain over.
            var push = new Vector3(1, 0, .45f) * (wind * 4.5f); blown += wind * 4.5f * dt;
            var right = cam.transform.right; right.y = 0; right = right.sqrMagnitude > .001f ? right.normalized : Vector3.right;
            drops.Draw(w, eye, right, (int)(Drops * rain), 8.5f, push, blown, .0022f, .26f, 0, 1 + bright * 3);
            flakes.Draw(w, eye, right, (int)(Flakes * chill), .8f, push * .4f, blown * .4f, .008f, .016f, .35f, 1 + bright * 2);
            red = Mathf.MoveTowards(red, m.Sky == WeatherKind.RedSky ? 1 : 0, dt * .4f); Gfx.RedSky(inside ? red * .35f : red, red);
        }

        float Lightning(float dt)
        {
            for (int i = thunder.Count - 1; i >= 0; i--)
                if (Time.time >= thunder[i].at)
                {
                    float d = thunder[i].delay; thunder.RemoveAt(i);
                    Art.Play("amb_thunder" + (d < 2 ? 0 : d < 4 ? 1 : 2), Camera.main.transform.position, Mathf.Lerp(1, .55f, d / 6), 30, Random.Range(.92f, 1.08f), true);
                }
            if (flash > 1) return 0;
            flash += dt;
            // Two stabs, the second weaker.
            float e = flash > .6f ? 0 : Mathf.Exp(-Mathf.Pow((flash - .04f) / .04f, 2)) + .65f * Mathf.Exp(-Mathf.Pow((flash - .24f) / .06f, 2));
            if (RenderSettings.sun) Gfx.Power(RenderSettings.sun, Moonlight + 2.2f * e);
            Gfx.SkyFlash(e); if (flash > .6f) flash = 9;
            return e;
        }

        public static bool InVan(World w, Vector3 p) { if ((p - w.Van.position).sqrMagnitude > 16) return false; var q = w.Van.InverseTransformPoint(p); return Mathf.Abs(q.x) < 1.1f && q.z > -2.4f && q.z < 2.7f && q.y < 2.4f; }

        /// <summary>A few thousand little quads falling round the camera, kept out from under every roof.</summary>
        sealed class Streaks
        {
            Mesh mesh; Material mat; GameObject go; Vector3[] verts, seeds; Color colour; int shown;
            public static Streaks Create(Transform parent, string name, int count, Color colour)
            {
                var s = new Streaks { colour = colour, verts = new Vector3[count * 4], seeds = new Vector3[count] }; var from = Art.Mat("fx_rain"); if (from == null) return s;
                var tris = new int[count * 6]; for (int i = 0; i < count; i++) { s.seeds[i] = new Vector3(Random.value, Random.value, Random.value); int v = i * 4, t = i * 6; tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2; tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3; }
                s.mesh = new Mesh { name = name }; s.mesh.MarkDynamic(); s.mesh.vertices = s.verts; s.mesh.triangles = tris; s.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
                s.mat = new Material(from); s.mat.SetColor("_UnlitColor", colour);
                s.go = new GameObject(name); s.go.transform.SetParent(parent, false); s.go.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = s.go.AddComponent<MeshRenderer>(); r.sharedMaterial = s.mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; s.go.SetActive(false);
                return s;
            }
            public void Draw(World w, Vector3 eye, Vector3 right, int count, float fall, Vector3 push, float blown, float half, float length, float wobble, float bright)
            {
                if (go == null) return; go.SetActive(count > 0); if (count <= 0) return;
                const float h = Top - Ground; float time = Time.time; var along = new Vector3(push.x, -fall, push.z).normalized * length;
                for (int i = 0; i < seeds.Length; i++)
                {
                    int v = i * 4; var s = seeds[i]; Vector3 p = default; bool on = i < count;
                    if (on)
                    {
                        p.x = eye.x - Span + Mathf.Repeat(s.x * Span * 2 + blown - eye.x, Span * 2); p.z = eye.z - Span + Mathf.Repeat(s.z * Span * 2 + blown * .45f - eye.z, Span * 2);
                        p.y = Ground + Mathf.Repeat(s.y * h - time * fall * (.85f + s.x * .3f), h);
                        if (wobble > 0) { p.x += Mathf.Sin(time * 1.3f + s.y * 40) * wobble; p.z += Mathf.Cos(time * 1.1f + s.x * 40) * wobble; }
                        on = !JobSetup.Roofed(w.House, p.x, p.z) && (p - eye).sqrMagnitude > .5f && !InVan(w, p);
                    }
                    else if (i >= shown) break;   // already folded away
                    if (!on) { verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = Vector3.zero; continue; }
                    var side = right * half; verts[v] = p - side; verts[v + 1] = p + side; verts[v + 2] = p + side + along; verts[v + 3] = p - side + along;
                }
                shown = count; mesh.vertices = verts; mat.SetColor("_UnlitColor", new Color(colour.r * bright, colour.g * bright, colour.b * bright, colour.a));
            }
            public void Free() { if (mesh) Object.Destroy(mesh); if (mat) Object.Destroy(mat); }
        }
    }
}
