// Every map in the book: loaded on every console, played, joined late, driven home from, and swapped for another.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void OnMap(MapInfo map, string when)
        {
            var host = new List<string>();
            foreach (var b in Crew)
            {
                Switch(b); var w = World.I; Check(w != null && w.Map == map && M.MapId == map.Id, b.Name + " isn't on " + map.Name + " " + when + ": " + w?.Map?.Name);
                var worlds = UnityEngine.Object.FindObjectsByType<World>(); Check(worlds.Length == 1, b.Name + " has " + worlds.Length + " maps loaded " + when);
                var shape = w.Doors.Count + " doors " + w.Lights.Count + " lights " + w.Hides.Count + " hides " + w.House.rooms.Length + " rooms";
                if (b == Host) host.Add(shape); else Check(shape == host[0], b.Name + " built a different place " + when + ": " + shape + " not " + host[0]);
            }
            Switch(Host);
        }

        static void EveryMap()
        {
            Full(mic: true);
            // every map in turn, then the first again, so a swap back is covered too
            var order = MapBook.All.Concat(new[] { MapBook.All[0] }).ToList();
            for (int n = 0; n < order.Count; n++)
            {
                var map = order[n]; Stage = "map " + n + " " + map.Name;
                if (n > 0) { Run(2f); }
                Drive(1, 61 + n, watch: n == 1, map: map.Id);
                if (n == 1) { Run(4f); foreach (var b in Crew) SkipScene(b); }       // let the arrival play a while on the new place
                OnMap(map, "on arrival"); Agree("on arrival");
                WorkTheRooms();
                if (n == 1) { Wheelchair(); LateOn(map); }
                HuntThere(map);
                if (n == 1) DieThere(); else DriveOff();
                if (!Until(() => Crew.All(x => Page(x) == "Results"), 30, "results")) return;
                Run(1.5f); foreach (var b in Crew) { Switch(b); if (Get<object>(App, "card") != null) A(b); }
                Menu(Host, "Back to the hideout"); if (!Until(() => Crew.All(x => Page(x) == "Lobby"), 15, "the hideout")) return;
                foreach (var b in Crew) { Switch(b); Check(Hideout.I != null && !M.Running && !M.Over && !P.Dead && !P.Locked, b.Name + " didn't get home clean"); }
            }
        }

        static void WorkTheRooms()
        {
            int who = 0; Box Next() => Crew[who++ % Crew.Count];
            Switch(Host); var w = World.I; var doors = w.Doors.Select((d, i) => (d, i)).Where(x => !x.d.Def.arch && x.d.Pivot != null).Select(x => x.i).ToList(); int lights = w.Lights.Count, hides = w.Hides.Count;
            foreach (var i in doors)
            {
                var b = Next(); Switch(Host); var was = World.I.Doors[i].Open; var name = World.I.Doors[i].Def.name;
                bool ok = Press(b, u => u.Kind == Use.Door && u.Index == i); Check(ok, b.Name + " couldn't work the " + name); if (!ok) continue;
                Switch(Host); Check(Math.Abs(World.I.Doors[i].Open - was) > .2f, "the " + name + " didn't move");
            }
            Agree("after the doors");
            for (int i = 0; i < lights; i++)
            {
                var b = Next(); Switch(Host); var was = World.I.Lights[i].On; var room = World.I.Lights[i].Def.room;
                bool ok = Press(b, u => u.Kind == Use.Light && u.Index == i, .7f); Check(ok, b.Name + " couldn't reach the switch in the " + room); if (!ok) continue;
                Switch(Host); Check(World.I.Lights[i].On != was, "the " + room + " light didn't change");
            }
            Agree("after the lights");
            for (int k = 0; k < 2; k++) { var b = Next(); Switch(Host); var was = World.I.Power; Check(Press(b, u => u.Kind == Use.Fuse), b.Name + " couldn't use the fuse box"); Switch(Host); Check(World.I.Power != was, "the fuse box did nothing"); Agree("fuse " + k); }
            for (int i = 0; i < 4; i++)
            {
                var b = Next(); bool ok = Press(b, u => u.Kind == Use.Note && u.Index == i, .6f); Check(ok, b.Name + " couldn't read note " + i); if (!ok) continue;
                Check(Get<object>(App, "note") != null, "note " + i + " didn't open"); Run(.3f); A(b); Run(.3f); Check(!Flag(b, "note"), "stuck reading note " + i);
            }
            for (int i = 0; i < hides; i++)
            {
                var b = Next(); Run(.6f); bool ok = Press(b, u => u.Kind == Use.Hide && u.Index == i, .8f); Check(ok, b.Name + " couldn't get into hiding place " + i); if (!ok) continue;
                Switch(b); Check(P.Hiding == i, b.Name + " isn't hiding in " + i); Run(1f); Check(Seen(Host, b)?.Hidden == true, "the host doesn't know " + b.Name + " is hidden");
                A(b); Run(.6f); Switch(b); Check(P.Hiding < 0, b.Name + " is stuck in hiding place " + i);
            }
            Agree("after hiding");
            // the keepsakes are where this map puts them, and a hand can get to each
            Switch(Host); var keeps = M.Items.Where(i => GearBook.IsKeepsake(i.Kind)).Select(i => (i.Id, i.Kind)).ToList();
            Check(keeps.Count == JobSetup.KeepsakesPerJob, "keepsakes on the map: " + keeps.Count);
            foreach (var (id, kind) in keeps)
            {
                var b = Next(); Switch(Host); var at = M.Items[id].View.transform.position; Check(World.I.House.RoomAt(at.x, at.z) != null, "the " + kind + " is outside the rooms");
                if (!Take(b, id)) { Fail(b.Name + " couldn't pick up the " + kind + " at " + at); continue; }
                Equip(b, id); Y(b); Run(.4f);
            }
            Agree("after the keepsakes");
        }

        /// <summary>Stand at one end of the corridor with your back to it, and it comes.</summary>
        static void Wheelchair()
        {
            var ben = Crew[1]; Switch(ben); var chair = UnityEngine.Object.FindObjectsByType<Creeper>().FirstOrDefault(); if (chair == null) { Fail("no wheelchair on " + ben.Name + "'s console"); return; }
            var was = chair.transform.position; Teleport(ben, new Vector3(2, 0, 7.5f)); LookAt(ben, new Vector3(0, 1.5f, 7.5f));
            float moved = 0; for (int t = 0; t < 100 && moved < .5f; t++) { var id = IdOf(ben); Switch(Host); Get<Senses>(M, "senses").Souls.Find(x => x.Id == id).Sanity = 60; Run(1f); Switch(ben); moved = (chair.transform.position - was).magnitude; }
            Check(moved > .5f, "the wheelchair never moved while nobody looked");
            Check((chair.transform.position - P.transform.position).magnitude > 2, "the wheelchair arrived on top of somebody");
        }

        static void LateOn(MapInfo map)
        {
            var dee = Crew[3]; Start(dee); Menu(dee, "Leave the job"); A(dee); Run(2f); if (Page(dee) != "Title") { Menu(dee, "Leave the job"); Left(dee); A(dee); Run(2f); }
            Check(Page(dee) == "Title", "Dee couldn't leave: " + Page(dee)); Crew.Remove(dee); Run(1f);
            Rejoin(dee); Run(1f); OnMap(map, "after joining late"); Agree("after Dee came back");
            Switch(dee); Check(P.transform.position.z < 0, "a late arrival should start outside");
        }

        static void HuntThere(MapInfo map)
        {
            Stage = "hunt on " + map.Name;
            var ben = Crew[1]; Run(.6f); Check(Press(ben, u => u.Kind == Use.Hide && u.Index == 0, .8f), "Ben couldn't hide");
            Switch(Host); var rooms = World.I.House.rooms.Length;
            for (int r = 0; r < rooms; r += 3) Teleport(Crew[(r / 3) % Crew.Count == 1 ? 0 : (r / 3) % Crew.Count], RoomSpot(r));
            var living = Crew.Count(x => Living(Host, x)); StartHunt(1f); Switch(Host);
            bool began = M.Brain.Mood == Mood.Hunting; var at = M.Brain.Pos; float went = 0;
            for (int t = 0; t < 12; t++) { Run(.4f); Switch(Host); went = Math.Max(went, Phasmo.Core.P.Dist(at, M.Brain.Pos)); Check(M.Brain.Nav.Walkable(M.Brain.Pos), "the ghost is inside a wall"); }
            var took = living - Crew.Count(x => Living(Host, x));
            Check(began || took > 0, "the hunt never started: " + M.Brain.Mood); Check(went > .5f || took > 0, "the ghost didn't move while hunting");
            EndHunt(); Run(3f); Switch(ben); if (!P.Dead && P.Hiding >= 0) { A(ben); Run(.6f); }
            Agree("after the hunt");
        }

        static void DriveOff()
        {
            Switch(Host); var van = World.I.VanSpot; foreach (var b in Crew) if (Living(Host, b)) { Switch(b); if (P.Hiding >= 0) { Run(.6f); A(b); Run(.6f); } Teleport(b, van); } Run(.6f);
            var leaver = Crew.FirstOrDefault(x => Living(Host, x));
            if (leaver == null) return;         // the hunt took everyone; the results come by themselves
            Check(Press(leaver, u => u.Kind == Use.Leave), "couldn't reach the leave handle");
            Run(2f); foreach (var b in Crew) SkipScene(b);
        }

        static void DieThere()
        {
            // the ending scene walks this map's own hall
            foreach (var b in Crew.ToList()) if (Living(Host, b)) { Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Kill, At = M.Brain.Pos, Target = IdOf(b) }); Run(7f); }
        }

        /// <summary>The board decides where the van goes.</summary>
        static void Board()
        {
            MakeHost("Ana"); Join("Ben"); int went = 0;
            for (int pick = 0; pick < 3; pick++)
            {
                Run(2f); Switch(Host); M.Posting = pick; Run(.5f);
                var sheet = Hideout.I.Postings[pick]; var want = sheet.Map;
                foreach (var b in Crew) { Switch(b); Check(Hideout.I.Postings.Count == 3 && Hideout.I.Postings[pick].Map == want, b.Name + " reads a different map off sheet " + pick); }
                Ready(); Switch(Host); Set(App, "diff", 0); Call(App, "TryStart");
                if (!Until(() => Crew.All(x => { Switch(x); return M != null && M.Running && Page(x) == "Play"; }), 12, "everyone to load into the job")) return;
                Run(1.3f); foreach (var b in Crew) { Switch(b); if (Get<object>(App, "card") != null) A(b); SkipScene(b); }
                OnMap(MapBook.At(want), "from sheet " + pick); Agree("from sheet " + pick); if (want != MapBook.Farm) went++;
                Switch(Host); Call(M, "Finish"); if (!Until(() => Crew.All(x => Page(x) == "Results"), 15, "results")) return;
                Run(1.5f); foreach (var b in Crew) SkipScene(b); Menu(Host, "Back to the hideout"); if (!Until(() => Crew.All(x => Page(x) == "Lobby"), 15, "the hideout")) return;
            }
            Check(went > 0, "none of the three sheets went anywhere new");
        }
    }
}
