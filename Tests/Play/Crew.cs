// What players do: host, join, ready up, drive out, pick things up and use them; and whether every console agrees afterwards.
using System; using System.Collections.Generic; using System.Linq; using System.Net; using System.Text;
using Phasmo; using Phasmo.Core; using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Harness
{
    public static partial class Rig
    {
        public static List<Box> Crew = new List<Box>();
        public static Box Host => Crew[0];

        public static Box MakeHost(string name, bool mic = false)
        {
            var b = Boot(name, mic: mic); b.Link = Net.Open("10.0.0." + (b.Number + 1), 47777);
            Call(App, "OpenLobby", NetLink.Host(name, b.Link, () => Net.Now)); Crew.Add(b); Run(.3f); return b;
        }
        public static Box Join(string name, bool mic = false, bool byMenu = false, bool welcomed = true)
        {
            var b = Boot(name, mic: mic, welcomed: welcomed);
            if (!welcomed) { Check(Page(b) == "Welcome", "a new player should see the welcome page"); Up(b); Run(.3f); A(b); Check(Page(b) == "Title", "Continue on the welcome page should lead to the title, page=" + Page(b)); }
            Call(App, "Browse"); b.Link = Net.Open("10.0.0." + (b.Number + 1), 5000 + b.Number);
            Get<NetLink>(App, "net")?.Dispose(); Set(App, "net", NetLink.Client(name, b.Link, () => Net.Now));
            Switch(b);
            if (byMenu)
            {
                Until(() => Get<NetLink>(App, "net").Games.Count > 0, 5, "the host's game to be found", b); Run(.4f); Switch(b); Up(b); A(b);
            }
            else Call(App, "Connect", new IPEndPoint(Boxes[Crew[0].Number].Link.At.Address, 47777));
            if (!Until(() => Get<object>(App, "page").ToString() == "Lobby", 8, name + " to reach the lobby", b)) { var n = Get<NetLink>(App, "net"); Fail("page=" + Page(b) + " net=" + (n != null) + " games=" + n?.Games.Count + " connected=" + n?.Connected + " toast=" + Get<string>(App, "toast") + " card=" + (Get<object>(App, "card") != null) + " confirm=" + (Get<object>(App,"confirm")!=null) + " keys=" + (Get<object>(App,"keys")!=null) + " pick=" + Get<int>(App,"pick")); }
            Run(.5f); Crew.Add(b); return b;
        }
        /// <summary>Leave by the menus, as a player would from wherever they are.</summary>
        public static void Quit(Box b) { Switch(b); Call(App, "ToMenu"); Run(1f); Crew.Remove(b); }

        public static void Ready(bool on = true) { foreach (var b in Crew.Skip(1)) { Switch(b); Set(App, "ready", on); } Run(.7f); }

        /// <summary>The host starts and everybody goes in. With a seed, the night is chosen; without, the job board's.</summary>
        public static void Drive(int difficulty, int seed = 0, bool watch = false, int map = 0)
        {
            Ready(); Switch(Host); Set(App, "diff", difficulty);
            if (seed == 0) { M.Posting = 0; Run(.2f); Switch(Host); Call(App, "TryStart"); }      // the softest sheet on the board is always the farm
            else { M.Starting(); Run(.6f); Switch(Host); M.NextSeed = seed; M.NextMap = map; M.Begin(difficulty); }
            Until(() => Crew.All(x => { Switch(x); return M != null && M.Running && Page(x) == "Play"; }), 12, "everyone to load into the job", Host);
            Run(1.3f);
            foreach (var b in Crew) { Switch(b); if (Get<object>(App, "card") != null) A(b); }
            Run(.3f);
            foreach (var b in Crew) { Switch(b); Check(Get<object>(App, "card") == null, b.Name + " is stuck on the loading card"); }
            if (!watch) foreach (var b in Crew) SkipScene(b);
            Switch(Host);
        }
        /// <summary>Holds A until whatever scene is up on this console has gone, as a player in a hurry would.</summary>
        public static void SkipScene(Box b)
        {
            Switch(b); if (!Cutscene.Showing) return;
            Run(.2f); Hold(b, p => p.buttonSouth, .7f); Check(!Cutscene.Showing, b.Name + " couldn't skip a cutscene");
        }

        // ---------- does everyone see the same job ----------
        static string F(float v) => Math.Round(v, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        public static List<string> Snapshot(Box b)
        {
            Switch(b); var m = M; var w = World.I; var s = new List<string>();
            if (m == null || !m.Running) { s.Add("not running"); return s; }
            foreach (var i in m.Items) s.Add("item " + i.Id + " " + i.Kind + " holder=" + i.Holder + " on=" + i.On + " spent=" + i.Spent + (i.Holder < 0 ? " at " + F(i.Pos.x) + "," + F(i.Pos.y) + "," + F(i.Pos.z) : ""));
            for (int k = 0; k < w.Doors.Count; k++) if (!w.Doors[k].Def.arch) s.Add("door " + w.Doors[k].Def.name + " open=" + F(w.Doors[k].Open));
            foreach (var l in w.Lights) s.Add("light " + l.Def.room + " " + l.On);
            s.Add("power " + w.Power); if (m.HasDemon) s.Add("rite " + m.Calling + " door " + (int)m.BoardOpen); s.Add("over " + m.Over); s.Add("hunting " + m.Hunting); s.Add("sky " + m.Sky);
            foreach (var mate in m.Mates.Values.OrderBy(x => x.Id)) s.Add("mate " + mate.Id + " " + mate.Name + " alive=" + mate.Alive);
            if (m.Goals != null) s.Add("goals " + m.Goals.Pack());
            s.Add("photos " + m.Album.Shots.Count + " $" + m.Album.Total);
            foreach (CurseEffect e in Enum.GetValues(typeof(CurseEffect))) if (m.Cursing(e)) s.Add("curse " + e);
            foreach (var p in m.Prints.Where(x => x.Value > UnityEngine.Time.time).Select(x => x.Key).OrderBy(x => x)) s.Add("print " + p);   // a worn-off print isn't sent to a late joiner
            return s;
        }
        public static void Agree(string when)
        {
            Run(1f); var host = Snapshot(Host);
            foreach (var b in Crew.Skip(1))
            {
                var mine = Snapshot(b); var only = host.Except(mine).Take(4).ToList(); var extra = mine.Except(host).Take(4).ToList();
                if (only.Count + extra.Count > 0) Fail("desync " + when + " on " + b.Name + ": host has [" + string.Join("; ", only) + "] client has [" + string.Join("; ", extra) + "]");
            }
            Switch(Host);
        }

        // ---------- hands ----------
        public static int IdOf(Box b) { Switch(b); return M != null ? M.MeId : -1; }
        public static Item ItemOn(Box b, int id) { Switch(b); return M.Items[id]; }
        public static Item Find(Gear kind, Func<Item, bool> with = null) { Switch(Host); return M.Items.FirstOrDefault(i => i.Kind == kind && (with == null || with(i))); }

        /// <summary>Walks up to an item, looks at it and presses A, as a player would.</summary>
        public static bool Take(Box b, int id)
        {
            var me = IdOf(b);
            foreach (var from in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Switch(b); var i = M.Items[id]; var at = i.View.transform.position; Teleport(b, new Vector3(at.x, 0, at.z) + from * .3f); Run(.6f); Switch(b); LookAt(b, i.View.transform.position);
                var p = P; Call(p, "Hands", M, M.Me); if (p.AimItem != M.Items[id]) continue;
                A(b); Run(.3f); Switch(Host); if (M.Items[id].Holder == me) return true;
            }
            return false;
        }
        /// <summary>Cycles pockets until the item is the one in hand.</summary>
        public static bool Equip(Box b, int id)
        {
            for (int k = 0; k < 4; k++) { Switch(b); if (P.Held == id) return true; RB(b); }
            Switch(b); return P.Held == id;
        }
        /// <summary>Press the trigger while looking at a spot on the floor just ahead.</summary>
        public static void UseAt(Box b, Vector3 floorSpot)
        {
            Teleport(b, new Vector3(floorSpot.x, 0, floorSpot.z - 1f)); LookAt(b, floorSpot); RT(b); Run(.4f);
        }
        public static void DropAt(Box b, Vector3 floorSpot)
        {
            Teleport(b, new Vector3(floorSpot.x, 0, floorSpot.z - 1f)); LookAt(b, floorSpot); Y(b); Run(.4f);
        }
        public static Vector3 RoomSpot(int room, float dx = 0, float dz = 0) { var r = World.I.House.rooms[room]; return new Vector3(r.CX + dx, 0, r.CZ + dz); }

        /// <summary>Aims at a collider in the world and presses A.</summary>
        public static bool Press(Box b, Func<Usable, bool> which, float back = .9f)
        {
            Switch(b); var u = UnityEngine.Object.FindObjectsByType<Usable>().Concat(UnityEngine.Object.FindObjectsByType<Gadget>()).FirstOrDefault(which); if (u == null) return false;
            var box = u.GetComponent<BoxCollider>(); var centre = u.transform.TransformPoint(box.center);
            foreach (var from in new[] { u.transform.forward, -u.transform.forward, u.transform.right, -u.transform.right })
            {
                var f = new Vector3(from.x, 0, from.z); if (f.magnitude < .1f) continue;
                Approach(b, centre, f, back); Run(.6f); Switch(b); LookAt(b, centre); var p = P; Call(p, "Hands", M, M.Me); if (p.Aim != u) continue;
                A(b); Run(.3f); Switch(b); return true;
            }
            return false;
        }

        // ---------- the ghost ----------
        public static GhostBrain Brain { get { Switch(Host); return M.Brain; } }
        public static void StartHunt(float warning = 1f) { Switch(Host); Call(M.Brain, "Warn", warning, Get<Senses>(M, "senses")); Run(warning + .3f); Switch(Host); }
        public static void PutGhost(Vector3 at) { Switch(Host); M.Brain.Pos = M.Brain.Nav.Nearest(new P(at.x, at.z)); }
        public static void EndHunt() { Switch(Host); if (M.Brain.Mood == Mood.Hunting || M.Brain.Mood == Mood.Warning) { Set(M.Brain, "modeTime", .05f); Run(M.Brain.Mood == Mood.Warning ? 6f : .3f); Switch(Host); if (M.Brain.Mood == Mood.Hunting) { Set(M.Brain, "modeTime", .05f); Run(.3f); } } Switch(Host); }
    }
}
