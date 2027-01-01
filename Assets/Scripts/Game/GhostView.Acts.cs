using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>A thrown thing is heard when it lands, and once more if it bounces hard: never before it gets there.</summary>
    public class Clatter : MonoBehaviour
    {
        public string Sound; float quiet; int left = 2;
        void OnCollisionEnter(Collision c)
        {
            float hit = c.relativeVelocity.magnitude; if (left <= 0 || hit < .8f || Time.time < quiet) return;
            left--; quiet = Time.time + .15f; Art.Play(Sound, transform.position, Mathf.Clamp01(hit / 4) * .8f, 14);
        }
    }

    /// <summary>Everything the ghost is seen and heard to do, on every player's machine.</summary>
    public partial class GhostView
    {
        float listenT, checkT, twitchT = 2, twitch, gait, pace; string apparition; int shownTo = -1, hunts, sniffs; bool wetLeft, running; Vector3 was; readonly Queue<GameObject> marks = new Queue<GameObject>(); Vector2 look;
        string Kind => Truth.Type.Name;
        /// <summary>Some kinds are the wrong size, if you get a good look.</summary>
        // While the case is open every kind of ghost wears the same sort of body at the same size: what it really is shows only once the guess is in.
        /// <summary>Stopped to listen or to look into a hiding place, or creeping back: the music holds its breath with it.</summary>
        public bool Quiet => listenT > 0 || checkT > 0 || prowl;
        bool Mine(Happening e) => e.Target == m.MeId && Player.I && !Player.I.Dead;
        /// <summary>Dice that fall the same way on every console, so everybody sees it do the same thing.</summary>
        static System.Random Dice(Vector3 at, int salt = 0) => new System.Random(Seed ^ Mathf.RoundToInt(at.x * 100) * 7349 ^ Mathf.RoundToInt(at.z * 100) * 911 ^ salt * 104729);

        public void React(Happening e, int level)
        {
            var w = World.I; var at = w.OnFloor(e.At.x, e.At.z); if (m.Brain == null && level > 0) { surge = 18; surgeAt = at; surgeLevel = level; }
            var up = Vector3.up;
            Heed(e.Act);
            switch (e.Act)
            {
                case Act.Knock: Art.Play("knock", at + up * 1.4f, .9f, 16); break;
                case Act.Rap: StartCoroutine(Repeat("knock", at + up * 1.4f, int.TryParse(e.Word, out var knocks) ? knocks : 3, .42f, .9f, 18, 1)); break;
                case Act.Whisper: Art.Play("whisper" + Random.Range(0, 6), at + up * 1.6f, .7f, 8); break;
                case Act.Footsteps: if (e.Word == "child") StartCoroutine(Skip(at)); else if (e.Word == "boots") StartCoroutine(Boots(at, e.Target)); else StartCoroutine(Steps(at)); break;
                case Act.Cry: Art.Play("cry", at + up * 1.5f, e.Word == "soft" ? .4f : e.Word == "long" ? 1 : .8f, e.Word == "long" ? 30 : 20, e.Word == "long" ? .82f : 1); break;
                case Act.Hum: Art.Play("hum", at + up * 1.5f, .8f, 22); w.Hush = .1f; break;
                case Act.TapOn: Art.Play("tap", at + up, .5f, 9); break;
                case Act.Throw: if (e.Word != null && e.Word.StartsWith("gear:")) Art.Play("crash", at + up * .5f, .5f, 14, 1.35f); else StartCoroutine(Fling(at)); break;
                case Act.Rearrange: if (level >= 0) Art.Play("creak", at + up * .3f, .9f, 14, .55f); break;
                case Act.Carry: if (level >= 0) Art.Play("pickup", at + up * .2f, .6f, 10, .7f); break;
                case Act.Handprint: Print(w.Doors.FindIndex(d => d.Def.name == e.Word)); break;
                case Act.SaltStep: if (level >= 0) Art.GhostStep(at, .8f, 12); if (e.Clue) PrintAt(at + up * .012f, Quaternion.Euler(90, Random.Range(0, 360), 0)); break;
                case Act.Speak:
                    var said = GhostVoices.Read(e.Word, GhostVoices.Of(m.Who)); var c = GhostVoices.Clip(said.voice, said.word); var src = m.Items.Where(i => i.Kind == Gear.Radio && i.On).OrderBy(i => (i.View.transform.position - at).sqrMagnitude).FirstOrDefault(); Art.Play(c, src != null ? src.View.transform.position : at, 1, 9); if (src != null) src.View.Answer(GhostVoices.IsSound(said.word) ? "..." : said.word.Replace('_', ' ')); if (e.Target == m.MeId) Haunting.I.Jolt(.25f); break;
                case Act.Giggle: Art.Play(GhostVoices.Giggle(GhostVoices.Of(m.Who)), at + up * 1.5f, 1, 22); w.Hush = .1f; if (e.Target == m.MeId && Player.I && !Player.I.Dead) Haunting.I.Jolt(.35f); break;
                case Act.Show: Appear(at, e); break;
                case Act.Vanish:
                    showFor = 0; w.Flicker(at, 6, .5f); if ((e.Word == "rush" || e.Word == "crawl") && Mine(e) && Vector3.Distance(Player.I.transform.position, at) < 2.2f) { Haunting.I.Jolt(1); Art.Play("sting", Player.I.Head, .9f, 9, 1.35f, true); }
                    apparition = null; break;
                case Act.Approach: StartCoroutine(Approach(e.Target, at, e.Word == "close")); break;
                case Act.DoorCreep: { int door = w.Doors.FindIndex(d => d.Def.name == e.Word); StartCoroutine(Settled(door, Creep(door))); break; }
                case Act.SlamAll: w.Hush = 0; w.Flicker(at, 40, 1.2f); if (Player.I && !Player.I.Dead) Haunting.I.Jolt(.45f); break;
                case Act.BulbPop: Art.Play("crash", at + up * 2.2f, .7f, 16, 1.5f); w.Flicker(at, 9, 1.4f); break;
                case Act.DoorShut: case Act.DoorOpen: if (Near(at, 4)) Haunting.I.Jolt(e.Act == Act.DoorOpen ? .6f : .4f); break;
                case Act.DoorBang: { int door = w.Doors.FindIndex(d => d.Def.name == e.Word); StartCoroutine(Settled(door, Bang(door))); break; }
                case Act.Scratch: Claw(at, e.Word == "high"); break;
                case Act.WetStep: Wet(at, float.TryParse(e.Word, out var heading) ? heading : Random.Range(0, 360)); break;
                case Act.Listen:
                    listenT = float.TryParse(e.Word, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var secs) ? secs : 2.5f; w.Hush = 0; Loud("whisper5", at + up * 1.6f, .45f, 7, .8f); break;
                case Act.Check: if (int.TryParse(e.Word, out var spot)) StartCoroutine(Sniff(spot)); break;
                case Act.Rip: if (int.TryParse(e.Word, out var torn)) StartCoroutine(Tear(torn)); break;
                case Act.Shriek: Loud("cry", at + up * 1.6f, 1, 34, 1.3f); Art.Play("scream", at + up * 1.6f, .55f, 28, 1.25f); if (Near(at, 7)) Haunting.I.Jolt(.45f); break;
                case Act.Blink: transform.position = target = at; Art.Play("blow", at + up, .7f, 14, .65f); w.Flicker(at, 7, .8f); break;
                case Act.WarnHunt: w.Flicker(at, 40, 5); w.Hush = 0; Art.Play("riser", Vector3.zero, .6f, 10, .75f, true); Pad.Rumble(.25f, .05f, .6f); break;
                case Act.StartHunt: transform.position = target = at; showFor = 0; listenT = checkT = 0; apparition = null; style = Dice(Vector3.zero, ++hunts).NextDouble() < .3 ? "crawl" : "run"; Art.Play("scream", at + up * 1.7f, 1, 34, Kind == "Hollow Child" ? 1.3f : Kind == "Crooked Man" ? .8f : 1); break;
                case Act.EndHunt: showFor = 0; listenT = checkT = 0; w.Hush = 0; w.Flicker(at, 40, .7f); break;   // then nothing at all
                case Act.Snarl: Loud("scream", at + up * 1.6f, .7f, 26, .55f); if (e.Target == m.MeId && Player.I && !Player.I.Dead) Haunting.I.Jolt(.6f); break;
                case Act.Kill:
                    killT = 2.6f; pup.Play("kill", .05f, true); w.Flicker(at, 12, 2); if (e.Target == m.MeId && m.Terms.DeathCam) DeathScene.Play(at, Model, 1); else Art.Play("scream", at + up * 1.5f, .8f, 30, 1.15f); break;
                case Act.Repelled: Art.Play(e.Word == "ward" ? "crash" : "blow", at + up, .8f, 14, .8f); w.Flicker(at, 9, 1.5f); break;
                case Act.Lure:
                    if (e.Word == "trap" && e.Target == m.MeId) { Haunting.I.Jolt(1); Art.Play("sting", Vector3.zero, .9f, 9, 1.15f, true); showFor = 1.3f; transform.position = target = at; pup.Play("stand", 0, true); }
                    else if (e.Target == m.MeId) w.Hush = .2f; break;
                default: Omened(e, level, at); break;
            }
        }
        /// <summary>A sound you have to hear to stay alive: it is never turned down.</summary>
        static void Loud(string clip, Vector3 at, float vol, float range, float pitch) { Mix.Warning = true; Art.Play(clip, at, vol, range, pitch); Mix.Warning = false; }
        bool Near(Vector3 at, float range) => Player.I && !Player.I.Dead && Vector3.Distance(Player.I.transform.position, at) < range;

        void Appear(Vector3 at, Happening e)
        {
            var w = World.I; apparition = e.Word ?? "stand"; shownTo = e.Target; transform.position = target = at; listenT = 0; var head = at + Vector3.up * 1.6f;
            switch (apparition)
            {
                case "cross": showFor = 2.3f; pup.Play(Dice(at).NextDouble() < .5 ? "walk" : "run", 0, true); Art.GhostStep(at, .7f, 14); w.Flicker(at, 6, 1.5f); break;
                case "rush": showFor = 2.6f; pup.Play("run", 0, true); Art.Play("scream", head, .8f, 20, 1.2f); w.Flicker(at, 9, 2.5f); w.Hush = 0; break;
                case "crawl": showFor = 3.6f; pup.Play("crawl", 0, true); Art.Play("creak", at + Vector3.up * .2f, .8f, 12, .55f); Art.Play("whisper1", at + Vector3.up * .3f, .6f, 9, .8f); w.Flicker(at, 7, 3); w.Hush = .05f; break;
                case "behind": showFor = 9.2f; pup.Play("stand", 0, true); Art.Play("breath", head, .5f, 5, .85f); w.Hush = .05f; break;
                case "doorway": showFor = 2.7f; pup.Play("stand", 0, true); Art.Play("creak", head, .5f, 12, .7f); w.Flicker(at, 8, 2.5f); w.Hush = .1f; break;
                default: showFor = 4.6f; pup.Play(Dice(at).NextDouble() < .4 ? "point" : "stand", 0, true); w.Flicker(at, 8, 4.5f); Art.Play("sting", head, .55f, 14); w.Hush = .05f; break;
            }
        }

        // ---------- sounds and things that move ----------
        IEnumerator Repeat(string clip, Vector3 at, int n, float gap, float vol, float range, float pitch) { for (int i = 0; i < n; i++) { Art.Play(clip, at, vol, range, pitch); yield return new WaitForSeconds(gap); } }
        /// <summary>Somebody in boots like yours, coming your way. Count your friends.</summary>
        IEnumerator Boots(Vector3 from, int who)
        {
            var to = m.Mates.TryGetValue(who, out var q) ? q.Pos : from; var way = to - from; way.y = 0; float far = way.magnitude; way = way.normalized;
            for (int i = 0; i < 6; i++) { var p = from + way * Mathf.Min(i * .65f, Mathf.Max(0, far - 2)); p.y = World.I.House.FloorAt(p.x, p.z); Art.Play(Homestead.Step(p), p, .5f, 9, Random.Range(.92f, 1.03f)); yield return new WaitForSeconds(.55f); }
        }
        /// <summary>Small quick feet.</summary>
        IEnumerator Skip(Vector3 a) { var d = Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * .35f; for (int i = 0; i < 9; i++) { Art.GhostStep(a + d * i, .3f, 10, 1.5f); yield return new WaitForSeconds(.21f); } }
        /// <summary>Footsteps that start across the room and finish right behind somebody.</summary>
        IEnumerator Approach(int who, Vector3 fallback, bool fast)
        {
            var from = Quaternion.Euler(0, (m.Mates.TryGetValue(who, out var q) ? q.Yaw : 0) + 180 + Random.Range(-35, 35), 0) * Vector3.forward; int n = fast ? 7 : 9;
            for (int i = 0; i < n; i++)
            {
                var goal = m.Mates.TryGetValue(who, out var t) ? t.Pos : fallback; float left = Mathf.Lerp(5.5f, .8f, i / (float)(n - 1)); Art.GhostStep(goal + from * left, .35f + i * .06f, 11, Random.Range(.88f, .96f));
                yield return new WaitForSeconds(fast ? .27f : Mathf.Lerp(.72f, .46f, i / (float)n));
            }
            yield return new WaitForSeconds(.7f); var end = m.Mates.TryGetValue(who, out var v) ? v.Pos : fallback; Art.Play("breath", end + from * .5f + Vector3.up * 1.6f, .7f, 4, .85f); if (who == m.MeId && Player.I && !Player.I.Dead) Haunting.I.Jolt(.55f);
        }
        /// <summary>Runs one of the ghost's door moves, then has the host say where the door ended up.</summary>
        IEnumerator Settled(int door, IEnumerator move)
        {
            var w = World.I; while (move.MoveNext()) yield return move.Current; if (World.I == w) m.SettleDoor(door);
        }
        /// <summary>A shut door eases open on its own.</summary>
        IEnumerator Creep(int door)
        {
            var w = World.I; if (door < 0 || w.Doors[door].Pivot == null) yield break; var d = w.Doors[door]; float from = d.Open, to = .55f + Mathf.Abs((Seed % 997 + door * 131) % 26) * .01f, last = from; int told = d.Told;   // the same on every console, or the doors drift apart Art.Play("creak", d.Pivot.position + Vector3.up, .6f, 12, .55f);
            for (float t = 0; t < 1; t += Time.deltaTime / 4.5f) { if (World.I != w || d.Told != told || Mathf.Abs(d.Open - last) > .001f) yield break; d.Open = last = Mathf.Lerp(from, to, t * t); yield return null; }
            if (World.I == w && d.Told == told && Mathf.Abs(d.Open - last) <= .001f) d.Open = to;
        }
        /// <summary>It beats on a shut door. The wood jumps in its frame.</summary>
        IEnumerator Bang(int door)
        {
            var w = World.I; if (door < 0 || w.Doors[door].Pivot == null) yield break; var d = w.Doors[door]; var at = d.Pivot.position + Vector3.up * 1.2f; int told = d.Told; int hits = Mathf.Max(1, Mathf.RoundToInt(Truth.Type.DoorTime / .55f));
            for (int i = 0; i < hits; i++)
            {
                if (World.I != w || d.Told != told || d.Open > .24f) yield break; Loud("knock", at, 1, 22, Random.Range(.55f, .65f)); Loud("thud", at, .7f, 20, .8f); if (Near(at, 3.5f)) { Player.I.Shake = Mathf.Max(Player.I.Shake, .35f); Pad.Rumble(.5f, .2f, .12f); }
                float shut = d.Open; d.Open = shut + .03f; yield return new WaitForSeconds(.09f); if (World.I != w || d.Told != told) yield break; if (d.Open > .24f) yield break; d.Open = shut; yield return new WaitForSeconds(.46f);
            }
        }
        /// <summary>It stands at your hiding place. If you're in there, the doors part just enough to see.</summary>
        IEnumerator Sniff(int spot)
        {
            var w = World.I; if (spot < 0 || spot >= w.Hides.Count) yield break; var h = w.Hides[spot]; checkT = 4.2f; Loud("breath", h.Out + Vector3.up * 1.5f, .9f, 5, .7f); Loud("creak", h.Inside + Vector3.up, .3f, 6, .7f);
            bool mine = Player.I && Player.I.Hiding == spot && !Player.I.Dead; if (mine) Haunting.I.Jolt(.4f); w.Hush = 0;
            bool tries = Dice(h.Inside, ++sniffs).NextDouble() < .45;   // sometimes it tries the doors, whether or not anyone is in there
            for (float t = 0; t < 2.4f && checkT > 0; t += Time.deltaTime)
            {
                if (World.I != w) yield break; h.Open = Mathf.Max(h.Open, Mathf.Min(.11f, t * .12f));
                if (tries && t > 1.3f) { tries = false; Loud("latch", h.Inside + Vector3.up, .8f, 6, .75f); h.Open = .2f; if (mine) Pad.Rumble(.35f, .1f, .15f); }
                yield return null;
            }
        }
        IEnumerator Tear(int spot)
        {
            var w = World.I; if (spot < 0 || spot >= w.Hides.Count) yield break; var h = w.Hides[spot]; checkT = 0; var at = h.Inside + Vector3.up * 1.2f; Art.Play("slam", at, 1, 24, 1.1f); Art.Play("crash", at, .5f, 18, .7f); if (Player.I && Player.I.Hiding == spot && !Player.I.Dead) { Haunting.I.Jolt(1); Pad.Rumble(1, .7f, .5f); }
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { if (World.I != w) yield break; h.Open = 1.15f; yield return null; }
        }

        // ---------- marks it leaves ----------
        void Mark(string material, Vector3 pos, Quaternion rot, Vector3 size, float life)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(World.I.transform, false); q.transform.position = pos; q.transform.rotation = rot; q.transform.localScale = size; var r = q.GetComponent<Renderer>(); r.sharedMaterial = Art.Mat(material); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Destroy(q, life);
            marks.Enqueue(q); while (marks.Count > 40) { var old = marks.Dequeue(); if (old) Destroy(old); }
        }
        void Wet(Vector3 at, float heading)
        {
            wetLeft = !wetLeft; var side = Quaternion.Euler(0, heading, 0) * Vector3.right * (wetLeft ? -.11f : .11f); Mark(wetLeft ? "dc_wet" : "dc_wet2", at + side + Vector3.up * .014f, Quaternion.Euler(90, heading, 0), new Vector3(.15f, .3f, 1), 75); Art.Play("tap", at, .18f, 6, 1.4f);
        }
        /// <summary>Claw marks on the nearest wall, high for the tall one, scorched and low for the burned.</summary>
        void Claw(Vector3 at, bool high)
        {
            var from = at + Vector3.up * (high ? 2.25f : 1.15f); bool found = false; RaycastHit best = default; float near = 3.2f;
            for (int i = 0; i < 8; i++) { var dir = Quaternion.Euler(0, i * 45, 0) * Vector3.forward; if (!Physics.Raycast(from, dir, out var h, near, 1 << World.SolidLayer) || Mathf.Abs(h.normal.y) > .3f) continue; float d = Vector3.Distance(from, h.point); if (d < near) { near = d; best = h; found = true; } }
            Art.Play("scribble", at + Vector3.up * 1.5f, .9f, 14, .5f); if (!found) return; var n = best.normal; Mark(high ? "dc_scratch" : "dc_scorch", best.point + n * .006f, Quaternion.Euler(0, Mathf.Atan2(-n.x, -n.z) * Mathf.Rad2Deg, high ? Random.Range(-12, 12) : 0), high ? new Vector3(.5f, .5f, 1) : new Vector3(.7f, .9f, 1), 600);
        }

        /// <summary>A sound some kinds carry with them through a hunt. It stops when they stop to listen.</summary>
        void Voice()
        {
            if (Kind == "Burned") { tell = Mouth("tell", "amb_embers", 0, 11); tellVol = 1; }
            else if (Kind == "Mourner") { tell = Mouth("tell", "cry", 0, 9); tellVol = .35f; }
        }

        // ---------- every frame ----------
        void Update()
        {
            float dt = Time.deltaTime; showFor -= dt; surge -= dt; killT -= dt; listenT -= dt; checkT -= dt; bool hunt = mood == Mood.Hunting; if (!m.Running) return; Unease(dt, hunt);
            transform.position = Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-dt * 13)); if (Vector3.Distance(transform.position, target) > 4) transform.position = target;
            bool shown = showFor > 0, moves = shown && (apparition == "cross" || apparition == "rush" || apparition == "crawl");
            var cam = Player.I ? Player.I.Head : Vector3.zero; if (shown && !moves) { var d = cam - transform.position; yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 9));
            Gait(dt, hunt, shown, moves);
            float far = Vector3.Distance(cam, transform.position); Head(dt, cam, far, hunt);
            blink -= dt; if (blink <= 0) blink = Random.Range(.3f, .75f);
            bool vis = killT > 0 || shown && (showFor > .35f || Mathf.Repeat(Time.time * 14, 1) > .5f) || hunt && (far < 1.6f || checkT > 0 || listenT > 0 || blink > .16f);
            pup.Skin.enabled = vis; rim.enabled = vis; if (Player.I && Player.I.Dead) pup.Skin.enabled = true; if (DeathScene.Playing) { pup.Skin.enabled = rim.enabled = false; }
            Pace(dt, hunt, far);
            Orbs(); Uv();
        }
        /// <summary>
        /// The legs go exactly as fast as it is really going over the floor, so its feet don't skate: walking, running or
        /// crawling, on the host and on everyone else's screen alike.
        /// </summary>
        void Gait(float dt, bool hunt, bool shown, bool moves)
        {
            var step = transform.position - was; was = transform.position; step.y = 0;
            if (dt > 0 && step.sqrMagnitude < 1) pace = Mathf.Lerp(pace, step.magnitude / dt, 1 - Mathf.Exp(-dt * 10)); else pace = 0;   // a blink isn't a step
            if (killT > 0) { pup.Speed = 1; return; }
            running = Gaits.Running(running, pace, 1.7f);
            if (!shown) pup.Play(hunt && pace > .12f ? style == "crawl" && moving > 1.2f ? "crawl" : running ? "run" : "walk" : hunt && checkT > 0 && listenT <= 0 ? "peer" : "stand", .25f);
            else if (moves && pup.Playing != "crawl" && pace > .12f) pup.Play(running ? "run" : "walk", .25f);
            float stride = pup.Stride(pup.Playing);
            pup.Speed = stride > 0 ? Mathf.Clamp(pace / stride, .25f, 2.8f) : 1;
        }
        /// <summary>The head turns to you, sweeps while it listens, and now and then jerks in a way a neck shouldn't.</summary>
        void Head(float dt, Vector3 cam, float far, bool hunt)
        {
            twitchT -= dt; if (twitchT <= 0) { twitchT = Random.Range(.7f, 3.2f); twitch = Random.Range(-45f, 45f); }
            Vector2 want = Vector2.zero;
            if (hunt && listenT > 0) want = new Vector2(Mathf.Sin(Time.time * 2.3f) * 62, Mathf.Sin(Time.time * 1.1f) * 8);
            else if (hunt && checkT > 0) want = new Vector2(Mathf.Sin(Time.time * .8f) * 14, pup.Playing == "peer" ? 4 : 22);
            else if (killT <= 0 && pup.Playing != "crawl" && far < 9 && (showFor > 0 || hunt)) { var d = transform.InverseTransformDirection(cam - transform.position); want = new Vector2(Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -70, 70), 0); }
            look = new Vector2(Mathf.MoveTowards(look.x, want.x, dt * 240), Mathf.MoveTowards(look.y, want.y, dt * 90));
            pup.Look = killT > 0 ? Vector2.zero : look + new Vector2(twitchT < .12f && pup.Playing != "crawl" ? twitch : 0, 0);
        }
        /// <summary>You know what is coming by how it walks.</summary>
        void Pace(float dt, bool hunt, float far)
        {
            if (!hunt) { if (breath.isPlaying) breath.Stop(); if (tell && tell.isPlaying) tell.Stop(); return; }
            // While it listens, or creeps back, it holds its breath. The silence is the warning.
            bool silent = listenT > 0 || prowl;
            if (silent) { if (breath.isPlaying) breath.Stop(); } else if (!breath.isPlaying) breath.Play(); breath.volume = .9f * Prefs.S.Effects;
            if (tell) { if (silent) { if (tell.isPlaying) tell.Stop(); } else if (!tell.isPlaying) tell.Play(); tell.volume = tellVol * Prefs.S.Effects; }
            if (prowl) return;
            float stride = Kind == "Hollow Child" ? .5f : Kind == "Crooked Man" ? 1.15f : .82f, pitch = Kind == "Hollow Child" ? 1.4f : Kind == "Crooked Man" ? .72f : Kind == "Coal Man" ? .84f : 1;
            gait += moving * dt; if (gait > stride)
            {
                gait = 0; Art.GhostStep(transform.position, 1, 17, pitch * Random.Range(.92f, 1.05f));
                if (Kind == "Crooked Man" && Random.value < .4f) Art.Play("creak", transform.position + Vector3.up * 2.2f, .7f, 12, 1.7f);
                if (Kind == "Drowned") Art.Play("tap", transform.position, .5f, 10, .8f);
                if (Kind == "Coal Man" && ++stride3 % 3 == 0) Loud("amb_chain" + Random.Range(0, 2), transform.position + Vector3.up, .9f, 16, .9f);
            }
            World.I.Flicker(transform.position, 7, .3f);
            if (Player.I && !Player.I.Dead) { Player.I.Shake = Mathf.Max(Player.I.Shake, Mathf.Clamp01(1 - far / 5) * .5f); if (far < 5) Pad.Rumble(.5f * (1 - far / 5), .2f, .1f); }
        }
    }
}
