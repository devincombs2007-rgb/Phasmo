// Four people who press whatever they like, on a network that loses things. Nothing may throw, stick or disagree.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine; using UnityEngine.InputSystem;
using NetLink = Phasmo.Core.Net;
namespace Harness
{
    public static partial class Rig
    {
        static void Fuzz()
        {
            int seeds = int.TryParse(Environment.GetEnvironmentVariable("FUZZ"), out var f) ? f : 3;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var keep = Failures.ToList(); Reset(); Crew.Clear(); Failures.Clear(); Failures.AddRange(keep); Stage = "fuzz " + seed; int before = Failures.Count;
                Mash(seed);
                foreach (var p in Boxes.SelectMany(b => b.Sim.Problems).Take(4)) Failures.Add(Stage + ": " + p);
                foreach (var b in Boxes) b.Sim.Problems.Clear();
                if (Failures.Count > before + 8) break;
            }
        }

        static void Mash(int seed)
        {
            var rng = new System.Random(seed); Full(mic: true); var all = Crew.ToList(); var stuck = new int[4]; var away = new int[4]; var trail = new Queue<string>(); int jobs = 0; bool was = false;
            Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl>[] buttons = { p => p.buttonSouth, p => p.buttonSouth, p => p.buttonSouth, p => p.buttonSouth, p => p.buttonEast, p => p.buttonWest, p => p.buttonNorth, p => p.rightTrigger, p => p.rightTrigger, p => p.rightShoulder, p => p.leftShoulder, p => p.selectButton, p => p.startButton, p => p.dpad.up, p => p.dpad.down, p => p.dpad.left, p => p.dpad.right, p => p.leftTrigger, p => p.leftStickButton };
            for (int turn = 0; turn < 2500; turn++)
            {
                Net.Loss = turn / 400 % 2 == 1 ? .15 : 0;
                for (int n = 0; n < all.Count; n++)
                {
                    var b = all[n]; Switch(b); var page = Page(b);
                    if (page == "Title" || page == "Join")
                    {
                        if (n == 0) { Restart(all); goto next; }
                        if (++away[n] > 30) { Crew.Remove(b); if (Come(b)) away[n] = 0; else away[n] = 10; }
                        continue;
                    }
                    away[n] = 0;
                    if (rng.Next(3) == 0) buttons[rng.Next(buttons.Length)](b.Sim.Pad).Tap();
                    b.Sim.Pad.buttonWest.Want = page == "Lobby" && rng.Next(3) == 0;
                    if (rng.Next(6) == 0) b.Sim.Pad.leftStick.Value = new Vector2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1);
                    if (rng.Next(6) == 0) b.Sim.Pad.rightStick.Value = new Vector2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() - .5f);
                    if (rng.Next(12) == 0) Wander(b, rng);
                    if (page == "Lobby" && b != Host && rng.Next(8) == 0) Set(App, "ready", true);
                }
                Switch(Host);
                if (Page(Host) == "Lobby" && rng.Next(25) == 0) { var hd = Get<object>(App, "den").ToString(); if (hd == "Walk") { Ready(); Switch(Host); if (Get<object>(App, "card") == null) { Set(App, "diff", rng.Next(4)); Call(App, "TryStart"); } } }
                if (M != null && M.Running && !M.Over && rng.Next(60) == 0 && M.Brain != null && M.Brain.Mood != Mood.Hunting) Call(M.Brain, "Warn", 1f, Get<Senses>(M, "senses"));
                if (M != null && M.Running && !M.Over && rng.Next(40) == 0) { var live = Crew.Where(x => Living(Host, x)).ToList(); if (live.Count > 0) PutGhost(Seen(Host, live[rng.Next(live.Count)]).Pos); }
                if (M != null && M.Running && !M.Over && turn % 700 == 650) { foreach (var x in Crew) { Switch(x); if (M != null && M.Running) Teleport(x, World.I.VanSpot); } Run(.5f); Switch(Host); EndHunt(); if (Living(Host, Host)) Press(Host, u => u.Kind == Use.Leave); }
                Switch(Host); if (Page(Host) == "Results" && rng.Next(20) == 0) { Run(1.4f); if (Page(Host) == "Results") Menu(Host, "Back to the hideout"); }
                if (M != null && M.Running != was) { was = M.Running; if (was) jobs++; }
                Run(.15f);
                // nobody may be left looking at a card that never goes
                for (int n = 0; n < all.Count; n++) { Switch(all[n]); var card = Get<object>(App, "card"); stuck[n] = card != null ? stuck[n] + 1 : 0; if (stuck[n] == 250) Fail(all[n].Name + " has had the card '" + Get<object>(card, "Title") + "' for half a minute on " + Page(all[n]) + " turn " + turn); }
                if (turn % 250 == 249) Settle(all, "turn " + turn);
                next:;
                if (Failures.Count > 8) return;
            }
            Console.WriteLine("   fuzz " + seed + ": " + jobs + " jobs");
        }
        static void Wander(Box b, System.Random rng)
        {
            Switch(b);
            if (M != null && M.Running)
            {
                var usables = UnityEngine.Object.FindObjectsByType<Usable>().Concat(UnityEngine.Object.FindObjectsByType<Gadget>()).Where(u => u.Kind != Use.Leave).ToList(); if (usables.Count == 0) return;
                var u = rng.Next(3) == 0 ? M.Items[rng.Next(M.Items.Count)].View.GetComponent<Usable>() : usables[rng.Next(usables.Count)]; var box = u.GetComponent<BoxCollider>(); var centre = u.transform.TransformPoint(box.center);
                var side = new[] { u.transform.forward, -u.transform.forward, u.transform.right, -u.transform.right }[rng.Next(4)]; side.y = 0; if (side.magnitude < .1f) side = Vector3.forward;
                if (!Flag(b, "note") && P.Hiding < 0 && !P.Locked) { Approach(b, centre, side, .8f); Run(.1f); Switch(b); LookAt(b, centre); b.Sim.Pad.buttonSouth.Tap(); }
            }
            else if (Hideout.I != null)
            {
                var court = M.Court; var spots = new[] { HideoutLayout.Scoreboard, HideoutLayout.JobBoard, HideoutLayout.GearShelf, HideoutLayout.TrophyWall, HideoutLayout.Dart, HideoutLayout.Rim, court.Ball[rng.Next(court.Ball.Length)].Pos };
                var s = spots[rng.Next(spots.Length)]; Walk(b, new H3(s.X, 0, s.Z + (s.Z < -5 ? 1.2f : -1.2f))); LookAt(b, Hideout.Origin + Phasmo.Kit.V(s)); if (rng.Next(2) == 0) b.Sim.Pad.buttonSouth.Tap();
            }
        }
        /// <summary>Hands off, a moment's quiet on a good network, then everyone in the house must see the same house.</summary>
        static void Settle(List<Box> all, string when)
        {
            Net.Loss = 0; foreach (var b in all) { b.Sim.Pad.buttonWest.Want = false; b.Sim.Pad.leftStick.Value = Vector2.zero; b.Sim.Pad.rightStick.Value = Vector2.zero; }
            Run(4f); Switch(Host); if (M == null || !M.Running || M.Over || Page(Host) != "Play") return;
            var host = Snapshot(Host);
            foreach (var b in Crew.Skip(1))
            {
                Switch(b); if (Page(b) != "Play" || M == null || !M.Running) continue; var mine = Snapshot(b); var only = host.Except(mine).Take(4).ToList(); var extra = mine.Except(host).Take(4).ToList();
                if (only.Count + extra.Count > 0) Fail("desync " + when + " on " + b.Name + ": host has [" + string.Join("; ", only) + "] client has [" + string.Join("; ", extra) + "]");
            }
            Switch(Host);
        }
        static bool Come(Box b)
        {
            Switch(b); Call(App, "ToMenu"); Run(1f); Switch(b); Call(App, "Browse"); b.Link = Net.Open("10.0.0." + (b.Number + 1), 5000 + b.Number + 20 * ++rejoins);
            Get<NetLink>(App, "net")?.Dispose(); Set(App, "net", NetLink.Client(b.Name, b.Link, () => Net.Now));
            Call(App, "Connect", new System.Net.IPEndPoint(Boxes[Crew[0].Number].Link.At.Address, 47777));
            for (int i = 0; i < 160; i++) { Step(); Switch(b); var p = Page(b); if (p == "Lobby" || p == "Play") { Crew.Add(b); return true; } }
            return false;
        }
        /// <summary>The host went to the menu: host again and everyone comes back.</summary>
        static void Restart(List<Box> all)
        {
            foreach (var b in all) { Switch(b); Call(App, "ToMenu"); }
            Run(3f); Crew.Clear(); var h = all[0]; Switch(h); h.Link = Net.Open("10.0.0." + (h.Number + 1), 47777);
            Call(App, "OpenLobby", NetLink.Host(h.Name, h.Link, () => Net.Now)); Crew.Add(h); Run(.5f);
            foreach (var b in all.Skip(1)) if (!Come(b)) Fail(b.Name + " couldn't rejoin a new game: " + Page(b) + " " + Get<string>(App, "toast"));
        }
    }
}
