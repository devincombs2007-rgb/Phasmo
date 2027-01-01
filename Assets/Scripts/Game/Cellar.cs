using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// What was left burning in the farmhouse cellar, and what the place sounds like. Each machine runs its own from
    /// things it already knows (the hunt, the ghost's doings, where you stand), so nothing extra crosses the network.
    /// </summary>
    public class Cellar : MonoBehaviour
    {
        const int Groups = 3; const float Power = .75f;
        World w; Prop[] flames; Transform[] tips; int[] group;
        readonly Light[] glow = new Light[Groups]; readonly float[] dark = new float[Groups], gutter = new float[Groups], lit = new float[Groups];
        Match heard; AudioSource drip, breath; AudioReverbZone echo; float flare, stir = 20; bool stepped, snuffed;

        public static Cellar Create(World world)
        {
            var h = world.House; if (h.flames == null || h.flames.Length == 0) return null;
            var c = new GameObject("cellar").AddComponent<Cellar>(); c.transform.SetParent(world.transform, false); c.w = world; c.Light(h); c.Sound(h); return c;
        }

        void Light(House h)
        {
            flames = h.flames; tips = new Transform[flames.Length]; group = new int[flames.Length]; var sum = new Vector3[Groups]; var n = new int[Groups];
            for (int i = 0; i < flames.Length; i++)
            {
                var f = flames[i]; var at = new Vector3(f.x, f.y, f.z);
                // The altar's candles burn together; the ring splits into its two halves.
                int g = f.y > h.FloorAt(f.x, f.z) + .8f ? 2 : f.x < h.ritualX ? 0 : 1; group[i] = g; sum[g] += at; n[g]++;
                tips[i] = Props.Ball(transform, "bulb", at + Vector3.up * .016f, new Vector3(.014f, .036f, .014f)).transform; tips[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int g = 0; g < Groups; g++)
            {
                var o = new GameObject("candlelight"); o.transform.SetParent(transform, false); o.transform.position = n[g] > 0 ? sum[g] * (1f / n[g]) + Vector3.up * .22f : Vector3.zero;
                glow[g] = Gfx.Lamp(o, LightType.Point, new Color(1, .52f, .2f), Power, 4.6f, false, .06f, .7f); lit[g] = 1;
            }
        }

        void Sound(House h)
        {
            drip = Loop("amb_drip", new Vector3(10.6f, -1.0f, 22.4f), 6, 1); breath = Loop("amb_draught", new Vector3(7, .3f, 11.4f), 4, .62f);
            var z = new GameObject("echo"); z.transform.SetParent(transform, false); z.transform.position = new Vector3(8.8f, -2.0f, 19.3f);
            echo = z.AddComponent<AudioReverbZone>(); echo.minDistance = 6; echo.maxDistance = 8.5f; echo.reverbPreset = AudioReverbPreset.Stoneroom; echo.enabled = false;
        }
        AudioSource Loop(string clip, Vector3 at, float range, float pitch)
        {
            var g = new GameObject(clip); g.transform.SetParent(transform, false); g.transform.position = at; var s = Art.Loop(g, clip, 0, false, range); s.pitch = pitch; return s;
        }

        void OnDestroy() { if (heard) heard.OnGhost -= Heard; }

        /// <summary>Whatever it does down there, the flames feel first.</summary>
        void Heard(Happening e)
        {
            var r = w.House.RoomAt(e.At.x, e.At.z); if (r == null || !r.below) return;
            int near = Nearest(new Vector3(e.At.x, r.FloorAt(e.At.z), e.At.z));
            if (e.Act == Act.CandleOut) { dark[near] = Random.Range(14f, 24f); Art.Play("blow", glow[near].transform.position, .55f, 8, .8f); return; }
            if (e.Act == Act.Footsteps || e.Act == Act.Speak || e.Act == Act.Whisper) gutter[near] = Mathf.Max(gutter[near], 1.4f);
            else for (int g = 0; g < Groups; g++) gutter[g] = Mathf.Max(gutter[g], g == near ? 2.6f : 1.1f);
        }
        int Nearest(Vector3 at) { int best = 0; for (int g = 1; g < Groups; g++) if ((glow[g].transform.position - at).sqrMagnitude < (glow[best].transform.position - at).sqrMagnitude) best = g; return best; }

        void Update()
        {
            var cam = Camera.main; if (!cam) return; var ear = cam.transform.position; float dt = Time.deltaTime; var m = Match.I; bool job = m != null && m.Running && !m.Over;
            if (m != heard) { if (heard) heard.OnGhost -= Heard; heard = m; if (heard) heard.OnGhost += Heard; stepped = false; flare = 0; for (int g = 0; g < Groups; g++) { dark[g] = gutter[g] = 0; lit[g] = 1; } }
            bool under = w.Underground(ear), indoors = w.Here(ear) != null, hunt = job && m.Hunting;

            // A hunt takes every flame at once. Afterwards they come back one at a time, with nobody there to light them.
            if (hunt && !snuffed) { snuffed = true; if (under) Art.Play("blow", new Vector3(w.House.ritualX, -2.9f, w.House.ritualZ), .7f, 12, .65f); }
            if (hunt) for (int g = 0; g < Groups; g++) dark[g] = 5 + g * 3.5f;
            else snuffed = false;
            for (int g = 0; g < Groups; g++)
            {
                bool was = dark[g] > 0; if (!hunt) dark[g] -= dt; gutter[g] -= dt;
                if (was && dark[g] <= 0 && under) Art.Play("match", glow[g].transform.position, .4f, 7, Random.Range(.85f, 1));
                float want = dark[g] > 0 ? 0 : gutter[g] > 0 ? Mathf.PerlinNoise(Time.time * 13, g * 7.1f) * 1.5f - .15f : .86f + .28f * Mathf.PerlinNoise(Time.time * 4.2f, g * 3.3f);
                lit[g] = Mathf.MoveTowards(lit[g], Mathf.Max(0, want), dt * (dark[g] > 0 ? 9 : 5));
            }
            flare = Mathf.MoveTowards(flare, 0, dt * .45f);
            int shade = under ? Nearest(ear) : -1;
            for (int g = 0; g < Groups; g++) { var l = glow[g]; bool on = indoors && lit[g] > .02f; l.enabled = on; if (!on) continue; Gfx.Power(l, Power * lit[g] * (1 + flare * 2.2f)); l.shadows = g == shade ? LightShadows.Soft : LightShadows.None; }
            for (int i = 0; i < tips.Length; i++)
            {
                int g = group[i]; bool on = dark[g] <= 0 && indoors; if (tips[i].gameObject.activeSelf != on) tips[i].gameObject.SetActive(on); if (!on) continue;
                float wave = Mathf.PerlinNoise(Time.time * (gutter[g] > 0 ? 11 : 3), i * 1.9f);
                tips[i].localScale = new Vector3(.014f, .028f + (.016f + flare * .05f) * wave, .014f);
            }

            // The first time somebody living steps inside the ring, the room notices.
            if (job && !stepped && !hunt && Player.I && !Player.I.Dead && under)
            {
                var p = Player.I.transform.position; float dx = p.x - w.House.ritualX, dz = p.z - w.House.ritualZ;
                if (dx * dx + dz * dz < 1.2f) { stepped = true; flare = 1; w.Hush = 0; Art.Play("gong", new Vector3(w.House.ritualX, -3f, w.House.ritualZ), .3f, 12, .52f); Art.Play("whisper5", ear - cam.transform.forward * .4f, .6f, 4, .8f); }
            }

            float duck = w.Hush * Mix.Gain(Cue.Ambience);
            Keep(drip, under ? .55f * duck : 0, dt); Keep(breath, indoors ? .3f * duck : 0, dt);
            if (echo.enabled != under) echo.enabled = under;
            if (under && !hunt && w.Hush > .6f && (stir -= dt) <= 0) { stir = Random.Range(18f, 55f); Stir(ear); }
        }
        static void Keep(AudioSource s, float want, float dt) { s.volume = Mathf.MoveTowards(s.volume, want, dt * 1.2f); if (s.volume > .002f) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop(); }

        /// <summary>Small things in the dark: something in the straw, a chain, the timbers overhead. Never a footstep; those mean something.</summary>
        void Stir(Vector3 ear)
        {
            switch (Random.Range(0, 5))
            {
                case 0: Art.Play(Random.value < .5f ? "amb_rat0" : "amb_rat1", new Vector3(14.2f, -3.1f, 16.6f), .45f, 7, Random.Range(.85f, 1.1f)); break;
                case 1: Art.Play(Random.value < .5f ? "amb_chain0" : "amb_chain1", new Vector3(13.4f, -1.4f, 22.4f), .3f, 8, .75f); break;
                case 2: Art.Play(Random.value < .5f ? "amb_settle0" : "amb_settle1", new Vector3(ear.x + Random.Range(-2.5f, 2.5f), -.9f, ear.z + Random.Range(-2.5f, 2.5f)), .45f, 8, .7f); break;
                case 3: Art.Play("amb_creak0", new Vector3(7, -.4f, 12.6f), .4f, 10, .65f); break;                  // the top stair
                default: Art.Play("amb_rattle0", new Vector3(3.6f, -2.2f, 19.5f), .25f, 7, .6f); break;
            }
        }
    }
}
