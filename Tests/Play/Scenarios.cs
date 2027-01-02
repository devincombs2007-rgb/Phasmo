using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        public static readonly List<(string, Action)> All = new List<(string, Action)> { ("lobby", Lobby), ("hideout", HideoutPlay), ("casting", Casting), ("voices", Voices), ("cold", Cold), ("redsky", RedNight), ("tools", Tools), ("bestkit", BestKit), ("house", House), ("hunt", Hunt), ("leaving", Leaving), ("comings", Comings), ("hostgone", HostGone), ("solo", Solo), ("nights", Nights), ("interrupted", Interrupted), ("fuzz", Fuzz), ("trouble", Trouble) , ("drivein", DriveIn), ("caught", Caught), ("comingsmidscene", MidScene), ("endings", Endings) , ("signs", Signs), ("remains", Remains), ("aboard", Aboard), ("walls", Walls), ("fresh", Fresh), ("lost", Lost), ("keepsakes", Keeps), ("mouths", Mouths) , ("maps", EveryMap), ("jobboard", Board), ("sound", Hearing), ("glows", Glows), ("bounce", Bounced), ("edges", Edges), ("demon", DemonJob), ("demonboard", DemonBoard), ("thedead", TheDead), ("possess", Worn_) };

        static void Full(bool mic = false) { MakeHost("Ana", mic); Join("Ben", mic); Join("Cat", byMenu: true); Join("Dee", welcomed: false); }

        static void Lobby()
        {
            Full();
            foreach (var b in Crew) { Switch(b); Check(M.Mates.Count == 4, b.Name + " sees " + M.Mates.Count + " of 4 players"); Check(Hideout.I != null, b.Name + " has no hideout"); }
            Drive(1);
            Agree("on arrival");
        }
    }
}
namespace Harness
{
    public static partial class Rig
    {
        static object DenOf(Box b) { Switch(b); return Get<object>(App, "den").ToString(); }
        static void Walk(Box b, H3 at) { Teleport(b, Hideout.Origin + Phasmo.Kit.V(at)); }

        static void HideoutPlay()
        {
            Full(mic: true);
            foreach (var b in Crew)
            {
                Switch(b); var court = M.Court; var ball = court.Ball[b.Number % court.Ball.Length];
                Walk(b, new H3(ball.Pos.X, 0, ball.Pos.Z - .5f)); Switch(b); LookAt(b, Hideout.Origin + Phasmo.Kit.V(ball.Pos)); Run(.3f);
                A(b); Run(.3f); Switch(b); Check(Hideout.I.InHand != null, b.Name + " couldn't pick up ball " + ball.Id + " state=" + ball.State + " looking=" + Hideout.I.Looking);
                Walk(b, new H3(HideoutLayout.Rim.X - 1, 0, HideoutLayout.Rim.Z - 2)); LookAt(b, Hideout.Origin + Phasmo.Kit.V(HideoutLayout.Rim));
                Hold(b, p => p.buttonWest, .5f); Run(2f);
                Walk(b, new H3(0, 0, 0)); LookAt(b, Hideout.Origin + new Vector3(0, 1, 2)); Hold(b, p => p.buttonWest, 3f); Run(1f); Y(b); Run(.5f);
                // darts
                Walk(b, new H3(HideoutLayout.Dart.X, 0, HideoutLayout.DartLine - .3f));
                for (int i = 0; i < 3; i++) { LookAt(b, Hideout.Origin + Phasmo.Kit.V(HideoutLayout.Dart)); Hold(b, p => p.buttonWest, .6f); Run(.6f); }
                // games menu and every screen off the walk view
                foreach (var spot in new[] { HideoutLayout.Scoreboard, HideoutLayout.JobBoard, HideoutLayout.GearShelf, HideoutLayout.TrophyWall })
                {
                    Walk(b, new H3(spot.X, 0, spot.Z - 1.2f)); if (spot.Z - 1.2f < -5) Walk(b, new H3(spot.X, 0, spot.Z + 1.2f));
                    LookAt(b, Hideout.Origin + Phasmo.Kit.V(spot)); Run(.3f); A(b); Run(.3f);
                    Down(b); Up(b); Right(b); Left(b); if (DenOf(b) as string == "Gear") { A(b); A(b); } Bk(b); Run(.2f);
                    Check(DenOf(b) as string == "Walk", b.Name + " is stuck in " + DenOf(b));
                }
                Start(b); Run(.3f); Check(DenOf(b) as string == "Crew", "menu button should open the crew list, got " + DenOf(b));
                for (int i = 0; i < 8; i++) Down(b);
                foreach (var label in new[] { "Voice chat", "Settings" })
                {
                    Switch(b); Call(App, "Fill"); var rows = Get<System.Collections.IList>(App, "rows"); int k = 0; for (; k < rows.Count; k++) if ((string)Get<object>(rows[k], "Label") == label) break; if (k == rows.Count) { Fail("no " + label + " row"); continue; }
                    Set(App, "pick", k); Call(App, "LetGo"); Run(.4f); A(b); Run(.3f);
                    Switch(b); Check(Get<object>(App, "panel").ToString() == "Settings", label + " didn't open");
                    for (int t = 0; t < 9; t++) { for (int d = 0; d < 9; d++) { Down(b); if (d % 2 == 0) Right(b); else Left(b); } RB(b); Switch(b); if (Get<object>(App, "panel").ToString() != "Settings" || Get<object>(App, "confirm") != null) break; }
                    for (int n = 0; n < 4; n++) { Switch(b); if (Get<object>(App, "panel").ToString() == "None" && !Get<bool>(App, "calibrating") && Get<object>(App, "confirm") == null) break; Bk(b); Run(.2f); }
                    Switch(b); Check(Get<object>(App, "panel").ToString() == "None", "settings wouldn't close");
                }
                Bk(b); Run(.3f); Check(DenOf(b) as string == "Walk", "crew list wouldn't close: " + DenOf(b));
            }
            // the games, one at a time, played by everyone
            foreach (HoopMode mode in new[] { HoopMode.Shootout, HoopMode.World, HoopMode.Horse })
            {
                Switch(Host); Hideout.I.StartGame(mode); Run(4f); Switch(Host); Check(Hideout.I.Game.Running, mode + " didn't start");
                for (int round = 0; round < 6; round++) foreach (var b in Crew)
                {
                    Switch(b); if (Hideout.I.InHand == null) { var free = M.Court.Ball.FirstOrDefault(x => x.State == BallState.Loose); if (free != null) { Walk(b, new H3(free.Pos.X, 0, free.Pos.Z)); Switch(b); M.HideoutDo(HideoutWire.Do.Pick, free.Id); Run(.3f); } }
                    Switch(b); var on = M.Court.Game.Target(M.MeId, out var spot) ? spot : new H3(0, 0, 1); Walk(b, new H3(on.X, 0, on.Z)); LookAt(b, Hideout.Origin + Phasmo.Kit.V(HideoutLayout.Rim)); Run(.2f); Hold(b, p => p.buttonWest, .45f); Run(.8f);
                }
                Switch(Host); Hideout.I.StopGame(); Run(1f);
                foreach (var b in Crew) { Switch(b); Check(!Hideout.I.Game.Running, b.Name + " still thinks " + mode + " is running"); }
            }
            Drive(0); Agree("after the hideout");
        }

        // ---------- every tool ----------
        static void Tools() { Full(mic: true); ToolsJob(0, 11); }

        /// <summary>Buys the whole gear shelf from the hideout, then does the tools again with the good stuff.</summary>
        static void BestKit()
        {
            Full(mic: true);
            var rich = new Career(); foreach (var (name, v) in new[] { ("Contracts", 1000L), ("Earned", 1000000L), ("Xp", 100000L) }) typeof(Career).GetProperty(name).SetValue(rich, v);
            foreach (var b in Crew)
            {
                b.Sim.Prefs["career"] = rich.Save(); var shelf = HideoutLayout.GearShelf;
                Walk(b, new H3(shelf.X, 0, shelf.Z - 1.2f)); if (shelf.Z - 1.2f < -5) Walk(b, new H3(shelf.X, 0, shelf.Z + 1.2f)); LookAt(b, Hideout.Origin + Phasmo.Kit.V(shelf)); Run(.3f); A(b); Run(.4f);
                Check(DenOf(b) as string == "Gear", b.Name + " couldn't open the gear shelf: " + DenOf(b));
                for (int t = 0; t < 10; t++) { A(b); Run(.3f); A(b); Run(.3f); A(b); Down(b); Run(.3f); }
                Bk(b); Run(.3f); Switch(b); var c = Career.Load(PlayerPrefs.GetString("career", ""));
                foreach (CareerTool tool in Enum.GetValues(typeof(CareerTool))) Check(c.Owned(tool) == 3, b.Name + " didn't get tier 3 " + tool + ": " + c.Owned(tool));
            }
            ToolsJob(3, 31);
        }

        static void ToolsJob(int difficulty, int seed)
        {
            Drive(difficulty, seed);
            Switch(Host); var house = World.I.House; int lair = Array.IndexOf(house.rooms, M.Brain.Lair);
            var spot = RoomSpot(lair);
            int who = 0; Box Next() => Crew[who++ % Crew.Count];
            Item Kind(Gear g) { var i = Find(g, x => x.Holder < 0 && !x.Spent && !(x.On && GearBook.Placed(x.Kind))); if (i == null) Fail("no " + g + " left"); return i; }
            bool TakeIt(Box b, Item i) { if (i == null) return false; bool ok = Take(b, i.Id); Check(ok, b.Name + " couldn't take the " + i.Kind); if (ok) { Run(.3f); Check(Equip(b, i.Id), b.Name + " couldn't get the " + i.Kind + " in hand"); } return ok; }
            void Drop(Box b, int id, float dx) { DropAt(b, spot + new Vector3(dx, 0, 0)); Check(ItemOn(Host, id).Holder < 0, b.Name + " couldn't drop the " + ItemOn(Host, id).Kind); }

            // things you switch on and carry
            foreach (var g in new[] { Gear.Emf, Gear.Thermometer, Gear.Radio, Gear.Uv, Gear.Camcorder })
            {
                var b = Next(); var i = Kind(g); if (!TakeIt(b, i)) continue; var id = i.Id; UseAt(b, spot); Check(ItemOn(b, id).On, g + " didn't switch on"); Run(1f);
                StandIn(b, spot); Switch(b); M.Ghost.InLair(lair); Run(.5f);
                Switch(b); if (g == Gear.Radio) { X(b); Down(b); Down(b); A(b); Run(3f); VoiceChat.I.Said("how old are you"); Run(3f); }
                Agree(g + " in hand"); Drop(b, id, g == Gear.Emf ? -.3f : .3f); UseAt(b, spot); Agree(g + " dropped");
            }
            // flame
            var c = Next(); var candle = Kind(Gear.Candle); var lighter = Kind(Gear.Lighter);
            if (TakeIt(c, candle)) { int cid = candle.Id; UseAt(c, spot); Check(!ItemOn(Host, cid).On, "a candle lit with no lighter"); if (TakeIt(c, lighter)) { int lid = lighter.Id; Switch(Host); M.Brain.Pos = new P(spot.x + 9, spot.z); /* a near ghost can blow it out */ UseAt(c, spot); Check(ItemOn(Host, lid).On, "lighter didn't strike"); Equip(c, cid); UseAt(c, spot); Check(ItemOn(Host, cid).On, "candle didn't light in hand"); Drop(c, cid, 0); Agree("lit candle down"); Equip(c, lid); Drop(c, lid, .5f); } }
            var s = Next(); var smoke = Kind(Gear.Smoke); var l2 = Find(Gear.Lighter, x => x.Holder < 0);
            if (l2 != null && TakeIt(s, l2) && TakeIt(s, smoke)) { int sid = smoke.Id; PutGhost(spot); UseAt(s, spot); Check(ItemOn(Host, sid).Spent, "smoke didn't burn"); Run(2f); Drop(s, sid, .6f); Agree("smoke"); Equip(s, l2.Id); Drop(s, l2.Id, .8f); }
            // things you set down
            float x = -1.4f;   // the row has to fit between the shelves of the narrowest room it can land in
            foreach (var g in new[] { Gear.Salt, Gear.Ward, Gear.Book, Gear.Motion, Gear.Listener, Gear.Tripod, Gear.Tripod, Gear.Salt })
            {
                var b = Next(); var i = Kind(g); if (!TakeIt(b, i)) continue; int id = i.Id; x += .3f; UseAt(b, spot + new Vector3(x, 0, 0)); Check(ItemOn(Host, id).Holder < 0, g + " didn't go down"); Run(.5f); Agree(g + " set down");
            }
            // let the ghost walk about among it all
            for (int n = 0; n < 40; n++) { PutGhost(spot + new Vector3((n % 9 - 4) * .3f, 0, (n % 5 - 2) * .3f)); Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Writing, At = new P(spot.x, spot.z), Clue = true }); Run(.4f); }
            Agree("ghost among the gear");
            foreach (Act a in Enum.GetValues(typeof(Act)))
            {
                if (a == Act.Kill || a == Act.StartHunt || a == Act.WarnHunt || a == Act.EndHunt) continue;
                Switch(Host); var door = World.I.House.doors.First(d => !d.arch && d.b != "Outside"); var at = new P(door.x, door.z);
                string word = a == Act.Speak ? "yes" : a == Act.Check || a == Act.Rip ? "1" : a == Act.Show ? "rush" : a == Act.Vanish ? "crawl" : door.name;
                M.Brain.Events.Add(new Happening { Act = a, At = at, Word = word, Clue = true, Target = IdOf(Next()), Voice = a == Act.Lure ? 1 : -1 }); Run(.4f);
                Switch(Host); M.Brain.Events.Add(new Happening { Act = a, At = new P(spot.x, spot.z), Word = a == Act.Lure ? "trap" : a == Act.Speak ? "no" : null, Clue = false, Target = -1, Voice = -1 }); Run(.3f);
            }
            foreach (var w in new[] { "cross", "rush", "crawl", "behind", "doorway", "stand" }) { Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Show, At = new P(spot.x, spot.z), Word = w, Target = 1 }); Run(1f); }
            Run(8f); Agree("after every act");
            // pills and pictures
            var p1 = Next(); var pills = Kind(Gear.Pills); var pid = IdOf(p1); Switch(Host); M.Mates[pid].Sanity = 40; var soul = Get<Senses>(M, "senses").Souls.First(q => q.Id == pid); soul.Sanity = 40; Run(.3f);
            if (TakeIt(p1, pills)) { int id = pills.Id; RT(p1); Run(.5f); Check(ItemOn(Host, id).Spent, "pills weren't swallowed"); Switch(Host); Check(M.Mates[IdOf(p1)].Sanity > 60, "pills gave no nerve back"); Agree("pills"); }
            var ph = Next(); var cam = Kind(Gear.Photo);
            if (TakeIt(ph, cam))
            {
                StandIn(ph, spot);
                for (int n = 0; n < 12; n++) { Switch(Host); var g = M.Brain.Pos; PutGhost(spot + new Vector3(0, 0, 1)); M.Brain.Events.Add(new Happening { Act = Act.Show, At = new P(spot.x, spot.z + 1), Word = "stand", Target = -1 }); Run(.3f); LookAt(ph, spot + new Vector3((n % 3 - 1) * .4f, n % 2 == 0 ? 1.3f : .05f, 1)); RT(ph); Run(1.4f); }
                Switch(Host); Check(M.Album.Shots.Count > 0, "no pictures taken"); Agree("photographs");
            }
            // the van screens
            var v = Next(); Check(Press(v, u => u is Gadget g && g.name == "monitor"), "couldn't use the monitor"); Run(.5f); Switch(v); Check(VanStation.Viewing, "the van screens didn't open"); RB(v); LB(v); Run(1f); Bk(v); Run(.3f); Switch(v); Check(!VanStation.Viewing && !P.Locked, "stuck at the van screens");
            // keepsakes, inside the house
            foreach (var keep in new[] { 0, 1 })
            {
                Switch(Host); var i = M.Items[GearBook.Loadout().Length + keep]; var b = Next(); EmptyPockets(b, spot); if (!TakeIt(b, i)) continue;
                EndHunt(); StandIn(b, spot); UseAt(b, spot); Run(1f); Check(ItemOn(Host, i.Id).Spent, "the " + i.Kind + " did nothing");
                Agree("keepsake " + i.Kind); Run(6f); EndHunt();
            }
            Agree("end of tools");
        }
        static void StandIn(Box b, Vector3 at) { Teleport(b, at); Run(.2f); }
        static void EmptyPockets(Box b, Vector3 at) { for (int k = 0; k < 4; k++) { Switch(b); if (P.Held < 0) return; DropAt(b, at + new Vector3(1 + k * .2f, 0, 0)); } }
    }
}
