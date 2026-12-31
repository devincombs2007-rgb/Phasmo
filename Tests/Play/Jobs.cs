// Whole jobs: the house, a hunt, dying, getting home, and doing it again.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Harness
{
    public static partial class Rig
    {
        /// <summary>Picks a row of whatever menu is up, by its words.</summary>
        static bool Menu(Box b, string label)
        {
            SkipScene(b); Run(1.4f); Switch(b); Call(App, "Fill"); var rows = Get<System.Collections.IList>(App, "rows"); int k = 0;
            for (; k < rows.Count; k++) if ((string)Get<object>(rows[k], "Label") == label) break;
            if (k == rows.Count) { Fail(b.Name + " has no '" + label + "' on " + Page(b) + ": " + string.Join(", ", rows.Cast<object>().Select(r => (string)Get<object>(r, "Label")))); return false; }
            Set(App, "pick", k); Call(App, "LetGo"); Run(.4f); A(b); Run(.3f); Switch(b); return true;
        }
        static bool Flag(Box b, string field) { Switch(b); var o = Get<object>(App, field); return o is bool x ? x : o != null; }
        static Mate Seen(Box by, Box who) { var id = IdOf(who); Switch(by); return M != null && M.Mates.TryGetValue(id, out var m) ? m : null; }

        // ---------- the house itself ----------
        static void House()
        {
            Full(); Drive(1, 7);
            int who = 0; Box Next() => Crew[who++ % Crew.Count];
            Switch(Host); var doors = World.I.Doors.Select((d, i) => (d, i)).Where(x => !x.d.Def.arch && x.d.Pivot != null).Select(x => x.i).ToList(); int lights = World.I.Lights.Count, hides = World.I.Hides.Count;
            foreach (var i in doors)
            {
                var b = Next(); Switch(Host); var was = World.I.Doors[i].Open; var name = World.I.Doors[i].Def.name;
                bool ok = Press(b, u => u.Kind == Use.Door && u.Index == i); Check(ok, b.Name + " couldn't work the " + name); if (!ok) continue;
                Switch(Host); Check(Math.Abs(World.I.Doors[i].Open - was) > .2f, "the " + name + " didn't move");
                Press(Next(), u => u.Kind == Use.Door && u.Index == i);
            }
            Agree("after the doors");
            for (int i = 0; i < lights; i++)
            {
                var b = Next(); Switch(Host); var was = World.I.Lights[i].On;
                bool ok = Press(b, u => u.Kind == Use.Light && u.Index == i, .7f); Check(ok, b.Name + " couldn't reach light switch " + i); if (!ok) continue;
                Switch(Host); Check(World.I.Lights[i].On != was, "light " + i + " didn't change");
            }
            Agree("after the lights");
            for (int k = 0; k < 3; k++) { var b = Next(); Switch(Host); var was = World.I.Power; Check(Press(b, u => u.Kind == Use.Fuse), b.Name + " couldn't use the fuse box"); Switch(Host); Check(World.I.Power != was, "the fuse box did nothing"); Agree("fuse " + k); }
            for (int i = 0; i < 4; i++)
            {
                var b = Next(); bool ok = Press(b, u => u.Kind == Use.Note && u.Index == i, .6f); Check(ok, b.Name + " couldn't read note " + i); if (!ok) continue;
                Check(Get<object>(App, "note") != null, "note " + i + " didn't open"); Run(.3f); A(b); Run(.3f); Check(!Flag(b, "note"), "stuck reading note " + i);
            }
            for (int i = 0; i < hides; i++)
            {
                var b = Next(); Run(.6f); bool ok = Press(b, u => u.Kind == Use.Hide && u.Index == i, .8f); Check(ok, b.Name + " couldn't get into hiding place " + i); if (!ok) continue;
                Switch(b); Check(P.Hiding == i, b.Name + " isn't hiding in " + i); Run(1f); Check(Seen(Host, b)?.Hidden == true, "the host doesn't know " + b.Name + " is hidden");
                Start(b); Run(.3f); Bk(b); Run(.3f); A(b); Run(.6f); Switch(b); Check(P.Hiding < 0, b.Name + " is stuck in hiding place " + i);
            }
            Agree("after hiding");
            foreach (var b in Crew)
            {
                View(b); Run(.3f); Check(Flag(b, "journal"), b.Name + " couldn't open the journal");
                for (int t = 0; t < 4; t++) { for (int k = 0; k < 6; k++) { Down(b); Right(b); A(b); } Up(b); Left(b); A(b); X(b); Y(b); RB(b); }
                LB(b); Bk(b); Run(.3f); Check(!Flag(b, "journal"), b.Name + " is stuck in the journal");
                for (int k = 0; k < 9; k++) { X(b); Run(.2f); for (int d = 0; d < k; d++) Down(b); A(b); Run(1.5f); Check(!Flag(b, "ask"), "the question list won't close"); }
                Start(b); Run(.3f); Check(Flag(b, "paused"), "menu button didn't pause");
                if (Menu(b, "Settings")) { for (int k = 0; k < 6; k++) { Down(b); Right(b); RB(b); } for (int n = 0; n < 4; n++) { Switch(b); if (Get<object>(App, "panel").ToString() == "None" && Get<object>(App, "confirm") == null && !Get<bool>(App, "calibrating")) break; Bk(b); Run(.2f); } }
                if (Menu(b, "How to play")) { for (int k = 0; k < 8; k++) Right(b); Bk(b); Run(.2f); }
                if (Menu(b, "Leave the job")) { Check(Flag(b, "confirm"), "no confirmation before leaving"); Bk(b); Run(.2f); }
                Switch(b); if (Get<bool>(App, "paused")) { Bk(b); Run(.3f); }
                Check(!Flag(b, "paused") && Page(b) == "Play", b.Name + " is stuck paused");
            }
            Agree("after the menus");
            // walk, run, crouch and look about for a while
            var rng = new System.Random(3);
            for (int n = 0; n < 60; n++)
            {
                foreach (var b in Crew) { b.Sim.Pad.leftStick.Value = new Vector2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1); b.Sim.Pad.rightStick.Value = new Vector2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() - .5f); if (rng.Next(9) == 0) b.Sim.Pad.buttonEast.Tap(); if (rng.Next(9) == 0) b.Sim.Pad.leftStickButton.Tap(); if (rng.Next(9) == 0) b.Sim.Pad.leftShoulder.Tap(); }
                Run(.25f);
            }
            Still(); Agree("after wandering");
        }
        static void Still() { foreach (var b in Crew) { b.Sim.Pad.leftStick.Value = Vector2.zero; b.Sim.Pad.rightStick.Value = Vector2.zero; } Run(.3f); }

        // ---------- a hunt, and dying in it ----------
        static Vector3 Ghost3 { get { Switch(Host); return new Vector3(M.Brain.Pos.x, 0, M.Brain.Pos.z); } }
        static bool Living(Box by, Box who) => Seen(by, who)?.Alive == true;
        static void Catch(Box victim)
        {
            Switch(victim); if (P.Hiding >= 0) { Run(.6f); A(victim); Run(.6f); }   // nobody can be stood on while they're in a cupboard
            for (int n = 0; n < 8 && Living(Host, victim); n++)
            {
                Switch(Host); if (M.Brain.Mood != Mood.Hunting) StartHunt(.5f);
                Switch(Host); var g = Ghost3; Teleport(victim, g + new Vector3(.3f, 0, 0)); Run(1f);
            }
            Run(.5f); Check(!Living(Host, victim), "the ghost stood on " + victim.Name + " and nothing happened");
        }
        static void Hunt()
        {
            Full(mic: true); Drive(2, 23); var ana = Crew[0]; var ben = Crew[1]; var cat = Crew[2]; var dee = Crew[3];
            Check(Press(ben, u => u.Kind == Use.Hide && u.Index == 0, .8f), "Ben couldn't hide");
            var smoke = Find(Gear.Smoke); var lighter = Find(Gear.Lighter);
            if (Take(dee, lighter.Id) && Take(dee, smoke.Id)) Check(Equip(dee, smoke.Id), "no smoke in hand"); else Fail("Dee couldn't get smoke and a light");
            Teleport(cat, RoomSpot(1)); cat.Sim.Pad.buttonEast.Tap(); cat.Sim.Pad.leftShoulder.Tap(); Run(.5f);
            Teleport(ana, RoomSpot(2)); Run(.3f);
            StartHunt(3f); Run(.5f);
            foreach (var b in Crew) { Switch(b); Check(M.Mates.Count == 4, "roster during the hunt"); }
            Press(ana, u => u.Kind == Use.Leave); Switch(Host); Check(!M.Over, "drove off in the middle of a hunt");
            Press(ana, u => u.Kind == Use.Door && World.I.Doors[u.Index].Def.b == "Outside");
            Run(1f); Switch(Host); Check(M.Hunting, "the hunt never started: " + M.Brain.Mood); Agree("hunting");
            for (int n = 0; n < 6; n++) { View(ana); View(ana); X(cat); Bk(cat); RT(dee); Run(.4f); }
            foreach (var word in new[] { "0", "1" }) { Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Check, At = M.Brain.Pos, Word = word }); Run(3f); Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Rip, At = M.Brain.Pos, Word = word }); Run(3f); }
            Switch(ben); Check(P.Hiding != 0 || Seen(Host, ben).Hidden, "hidden flag lost");
            EndHunt(); Run(2f); Agree("after the hunt");
            // one dies
            var victim = ben; Catch(victim); EndHunt(); Run(6f);
            foreach (var b in Crew) Check(!Living(b, victim), b.Name + " doesn't know " + victim.Name + " is dead");
            Switch(victim); Check(P.Dead && P.Hiding < 0, "the dead player isn't dead on their own screen");
            Agree("one dead");
            // the dead try things
            View(victim); Run(.3f); Right(victim); A(victim); Bk(victim); Run(.3f); X(victim); A(victim); RT(victim); Y(victim); RB(victim); LB(victim);
            Press(victim, u => u.Kind == Use.Door); Press(victim, u => u.Kind == Use.Leave); Switch(Host); Check(!M.Over, "a dead player ended the job");
            Start(victim); Run(.3f); Check(Flag(victim, "paused"), "a ghost can't open the menu"); Bk(victim); Run(.3f);
            victim.Sim.Pad.leftStick.Value = new Vector2(.4f, 1); Run(4f); Still();
            foreach (var w in Crew.Where(x => x != victim)) { Check(Seen(w, victim) != null, "the dead vanished from the roster"); }
            // the host dies too, and spectates while the others carry on
            Catch(ana); EndHunt(); Run(6f); Agree("host dead");
            Switch(Host); Check(!M.Over, "the job ended with two alive");
            Press(cat, u => u.Kind == Use.Light); Agree("after the host died");
            Catch(cat); Catch(dee); Run(3f);
            Until(() => Crew.All(x => Page(x) == "Results"), 20, "results after everyone died");
            foreach (var b in Crew) { Switch(b); Check(M.Over && Get<bool>(App, "died"), b.Name + "'s results don't say they died"); }
            Home();
        }

        /// <summary>From the results: read the story, go back to the hideout, and drive out again.</summary>
        static void Home(int nextDifficulty = 0)
        {
            foreach (var b in Crew) { Run(1.5f); Switch(b); if (Get<object>(App, "card") != null) A(b); Switch(b); if (M.Story == null || M.Story.Count == 0 || !Menu(b, "Story of the night")) continue; for (int k = 0; k < 4; k++) Down(b); Up(b); Run(.4f); Bk(b); Run(.3f); Check(!Flag(b, "storyOpen"), "stuck in the story"); }
            Menu(Host, "Back to the hideout"); Run(3f);
            Until(() => Crew.All(x => Page(x) == "Lobby"), 10, "everyone back in the hideout");
            foreach (var b in Crew) { Switch(b); Check(Hideout.I != null, b.Name + " has no hideout after the job"); Check(M.Mates.Count == Crew.Count, b.Name + " sees " + M.Mates.Count + " of " + Crew.Count + " after the job"); Check(!M.Over && !M.Running, b.Name + " carried the last job home"); Check(IdOf(b) >= 0, b.Name + " lost their number"); }
            Run(2f); Drive(nextDifficulty); Agree("on the next job");
        }

        // ---------- driving home ----------
        static void Leaving()
        {
            Full(); Drive(1, 5);
            Switch(Host); var van = World.I.VanSpot;
            foreach (var b in Crew) { Teleport(b, van); } Teleport(Crew[2], van + new Vector3(0, 0, 12)); Run(.5f);
            foreach (var b in Crew) { View(b); Run(.2f); A(b); Down(b); Right(b); A(b); Bk(b); Run(.2f); }
            Check(Press(Crew[1], u => u.Kind == Use.Leave), "Ben couldn't reach the leave handle"); Switch(Host); Check(!M.Over, "left with Cat still in the house");
            Teleport(Crew[2], van); Run(.5f); Check(Press(Crew[1], u => u.Kind == Use.Leave), "Ben couldn't reach the leave handle again");
            Until(() => Crew.All(x => Page(x) == "Results"), 10, "results after driving off");
            foreach (var b in Crew) { Switch(b); Check(!Get<bool>(App, "died"), b.Name + " is told they died"); Check(M.Truth != null && M.Truth.Length > 0, "no answer"); }
            Home(3);
            // and once more, the host pulling the handle
            foreach (var b in Crew) { Teleport(b, World.I.VanSpot); } Run(.5f); Check(Press(Host, u => u.Kind == Use.Leave), "Ana couldn't reach the leave handle");
            Until(() => Crew.All(x => Page(x) == "Results"), 10, "results the second time");
            // one goes to the main menu from the results, the rest go again
            var gone = Crew[3]; Run(1.5f); if (Menu(gone, "Main menu")) { Run(.3f); if (Flag(gone, "confirm")) { Right(gone); A(gone); Switch(gone); if (Page(gone) == "Results") { Menu(gone, "Main menu"); Left(gone); A(gone); } } }
            Run(2f); Check(Page(gone) == "Title", "Dee is still at " + Page(gone)); Crew.Remove(gone);
            Home(2);
            Check(M.Mates.Count == 3, "the one who left is still listed");
        }

        // ---------- connections ----------
        static void Comings()
        {
            Full(); Drive(0, 9);
            var cat = Crew[2]; var dee = Crew[3];
            var emf = Find(Gear.Emf); Check(Take(dee, emf.Id), "Dee couldn't take the EMF"); Run(.3f); UseAt(dee, RoomSpot(1));
            Press(Crew[1], u => u.Kind == Use.Door); Press(Crew[1], u => u.Kind == Use.Light); Press(Crew[1], u => u.Kind == Use.Hide && u.Index == 1, .8f);
            // Dee quits from the pause menu, holding something
            Start(dee); Menu(dee, "Leave the job"); A(dee); Run(2f); if (Page(dee) != "Title") { Menu(dee, "Leave the job"); Left(dee); A(dee); Run(2f); }
            Check(Page(dee) == "Title", "Dee couldn't leave: " + Page(dee)); Crew.Remove(dee); Run(1f);
            Switch(Host); Check(M.Items[emf.Id].Holder == -1, "the EMF left with Dee"); Check(M.Mates.Count == 3, "Dee is still listed"); Agree("after Dee left");
            // and comes back
            Rejoin(dee); Agree("after Dee came back"); Switch(dee); Check(M.Mates.Count == 4, "Dee sees " + M.Mates.Count);
            // Cat's cable comes out
            cat.Link.Unplugged = true; Run(14f);
            Switch(Host); Check(M.Mates.Count == 3, "the host still waits for Cat"); Check(Page(cat) == "Title", "Cat doesn't know the connection died: " + Page(cat));
            Crew.Remove(cat); Run(2f); Agree("after Cat dropped");
            cat.Link.Unplugged = false; Rejoin(cat); Agree("after Cat came back");
            // a new face mid-job, someone dead already, during a hunt
            A(Crew[1]); Run(.5f); Switch(Crew[1]); Check(P.Hiding < 0, "Ben is stuck hiding"); Catch(Crew[1]); Switch(Host); if (M.Brain.Mood != Mood.Hunting) StartHunt(.5f);
            var id = IdOf(cat); Start(cat); Menu(cat, "Leave the job"); A(cat); Run(2f); if (Page(cat) != "Title") { Menu(cat, "Leave the job"); Left(cat); A(cat); Run(2f); } Crew.Remove(cat);
            Rejoin(cat); Run(1f); EndHunt(); Run(2f); Agree("joined mid-hunt");
            var ben = Crew[1]; Check(!Living(Host, ben), "Ben came back to life");
            Start(ben); Menu(ben, "Leave the job"); A(ben); Run(2f); if (Page(ben) != "Title") { Menu(ben, "Leave the job"); Left(ben); A(ben); Run(2f); } Crew.Remove(ben);
            Rejoin(ben); Run(2f); Agree("Ben rejoined"); Check(!Living(Host, ben), "rejoining brought Ben back to life"); Switch(ben); Check(P.Dead, "Ben's own console thinks they're alive");
            // the host drives everyone home while someone new joins at the results
            foreach (var b in Crew) Teleport(b, World.I.VanSpot); Run(.5f); Press(Host, u => u.Kind == Use.Leave);
            Until(() => Crew.All(x => Page(x) == "Results"), 10, "results");
            Quit(cat); var late = Join("Eve"); Run(2f); Check(Page(late) == "Lobby", "a latecomer should wait in the hideout: " + Page(late));
            Home(1);
        }
        static void Rejoin(Box b)
        {
            Switch(b); Run(1f); Call(App, "Browse"); b.Link = Net.Open("10.0.0." + (b.Number + 1), 5000 + b.Number + 20 * ++rejoins);
            Get<NetLink>(App, "net")?.Dispose(); Set(App, "net", NetLink.Client(b.Name, b.Link, () => Net.Now));
            Call(App, "Connect", new System.Net.IPEndPoint(Boxes[Crew[0].Number].Link.At.Address, 47777)); Crew.Add(b);
            Until(() => Page(b) == "Play", 15, b.Name + " to get back into the job", b); Run(1.5f); Switch(b); if (Get<object>(App, "card") != null) A(b); Run(.5f); SkipScene(b);
        }
        static int rejoins;

        static void HostGone()
        {
            Full(); Drive(1, 13);
            var emf = Find(Gear.Emf); Take(Crew[1], emf.Id);
            Start(Host); Menu(Host, "Leave the job"); A(Host); Run(.3f); if (Page(Host) != "Title") { Menu(Host, "Leave the job"); Left(Host); A(Host); }
            var others = Crew.Skip(1).ToList(); Crew.Clear(); Run(4f);
            Check(Page(Boxes[0]) == "Title", "host didn't get out");
            foreach (var b in others) { Check(Page(b) == "Title", b.Name + " is stranded at " + Page(b)); Switch(b); Run(2f); Switch(b); Check(Get<object>(App, "card") == null, b.Name + " is stuck heading back"); Check(World.I != null, "no house"); }
            // the same consoles start again, another of them hosting
            Crew.Add(others[0]); Switch(others[0]); var link = others[0].Link = Net.Open("10.0.0.99", 47777); Call(App, "OpenLobby", NetLink.Host(others[0].Name, link, () => Net.Now)); Run(.5f);
            foreach (var b in others.Skip(1)) { Switch(b); Call(App, "Browse"); b.Link = Net.Open("10.0.0." + (b.Number + 1), 6000 + b.Number); Get<NetLink>(App, "net")?.Dispose(); Set(App, "net", NetLink.Client(b.Name, b.Link, () => Net.Now)); Call(App, "Connect", new System.Net.IPEndPoint(link.At.Address, 47777)); Until(() => Page(b) == "Lobby", 10, b.Name + " to reach the new host", b); Crew.Add(b); }
            Run(1f); Drive(3); Agree("new host");
        }

        static void Solo()
        {
            var b = Boot("Ana", tutorial: true); Call(App, "OpenLobby", new object[] { null }); Crew.Add(b); Run(1f);
            foreach (var diff in new[] { 0, 1, 2, 3 })
            {
                Switch(b); Set(App, "diff", diff); Call(App, "TryStart");
                Until(() => M != null && M.Running && Page(b) == "Play", 12, "a solo job to start", b); Run(1.3f); Switch(b); if (Get<object>(App, "card") != null) A(b); Run(.5f); SkipScene(b);
                Start(b); Run(.3f); Switch(b); var clock = M.Clock; var at = M.Brain.Pos; Run(3f); Switch(b); Check(Math.Abs(M.Clock - clock) < .05f && M.Brain.Pos.x == at.x, "solo pause doesn't pause"); Bk(b); Run(1f); Switch(b); Check(M.Clock > clock + .3f, "stayed frozen after pause");
                Run(20f); StartHunt(.5f); Run(8f); EndHunt();
                if (diff % 2 == 0) { Catch(b); Until(() => Page(b) == "Results", 25, "solo death results", b); }
                else { Teleport(b, World.I.VanSpot); Run(.5f); Press(b, u => u.Kind == Use.Leave); Until(() => Page(b) == "Results", 10, "solo results", b); }
                Menu(b, "Back to the hideout"); Until(() => Page(b) == "Lobby", 10, "solo back to the hideout", b); Run(1.5f);
            }
        }

        // ---------- every night, at every difficulty ----------
        static void Nights()
        {
            var kinds = (WeatherKind[])Enum.GetValues(typeof(WeatherKind)); var seeds = kinds.Select(k => Enumerable.Range(100, 4000).First(s => JobSetup.Forecast(s) == k)).ToArray();
            MakeHost("Ana", true); Join("Ben", true); var rng = new System.Random(11);
            for (int diff = 0; diff < 4; diff++) for (int k = 0; k < kinds.Length; k++)
            {
                Stage = "night " + kinds[k] + " d" + diff;
                Drive(diff, seeds[k] + 0); Switch(Host); Check(M.Sky == kinds[k], "sky " + M.Sky); Agree("arriving");
                foreach (var b in Crew) { var room = rng.Next(World.I.House.rooms.Length); Teleport(b, RoomSpot(room)); }
                Run(30f); Switch(Host); PutGhost(RoomSpot(1)); Run(20f); StartHunt(1f); Run(15f); EndHunt(); Run(20f); Agree("after a while");
                foreach (var b in Crew) { Switch(b); if (!M.Me.Alive) continue; Teleport(b, World.I.VanSpot); }
                Run(.5f); Switch(Host); var leaver = Crew.FirstOrDefault(x => Living(Host, x)); EndHunt();
                if (leaver != null) Check(Press(leaver, u => u.Kind == Use.Leave), "couldn't reach the handle");
                if (!Until(() => Crew.All(x => Page(x) == "Results"), 25, "results")) return;
                Run(1.5f); Menu(Host, "Back to the hideout"); if (!Until(() => Crew.All(x => Page(x) == "Lobby"), 10, "the hideout")) return; Run(2f);
            }
        }
    }
}
namespace Harness
{
    public static partial class Rig
    {
        // ---------- dying, or driving off, with something on the screen ----------
        static readonly string[] Screens = { "van screens", "note", "journal", "questions", "pause", "pause settings", "leave question", "hiding" };
        static void Show(Box b, string screen)
        {
            switch (screen)
            {
                case "van screens": Check(Press(b, u => u is Gadget g && g.name == "monitor"), "couldn't use the monitor"); Run(.5f); Switch(b); Check(VanStation.Viewing, "no van screens"); break;
                case "note": Check(Press(b, u => u.Kind == Use.Note && u.Index == 0, .6f), "couldn't read a note"); Check(Flag(b, "note"), "no note up"); break;
                case "journal": View(b); Run(.3f); break;
                case "questions": X(b); Run(.3f); break;
                case "pause": Start(b); Run(.3f); break;
                case "pause settings": Start(b); Run(.3f); Menu(b, "Settings"); break;
                case "leave question": Start(b); Run(.3f); Menu(b, "Leave the job"); break;
                case "hiding": Run(.6f); Check(Press(b, u => u.Kind == Use.Hide && u.Index == 0, .8f), "couldn't hide"); break;
            }
        }
        static void CloseEverything(Box b) { for (int k = 0; k < 6; k++) { Switch(b); if (!Flag(b, "paused") && !Flag(b, "journal") && !Flag(b, "note") && !Flag(b, "confirm") && !VanStation.Viewing && Get<object>(App, "panel").ToString() == "None") return; Bk(b); Run(.3f); } Fail(b.Name + " can't close what's on screen"); }

        static void Interrupted()
        {
            Full(); int night = 40;
            foreach (var screen in Screens)
            {
                Stage = "interrupted: " + screen;
                // killed with it up
                Drive(1, night++); var victim = Crew[1]; var other = Crew[2];
                Show(victim, screen); Show(other, screen);
                Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Kill, At = M.Brain.Pos, Target = IdOf(victim) }); Run(7f);
                Switch(victim); Check(P.Dead, "not dead"); CloseEverything(victim); Switch(victim); Check(!P.Locked, "the dead player is held in place");
                var was = P.transform.position; victim.Sim.Pad.leftStick.Value = new Vector2(0, 1); Run(1.5f); Still(); Switch(victim); Check((P.transform.position - was).magnitude > .5f, "the dead player can't move");
                // and everyone driven home with it up
                foreach (var b in Crew) if (b != victim && b != other && Living(Host, b)) Teleport(b, World.I.VanSpot);
                CloseEverything(other); Teleport(other, World.I.VanSpot); Run(.5f); if (screen != "hiding") Show(other, screen == "note" ? "journal" : screen);
                Switch(Host); Call(M, "Finish");
                if (!Until(() => Crew.All(x => Page(x) == "Results"), 10, "results")) return;
                foreach (var b in Crew) { Switch(b); Check(!VanStation.Viewing && !Flag(b, "paused") && !Flag(b, "note") && !Flag(b, "journal") && !Flag(b, "confirm") && Time.timeScale == 1, b.Name + " still has something up on the results"); }
                Run(1.5f); Menu(Host, "Back to the hideout"); if (!Until(() => Crew.All(x => Page(x) == "Lobby"), 10, "the hideout")) return; Run(2f);
                foreach (var b in Crew) { Switch(b); Check(!P.Locked && !P.Dead && P.Hiding < 0, b.Name + " carried that into the hideout: locked=" + P.Locked + " dead=" + P.Dead + " hiding=" + P.Hiding); var at = P.transform.position; b.Sim.Pad.leftStick.Value = new Vector2(0, 1); Run(.5f); Still(); Switch(b); Check((P.transform.position - at).magnitude > .2f, b.Name + " can't walk in the hideout"); }
            }
        }
    }
}
