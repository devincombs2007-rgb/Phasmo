// Each sign, found the way a player finds it (on a joiner's console), and faults found while playing through.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        /// <summary>A night whose ghost does (or doesn't) leave this sign.</summary>
        static int SeedWith(Evidence e, bool has = true, int from = 200) => Enumerable.Range(from, 5000).First(s => GhostBook.All[new System.Random(s).Next(GhostBook.All.Length)].Clues.Contains(e) == has);

        static void Signs()
        {
            foreach (Evidence e in Enum.GetValues(typeof(Evidence))) { OneSign(e, true); OneSign(e, false); }
        }
        static void OneSign(Evidence sign, bool has)
        {
            Stage = "sign: " + sign + (has ? "" : " (not this ghost)");
            Reset(); Crew.Clear(); MakeHost("Ana"); Join("Ben"); var ben = Crew[1];
            Drive(0, SeedWith(sign, has)); Switch(Host); var house = World.I.House; int lair = Array.IndexOf(house.rooms, M.Brain.Lair); var spot = RoomSpot(lair);
            Check(M.Brain.Has(sign) == has, "picked the wrong night: " + M.Brain.Type.Name);
            void Hold(Gear g) { var i = Find(g, x => x.Holder < 0); Check(Take(ben, i.Id), "couldn't take the " + g); Run(.3f); Check(Equip(ben, i.Id), "couldn't hold the " + g); RT(ben); Run(.4f); Check(ItemOn(Host, i.Id).On, g + " didn't switch on"); }
            void Stand(Vector3 from, Vector3 look) { Teleport(ben, from); Run(.2f); LookAt(ben, look); }
            void Ghost(Vector3 at) { PutGhost(at); Run(.1f); }
            bool Did(string what) { Switch(ben); return Get<HashSet<string>>(M, "did").Contains(what); }
            Item Held() { Switch(ben); return M.Items[P.Held]; }
            bool found = false;
            switch (sign)
            {
                case Evidence.Surge:
                    Hold(Gear.Emf); Stand(spot + new Vector3(0, 0, -.8f), spot);
                    for (int n = 0; n < 60 && !found; n++) { Ghost(spot); Switch(Host); var at = new P(spot.x, spot.z); Call(M.Brain, "Disturb", at); M.Brain.Events.Add(new Happening { Act = Act.Throw, At = at }); Run(.3f); found = Held().View.EmfNow == 5; }
                    Check(found == has, has ? "the reader never reached 5 on the joiner's console" : "the reader showed 5 for a ghost that can't"); Run(.3f); Check(Did("emf5") == has, "the side job report for a 5 is wrong");
                    break;
                case Evidence.KillingCold:
                    Hold(Gear.Thermometer); Stand(spot + new Vector3(0, 0, -.8f), spot); Switch(Host); M.Clock = 120; M.Brain.Clock = 120; Switch(ben); M.Clock = 120;
                    for (int n = 0; n < 80; n++) { Ghost(spot); Run(.25f); found |= Held().View.TempNow < 0; }
                    Check(found == has, has ? "the room never froze on the joiner's thermometer: " + Held().View.TempNow : "it froze for a ghost that can't");
                    break;
                case Evidence.SpiritVoice:
                    Hold(Gear.Radio); Stand(spot + new Vector3(0, 0, -.8f), spot);
                    for (int n = 0; n < 40 && !found; n++) { Ghost(spot); Switch(ben); VoiceChat.I.Said("where are you"); for (int k = 0; k < 14; k++) { Ghost(spot); Run(.15f); found |= Held().View.Readout != null && Held().View.Readout.StartsWith("\""); } }
                    Check(found == has, has ? "the spirit radio never answered the joiner" : "it answered for a ghost that can't");
                    break;
                case Evidence.GraveScript:
                {
                    var book = Find(Gear.Book); Check(Take(ben, book.Id), "couldn't take the book"); Run(.3f); Equip(ben, book.Id); UseAt(ben, spot); Check(ItemOn(Host, book.Id).On, "book didn't go down");
                    Stand(spot + new Vector3(0, 0, -.8f), spot);
                    for (int n = 0; n < 40 && !found; n++) { Ghost(spot); Switch(ben); VoiceChat.I.Said("write in the book"); Run(.6f); found = ItemOn(ben, book.Id).Spent; }
                    Check(found == has, has ? "nothing was written" : "it wrote for a ghost that can't"); if (has) Check(ItemOn(Host, book.Id).Spent, "the host's book is blank");
                    break;
                }
                case Evidence.Handprints:
                {
                    Hold(Gear.Uv); Switch(Host); var door = World.I.House.doors.First(d => !d.arch && d.b != "Outside"); var at = new Vector3(door.x, 0, door.z);
                    var front = door.axis == "x" ? Vector3.forward : Vector3.right;
                    for (int n = 0; n < 30 && !found; n++)
                    {
                        Ghost(at + front * .4f); Call(M.Brain, "TouchDoor"); Run(.5f); Switch(ben);
                        foreach (var k in M.Prints.Keys.ToList())
                        {
                            var piv = World.I.Doors[k].Pivot.position; var mid = new Vector3(World.I.Doors[k].Def.x, 1.28f, World.I.Doors[k].Def.z); var side = World.I.Doors[k].Def.axis == "x" ? Vector3.forward : Vector3.right;
                            foreach (var s in new[] { 1f, -1f }) { Stand(mid + side * s - Vector3.up * 1.28f, mid); Run(.3f); Switch(ben); found |= M.Ghost.LitPrints().Any(p => !p.foot); }
                        }
                    }
                    Check(found == has, has ? "no handprint ever glowed for the joiner" : "a handprint glowed for a ghost that can't"); Run(.3f); Check(Did("uv") == has, "the side job report for a print is wrong");
                    break;
                }
                case Evidence.DriftingLights:
                    Hold(Gear.Camcorder); Stand(spot + new Vector3(0, 0, -2f), spot + Vector3.up);
                    for (int n = 0; n < 60 && !found; n++)
                    {
                        Ghost(spot); Run(.2f); Switch(ben); Check(App.NightVision, "no night vision with the camcorder on");
                        var orb = Get<List<GameObject>>(M.Ghost, "orbs").FirstOrDefault(o => o.activeSelf); if (orb == null) continue;
                        LookAt(ben, orb.transform.position); Switch(ben); found = M.Ghost.OrbSeen(P.Head, P.Cam.transform.forward); Run(.1f);
                    }
                    Check(found == has, has ? "no drifting light on the camcorder" : "lights drifted for a ghost that can't"); Run(.3f); Check(Did("lights") == has, "the side job report for lights is wrong");
                    break;
            }
            Agree("after looking for " + sign);
            var problems = Boxes.SelectMany(b => b.Sim.Problems).ToList(); if (problems.Count > 0) Fail(problems[0]);
        }

        // ---------- nothing of last night comes along ----------
        static void Fresh()
        {
            Full(); Drive(1, 62); var ben = Crew[1]; var cat = Crew[2];
            const int answer = 3; Switch(ben); M.Do(new Fx { K = Msg.Guess, A = answer }); Run(.5f);
            Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Kill, At = M.Brain.Pos, Target = IdOf(cat) }); Run(6f);
            Quit(cat); Run(1f); Switch(Host); Call(M, "Finish"); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results");
            Run(1.5f); Menu(Host, "Back to the hideout"); Until(() => Crew.All(x => Page(x) == "Lobby"), 10, "the hideout"); Run(2f);
            // the next night's ghost happens to be the one Ben circled last night, and this time Ben circles nothing
            Drive(1, Enumerable.Range(400, 5000).First(s => new System.Random(s).Next(GhostBook.All.Length) == answer));
            foreach (var b in Crew) { Switch(b); Check(M.Me.Alive && !P.Dead, b.Name + " started the night dead"); Check(M.Mates.Values.All(m => m.Guess < 0), b.Name + " starts with last night's answers"); }
            Rejoin(cat); Switch(Host); Check(M.Mates[IdOf(cat)].Alive, "Cat came back dead from a death the night before"); Switch(cat); Check(!P.Dead, "Cat's own console says they're dead");
            Switch(Host); Call(M, "Finish"); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results again");
            Switch(ben); Check(Get<int>(App, "guess") < 0 && Get<int>(App, "basePay") == 25, "Ben was paid for last night's answer: $" + Get<int>(App, "basePay"));
        }

        /// <summary>A crew that lost someone didn't all get out, even if the one they lost has since switched off.</summary>
        static void Lost()
        {
            Full(); Drive(1, 62); var cat = Crew[2];
            foreach (var b in Crew) { Switch(b); M.Contract = new Posting { Bonus = BonusRule.EveryoneOut, BonusPay = 40, Difficulty = 1 }; }
            Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Kill, At = M.Brain.Pos, Target = IdOf(cat) }); Run(6f);
            Quit(cat); Run(1f); Switch(Host); Call(M, "Finish"); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results"); Run(.5f);
            foreach (var b in Crew) { Switch(b); Check(Get<int>(App, "contractBonus") == 0, b.Name + " was paid for bringing everyone out: $" + Get<int>(App, "contractBonus")); }
        }

        // ---------- nobody is left behind ----------
        static void Aboard()
        {
            Full(); Drive(1, 62); var ben = Crew[1]; var cat = Crew[2];
            foreach (var b in Crew) Teleport(b, World.I.VanSpot);
            // the rooms nearest the truck are only a few steps from its ramp, but they are still the house
            foreach (var name in new[] { "Bedroom", "Hallway", "Living Room" })
            {
                Switch(Host); var r = World.I.House.rooms.First(q => q.name == name); var van = World.I.VanSpot;
                var at = new Vector3(Mathf.Clamp(van.x, r.x0 + .1f, r.x1 - .1f), 0, Mathf.Clamp(van.z, r.z0 + .1f, r.z1 - .1f));
                Teleport(cat, at); Run(.5f); Check(Press(ben, u => u.Kind == Use.Leave), "Ben couldn't reach the keypad"); Switch(Host); Check(!M.Over, "drove off with Cat in the " + name);
                if (M.Over) return;
            }
            // anywhere in the truck or on its ramp will do
            foreach (var z in new[] { -4f, -1f, 1.5f }) { Switch(cat); Teleport(cat, World.I.Van.TransformPoint(new Vector3(0, .6f, z))); Run(.1f); }
            Run(.5f); Check(Press(ben, u => u.Kind == Use.Leave), "Ben couldn't reach the keypad again"); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results with Cat up at the front of the truck");
        }

        // ---------- nothing is picked up through a wall ----------
        static void Walls()
        {
            Full(); Drive(1, 63); var ben = Crew[1];
            var emf = Find(Gear.Emf); Check(Take(ben, emf.Id), "Ben couldn't take the EMF"); Run(.3f); var spot = RoomSpot(1); DropAt(ben, spot); Run(.8f);
            Switch(ben); var at = M.Items[emf.Id].View.transform.position; var from = new Vector3(at.x, 0, at.z - 1.3f);
            // a wall a hand's width short of it
            var wall = new GameObject("test wall"); wall.layer = World.SolidLayer; wall.transform.position = new Vector3(at.x, 1.2f, at.z - .5f); wall.AddComponent<BoxCollider>().size = new Vector3(3, 2.4f, .12f);
            Teleport(ben, from); Run(.3f); Switch(ben); LookAt(ben, at); Call(P, "Hands", M, M.Me); Check(P.AimItem == null, "the reader can be aimed at through a wall");
            A(ben); Run(.3f); Switch(Host); Check(M.Items[emf.Id].Holder < 0, "the reader was picked up through a wall");
            Switch(ben); UnityEngine.Object.DestroyImmediate(wall); Run(.3f); Switch(ben); LookAt(ben, at + new Vector3(.08f, 0, 0)); Call(P, "Hands", M, M.Me); Check(P.AimItem == M.Items[emf.Id], "a near miss should still find it in the open");
        }

        // ---------- what happens around a death ----------
        static void Remains()
        {
            Full(); Drive(1, 61); var ben = Crew[1]; var cat = Crew[2]; var dee = Crew[3];
            // Ben is torn out of a hiding place with gear in his pockets
            var emf = Find(Gear.Emf); var cam = Find(Gear.Photo); Check(Take(ben, emf.Id), "Ben couldn't take the EMF"); Check(Take(cat, cam.Id), "Cat couldn't take the camera");
            Run(.3f); Check(Press(ben, u => u.Kind == Use.Hide && u.Index == 0, .8f), "Ben couldn't hide"); Run(1f);
            Switch(Host); var hide = World.I.Hides[0];
            M.Brain.Events.Add(new Happening { Act = Act.Kill, At = M.Brain.Pos, Target = IdOf(ben) }); Run(3f);
            Switch(Host); var dropped = M.Items[emf.Id]; Check(dropped.Holder < 0, "the dead kept the EMF");
            var local = Quaternion.Euler(0, -hide.Yaw, 0) * (dropped.Pos - hide.Inside); Check(local.z > .45f, "the gear was dropped inside the closet, where nobody can pick it up: " + local.z);
            Check(Take(dee, emf.Id), "Dee couldn't pick the EMF back up");
            // the body stays where it fell, however far the dead player wanders
            Switch(cat); var body = M.Mates[IdOf(ben)].View; Switch(cat); Check(body != null, "no body"); var lies = body.transform.position;
            ben.Sim.Pad.leftStick.Value = new Vector2(1, 1); Run(4f); Still();
            Switch(cat); Check((body.transform.position - lies).magnitude < .3f, "the body wandered off");
            Check(Equip(cat, cam.Id), "Cat couldn't get the camera in hand"); Run(1.5f);
            Teleport(cat, new Vector3(lies.x, 0, lies.z - 2)); Run(.4f); LookAt(cat, lies + Vector3.up * .3f); RT(cat); Run(2f);
            Switch(Host); Check(M.Album.Shots.Any(s => s.What == Subject.Body), "a photograph of the body showed: " + string.Join(",", M.Album.Shots.Select(s => s.What)));
            Agree("after the photograph");
            // and nothing keeps sounding over the results
            var radio = Find(Gear.Radio); Check(Take(dee, radio.Id), "Dee couldn't take the radio"); Run(.3f); Equip(dee, radio.Id); RT(dee); Run(.5f); Equip(dee, emf.Id); RT(dee); Run(.5f);
            var at = RoomSpot(1); Teleport(dee, at); Run(.3f); PutGhost(at); Call(M.Brain, "Disturb", new P(at.x, at.z)); M.Brain.Events.Add(new Happening { Act = Act.Throw, At = new P(at.x, at.z) }); Run(.3f);
            Call(M, "Finish"); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results"); Run(1f);
            foreach (var b in Crew)
            {
                Switch(b); var loop = Get<AudioSource>(M.Items[radio.Id].View, "loop"); Check(!loop.isPlaying, b.Name + " still hears radio static on the results");
                int before = UnityEngine.Object.FindObjectsByType<AudioSource>().Count(a => a.gameObject.name.StartsWith("snd beep")); Run(2f); Switch(b);
                int after = UnityEngine.Object.FindObjectsByType<AudioSource>().Count(a => a.gameObject.name.StartsWith("snd beep")); Check(after <= before, b.Name + " still hears the EMF beeping on the results");
            }
        }
    }
}
