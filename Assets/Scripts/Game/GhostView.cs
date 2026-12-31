using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>What you see and hear of the ghost.</summary>
    public class GhostView : MonoBehaviour
    {
        Match m; Puppet pup; Vector3 target; float yaw, moving, step, showFor, blink, surge; Mood mood; AudioSource breath, drone; Light rim; int surgeLevel; Vector3 surgeAt; bool woman; readonly List<GameObject> orbs = new List<GameObject>(); readonly Dictionary<int, GameObject> prints = new Dictionary<int, GameObject>(); public bool Seen => pup.Skin.enabled; float killT; string style;
        public static GhostView Create(Match m)
        {
            Model = m.Who.Woman ? "ghost" : (Seed & 7) < 3 ? "ghostt" : "ghostm"; var p = Art.MakePuppet(Model); var g = p.gameObject.AddComponent<GhostView>(); g.m = m; g.pup = p; g.breath = Art.Loop(p.gameObject, "breath", .9f, false, 9); g.drone = Art.Loop(p.gameObject, "hunt", 0, true); g.woman = m.Who.Woman; p.Skin.enabled = false; var r = new GameObject("rim"); r.transform.SetParent(p.transform, false); r.transform.localPosition = new Vector3(0, 2.0f, .9f); g.rim = Gfx.Lamp(r, LightType.Point, new Color(.7f, .82f, 1), .20f, 2.6f, false, .2f, .3f); g.rim.enabled = false; g.style = "run";
            for (int i = 0; i < 7; i++) { var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(o.GetComponent<Collider>()); o.transform.localScale = Vector3.one * Random.Range(.012f, .03f); o.transform.SetParent(p.transform.parent, false); o.GetComponent<Renderer>().sharedMaterial = Art.Mat("fx_orb"); o.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.orbs.Add(o); } return g;
        }
        void OnDestroy() { foreach (var o in orbs) if (o) Destroy(o); foreach (var p in prints.Values) if (p) Destroy(p); }
        GhostBrain Truth => truth ?? (truth = m.Brain ?? new GhostBrain(World.I.House, World.I.Nav, Rules.All[m.Difficulty], Seed)); GhostBrain truth; public static int Seed; /// <summary>Which body it wears. Never says what kind of ghost it is.</summary>
        public static string Model = "ghost";
        public void Net(Vector3 at, float y, float mv, Mood md) { target = at; yaw = y; moving = mv; mood = md; }
        public void LairAt(int room) { if (m.Brain == null) Truth.LairIs(room); }
        public int Emf(Vector3 p) { if (m.Brain != null) return m.Brain.Emf(new P(p.x, p.z)); if (surge > 0) { float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(surgeAt.x, surgeAt.z)); if (d < 3.2f) return Mathf.Clamp((int)(surgeLevel * (1.25f - d / 3.2f)), 1, surgeLevel); } var flat = p - target; flat.y = 0; return flat.magnitude < 1.3f ? 1 : 0; }
        public float Temperature(Vector3 p) { if (m.Brain == null) Truth.Clock = Mathf.Max(Truth.Clock, m.Clock); if (m.Brain == null) Truth.Pos = new P(target.x, target.z); return Truth.Temperature(new P(p.x, p.z), World.I.Power); }

        public void React(Happening e, int level)
        {
            var at = new Vector3(e.At.x, 0, e.At.z); var w = World.I; if (m.Brain == null && level > 0) { surge = 18; surgeAt = at; surgeLevel = level; }
            switch (e.Act)
            {
                case Act.Knock: Art.Play("knock", at + Vector3.up * 1.4f, .9f, 16); break; case Act.Whisper: Art.Play("whisper" + Random.Range(0, 6), at + Vector3.up * 1.6f, .7f, 8); break; case Act.Footsteps: StartCoroutine(Steps(at)); break; case Act.Cry: Art.Play("cry", at + Vector3.up * 1.5f, .8f, 20); break; case Act.Hum: Art.Play("hum", at + Vector3.up * 1.5f, .8f, 22); w.Hush = .1f; break;
                case Act.TapOn: Art.Play("tap", at + Vector3.up, .5f, 9); break; case Act.Throw: StartCoroutine(Fling(at)); break; case Act.Handprint: Print(w.Doors.FindIndex(d => d.Def.name == e.Word)); break; case Act.SaltStep: Art.Play("ghoststep" + Random.Range(0, 4), at, .8f, 12); if (e.Clue) PrintAt(at + Vector3.up * .012f, Quaternion.Euler(90, Random.Range(0, 360), 0)); break;
                case Act.Speak: var c = "say_" + (woman ? "f" : "m") + "_" + e.Word; var src = m.Items.Where(i => i.Kind == Gear.Radio && i.On).OrderBy(i => (i.View.transform.position - at).sqrMagnitude).FirstOrDefault(); Art.Play(c, src != null ? src.View.transform.position : at, 1, 9); if (src != null) src.View.Answer(e.Word.Replace('_', ' ')); if (e.Target == m.MeId) Haunting.I.Jolt(.25f); break;
                case Act.Show: showFor = 4.5f; transform.position = target = at; pup.Play(Random.value < .4f ? "point" : "stand", 0, true); w.Flicker(at, 8, 4.5f); Art.Play("sting", at + Vector3.up * 1.6f, .55f, 14); w.Hush = .05f; break;
                case Act.WarnHunt: w.Flicker(at, 40, 5); w.Hush = 0; Art.Play("riser", Vector3.zero, .6f, 10, .75f, true); Pad.Rumble(.25f, .05f, .6f); break;
                case Act.StartHunt: transform.position = target; style = Random.value < .3f ? "crawl" : "run"; Art.Play("scream", at + Vector3.up * 1.7f, 1, 34); drone.Play(); break; case Act.EndHunt: showFor = 0; break;
                case Act.Kill: killT = 1.6f; pup.Play("kill", .05f, true); break; case Act.Repelled: Art.Play(e.Word == "ward" ? "crash" : "blow", at + Vector3.up, .8f, 14, .8f); w.Flicker(at, 9, 1.5f); break;
                case Act.Lure: if (e.Word == "trap" && e.Target == m.MeId) { Haunting.I.Jolt(1); Art.Play("sting", Vector3.zero, .9f, 9, 1.15f, true); showFor = 1.3f; transform.position = target = at; pup.Play("stand", 0, true); } else if (e.Target == m.MeId) w.Hush = .2f; break;
            }
        }
        System.Collections.IEnumerator Steps(Vector3 a) { var d = Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * .6f; for (int i = 0; i < 6; i++) { Art.Play("ghoststep" + Random.Range(0, 4), a + d * i * .7f, .45f, 11); yield return new WaitForSeconds(.62f); } }
        System.Collections.IEnumerator Fling(Vector3 a)
        {
            var g = Art.Make(Random.value < .5f ? "candle" : "salt", null, a + Vector3.up * .9f); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(.08f, .1f, .08f); g.layer = 2; var r = g.AddComponent<Rigidbody>(); r.mass = .4f; r.AddForce((Random.onUnitSphere + Vector3.up * .6f) * 2.6f, ForceMode.Impulse); r.AddTorque(Random.onUnitSphere, ForceMode.Impulse); yield return new WaitForSeconds(.45f); Art.Play(Random.value < .4f ? "crash" : "thud", g.transform.position, .8f, 14); yield return new WaitForSeconds(20); Destroy(g);
        }
        void Print(int door) { if (door < 0 || World.I.Doors[door].Pivot == null) return; if (prints.TryGetValue(door, out var old) && old) Destroy(old); var piv = World.I.Doors[door].Pivot; var root = new GameObject("print"); root.transform.SetParent(piv, false); for (int s = -1; s <= 1; s += 2) { var q = Quad(root.transform); q.transform.localPosition = new Vector3(.68f, 1.28f, s * .034f); q.transform.localRotation = Quaternion.Euler(0, s > 0 ? 180 : 0, Random.Range(-25, 25)); q.transform.localScale = Vector3.one * .24f; } prints[door] = root; Destroy(root, 120); }
        void PrintAt(Vector3 p, Quaternion r) { var g = new GameObject("print"); var q = Quad(g.transform); g.transform.position = p; g.transform.rotation = r; q.transform.localScale = Vector3.one * .26f; prints[1000 + prints.Count] = g; }
        GameObject Quad(Transform t) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(t, false); var r = q.GetComponent<Renderer>(); r.material = Art.Mat("fx_print"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; return q; }

        void Update()
        {
            float dt = Time.deltaTime; showFor -= dt; surge -= dt; killT -= dt; bool hunt = mood == Mood.Hunting; if (!m.Running) return; transform.position = hunt || showFor <= 0 ? Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-dt * 13)) : transform.position; if (Vector3.Distance(transform.position, target) > 4) transform.position = target;
            var cam = Player.I ? Player.I.Head : Vector3.zero; if (showFor > 0) { var d = cam - transform.position; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; } transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 9));
            if (killT <= 0 && showFor <= 0) { pup.Play(hunt ? moving > 1.2f ? style : "walk" : "stand", .25f); pup.Speed = hunt ? style == "crawl" && moving > 1.2f ? moving / 1.5f : moving > 1.2f ? moving / 2.3f : moving / .75f : 1; } else pup.Speed = 1;
            float far = Vector3.Distance(cam, transform.position); blink -= dt; if (blink <= 0) blink = Random.Range(.3f, .75f); bool vis = killT > 0 || showFor > 0 && (showFor > .35f || Mathf.Repeat(Time.time * 14, 1) > .5f) || hunt && (far < 1.6f || blink > .16f); pup.Skin.enabled = vis; rim.enabled = vis; if (Player.I && Player.I.Dead) pup.Skin.enabled = true;
            if (hunt) { if (!breath.isPlaying) breath.Play(); step += moving * dt; if (step > .82f) { step = 0; Art.Play("ghoststep" + Random.Range(0, 4), transform.position, 1, 17, Random.Range(.92f, 1.05f)); } World.I.Flicker(transform.position, 7, .3f); if (Player.I && !Player.I.Dead) { Player.I.Shake = Mathf.Max(Player.I.Shake, Mathf.Clamp01(1 - far / 5) * .5f); if (far < 5) Pad.Rumble(.5f * (1 - far / 5), .2f, .1f); } } else if (breath.isPlaying) breath.Stop();
            float dv = hunt && Player.I && !Player.I.Dead && m.Me != null && m.Me.Inside ? Mathf.Clamp01(1.25f - far / 13) * .75f : 0; drone.volume = Mathf.MoveTowards(drone.volume, dv, dt * .7f); if (!hunt && drone.volume <= 0 && drone.isPlaying) drone.Stop();
            Orbs(); Uv();
        }
        /// <summary>Is a drifting light actually on this player's screen?</summary>
        public bool OrbSeen(Vector3 from, Vector3 look) => orbs.Any(o => o.activeSelf && Vector3.Angle(look, o.transform.position - from) < 28 && !Physics.Linecast(from, o.transform.position, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore));
        void Orbs() { bool on = (App.I.NightVision || VanStation.Watching) && Truth.Has(Evidence.DriftingLights) && !m.Hunting; var r = Truth.Lair; for (int i = 0; i < orbs.Count; i++) { orbs[i].SetActive(on); if (!on) continue; float t = Time.time * .11f + i * 13.7f; orbs[i].transform.position = new Vector3(Mathf.Lerp(r.x0 + .4f, r.x1 - .4f, Mathf.PerlinNoise(t, i)), .5f + Mathf.PerlinNoise(i, t) * 1.8f, Mathf.Lerp(r.z0 + .4f, r.z1 - .4f, Mathf.PerlinNoise(t + 40, i + 9))); } }
        /// <summary>A camera's flash can show it for one picture.</summary>
        public void Reveal() { pup.Skin.enabled = true; rim.enabled = true; }
        /// <summary>Prints a UV light is showing right now, for the camera.</summary>
        public IEnumerable<(Vector3 at, bool foot)> LitPrints()
        {
            foreach (var kv in prints) { var g = kv.Value; if (!g) continue; var r = g.GetComponentsInChildren<Renderer>(); if (r.Length == 0 || !r[0].enabled) continue; bool door = g.transform.childCount > 1; yield return (door ? g.transform.TransformPoint(new Vector3(.68f, 1.28f, 0)) : g.transform.position + Vector3.up * .05f, !door); }
        }
        void Uv()
        {
            foreach (var g in prints.Values) { if (!g) continue; float lit = 0; foreach (var i in m.Items) if (i.Kind == Gear.Uv && i.On && !i.View.Stowed) { var t = i.View.transform; var d = g.transform.TransformPoint(g.transform.childCount > 1 ? new Vector3(.68f, 1.28f, 0) : Vector3.zero) - t.position; float a = Vector3.Angle(t.forward, d); lit = Mathf.Max(lit, Mathf.Clamp01(1.3f - d.magnitude / 4) * Mathf.Clamp01((38 - a) / 14)); } foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.enabled = lit > .02f; if (r.enabled) r.material.SetColor("_UnlitColor", new Color(.25f, 1.3f, .75f, 1) * lit); } }
        }
    }

    /// <summary>The Dread system's stage: scares that only this player sees and hears.</summary>
    public class Haunting : MonoBehaviour
    {
        public static Haunting I; Dread dread; public float TorchSick; public float Pulse; Puppet figure; float life, heart; string plan; Coroutine running; float jolt; public static void Create() { I = new GameObject("Haunting").AddComponent<Haunting>(); } public void Begin(int seed) { dread = new Dread(seed); Clear(); }
        public void Jolt(float power) { jolt = Mathf.Max(jolt, power); if (Player.I) Player.I.Shake = Mathf.Max(Player.I.Shake, power * .7f); Pad.Rumble(power, power * .6f, .3f * power); }
        public float Fear => jolt; void Clear() { if (figure) Destroy(figure.gameObject); figure = null; life = 0; plan = null; }
        void Update()
        {
            float dt = Time.deltaTime; jolt = Mathf.MoveTowards(jolt, 0, dt * .8f); TorchSick -= dt; var m = Match.I; var p = Player.I; if (m == null || !m.Running || m.Over || dread == null || p == null || p.Dead || m.Me == null) { Clear(); StopAllCoroutines(); return; } var me = m.Me;
            float hunt = m.Hunting && m.Ghost ? Mathf.Clamp01(1.2f - Vector3.Distance(m.Ghost.transform.position, p.transform.position) / 12) : 0; float fear = Mathf.Max(hunt, (1 - me.Sanity / 100) * .55f, jolt); heart -= dt; Pulse = Mathf.MoveTowards(Pulse, 0, dt * 2.5f); if (me.Inside && fear > .3f && heart <= 0) { heart = Mathf.Lerp(1.25f, .46f, fear); Pulse = fear; Art.Play("heart", p.Head, fear * .75f, 4, 1, true); }
            Act2(dt, m, p); if (m.Hunting) { if (figure) Clear(); StopAllCoroutines(); }
            float alone = m.Mates.Count > 1 ? m.Mates.Values.Where(q => q != me && q.Alive).Select(q => Vector3.Distance(q.Pos, me.Pos)).DefaultIfEmpty(12).Min() : 9; var k = dread.Tick(dt, me.Sanity, alone, me.Inside, m.Hunting || m.Ghost.Seen, World.I.Lit(World.I.House.RoomAt(me.Pos.x, me.Pos.z)), m.Mates.Values.Count(q => q.Alive) > 1); if (k != Scare.None && Mix.Allow(Cue.PrivateScare)) { Mix.Private = true; Do(k, m, p); Mix.Private = false; Mix.Heard(Cue.PrivateScare, k == Scare.BehindYou || k == Scare.FakeHunt ? 1 : .4f); }
        }
        bool InView(Vector3 at, float deg = 34) => Vector3.Angle(Player.I.Cam.transform.forward, at - Player.I.Head) < deg && !Physics.Linecast(Player.I.Head, at, 1 << World.SolidLayer);
        void Spawn(string who, Vector3 at, string clip, string p, float time) { Clear(); figure = Art.MakePuppet(who); figure.transform.position = at; var d = Player.I.transform.position - at; figure.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); figure.Play(clip, 0); plan = p; life = time; }
        void Do(Scare k, Match m, Player p)
        {
            var w = World.I; var f = p.Cam.transform.forward; f.y = 0; f.Normalize(); var pos = p.transform.position; Vector3 Walk(Vector3 v) { var q = w.Nav.Nearest(new P(v.x, v.z)); return new Vector3(q.x, 0, q.z); }
            switch (k)
            {
                case Scare.SoftSteps: StartCoroutine(Behind(4, .55f)); break; case Scare.DoorAjar: { var d = w.Doors.Where(x => x.Pivot && x.Def.b != "Outside").OrderBy(x => Vector3.Distance(x.Pivot.position, pos)).Skip(1).First(); Art.Play("creak", d.Pivot.position + Vector3.up, .5f, 12, .8f); break; }
                case Scare.Silence: w.Hush = 0; break; case Scare.Breath: Art.Play("breath", p.Head - f * .35f, .55f, 4, .9f); w.Hush = .1f; break; case Scare.EarWhisper: Art.Play("whisper" + Random.Range(0, 6), p.Head - f * .3f + p.transform.right * (Random.value < .5f ? .3f : -.3f), .9f, 4); w.Hush = .15f; break;
                case Scare.LightsDie: StartCoroutine(Dark()); break; case Scare.FakeHunt: w.Flicker(pos, 40, 2.6f); TorchSick = 2.6f; Art.Play("riser", pos, .6f, 9, .8f, true); w.Hush = 0; break;
                case Scare.FarFigure: { var c = Enumerable.Range(0, 40).Select(_ => w.House.rooms[Random.Range(0, w.House.rooms.Length)]).Select(r => Walk(new Vector3(Random.Range(r.x0, r.x1), 0, Random.Range(r.z0, r.z1)))).Where(q => { float d = Vector3.Distance(q, pos); return d > 4 && d < 11 && w.Nav.Sees(new P(pos.x, pos.z), new P(q.x, q.z), w.DoorClosed); }).OrderBy(q => Vector3.Angle(f, q - pos)).ToList(); if (c.Count > 0) { Spawn(GhostView.Model, c[0], "stand", "vanish", 14); w.Hush = .1f; } break; }
                case Scare.WrongFriend: { var o = m.Mates.Values.Where(q => q.Id != m.MeId && q.Alive).OrderByDescending(q => Vector3.Distance(q.Pos, pos)).FirstOrDefault(); var c = Enumerable.Range(0, 30).Select(_ => Walk(pos + Quaternion.Euler(0, Random.Range(-60, 60), 0) * f * Random.Range(3.5f, 7))).Where(q => w.Nav.Sees(new P(pos.x, pos.z), new P(q.x, q.z), w.DoorClosed)).ToList(); if (o == null || c.Count == 0) break; Spawn("hunter", c[0], "idle", "friend", 9); figure.transform.Rotate(0, 180, 0); break; }
                case Scare.BehindYou: Spawn(GhostView.Model, Walk(pos - f * 1.3f), "stand", "turn", 9); Art.Play("breath", pos - f * 1.1f + Vector3.up * 1.6f, .35f, 4); break;
                case Scare.WindowFace: { var c = w.House.windows.Where(x => x.axis == "x" ? x.z < 1 || x.z > 10 : x.x < 1 || x.x > 13).Select(x => x.axis == "x" ? new Vector3(x.x, -.42f, x.z < 1 ? -.55f : x.z + .55f) : new Vector3(x.x < 1 ? -.55f : x.x + .55f, -.42f, x.z)).OrderBy(q => Vector3.Distance(q, pos)).First(); if (Vector3.Distance(c, pos) < 7) Spawn(GhostView.Model, c, "stand", "vanish", 20); break; }
            }
        }
        System.Collections.IEnumerator Behind(int n, float gap) { for (int i = 0; i < n; i++) { var p = Player.I; if (!p) yield break; Art.Play("step" + Random.Range(0, 5), p.transform.position - p.transform.forward * (2.6f - i * .5f), .32f, 7, .88f); yield return new WaitForSeconds(gap); } }
        System.Collections.IEnumerator Dark() { var w = World.I; var pos = Player.I.transform.position; foreach (var l in w.Lights.Where(l => l.On).OrderByDescending(l => Vector3.Distance(l.Lamp.transform.position, pos)).ToList()) { if (World.I != w || !l.Lamp) yield break; l.Flicker = Mathf.Max(l.Flicker, .5f); Art.Play("thud", l.Lamp.transform.position, .6f, 16); yield return new WaitForSeconds(.8f); } TorchSick = 1.2f; w.Hush = 0; }
        void Act2(float dt, Match m, Player p)
        {
            if (!figure) return; life -= dt; var head = figure.transform.position + Vector3.up * 1.7f; float d = Vector3.Distance(head, p.Head); bool see = InView(head, plan == "turn" ? 42 : 13); if (see && plan == "vanish") { plan = "gone"; life = Mathf.Min(life, .42f); World.I.Hush = 0; Art.Play("sting", head, .30f, 12, .7f); TorchSick = .7f; }
            if (see && plan == "turn") { plan = "gone"; life = .24f; Jolt(1); Art.Play("scream", p.Head, .8f, 9, 1.2f, true); figure.Play("kill", .02f, true); } if (plan == "friend" && d < 2.4f) { life = 0; TorchSick = 1; Art.Play("whisper3", head, .9f, 5); Jolt(.5f); } if (life <= 0) Clear();
        }
    }
}
