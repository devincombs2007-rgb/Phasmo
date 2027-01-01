using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// The dead keep playing, to an extent: rock something small, breathe on a friend, blink a light. None of it touches
    /// anything the ghost leaves as evidence (no EMF, cold, radio, writing, prints or orbs), each has its own sound, and
    /// the host keeps it rare (see Veil). The dead ask with Msg.Stir; the host tells everyone what happened.
    /// </summary>
    public partial class Match
    {
        public const float StirReach = 2.5f, BreathReach = 3, BlinkSeconds = .45f;
        Veil veil; readonly Dictionary<int, (int left, float at)> stirTold = new Dictionary<int, (int, float)>(); readonly Dictionary<int, float> blinks = new Dictionary<int, float>(); float stirAt;
        /// <summary>How many stirs this player has left, while dead.</summary>
        public int StirsLeft { get; private set; }
        /// <summary>Seconds until this player may stir again.</summary>
        public float StirWait => Mathf.Max(0, stirAt - Clock);
        /// <summary>Their torch has just dipped.</summary>
        public bool Blinking(int id) => blinks.TryGetValue(id, out var until) && Time.time < until;
        /// <summary>The host's rules, for the checks. Null on a joiner.</summary>
        public Veil Dead => veil;

        void VeilBegin(int seed) { veil = Hosting ? new Veil(seed) : null; stirTold.Clear(); blinks.Clear(); StirsLeft = 0; stirAt = 0; }

        /// <summary>A dead player pressed one of their buttons.</summary>
        public void AskStir(DeadStir what, float yaw) => Do(new Fx { K = Msg.Stir, A = (int)what, W = yaw });

        /// <summary>Host: to one player only.</summary>
        void Whisper(int to, Fx f) { if (to == MeId) Apply(f); else if (Net != null && inJob.Contains(to)) Net.Send(Pack(f), true, to); }

        /// <summary>No stirring while it hunts or warns, or while the other thing is up: nothing of theirs may cover a danger.</summary>
        bool Loud => Brain.Mood == Mood.Hunting || Brain.Mood == Mood.Warning || Rising;

        static float Flat2(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
        bool Level(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) < 1.6f;

        /// <summary>Small loose things only. Never the book, and never salt: those can hold evidence.</summary>
        bool Rockable(Item i) => i.Holder < 0 && !i.On && !i.Spent && i.Kind != Gear.Book && i.Kind != Gear.Salt && World.I.Here(i.Pos) != null;

        /// <summary>What a dead player would touch from where they are: an item, a friend, a lamp, or a friend's torch (negative, -1 - id). Null if there is nothing.</summary>
        int? TargetFor(DeadStir what, Mate m, float yaw)
        {
            var w = World.I; var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            switch (what)
            {
                case DeadStir.Move:
                    var it = Items.Where(i => Rockable(i) && Level(i.Pos, m.Pos + Vector3.up * .6f) && Flat2(i.Pos, m.Pos) < StirReach)
                        .OrderBy(i => Flat2(i.Pos, m.Pos) + (Vector3.Angle(ahead, new Vector3(i.Pos.x - m.Pos.x, 0, i.Pos.z - m.Pos.z)) < 50 ? 0 : 3)).FirstOrDefault();
                    return it == null ? (int?)null : it.Id;
                case DeadStir.Breath:
                    var near = Mates.Values.Where(q => q.Alive && Level(q.Pos, m.Pos) && Flat2(q.Pos, m.Pos) < BreathReach).OrderBy(q => Flat2(q.Pos, m.Pos)).FirstOrDefault();
                    return near?.Id;
                default:
                    var room = w.Here(m.Pos); int lamp = room == null || !w.Power ? -1 : w.Lights.FindIndex(l => l.Room == room && l.On);
                    if (lamp >= 0) return lamp;
                    var torch = Mates.Values.Where(q => q.Alive && q.Torch && !q.Hidden && Level(q.Pos, m.Pos) && Flat2(q.Pos, m.Pos) < BreathReach + 1).OrderBy(q => Flat2(q.Pos, m.Pos)).FirstOrDefault();
                    return torch == null ? (int?)null : -1 - torch.Id;
            }
        }

        /// <summary>Host: a dead player asked.</summary>
        void StirAsk(Fx f, Mate m, int from)
        {
            if (veil == null || !Running || Over || m.Alive || f.A < 0 || f.A > (int)DeadStir.Blink) return;
            var what = (DeadStir)f.A; var target = TargetFor(what, m, f.W);
            string no = null;
            if (target == null) no = what == DeadStir.Move ? "Nothing small enough in reach." : what == DeadStir.Breath ? "Nobody close enough." : "No light to touch.";
            else switch (veil.Ask(from, m.Name, what, target.Value, Clock, Loud))
            {
                case Still.Loud: no = "Not now. It's too strong."; break;
                case Still.Spent: no = "Nothing left. Wait."; break;
                case Still.Resting: no = "Not yet."; break;
                case Still.Crowded: no = "Someone else is reaching through. Wait."; break;
            }
            if (no != null) Whisper(from, new Fx { K = Msg.Toast, A = from, S = no });
        }

        /// <summary>Host, every frame.</summary>
        void VeilTick()
        {
            if (veil == null) return;
            foreach (var s in veil.Due(Clock, Loud)) if (!Stirs(s)) veil.Back(s);
            foreach (var m in Mates.Values)
            {
                if (m.Alive) continue; veil.Died(m.Name, Clock);
                if (m.Id != MeId && !inJob.Contains(m.Id)) continue;
                var (left, wait) = veil.State(m.Name, Clock); float at = wait > 0 ? Clock + wait : 0;
                if (stirTold.TryGetValue(m.Id, out var was) && was.left == left && (at == 0 || Mathf.Abs(was.at - at) < .5f)) continue;
                stirTold[m.Id] = (left, at); Whisper(m.Id, new Fx { K = Msg.Stir, A = -1, B = left, W = wait });
            }
        }

        /// <summary>Host: it is time. False when what it was going to touch has gone.</summary>
        bool Stirs(Stirring s)
        {
            var w = World.I; if (!Mates.TryGetValue(s.Player, out var dead) || dead.Alive) return false;
            Vector3 at;
            switch (s.What)
            {
                case DeadStir.Move: if (s.Target < 0 || s.Target >= Items.Count || !Rockable(Items[s.Target])) return false; at = Items[s.Target].Pos; break;
                case DeadStir.Breath: if (!Mates.TryGetValue(s.Target, out var q) || !q.Alive) return false; at = q.Pos; break;
                default:
                    if (s.Target >= 0) { if (s.Target >= w.Lights.Count || !w.Lights[s.Target].On || !w.Power) return false; at = w.Lights[s.Target].Switch.position; }
                    else { if (!Mates.TryGetValue(-1 - s.Target, out var t) || !t.Alive) return false; at = t.Pos + Vector3.up * 1.3f; }
                    break;
            }
            Emit(new Fx { K = Msg.Stir, A = (int)s.What, B = s.Target, X = at.x, Y = at.y, Z = at.z });
            return true;
        }

        /// <summary>Everyone shows it. A = -1 is a dead player's own count.</summary>
        void StirApply(Fx f)
        {
            if (f.A < 0) { StirsLeft = f.B; stirAt = Clock + f.W; return; }
            var at = new Vector3(f.X, f.Y, f.Z); var w = World.I;
            switch ((DeadStir)f.A)
            {
                case DeadStir.Move: if (f.B >= 0 && f.B < Items.Count && Items[f.B].View) Rocking.Start(Items[f.B]); Art.Play("veil_stir", at, .8f, 7); break;
                case DeadStir.Breath:
                    Art.Play("veil_sigh", at + Vector3.up * 1.55f, .9f, 5);
                    if (f.B == MeId && Me != null && Me.Alive && Player.I) { Player.I.Shake = Mathf.Max(Player.I.Shake, .12f); Pad.Rumble(0, .12f, .25f); }
                    break;
                case DeadStir.Blink:
                    if (f.B >= 0) { if (f.B < w.Lights.Count) w.Lights[f.B].Blink = BlinkSeconds; } else blinks[-1 - f.B] = Time.time + BlinkSeconds;
                    Art.Play("veil_stir", at, .45f, 9, 1.5f); break;
            }
        }
    }

    /// <summary>Something on the floor rocks twice and settles where it was. Only how it looks: nothing is moved.</summary>
    public class Rocking : MonoBehaviour
    {
        const float Lasts = 1.2f;
        Item it; Vector3 home, last; Quaternion turned; float t;
        public static void Start(Item item) { var g = item.View.gameObject; if (g.GetComponent<Rocking>()) return; var r = g.AddComponent<Rocking>(); r.it = item; r.home = r.last = g.transform.position; r.turned = g.transform.rotation; }
        void Update()
        {
            // Picked up or moved while it rocked: leave it wherever the game has put it.
            if (it.Holder >= 0 || (transform.position - last).sqrMagnitude > .0004f) { Destroy(this); return; }
            t += Time.deltaTime; if (t >= Lasts) { transform.position = home; transform.rotation = turned; Destroy(this); return; }
            float s = Mathf.Sin(t / Lasts * Mathf.PI * 4) * (1 - t / Lasts);
            transform.rotation = turned * Quaternion.Euler(0, 0, s * 14); transform.position = last = home + Vector3.up * Mathf.Abs(s) * .02f;
        }
    }
}
