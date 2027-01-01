using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// What Ashmaw looks and sounds like on this console: the signs, the floor giving way, what can be seen down the
    /// hole, and the thing itself. It only reads what Match has been told, so a late joiner sees the same as everyone.
    /// </summary>
    public class Infernal : MonoBehaviour
    {
        const int Flames = 30, Embers = 70, Drops = 46, Cracks = 16;
        Match m; World w; Vector3 mid; float floor;
        // under the circle
        GameObject pit, lip; Material lava; Light throat, above, deep, seep;
        Transform[] flames, embers, drops, cracks; MeshFilter[] flameSkin; Mesh[] frames;
        readonly float[] flameSize = new float[Flames], flameBeat = new float[Flames], emberAge = new float[Embers], emberLife = new float[Embers], order = new float[8];
        readonly Vector3[] emberGo = new Vector3[Embers], dropGo = new Vector3[Drops]; float dropT = -1;
        AudioSource roil, breath;
        // the thing itself
        Puppet it; Light chest; Vector3 at, from; float yaw, fromYaw, actUntil, lastPhase, screamT, sighT, shakeT;

        public static Infernal Create(Match match)
        {
            var h = new GameObject("infernal").AddComponent<Infernal>(); h.m = match; h.w = World.I;
            var c = h.w.OnFloor(h.w.House.ritualX, h.w.House.ritualZ); h.mid = c; h.floor = c.y; h.Build(); return h;
        }
        /// <summary>Whether the demon can be seen standing somewhere, and where its head is.</summary>
        public bool Shown => it && it.gameObject.activeSelf;
        public Vector3 Head => Shown && it.Head ? it.Head.position : mid;
        public Vector3 Stands => Shown ? it.transform.position : mid;
        public bool PitOpen => pit && pit.activeSelf;

        // ---------- made once, out of sight ----------
        void Build()
        {
            frames = new Mesh[16]; for (int i = 0; i < 16; i++) frames[i] = Card(i % 4 * .25f, .75f - i / 4 * .25f, .25f);
            var whole = Card(0, 0, 1);
            flames = new Transform[Flames]; flameSkin = new MeshFilter[Flames];
            for (int i = 0; i < Flames; i++)
            {
                flames[i] = Quad("flame", frames[0], "fx_flame"); flameSkin[i] = flames[i].GetComponent<MeshFilter>(); flameBeat[i] = Random.value * 16;
                // most lick up round the inside of the lip; a few great ones stand further down
                bool far = i >= 22; float a = Mathf.PI * 2 * i / (far ? 8 : 22) + Random.Range(-.1f, .1f), r = far ? Random.Range(.3f, 1.4f) : Random.Range(.92f, 1.13f);
                flames[i].localPosition = mid + new Vector3(Mathf.Cos(a) * r, far ? Random.Range(-7f, -4f) : Random.Range(-1.35f, -.55f), Mathf.Sin(a) * r);
                flameSize[i] = far ? Random.Range(1.6f, 2.8f) : Random.Range(.55f, 1.05f);
            }
            embers = new Transform[Embers]; for (int i = 0; i < Embers; i++) { embers[i] = Quad("ember", whole, "fx_ember"); emberLife[i] = 0; }
            drops = new Transform[Drops]; for (int i = 0; i < Drops; i++) drops[i] = Quad("drop", whole, "true_water");
            cracks = new Transform[Cracks]; for (int i = 0; i < Cracks; i++) cracks[i] = Crack(i);
            for (int i = 0; i < 8; i++) order[i] = i; for (int i = 7; i > 0; i--) { int j = (i * 5 + 3) % (i + 1); (order[i], order[j]) = (order[j], order[i]); }

            seep = Lamp("seep", Vector3.up * .25f, new Color(1, .25f, .05f), 4, false);
            throat = Lamp("throat", Vector3.down * 1.3f, new Color(1, .36f, .07f), 9, true);
            above = Lamp("above", Vector3.up * .9f, new Color(1, .3f, .05f), 13, false);
            deep = Lamp("deep", Vector3.down * 9, new Color(1, .4f, .1f), 24, false);
            roil = Source("roil", mid + Vector3.down * 1.5f, "hell_loop", 22);
        }
        Mesh Card(float u, float v, float s)
        {
            var mesh = new Mesh { name = "card" };
            mesh.vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(.5f, 1, 0), new Vector3(-.5f, 1, 0) };
            mesh.uv = new[] { new Vector2(u, v), new Vector2(u + s, v), new Vector2(u + s, v + s), new Vector2(u, v + s) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0, false); mesh.RecalculateBounds(); return mesh;
        }
        Transform Quad(string name, Mesh mesh, string mat)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { Art.Mat(mat) }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.SetActive(false); return g.transform;
        }
        /// <summary>One jagged split in the floor with the light of the pit in it, running out from the middle.</summary>
        Transform Crack(int n)
        {
            var v = new List<Vector3>(); var tris = new List<int>(); float a = Mathf.PI * 2 * n / Cracks + Random.Range(-.2f, .2f), d = .06f, len = Random.Range(.7f, 2.1f);
            while (d < len)
            {
                float wide = Mathf.Lerp(.014f, .002f, d / len); var p = new Vector3(Mathf.Cos(a) * d, .006f, Mathf.Sin(a) * d); var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * wide;
                v.Add(p - side); v.Add(p + side); a += Random.Range(-.45f, .45f) / Mathf.Max(.5f, d * 1.6f); d += .11f;
            }
            for (int i = 0; i + 3 < v.Count; i += 2) { tris.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 }); }
            var mesh = new Mesh { name = "crack" }; mesh.vertices = v.ToArray(); var up = new Vector3[v.Count]; var uv = new Vector2[v.Count]; for (int i = 0; i < v.Count; i++) up[i] = Vector3.up; mesh.normals = up; mesh.uv = uv; mesh.SetTriangles(tris.ToArray(), 0, false); mesh.RecalculateBounds();
            var t = Quad("crack", mesh, "demon_glow"); t.localPosition = mid; return t;
        }
        Light Lamp(string name, Vector3 off, Color c, float range, bool shadows)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.localPosition = mid + off; var l = Gfx.Lamp(g, LightType.Point, c, 1, range, shadows, .05f, .8f); l.enabled = false; return l;
        }
        AudioSource Source(string name, Vector3 where, string clip, float range)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.localPosition = where; var s = Art.Loop(g, clip, 0, false, range); return s;
        }
        /// <summary>The big models, brought in at the first sign so nothing hitches when the floor goes.</summary>
        void Ready()
        {
            if (pit) return;
            pit = Art.Make("hell", transform, mid); pit.SetActive(false); lip = Art.Make("hellrim", transform, mid); lip.SetActive(false);
            lava = Art.Mat("hell_lava");
            it = Art.MakePuppet("demon"); it.transform.SetParent(transform, false); it.gameObject.SetActive(false);
            var g = new GameObject("chest fire"); g.transform.SetParent(it.transform, false); g.transform.localPosition = new Vector3(0, 1.55f, .34f); chest = Gfx.Lamp(g, LightType.Point, new Color(1, .3f, .04f), 1.4f, 4.5f, false, .03f, .5f);
            breath = Art.Loop(it.gameObject, "demon_breath", 0, false, 13);
        }

        // ---------- told by the host ----------
        public void Entered(RitePhase was, bool late)
        {
            if (m.Rising) Ready();
            if (late) return;
            switch (m.Calling)
            {
                case RitePhase.Stirring: Art.Play("hell_scream" + Random.Range(0, 4), mid + Vector3.down * 9, .25f, 26, .8f); w.Flicker(mid, 30, 1.5f); break;
                case RitePhase.Boiling: Art.Play("board_scrape", mid, .7f, 20, .5f); w.Flicker(mid, 30, 3); break;
                case RitePhase.Rupture: Art.Play("hell_open", mid, 1, 45); w.Flicker(mid, 60, 5); Quake(1, 1, 2.2f, 18); break;
                case RitePhase.Quiet: if (was != RitePhase.Quiet) { Art.Play("step_water1", mid, .8f, 14, .6f); Art.Play("demon_burn", mid + Vector3.down * 2, .5f, 24, .7f); } break;
                case RitePhase.Closed: Art.Play("hell_shut", mid, 1, 45); w.Flicker(mid, 60, 2); Quake(1, .6f, .8f, 18); break;
            }
        }
        public void Did(DemonAct act, int target, P where, string word)
        {
            Ready(); var spot = w.OnFloor(where.x, where.z); var head = Shown ? Head : spot + Vector3.up * 2.1f; var me = Player.I;
            switch (act)
            {
                case DemonAct.Emerged: Art.Play("demon_roar", head, 1, 45); w.Flicker(spot, 40, 3); Quake(.8f, .8f, 1.2f, 16); break;
                case DemonAct.Roar: Art.Play("demon_roar", head, 1, 40, Random.Range(.9f, 1.05f)); Clip("roar", 2.4f); w.Flicker(spot, 10, 2); Quake(.4f, .4f, .9f, 10); break;
                case DemonAct.Smash: Art.Play("slam", spot + Vector3.up, 1, 30, .8f); Art.Play("crash", spot + Vector3.up, .8f, 24, .8f); Clip("smash", 1.1f); Quake(.5f, .4f, .4f, 9); break;
                case DemonAct.Check: Art.Play("demon_breath", spot + Vector3.up, .9f, 12, 1.15f); Clip("check", 3); break;
                case DemonAct.Sniff: Art.Play("demon_breath", head, .8f, 16, Random.Range(1.2f, 1.45f)); break;
                case DemonAct.Rip: Art.Play("crash", spot + Vector3.up, 1, 26, .7f); Clip("smash", 1.1f); if (int.TryParse(word, out int hide) && hide >= 0 && hide < w.Hides.Count) w.Hides[hide].Open = 1; break;
                case DemonAct.Kill:
                    Clip("kill", 2.6f); w.Flicker(spot, 14, 3);
                    if (me && target == m.MeId) { if (m.Terms.DeathCam) DeathScene.Play(spot, "demon", 1); else Art.Play("demon_roar", head, 1, 20, 1.1f); }
                    else Art.Play("kill", spot + Vector3.up, 1, 30, .8f);
                    break;
                case DemonAct.Stagger: Art.Play("demon_burn", head, 1, 36); Clip("stagger", 2.4f); break;
                case DemonAct.Recoil: Art.Play("demon_burn", head, .6f, 20, 1.25f); break;
                case DemonAct.Held: Art.Play("demon_burn", head, .9f, 36, .85f); actUntil = 0; m.Toast("It is held. Kneel in the break in the chalk."); break;
                case DemonAct.Broke: m.Toast("It tore free."); break;
                case DemonAct.CrossBurns: Art.Play("demon_burn", spot + Vector3.up, .3f, 8, 1.8f); if (target == m.MeId) m.Toast("The iron burns your hand. Let it cool."); break;
                case DemonAct.Banished: Art.Play("demon_roar", head, 1, 45, .75f); actUntil = 0; break;
                case DemonAct.Leaving: m.Toast("It is going back down."); break;
            }
        }
        void Clip(string name, float time) { if (!Shown || !it.Has(name)) return; it.Speed = 1; it.Play(name, .15f, true); actUntil = Time.time + time; }
        /// <summary>The house shakes, more the nearer you are.</summary>
        void Quake(float low, float high, float time, float range)
        {
            var p = Player.I; if (!p) return; float near = Mathf.Clamp01(1 - (Vector3.Distance(p.transform.position, mid) - 3) / range); if (near <= 0) return;
            if (!p.Dead) { p.Shake = Mathf.Max(p.Shake, near * .9f); Pad.Rumble(low * near, high * near, time); }
        }
        /// <summary>A flask's worth thrown.</summary>
        public void Splash(Vector3 where, float way, int hit)
        {
            Art.Play("step_water" + Random.Range(0, 5), where, .9f, 12, 1.5f); if (hit == 1) Art.Play("demon_burn", where + Quaternion.Euler(0, way, 0) * Vector3.forward * 2, .8f, 30);
            var fwd = Quaternion.Euler(0, way, 0) * Vector3.forward;
            for (int i = 0; i < Drops; i++)
            {
                drops[i].localPosition = where + fwd * .35f; drops[i].localScale = Vector3.one * Random.Range(.012f, .034f); drops[i].gameObject.SetActive(true);
                dropGo[i] = fwd * Random.Range(3.2f, 6.5f) + new Vector3(Random.Range(-1f, 1f), Random.Range(-.3f, 1.5f), Random.Range(-1f, 1f)) * .8f;
            }
            dropT = 0;
        }

        // ---------- every frame ----------
        void Update()
        {
            if (m == null || !m.Running) return; float dt = Mathf.Min(Time.deltaTime, .1f); var cam = Camera.main; if (!cam) return; var eye = cam.transform.position;
            if (m.Over) { Hush(roil, 0, dt); if (breath) Hush(breath, 0, dt); return; }
            var phase = m.Calling; float t = m.CallT, heat = Rite.Heat(phase, t), open = m.Openness;
            if (phase != RitePhase.Quiet) Ready();
            if (dropT >= 0) Water(dt);
            Floor(phase, t, open); Portal(phase, open, dt, eye); Sparks(phase, heat, open, dt, eye); Signs(phase, t, heat, dt); Demon(phase, t, dt);
        }
        static void Hush(AudioSource s, float want, float dt) { s.volume = Mathf.MoveTowards(s.volume, want, dt * .7f); if (s.volume > .002f) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop(); }

        /// <summary>The middle of the circle: still, trembling, falling in piece by piece, or knitting back.</summary>
        void Floor(RitePhase phase, float t, float open)
        {
            var plug = w.Plug; if (plug == null) return;
            bool gone = false;
            for (int i = 0; i < plug.Length; i++)
            {
                if (!plug[i]) continue; float fall = 0, shiver = 0;
                if (phase == RitePhase.Boiling) shiver = Mathf.Clamp01(t / Rite.BoilTime);
                else if (phase == RitePhase.Rupture) { float u = t - .25f - order[i % 8] * .36f; shiver = u < 0 ? 1.6f : 0; fall = Mathf.Max(0, u); }
                else if (phase == RitePhase.Crawling || phase == RitePhase.Loose || phase == RitePhase.Bound || phase == RitePhase.Banishing) fall = 9;
                else if (phase == RitePhase.Closed) fall = Mathf.Max(0, 1 - t / 2) * 1.6f;
                bool show = fall < 1.9f; plug[i].gameObject.SetActive(show); gone |= fall > 0; if (!show) continue;
                // each piece tips in toward the middle about its own outer edge as it drops
                float a = Mathf.PI * 2 * (i + .5f) / plug.Length; var edge = mid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Rite.HoleRadius; var axis = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                float tip = fall * fall * 70 + shiver * (Mathf.PerlinNoise(Time.time * 17, i * 3.1f) - .35f) * 1.6f; var turn = Quaternion.AngleAxis(tip, axis);
                plug[i].localRotation = turn; plug[i].localPosition = edge - turn * edge + Vector3.down * (fall * fall * 4.9f) + Vector3.up * (shiver * Mathf.Max(0, Mathf.PerlinNoise(Time.time * 23, i * 1.7f) - .6f) * .05f);
            }
            if (w.PlugFloor) w.PlugFloor.enabled = !gone;
        }

        void Portal(RitePhase phase, float open, float dt, Vector3 eye)
        {
            bool torn = open > .001f; if (!pit) return; if (pit.activeSelf != torn) { pit.SetActive(torn); lip.SetActive(torn); }
            float flick = .72f + .36f * Mathf.PerlinNoise(Time.time * 7.3f, .5f) + .18f * Mathf.PerlinNoise(Time.time * 19, 3.5f);
            // it bursts out as the floor goes, then settles to a steady roar
            float burst = phase == RitePhase.Rupture ? 1 + 1.6f * Mathf.Exp(-Mathf.Pow((m.CallT - 1.4f) * 1.4f, 2)) : 1;
            Lit(throat, torn, 60 * open * flick * burst); Lit(above, torn, 22 * open * flick * burst); Lit(deep, torn, 900 * open * (.85f + .15f * flick));
            Hush(roil, phase == RitePhase.Quiet || phase == RitePhase.Closed ? 0 : torn ? .95f * Mix.Gain(Cue.Ambience) : Rite.Heat(phase, m.CallT) * .4f, dt);
            if (torn) { lip.transform.localPosition = mid + Vector3.down * ((1 - open) * .14f); lava.SetTextureOffset("_UnlitColorMap", new Vector2(Time.time * .006f % 1, Time.time * .011f % 1)); }
            var flat = eye - mid; flat.y = 0;
            for (int i = 0; i < Flames; i++)
            {
                if (flames[i].gameObject.activeSelf != torn) flames[i].gameObject.SetActive(torn); if (!torn) continue;
                float beat = Time.time * 17 + flameBeat[i]; flameSkin[i].sharedMesh = frames[(int)beat % 16];
                float size = flameSize[i] * open * burst * (.75f + .5f * Mathf.PerlinNoise(Time.time * 2.3f, i * 1.31f));
                flames[i].localScale = new Vector3(size * .55f, size * 1.25f, 1);
                var to = eye - flames[i].localPosition; to.y = 0; if (to.sqrMagnitude > .01f) flames[i].localRotation = Quaternion.LookRotation(-to);
            }
        }
        static void Lit(Light l, bool on, float power) { l.enabled = on; if (on) Gfx.Power(l, power); }

        /// <summary>Cracks creeping out, sparks coming up, and the red light under the chalk before it gives.</summary>
        void Sparks(RitePhase phase, float heat, float open, float dt, Vector3 eye)
        {
            bool warn = phase == RitePhase.Stirring || phase == RitePhase.Boiling;
            int split = warn ? Mathf.CeilToInt(Cracks * Mathf.Clamp01((heat - .1f) / .7f)) : 0;
            for (int i = 0; i < Cracks; i++) { bool on = i < split; int k = i * 7 % Cracks; if (cracks[k].gameObject.activeSelf != on) cracks[k].gameObject.SetActive(on); }
            float pulse = .6f + .4f * Mathf.Sin(Time.time * (2 + heat * 7));
            Lit(seep, warn || phase == RitePhase.Closed && heat > .02f, heat * (warn ? 11 : 3) * pulse);
            int want = open > .5f ? Embers : warn ? Mathf.RoundToInt(heat * 30) : 0;
            for (int i = 0; i < Embers; i++)
            {
                var e = embers[i]; emberAge[i] += dt;
                if (emberAge[i] >= emberLife[i])
                {
                    bool again = i < want; if (e.gameObject.activeSelf != again) e.gameObject.SetActive(again); if (!again) continue;
                    float a = Random.value * Mathf.PI * 2, r = Mathf.Sqrt(Random.value) * (open > .5f ? 1.05f : 1.6f);
                    e.localPosition = mid + new Vector3(Mathf.Cos(a) * r, open > .5f ? Random.Range(-2.5f, -.3f) : .02f, Mathf.Sin(a) * r);
                    emberGo[i] = new Vector3(Random.Range(-.18f, .18f), Random.Range(.25f, open > .5f ? 1.25f : .6f), Random.Range(-.18f, .18f)); emberAge[i] = 0; emberLife[i] = Random.Range(1.2f, 3.4f);
                }
                e.localPosition += (emberGo[i] + new Vector3(Mathf.Sin(Time.time * 3 + i), 0, Mathf.Cos(Time.time * 2.3f + i * 2)) * .15f) * dt;
                float s = .014f * (1 - emberAge[i] / emberLife[i]) + .003f; e.localScale = new Vector3(s, s, s);
                var to = eye - e.localPosition; if (to.sqrMagnitude > .01f) e.localRotation = Quaternion.LookRotation(-to);
            }
        }

        /// <summary>Screams a long way down, the ground working, and the night going quiet.</summary>
        void Signs(RitePhase phase, float t, float heat, float dt)
        {
            if (phase == RitePhase.Quiet || phase == RitePhase.Closed) return;
            w.Hush = 0;   // not a cricket
            bool torn = m.Openness > .2f;
            if ((screamT -= dt) <= 0)
            {
                // several voices, each from its own depth, and they run over one another once the floor is gone
                screamT = torn ? Random.Range(.5f, 1.7f) : Mathf.Lerp(9, 2.2f, heat) * Random.Range(.8f, 1.25f);
                float a = Random.value * Mathf.PI * 2; var voice = mid + new Vector3(Mathf.Cos(a) * Random.Range(1f, 6f), torn ? Random.Range(-14f, -5f) : Random.Range(-10f, -7f), Mathf.Sin(a) * Random.Range(1f, 6f));
                Art.Play("hell_scream" + Random.Range(0, 4), voice, torn ? Random.Range(.3f, .6f) : .12f + heat * .35f, torn ? 30 : 26, Random.Range(.78f, 1.12f));
            }
            if (phase == RitePhase.Boiling && (shakeT -= dt) <= 0) { shakeT = Mathf.Lerp(4, .8f, t / Rite.BoilTime); Quake(.15f + heat * .4f, .1f, .35f, 10); if (Random.value < .5f) Art.Play("thud", mid + Vector3.down, .4f + heat * .4f, 18, .55f); }
            else if (phase == RitePhase.Rupture) Quake(.9f, .7f, .2f, 18);
        }

        // ---------- the thing itself ----------
        void Demon(RitePhase phase, float t, float dt)
        {
            if (!it) return;
            bool up = phase == RitePhase.Crawling || phase == RitePhase.Loose || phase == RitePhase.Bound || phase == RitePhase.Banishing && t < Rite.DragTime - .1f;
            if (it.gameObject.activeSelf != up) { it.gameObject.SetActive(up); if (up) { at = w.OnFloor(m.Below.X, m.Below.Z); yaw = m.Below.Yaw; actUntil = 0; lastPhase = 0; } }
            if (!up) { Hush(breath, 0, dt); return; }
            var gap = Rite.Gap(w.House); var home = w.OnFloor(gap.x, gap.z); Vector3 pos; float speed = 1;
            if (phase == RitePhase.Crawling)
            {
                at = home; yaw = 180; if (it.Playing != "climb") it.Play("climb", 0, true); it.At = Mathf.Min(t, it.Length("climb") - .04f);
                pos = home + Vector3.down * DemonDepth.Climbing(t); speed = 0; from = at; fromYaw = yaw;
            }
            else if (phase == RitePhase.Banishing)
            {
                // hauled from wherever it was held to the lip, and over
                if (it.Playing != "dragged") { from = at; fromYaw = yaw; it.Play("dragged", .25f, true); }
                it.At = Mathf.Min(t, it.Length("dragged") - .04f); float slide = Mathf.SmoothStep(0, 1, t / 1.1f);
                at = Vector3.Lerp(from, home, slide); yaw = Mathf.LerpAngle(fromYaw, 180, slide); pos = at + Vector3.down * DemonDepth.Dragging(t); speed = 0;
            }
            else
            {
                var b = m.Below; var want = w.OnFloor(b.X, b.Z);
                at = (want - at).sqrMagnitude > 9 ? want : Vector3.Lerp(at, want, 1 - Mathf.Exp(-dt * 14)); yaw = Mathf.LerpAngle(yaw, b.Yaw, 1 - Mathf.Exp(-dt * 12)); pos = at;
                bool caught = b.State == DemonState.Held;
                if (caught) actUntil = 0;
                if (Time.time >= actUntil)
                {
                    string clip = caught ? "held" : b.State == DemonState.Staggered ? "stagger" : b.Moving > 2.1f ? "chase" : b.Moving > .1f ? "walk" : "idle";
                    it.Play(clip, .25f); float stride = it.Stride(clip); speed = stride > .1f ? b.Moving / stride : 1;
                }
            }
            if (phase != RitePhase.Loose && phase != RitePhase.Bound || Time.time >= actUntil) it.Speed = speed;
            it.transform.position = pos; it.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (chest) Gfx.Power(chest, (.9f + Mathf.PerlinNoise(Time.time * 5, 9) * 1.1f) * (m.Below.State == DemonState.Held ? 2.5f : 1));
            Hush(breath, .85f, dt);
            if (it.Playing == "walk" || it.Playing == "chase")
            {
                float ph = it.Phase; if (ph < lastPhase || lastPhase < .5f && ph >= .5f)
                {
                    bool run = it.Playing == "chase"; Art.Play("demon_step", pos + Vector3.up * .1f, run ? 1 : .75f, run ? 30 : 22, Random.Range(.9f, 1.08f)); Quake(run ? .35f : .18f, .1f, .12f, 4);
                }
                lastPhase = ph;
            }
        }
        void Water(float dt)
        {
            dropT += dt;
            for (int i = 0; i < Drops; i++)
            {
                var d = drops[i]; if (!d.gameObject.activeSelf) continue; dropGo[i] += Vector3.down * (9.8f * dt); d.localPosition += dropGo[i] * dt;
                var cam = Camera.main; var to = cam.transform.position - d.localPosition; if (to.sqrMagnitude > .01f) d.localRotation = Quaternion.LookRotation(-to);
                if (dropT > .9f) d.gameObject.SetActive(false);
            }
            if (dropT > .9f) dropT = -1;
        }
        void OnDestroy() { if (w != null && w.Plug != null) { foreach (var p in w.Plug) if (p) { p.gameObject.SetActive(true); p.localPosition = Vector3.zero; p.localRotation = Quaternion.identity; } if (w.PlugFloor) w.PlugFloor.enabled = true; } }
    }
}
