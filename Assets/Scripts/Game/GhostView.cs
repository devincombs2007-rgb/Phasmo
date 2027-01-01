using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>What you see and hear of the ghost.</summary>
    public partial class GhostView : MonoBehaviour
    {
        Match m; Puppet pup; Vector3 target; float yaw, moving, showFor, blink, surge; Mood mood; AudioSource breath; Light rim; int surgeLevel; Vector3 surgeAt; bool woman; readonly List<GameObject> orbs = new List<GameObject>(); readonly Dictionary<int, GameObject> prints = new Dictionary<int, GameObject>(); public bool Seen => pup.Skin.enabled; float killT; string style; AudioSource tell; float tellVol; int stride3; readonly List<PrintMark> quads = new List<PrintMark>();
        public static GhostView Create(Match m)
        {
            Model = m.Who.Woman ? "ghost" : (Seed & 7) < 3 ? "ghostt" : "ghostm"; var p = Art.MakePuppet(Model); var g = p.gameObject.AddComponent<GhostView>(); g.m = m; g.pup = p; g.breath = g.Mouth("breath", "breath", .9f, 9); g.woman = m.Who.Woman; p.Skin.enabled = false; g.Voice(); var r = new GameObject("rim"); r.transform.SetParent(p.transform, false); r.transform.localPosition = new Vector3(0, 2.0f, .9f); g.rim = Gfx.Lamp(r, LightType.Point, new Color(.7f, .82f, 1), .20f, 2.6f, false, .2f, .3f); g.rim.enabled = false; g.style = "run";
            for (int i = 0; i < 7; i++) { var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(o.GetComponent<Collider>()); o.transform.localScale = Vector3.one * Random.Range(.022f, .042f); o.transform.SetParent(p.transform.parent, false); o.GetComponent<Renderer>().sharedMaterial = Art.Mat("fx_orb"); o.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.orbs.Add(o); } return g;
        }
        /// <summary>A loop that comes from its head, on an object of its own so walls and rooms can colour it.</summary>
        AudioSource Mouth(string name, string clip, float volume, float range)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * 1.5f;
            var s = Art.Loop(g, clip, volume, false, range); Spatial.On(s, range, true); return s;
        }
        void OnDestroy() { foreach (var o in orbs) if (o) Destroy(o); foreach (var p in prints.Values) if (p) Destroy(p); }
        GhostBrain Truth => truth ?? (truth = m.Known); GhostBrain truth; public static int Seed; /// <summary>Which body it wears. Never says what kind of ghost it is.</summary>
        public static string Model = "ghost";
        /// <summary>Which room is its own right now (the Visitor changes its mind). Cold and drifting lights follow it.</summary>
        public void InLair(int room) { var all = World.I.House.rooms; if (m.Brain == null && room < all.Length) Truth.MoveLair(all[room]); }
        public void Net(Vector3 at, float y, float mv, Mood md) { at = World.I.OnFloor(at.x, at.z); target = at; yaw = y; moving = mv; mood = md; }
        public int Emf(Vector3 p) { if (World.I.House.Above(p.x, p.y, p.z)) return 0; /* the yard over the cellar reads nothing of what is under it */ if (m.Brain != null) return m.Brain.Emf(new P(p.x, p.z)); if (surge > 0) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(surgeAt.x, surgeAt.z)); float reach = m.Reach(CareerTool.Emf); if (d <= reach) return Gauges.Emf(surgeLevel, d, reach); } return Vector2.Distance(new Vector2(p.x, p.z), new Vector2(target.x, target.z)) < 1.3f ? 1 : 0; }
        public float Temperature(Vector3 p) { if (World.I.House.Above(p.x, p.y, p.z)) return m.OutdoorC; if (m.Brain == null) Truth.Clock = Mathf.Max(Truth.Clock, m.Clock); if (m.Brain == null) Truth.Pos = new P(target.x, target.z); return Truth.Temperature(new P(p.x, p.z), World.I.Power) + m.HeatAt(p); }

        System.Collections.IEnumerator Steps(Vector3 a) { var d = Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * .6f; for (int i = 0; i < 6; i++) { Art.GhostStep(a + d * i * .7f, .45f, 11); yield return new WaitForSeconds(.62f); } }
        System.Collections.IEnumerator Fling(Vector3 a)
        {
            var dice = Dice(a); float Die() => (float)dice.NextDouble() * 2 - 1; var g = Art.Make(dice.NextDouble() < .5 ? "candle" : "salt", World.I.transform, a + Vector3.up * .9f); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(.08f, .1f, .08f); g.layer = 2; var r = g.AddComponent<Rigidbody>(); r.mass = .4f; r.AddForce((new Vector3(Die(), Die(), Die()).normalized + Vector3.up * .6f) * 2.6f, ForceMode.Impulse); r.AddTorque(new Vector3(Die(), Die(), Die()).normalized, ForceMode.Impulse); g.AddComponent<Clatter>().Sound = dice.NextDouble() < .4 ? "crash" : "thud"; yield return new WaitForSeconds(20); Destroy(g);
        }
        void Print(int door) { if (door < 0 || World.I.Doors[door].Pivot == null) return; if (prints.TryGetValue(door, out var old) && old) Destroy(old); var piv = World.I.Doors[door].Pivot; var root = new GameObject("print"); root.transform.SetParent(piv, false); for (int s = -1; s <= 1; s += 2) { var q = Quad(root.transform); q.transform.localPosition = new Vector3(.68f, 1.28f, s * .034f); q.transform.localRotation = Quaternion.Euler(0, s > 0 ? 180 : 0, Random.Range(-25, 25)); q.transform.localScale = Vector3.one * .24f; } prints[door] = root; Destroy(root, 120); }
        readonly List<Transform> trodden = new List<Transform>();
        // A pile walked through again and again keeps one print, not a stack of them.
        void PrintAt(Vector3 p, Quaternion r) { foreach (var old in trodden) if (old && (old.position - p).sqrMagnitude < .06f) { old.rotation = r; return; } var g = new GameObject("print"); var q = Quad(g.transform); g.transform.position = p; g.transform.rotation = r; q.transform.localScale = Vector3.one * .26f; prints[1000 + prints.Count] = g; trodden.Add(g.transform); }
        GameObject Quad(Transform t)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(t, false); var r = q.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false;
            // Each print fades on its own, so each needs its own material, and that has to be thrown away with it.
            var mark = q.AddComponent<PrintMark>(); mark.Root = t; mark.R = r; r.sharedMaterial = mark.M = new Material(Art.Mat("fx_print")); quads.Add(mark); return q;
        }

        /// <summary>Is a drifting light actually on this player's screen?</summary>
        public bool OrbSeen(Vector3 from, Vector3 look) { foreach (var o in orbs) if (o.activeSelf && Vector3.Angle(look, o.transform.position - from) < 28 && !Physics.Linecast(from, o.transform.position, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) return true; return false; }
        void Orbs() { bool on = (App.I.NightVision || VanStation.Watching) && Truth.Has(Evidence.DriftingLights) && !m.Hunting; var r = Truth.Lair; for (int i = 0; i < orbs.Count; i++) { orbs[i].SetActive(on); if (!on) continue; float t = Time.time * .11f + i * 13.7f; orbs[i].transform.position = new Vector3(Mathf.Lerp(r.x0 + .4f, r.x1 - .4f, Mathf.PerlinNoise(t, i)), r.y + .5f + Mathf.PerlinNoise(i, t) * (r.below ? 1.3f : 1.8f), Mathf.Lerp(r.z0 + .4f, r.z1 - .4f, Mathf.PerlinNoise(t + 40, i + 9))); } }
        /// <summary>A camera's flash can show it for one picture.</summary>
        public void Reveal() { pup.Skin.enabled = true; rim.enabled = true; }
        /// <summary>Prints a UV light is showing right now, for the camera.</summary>
        public IEnumerable<(Vector3 at, bool foot)> LitPrints()
        {
            foreach (var kv in prints) { var g = kv.Value; if (!g) continue; var r = g.GetComponentsInChildren<Renderer>(); if (r.Length == 0 || !r[0].enabled) continue; bool door = g.transform.childCount > 1; yield return (door ? g.transform.TransformPoint(new Vector3(.68f, 1.28f, 0)) : g.transform.position + Vector3.up * .05f, !door); }
        }
        void Uv()
        {
            for (int n = quads.Count - 1; n >= 0; n--)
            {
                var q = quads[n]; if (!q) { quads.RemoveAt(n); continue; } var g = q.Root; float lit = 0;
                foreach (var i in m.Items) if (i.Kind == Gear.Uv && i.On && !i.View.Stowed) { var t = i.View.transform; var d = g.TransformPoint(g.childCount > 1 ? new Vector3(.68f, 1.28f, 0) : Vector3.zero) - t.position; float a = Vector3.Angle(t.forward, d); lit = Mathf.Max(lit, Mathf.Clamp01(1.3f - d.magnitude / (4 * m.Reach(CareerTool.Uv) / 2.6f)) * Mathf.Clamp01((38 - a) / 14)); }
                q.R.enabled = lit > .02f; if (q.R.enabled) q.M.SetColor("_UnlitColor", new Color(.25f, 1.3f, .75f, 1) * lit);
            }
        }
    }

    /// <summary>One hand or foot print, and the material only it uses.</summary>
    public class PrintMark : MonoBehaviour { public Transform Root; public Renderer R; public Material M; void OnDestroy() { if (M) Destroy(M); } }

    /// <summary>The Dread system's stage: scares that only this player sees and hears.</summary>
    public partial class Haunting : MonoBehaviour
    {
        public static Haunting I; Dread dread; public float TorchSick; public float Pulse; Puppet figure; float life, heart; string plan; Coroutine running; float jolt; public static void Create() { I = new GameObject("Haunting").AddComponent<Haunting>(); } public void Begin(int seed) { dread = new Dread(seed); glimpse = new Glimpse(seed ^ 0x51A7); Clear(); Unglass(); }
        public void Jolt(float power) { jolt = Mathf.Max(jolt, power); if (Player.I) Player.I.Shake = Mathf.Max(Player.I.Shake, power * .7f); Pad.Rumble(power, power * .6f, .3f * power); }
        public float Fear => jolt; void Clear() { if (figure) Destroy(figure.gameObject); figure = null; life = 0; plan = null; torchOut = 0; }
        void Update()
        {
            float dt = Time.deltaTime; jolt = Mathf.MoveTowards(jolt, 0, dt * .8f); TorchSick -= dt; torchOut -= dt; var m = Match.I; var p = Player.I; if (m == null || !m.Running || m.Over || dread == null || p == null || p.Dead || m.Me == null) { Clear(); Unglass(); StopAllCoroutines(); return; } var me = m.Me;
            float hunt = m.Hunting && m.Ghost ? Mathf.Clamp01(1.2f - Vector3.Distance(m.Ghost.transform.position, p.transform.position) / 12) : 0; float fear = Mathf.Max(hunt, (1 - me.Sanity / 100) * .55f, jolt); heart -= dt; Pulse = Mathf.MoveTowards(Pulse, 0, dt * 2.5f);
            // Hidden with it just the other side of the door: your heart is the loudest thing you own.
            bool atDoor = m.Hunting && m.Ghost && p.Hiding >= 0 && Vector3.Distance(m.Ghost.transform.position, p.transform.position) < 2.2f; if (atDoor) { fear = 1; heart = Mathf.Min(heart, .42f); }
            if (me.Inside && fear > .3f && heart <= 0 && !m.Hunting) { heart = Mathf.Lerp(1.25f, .42f, fear); Pulse = fear; Mix.Warning = atDoor; Art.Play("heart", p.Head, atDoor ? .4f : fear * .75f, 4, 1, true); Mix.Warning = false; }
            Act2(dt, m, p); Glimpses(dt, m, p); if (m.Hunting) { if (figure) Clear(); StopAllCoroutines(); }
            float alone = m.Mates.Count > 1 ? 99 : 9; int living = 0; foreach (var q in m.Mates.Values) { if (!q.Alive) continue; living++; if (q != me) alone = Mathf.Min(alone, Vector3.Distance(q.Pos, me.Pos)); } if (alone > 98) alone = 12;
            var k = dread.Tick(dt, me.Sanity, alone, me.Inside, m.Hunting || !m.Ghost || m.Ghost.Seen, World.I.Lit(World.I.Here(me.Pos)), living > 1); if (k != Scare.None && Mix.Allow(Cue.PrivateScare)) { Play(k, m, p); Mix.Heard(Cue.PrivateScare, k == Scare.BehindYou || k == Scare.FakeHunt ? 1 : .4f); }
        }
        bool InView(Vector3 at, float deg = 34) => Vector3.Angle(Player.I.Cam.transform.forward, at - Player.I.Head) < deg && !Physics.Linecast(Player.I.Head, at, 1 << World.SolidLayer);
        void Spawn(string who, Vector3 at, string clip, string p, float time) { Clear(); figure = Art.MakePuppet(who); figure.transform.position = at; var d = Player.I.transform.position - at; figure.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); figure.Play(clip, 0); plan = p; life = time; }
        void Do(Scare k, Match m, Player p)
        {
            var w = World.I; var f = p.Cam.transform.forward; f.y = 0; f.Normalize(); var pos = p.transform.position; Vector3 Walk(Vector3 v) { var q = w.Nav.Nearest(new P(v.x, v.z)); return w.OnFloor(q.x, q.z); }
            switch (k)
            {
                case Scare.SoftSteps: StartCoroutine(Behind(4, .55f)); break; case Scare.DoorAjar: { var d = w.Doors.Where(x => x.Pivot && x.Def.b != "Outside").OrderBy(x => Vector3.Distance(x.Pivot.position, pos)).Skip(1).First(); Art.Play("creak", d.Pivot.position + Vector3.up, .5f, 12, .8f); break; }
                case Scare.Silence: w.Hush = 0; break; case Scare.Breath: Art.Play("breath", p.Head - f * .35f, .55f, 4, .9f); w.Hush = .1f; break; case Scare.EarWhisper: Art.Play("whisper" + Random.Range(0, 6), p.Head - f * .3f + p.transform.right * (Random.value < .5f ? .3f : -.3f), .9f, 4); w.Hush = .15f; break;
                case Scare.LightsDie: StartCoroutine(Dark()); break; case Scare.FakeHunt: w.Flicker(pos, 40, 2.6f); TorchSick = 2.6f; Art.Play("riser", pos, .6f, 9, .8f, true); w.Hush = 0; break;
                case Scare.FarFigure: { var c = Enumerable.Range(0, 40).Select(_ => w.House.rooms[Random.Range(0, w.House.rooms.Length)]).Select(r => Walk(new Vector3(Random.Range(r.x0, r.x1), 0, Random.Range(r.z0, r.z1)))).Where(q => { float d = Vector3.Distance(q, pos); return d > 4 && d < 11 && w.Nav.Sees(new P(pos.x, pos.z), new P(q.x, q.z), w.DoorClosed); }).OrderBy(q => Vector3.Angle(f, q - pos)).ToList(); if (c.Count > 0) { Spawn(GhostView.Model, c[0], "stand", "vanish", 14); w.Hush = .1f; } break; }
                case Scare.WrongFriend: { var o = m.Mates.Values.Where(q => q.Id != m.MeId && q.Alive).OrderByDescending(q => Vector3.Distance(q.Pos, pos)).FirstOrDefault(); var c = Enumerable.Range(0, 30).Select(_ => Walk(pos + Quaternion.Euler(0, Random.Range(-60, 60), 0) * f * Random.Range(3.5f, 7))).Where(q => w.Nav.Sees(new P(pos.x, pos.z), new P(q.x, q.z), w.DoorClosed)).ToList(); if (o == null || c.Count == 0) break; Spawn(Cast.Models[Cast.Clamp(o.Look)], c[0], "idle", "friend", 9); figure.transform.Rotate(0, 180, 0); break; }
                case Scare.BehindYou: Spawn(GhostView.Model, Walk(pos - f * 1.3f), "stand", "turn", 9); Art.Play("breath", pos - f * 1.1f + Vector3.up * 1.6f, .35f, 4); break;
                default: More(k, m, p); break;
                case Scare.WindowFace: { if (w.Underground(p.Head)) break; var c = w.House.windows.Select(x => { var n = x.axis == "x" ? Vector3.forward : Vector3.right; var at = new Vector3(x.x, -.42f, x.z); return w.House.RoomAt(x.x + n.x * .55f, 1, x.z + n.z * .55f) == null ? at + n * .55f : at - n * .55f; }).OrderBy(q => Vector3.Distance(q, pos)).First(); if (Vector3.Distance(c, pos) < 7) Spawn(GhostView.Model, c, "stand", "vanish", 20); break; }
            }
        }
        System.Collections.IEnumerator Behind(int n, float gap) { for (int i = 0; i < n; i++) { var p = Player.I; if (!p) yield break; var at = p.transform.position - p.transform.forward * (2.6f - i * .5f); Mix.Private = true; Art.Play(Homestead.Step(at), at, .32f, 7, .88f); Mix.Private = false; yield return new WaitForSeconds(gap); } }
        System.Collections.IEnumerator Dark() { var w = World.I; var pos = Player.I.transform.position; foreach (var l in w.Lights.Where(l => l.On).OrderByDescending(l => Vector3.Distance(l.Lamp.transform.position, pos)).ToList()) { if (World.I != w || !l.Lamp) yield break; l.Flicker = Mathf.Max(l.Flicker, .5f); Art.Play("thud", l.Lamp.transform.position, .6f, 16); yield return new WaitForSeconds(.8f); } TorchSick = 1.2f; w.Hush = 0; }
        void Act2(float dt, Match m, Player p)
        {
            if (!figure) return; life -= dt; var head = figure.transform.position + Vector3.up * 1.7f; float d = Vector3.Distance(head, p.Head); bool see = InView(head, plan == "turn" ? 42 : 13); if (see && plan == "vanish") { plan = "gone"; life = Mathf.Min(life, .42f); World.I.Hush = 0; Art.Play("sting", head, .30f, 12, .7f); TorchSick = .7f; }
            if (plan == "peek" && see) { plan = "duck"; life = .55f; Art.Play("creak", head, .25f, 8, 1.5f); } if (plan == "duck" && life < .25f) figure.transform.position += duck * (dt * 3.5f);
            if (see && plan == "turn") { plan = "gone"; life = .24f; Jolt(1); Art.Play("scream", p.Head, .8f, 9, 1.2f, true); figure.Play("kill", .02f, true); } if (plan == "friend" && d < 2.4f) { life = 0; TorchSick = 1; Art.Play("whisper3", head, .9f, 5); Jolt(.5f); } if (life <= 0) Clear();
        }
    }
}
