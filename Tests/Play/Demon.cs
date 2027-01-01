// Ashmaw, end to end, on three consoles: the board, the circle, the signs, the floor giving way, the thing itself,
// and sending it back.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static bool AllOf(Func<bool> test) => Crew.All(b => { Switch(b); return test(); });
        static void Every(Func<bool> test, string what) { foreach (var b in Crew) { Switch(b); Check(test(), b.Name + ": " + what); } }
        static string Calls() => string.Join(" ", Crew.Select(b => { Switch(b); return b.Name + "=" + M.Calling; }));
        static Vector3 Circle() { Switch(Host); return new Vector3(World.I.House.ritualX, 0, World.I.House.ritualZ); }
        static void Face(Box b, Vector3 from, Vector3 at) { Teleport(b, new Vector3(from.x, 0, from.z)); Run(.15f); LookAt(b, new Vector3(at.x, 1.4f, at.z)); Run(.15f); }

        /// <summary>X, then the row that far from the top (negative counts from the bottom), then A.</summary>
        static void AskRow(Box b, int row)
        {
            X(b); Set(App, "askPick", 0); if (row < 0) for (int i = 0; i < -row; i++) Up(b); else for (int i = 0; i < row; i++) Down(b); A(b); Run(.2f);
        }
        /// <summary>Three candles, lit, standing on the chalk.</summary>
        static void LightTheCircle()
        {
            Switch(Host); var h = World.I.House; int n = 0;
            foreach (var c in M.Items.Where(i => i.Kind == Gear.Candle).Take(3))
            {
                c.Holder = -1; c.On = true; c.Pos = World.I.OnFloor(h.ritualX + 1.5f * (n - 1), h.ritualZ + (n == 1 ? 1.5f : .4f), .02f); n++; Call(M, "SendItem", c);
            }
            Run(.4f);
        }
        static bool Sit(Box b) { Switch(b); var at = World.I.OnFloor(M.BoardAt.x, M.BoardAt.z); bool ok = Press(b, u => u.Kind == Use.Board, .7f); Run(.3f); Switch(b); return ok; }
        static void StandUp(Box b) { Switch(b); var at = World.I.OnFloor(M.BoardAt.x, M.BoardAt.z); LookAt(b, at + Vector3.up * .03f); A(b); Run(.3f); }

        /// <summary>The board does it: three questions too many, and nobody sends it back.</summary>
        static void DemonBoard()
        {
            MakeHost("Ana"); Join("Ben");
            foreach (var b in Crew) { Switch(b); Match.DemonReady = true; }
            Drive(1, 11);
            Box ana = Crew[0], ben = Crew[1];
            Check(Sit(ben), "couldn't put a finger on the board");
            for (int i = 0; i < 3; i++) { AskRow(ben, 7); Run(6f); }
            Every(() => M.Calling != RitePhase.Quiet && M.CalledBy == RiteCause.Board, "asking about the demon never opened the door: " + M.BoardOpen);
            var c = Circle(); Teleport(ben, new Vector3(c.x + 2.4f, 0, c.z - 2.6f)); Teleport(ana, World.I.VanSpot);
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Loose), 70, "it to come out"), Calls());
            Every(() => !M.Sitting(1), "a finger is still on the board from across the house");
            Check(Until(() => { Switch(ben); return !M.Me.Alive; }, 60, "it to catch someone standing by the circle"), Night());
            Run(1f); Switch(ana); Check(!M.Mates[1].Alive, "Ana doesn't know Ben is dead"); Switch(ben); Check(P.Dead, "Ben isn't dead on his own console"); Check(DeathScene.Playing || !M.Terms.DeathCam, "Ben never saw its face");
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Closed), 220, "it to have enough and go"), Calls());
            Run(3f); Every(() => (M.CalledEnd == RiteEnd.Sated || M.CalledEnd == RiteEnd.Tired) && !M.Hell.PitOpen && !M.Hell.Shown, "it didn't go back down: " + M.CalledEnd);
            Switch(ana); Check(M.Me.Alive, "the one who got out died anyway"); Agree("after it left");
        }
        static string Night() { Switch(Host); var b = M.Night?.Brain; return b == null ? "no brain" : b.State + " at " + b.Pos.x + "," + b.Pos.z + " kills " + b.Kills; }

        static void DemonJob()
        {
            MakeHost("Ana"); Join("Ben"); Join("Cat");
            foreach (var b in Crew) { Switch(b); Match.DemonReady = true; }
            Drive(1, 5);
            Box ana = Crew[0], ben = Crew[1], cat = Crew[2];
            Every(() => M.HasDemon && M.Board && M.Hell && M.Items.Count(i => i.Kind == Gear.Cross) == 1 && M.Items.Count(i => i.Kind == Gear.Flask) == 1, "no circle, board, cross or flask");
            Agree("on arrival");

            // ---------- the board ----------
            Check(Sit(ana), "couldn't put a finger on the board"); Every(() => M.Sitting(0), "doesn't see Ana's finger on it");
            AskRow(ana, 0); Run(2.5f);
            Every(() => M.Board.Spelled == "YES", "the board didn't spell YES"); Every(() => M.BoardOpen > 5, "the door didn't open a crack");
            Check(Sit(ben), "Ben couldn't join"); Every(() => M.Sitting(1), "doesn't see Ben's finger");
            AskRow(ana, -1); Run(8f); Switch(Host); var open = M.BoardOpen; Check(open < 10, "goodbye didn't close it: " + open);
            StandUp(ana); StandUp(ben); Every(() => !M.Sitting(0) && !M.Sitting(1), "fingers still on it");
            Check(Sit(ben), "Ben couldn't sit again"); AskRow(ben, 1); Run(6f); Switch(Host); open = M.BoardOpen;
            Teleport(ben, World.I.VanSpot); Run(.6f); Switch(Host); Check(M.BoardOpen >= open + Ouija.Unsaid - 1 && !M.Sitting(1), "walking off without goodbye cost nothing: " + open + " to " + M.BoardOpen);
            Agree("after the board");

            // ---------- not by accident ----------
            var c = Circle(); var gap = new Vector3(c.x, 0, c.z - Rite.GapOut);
            Teleport(ana, new Vector3(c.x + 1.9f, 0, c.z)); Run(.3f); Switch(ana); Check(World.I.Underground(P.transform.position), "Ana isn't in the cellar: " + P.transform.position);
            AskRow(ana, -1); Run(1f); Every(() => M.Calling == RitePhase.Quiet, "it answered an unlit circle");

            // ---------- the flask and the cross, from where they're kept ----------
            var flask = Find(Gear.Flask); var cross = Find(Gear.Cross);
            Check(Take(ben, flask.Id), "Ben couldn't pick up the holy water"); Run(.3f); Check(Equip(ben, flask.Id), "not in Ben's hand");
            Check(Take(cat, cross.Id), "Cat couldn't pick up the cross"); Run(.3f); Check(Equip(cat, cross.Id), "not in Cat's hand");

            // ---------- called, and stopped while there's still time ----------
            LightTheCircle();
            Teleport(ana, new Vector3(c.x + 1.9f, 0, c.z)); Run(.3f); AskRow(ana, -1); Run(1f);
            Every(() => M.Calling == RitePhase.Stirring, "the circle didn't answer");
            Run(3f); Every(() => M.HeatAt(World.I.OnFloor(c.x + 1, c.z, 1)) > 4, "the air by the circle isn't hot");
            Every(() => !M.Hell.PitOpen, "the floor opened early");
            Agree("while it stirs");
            Face(ben, new Vector3(c.x - 1.6f, 0, c.z - .5f), c); RT(ben); Run(1f);
            Every(() => M.Calling == RitePhase.Quiet && M.CalledEnd == RiteEnd.Quenched, "holy water didn't stop it"); Every(() => M.FlaskLeft(flask.Id) == 2, "throws left wrong");
            Agree("after quenching it");

            // ---------- called again, and this time it comes ----------
            LightTheCircle();
            Teleport(ana, new Vector3(c.x + 2.2f, 0, c.z + .3f)); Run(.3f); AskRow(ana, -1); Run(1f); Every(() => M.Calling == RitePhase.Stirring, "it wouldn't come a second time");
            Face(ben, new Vector3(c.x - 1.5f, 0, gap.z - 1.7f), gap); Face(cat, new Vector3(c.x + 1.5f, 0, gap.z - 1.7f), gap);
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Rupture), 45, "the floor to go"), Calls());
            Run(2.5f); Every(() => M.Hell.PitOpen && M.Dreadful && !World.I.PlugFloor.enabled, "no pit to look into");
            Every(() => World.I.Doors.First(d => d.Def.b == "Outside").Open < .1f, "the front door is still open");
            Teleport(ana, new Vector3(c.x + .2f, 0, c.z + .1f)); Run(.4f); Switch(ana); var off = P.transform.position - World.I.OnFloor(c.x, c.z); off.y = 0;
            Check(off.magnitude >= Rite.HoleRadius + .1f, "Ana is standing on thin air over the hole: " + off.magnitude);
            Teleport(ana, new Vector3(c.x + 2.4f, 0, c.z + 1.5f));
            Agree("with the floor gone");

            // someone drops out and comes back while it's climbing
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Crawling), 20, "it to start climbing"), Calls());
            Run(2f); Quit(cat); Run(.5f); Rejoin(cat);
            Switch(cat); Check(M.Calling == RitePhase.Crawling && M.Hell && M.Hell.PitOpen && M.Hell.Shown, "a late arrival doesn't see it climbing: " + M.Calling);
            Check(Take(cat, cross.Id), "Cat couldn't pick the cross back up"); Run(.3f); Check(Equip(cat, cross.Id), "not back in Cat's hand");
            Face(ben, new Vector3(c.x - 1.3f, 0, gap.z - 1.8f), gap); Face(cat, new Vector3(c.x + 1.3f, 0, gap.z - 1.8f), gap);

            // ---------- it walks, and they send it back ----------
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Loose), 20, "it to stand up"), Calls()); Run(.3f);
            Every(() => M.Hell.Shown && Vector3.Distance(M.Hell.Stands, World.I.OnFloor(M.Below.X, M.Below.Z)) < .6f, "it isn't where the host says");
            Switch(Host); var it = World.I.OnFloor(M.Night.Brain.Pos.x, M.Night.Brain.Pos.z);
            LookAt(ben, it + Vector3.up * 1.4f); RT(ben); Run(.3f);
            Switch(Host); Check(M.Night.Brain.Weak > 0, "the water missed: " + M.Night.Brain.State); Every(() => M.FlaskLeft(flask.Id) == 1, "throws left wrong");
            Switch(Host); it = World.I.OnFloor(M.Night.Brain.Pos.x, M.Night.Brain.Pos.z); LookAt(cat, it + Vector3.up * 1.4f); RT(cat); Run(.6f);
            Every(() => M.Below.State == DemonState.Held && M.Calling == RitePhase.Bound, "the cross didn't hold it: " + M.Below.State + " " + M.Calling);
            Teleport(ana, new Vector3(gap.x, 0, gap.z - .35f)); Run(.2f); Bk(ana); Run(1.5f);
            Every(() => M.Below.Closed > .5f, "kneeling does nothing");
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Banishing), 8, "the circle to take it"), Calls());
            Check(Until(() => AllOf(() => M.Calling == RitePhase.Closed), 12, "the circle to close"), Calls());
            Run(3f); Every(() => M.CalledEnd == RiteEnd.Banished && !M.Hell.PitOpen && !M.Hell.Shown && !M.Dreadful && World.I.PlugFloor.enabled, "it didn't all close up: " + M.CalledEnd);
            Every(() => M.Me.Alive, "someone died who shouldn't have"); Agree("after it was sent back");
        }
    }
}
