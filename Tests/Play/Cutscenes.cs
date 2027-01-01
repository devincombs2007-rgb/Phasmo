// Cutscenes: who sees them, who doesn't, getting out of them, and whether the house is as it was afterwards.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static string Scene(Box b) { Switch(b); return Cutscene.Current == null ? "" : Cutscene.Current.GetType().Name; }
        static Vector3 CamAt(Box b) { Switch(b); return App.Cam.transform.position; }
        static bool VanDrawn(Box b) { Switch(b); return World.I.Van.GetComponent<Renderer>().enabled; }
        static List<string> HouseNow(Box b) { return Snapshot(b).Where(l => l.StartsWith("door ") || l.StartsWith("light ") || l.StartsWith("power ")).ToList(); }
        static void SameHouse(Box b, List<string> was, string when) { var now = HouseNow(b); var d = now.Except(was).Take(4).ToList(); if (d.Count > 0) Fail(b.Name + "'s house wasn't put back " + when + ": " + string.Join("; ", d)); }
        /// <summary>The camera is the player's again, the lens is theirs, and the sticks work.</summary>
        static void OwnAgain(Box b, string when)
        {
            Switch(b); Check(!Cutscene.Showing, b.Name + " still in a scene " + when); var head = P.transform.position + Vector3.up * World.HeadOut;
            Check(Vector3.Distance(App.Cam.transform.position, head) < .5f, b.Name + "'s camera wasn't handed back " + when + ": " + App.Cam.transform.position + " head " + head);
            Check(Math.Abs(App.Cam.fieldOfView - Prefs.S.Fov) < .1f, b.Name + "'s lens wasn't put back " + when);
        }
        static bool Moves(Box b)
        {
            Switch(b); var at = P.transform.position; b.Sim.Pad.leftStick.Value = new Vector2(0, -1); Run(.4f); Switch(b); b.Sim.Pad.leftStick.Value = Vector2.zero; Run(.2f); Switch(b);
            return Vector3.Distance(P.transform.position, at) > .1f;
        }

        static bool TrueBodyOut() => UnityEngine.Object.FindObjectsByType<Puppet>().Any(p => p.name.StartsWith("true_") && p.gameObject.activeInHierarchy);   // waiting unseen in the wings is not out

        static void DriveIn()
        {
            Full(); Drive(1, 7, watch: true);
            foreach (var b in Crew) Check(Scene(b) == "ArrivalScene", b.Name + " got no drive in: '" + Scene(b) + "'");
            var ben = Crew[1]; Check(CamAt(ben).z < -8, "the drive in doesn't start down the lane: " + CamAt(ben)); Check(!VanDrawn(ben), "the parked truck is in the shot of the truck arriving");
            Switch(Host); var clock = M.Clock; Check(!Moves(ben), "Ben walked about during the drive in"); Switch(Host); Check(M.Clock > clock + .3f, "the job stopped for a cutscene");
            // a tap isn't a skip
            A(ben); Check(Scene(ben) == "ArrivalScene", "one tap threw the scene away");
            // Menu skips at once, without opening the menu; holding A does too
            Start(Crew[2]); Check(Scene(Crew[2]) == "", "Menu didn't skip"); Switch(Crew[2]); Check(!Get<bool>(App, "paused"), "skipping with Menu also paused");
            SkipScene(Crew[3]); Check(Scene(Crew[3]) == "", "holding A didn't skip"); OwnAgain(Crew[3], "after skipping"); Check(VanDrawn(Crew[3]), "the truck stayed gone after skipping");
            Check(Scene(ben) == "ArrivalScene", "someone else skipping ended Ben's");
            Until(() => Crew.All(x => Scene(x) == ""), 12, "the drive in to end by itself", Host);
            foreach (var b in Crew) { OwnAgain(b, "after the drive in"); Check(VanDrawn(b), b.Name + " has no truck"); Check(Moves(b), b.Name + " can't move after the drive in"); }
            Agree("after the drive in");
            // the pad coming out takes the scene down and leaves the menu up
            foreach (var b in Crew) { Teleport(b, World.I.VanSpot); } Run(.5f); Press(Host, u => u.Kind == Use.Leave); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results"); Home(0);
            // and a hunt starting cuts it short (a night that allows one at once)
            EndHunt(); foreach (var b in Crew) Teleport(b, World.I.VanSpot); Run(.5f); Press(Host, u => u.Kind == Use.Leave); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results again");
            foreach (var b in Crew) SkipScene(b); Run(1.5f); Menu(Host, "Back to the hideout"); Run(3f); Until(() => Crew.All(x => Page(x) == "Lobby"), 10, "the hideout");
            Run(2f); Drive(3, 31, watch: true); Check(Scene(ben) == "ArrivalScene", "no drive in on the third job");
            StartHunt(.5f); Run(.3f); foreach (var b in Crew) { Check(Scene(b) == "", b.Name + " is watching a film while being hunted"); OwnAgain(b, "when the hunt started"); Check(VanDrawn(b), "no truck after the hunt cut in"); }
        }

        static void Caught()
        {
            Full(); Drive(2, 23); var ana = Crew[0]; var ben = Crew[1]; var cat = Crew[2];
            Teleport(ana, RoomSpot(2)); Teleport(cat, RoomSpot(3));
            Catch(ben);
            Check(Scene(ben) == "DeathScene", "Ben saw nothing: '" + Scene(ben) + "' dead=" + P.Dead);
            foreach (var b in Crew.Where(x => x != ben)) { Check(Scene(b) == "", b.Name + " is shown Ben's death"); Switch(b); Check(!App.Busy, b.Name + " lost the controls because Ben died"); }
            OwnAgain(cat, "while Ben dies");
            Switch(Host); var clock = M.Clock; Check(!Moves(ben), "Ben walked during his own death"); Switch(Host); Check(M.Clock > clock + .3f, "the job stopped for a death");
            EndHunt(); Until(() => Scene(ben) == "", 4, "the death to end", ben); Switch(ben); Check(Get<float>(App, "dieT") >= DeathScene.Length, "no dark after the death"); Run(3.5f); Switch(ben);
            Check(UnityEngine.Object.FindObjectsByType<DeathScene>().Length == 0, "the death scene is still lying about"); Check(P.Dead, "Ben came back");
            // the host dies, skips it, and the others' game carries on
            Catch(ana); Check(Scene(ana) == "DeathScene", "the host saw nothing: " + Scene(ana)); Switch(Host); var t0 = M.Clock; Run(.5f); Switch(Host); Check(M.Clock > t0 + .3f, "the host's death stopped the job");
            SkipScene(ana); Check(Scene(ana) == "", "couldn't skip a death"); Switch(ana); Check(Get<float>(App, "dieT") > DeathScene.Length, "skipping didn't move on to the dark"); Check(Scene(cat) == "", "Cat in a scene");
            // the menu is dropped so that nothing is between you and it
            EndHunt(); Run(5f); Start(cat); Check(Flag(cat, "paused"), "no menu"); Catch(cat); Check(!Flag(cat, "paused") && Scene(cat) == "DeathScene", "dying with the menu up: '" + Scene(cat) + "'");
            Run(4f); Agree("after three deaths");
        }

        static void MidScene()
        {
            Full(); Drive(0, 9, watch: true); var ben = Crew[1]; var cat = Crew[2]; var dee = Crew[3];
            // Cat quits mid drive
            Quit(cat); Switch(cat); Check(!Cutscene.Showing && Page(cat) == "Title", "Cat didn't get out: " + Page(cat) + " " + Scene(cat));
            Run(2f); Switch(cat); Check(UnityEngine.Object.FindObjectsByType<ArrivalScene>().Length == 0, "Cat's scene outlived the job");
            Check(Scene(ben) == "ArrivalScene", "Cat leaving ended Ben's scene");
            Run(45f); foreach (var b in Crew) Check(Scene(b) == "", b.Name + " is still driving in");
            // somebody arriving late doesn't get the drive in
            Rejoin(cat); Check(Scene(cat) == "", "a latecomer was made to watch: " + Scene(cat)); OwnAgain(cat, "on joining late"); Agree("Cat back");
            // someone joins while another is dying
            Catch(ben); Quit(dee); Check(Scene(ben) == "DeathScene", "Dee leaving ended Ben's death: '" + Scene(ben) + "'"); EndHunt(); Run(5f); Rejoin(dee); Agree("Dee back after a death");
            // the host walks out from under everyone mid-scene
            foreach (var b in Crew) Teleport(b, World.I.VanSpot); Run(.5f); Press(Host, u => u.Kind == Use.Leave); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results");
            Check(Scene(cat) == "DepartureScene", "no drive away: " + Scene(cat));
            var others = Crew.Skip(1).ToList(); Switch(Host); Call(App, "ToMenu"); Crew.Clear(); Run(5f);
            foreach (var b in others) { Check(Page(b) == "Title", b.Name + " is stranded at " + Page(b)); Switch(b); Check(!Cutscene.Showing, b.Name + " is left in a scene with no game"); Check(World.I != null, "no house"); }
        }

        static void Endings()
        {
            // a night with a Haint, whose true body is there to be unmasked
            Full(); Drive(1, Enumerable.Range(13, 5000).First(s => new System.Random(s).Next(GhostBook.All.Length) == 0)); var kind = GhostBook.All[0];
            Check(Crew.All(b => { Switch(b); return GhostView.Model == "ghost" || GhostView.Model == "ghostm" || GhostView.Model == "ghostt"; }) && !TrueBodyOut(), "what it really is was on show during the job");
            var ana = Crew[0]; var ben = Crew[1]; var cat = Crew[2]; var dee = Crew[3];
            // one is left behind, the rest drive off
            Catch(ben); EndHunt(); Run(5f); foreach (var b in Crew.Where(x => x != ben)) Teleport(b, World.I.VanSpot); Run(.5f);
            var was = Crew.ToDictionary(b => b, b => HouseNow(b));
            Check(Press(cat, u => u.Kind == Use.Leave), "Cat couldn't reach the handle"); Until(() => Crew.All(x => Page(x) == "Results"), 10, "results");
            foreach (var b in Crew) { Check(Scene(b) == "DepartureScene", b.Name + " got '" + Scene(b) + "'"); Check(!VanDrawn(b), "the parked truck is in the shot of the truck leaving"); }
            Switch(ana); Check(Cutscene.Current?.Title == "One seat is empty.", "title for the living: " + Cutscene.Current?.Title); Switch(ben); Check(Cutscene.Current?.Title == "They left without you.", "title for the dead: " + Cutscene.Current?.Title);
            A(ana); Switch(ana); Check(Page(ana) == "Results" && Cutscene.Showing, "a tap during the ending went to the screen under it");
            // the guess is in: nothing changes it now, and only now does it show what it was
            Switch(ben); M.Do(new Fx { K = Msg.Guess, A = 1 }); Run(.3f); Switch(Host); Check(M.Mates[IdOf(ben)].Guess != 1, "a guess was taken after the job was over");
            Check(!TrueBodyOut(), "the true body was out before the reveal");
            Until(() => { Switch(ana); return (Cutscene.Current as EndingScene)?.Unmasking == true; }, 9, "the reveal", Host);
            Run(1.6f); Switch(ana); Check(Cutscene.Current.Title == "It was the " + kind.Name + ".", "the reveal says: " + Cutscene.Current.Title); Check(TrueBodyOut(), "nobody stepped out for the reveal");
            Until(() => Crew.All(x => Scene(x) == ""), 9, "the drive away to end", Host); Check(!TrueBodyOut(), "the true body was left standing about");
            foreach (var b in Crew) { SameHouse(b, was[b], "after driving away"); Check(VanDrawn(b), b.Name + " lost the truck"); Check(Page(b) == "Results", b.Name + " isn't on the results"); }
            Home(1);
            // nobody makes it
            Catch(ben); Catch(cat); Catch(dee); EndHunt(); Run(5f); Catch(ana); was = Crew.ToDictionary(b => b, b => HouseNow(b));
            Until(() => Crew.All(x => Page(x) == "Results"), 20, "results after everyone died");
            foreach (var b in Crew) Check(Scene(b) == "WipeScene", b.Name + " got '" + Scene(b) + "'");
            Run(3f); Run(3f); Until(() => Crew.All(x => Scene(x) == ""), 13, "the wipe to end", Host);
            foreach (var b in Crew) { SameHouse(b, was[b], "after the wipe"); Check(VanDrawn(b), b.Name + " lost the truck"); }
            Home(1);
            // the host skips and goes home while the others are still watching
            Catch(ben); Catch(cat); Catch(dee); Catch(ana); Until(() => Crew.All(x => Page(x) == "Results"), 20, "results again");
            SkipScene(Host); Check(Scene(ben) == "WipeScene", "Ben's ending went with the host's: " + Scene(ben)); Menu(Host, "Back to the hideout"); Run(3f);
            Until(() => Crew.All(x => Page(x) == "Lobby"), 10, "everyone back, watching or not");
            foreach (var b in Crew) { Switch(b); Check(!Cutscene.Showing, b.Name + " brought the scene home"); Check(Hideout.I != null, b.Name + " has no hideout"); }
            Run(2f); Drive(2); Agree("on the job after");
        }
    }
}
