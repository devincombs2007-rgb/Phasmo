// The dead keep playing: three consoles, one of them dies and rocks, breathes and blinks; everyone sees the same,
// nothing of it looks like evidence, the living can't do it, and the host keeps it rare.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        /// <summary>Runs on, and says which consoles ever saw it.</summary>
        static List<string> Seeing(float seconds, Func<bool> probe)
        {
            var got = new List<string>();
            for (float t = 0; t < seconds; t += Dt) { Step(); foreach (var b in Crew) { Switch(b); if (!got.Contains(b.Name) && probe()) got.Add(b.Name); } }
            Switch(Host); return got;
        }
        static bool Sounding(string clip) => UnityEngine.Object.FindObjectsByType<AudioSource>().Any(s => s.clip != null && s.clip.name == clip);
        static void Everyone(List<string> got, string what) => Check(got.Count == Crew.Count, what + ": only " + string.Join(",", got) + " of " + Crew.Count);
        /// <summary>The ghost sits quietly, so a check isn't at the mercy of what it feels like doing.</summary>
        static void Calm() { Switch(Host); M.Brain.Mood = Mood.Resting; Set(M.Brain, "modeTime", 1e7f); }
        static void Kill(Box b) { var id = IdOf(b); Switch(Host); Call(M, "Emit", new Fx { K = Msg.Dead, A = id }); Run(.3f); }
        static string Said(Box b) { Switch(b); return Get<string>(App, "toast"); }
        static void Put(Item i, Vector3 at) { Switch(Host); i.Holder = -1; i.On = false; i.Pos = World.I.OnFloor(at.x, at.z, .02f); Call(M, "SendItem", i); Run(.3f); }
        static void LampOn(int lamp) { Switch(Host); Call(M, "Emit", new Fx { K = Msg.Power, A = 1, W = 1 }); Call(M, "Emit", new Fx { K = Msg.LightSet, A = lamp, B = 1, W = 1 }); Run(.5f); }

        static void TheDead()
        {
            MakeHost("Ana"); Join("Ben"); Join("Cat"); Drive(1, 12); Calm();
            Box ana = Crew[0], ben = Crew[1];
            var lamp = World.I.Lights[0]; var room = lamp.Room; var mid = new Vector3(room.CX, 0, room.CZ);
            var candle = M.Items.First(i => i.Kind == Gear.Candle); Put(candle, mid);

            // ---------- the living have no such buttons ----------
            Teleport(ana, mid + new Vector3(.4f, 0, -.8f)); Switch(ana); M.AskStir(DeadStir.Move, 0); var none = Seeing(6, () => Sounding("veil_stir") || Sounding("veil_sigh")); Check(none.Count == 0, "a living player stirred the house");

            // ---------- dying ----------
            Kill(ben); Run(1f); Switch(ben); Check(P.Dead, "Ben isn't dead"); Check(M.StirsLeft == Veil.Charges && M.StirWait > 5, "Ben wasn't told what he has: " + M.StirsLeft + " " + M.StirWait);
            Teleport(ben, mid + new Vector3(0, 0, -.9f)); LookAt(ben, new Vector3(mid.x, .1f, mid.z)); Tap(ben, p => p.buttonWest); Check(Said(ben) == "Not yet.", "a stir straight after dying: " + Said(ben));
            Run(12f); Calm();

            // ---------- X rocks something ----------
            Switch(Host); var where = candle.View.transform.position; var readings = (M.Brain.Emf(new P(mid.x, mid.z)), M.Prints.Count);
            Teleport(ben, mid + new Vector3(0, 0, -.9f)); LookAt(ben, new Vector3(mid.x, .1f, mid.z)); Tap(ben, p => p.buttonWest, 0);
            bool rocked = false; var heard = Seeing(6.5f, () => { if (M.Items[candle.Id].View.GetComponent<Rocking>()) rocked = true; return Sounding("veil_stir"); }); Everyone(heard, "the candle rocking"); Check(rocked, "nothing rocked");
            Run(2f); foreach (var b in Crew) { Switch(b); Check((M.Items[candle.Id].View.transform.position - where).magnitude < .01f && M.Items[candle.Id].Holder < 0, b.Name + ": the candle moved for good"); }
            Switch(Host); Check(readings == (M.Brain.Emf(new P(mid.x, mid.z)), M.Prints.Count), "a stir left a reading behind");
            Switch(ben); Check(M.StirsLeft == Veil.Charges - 1, "Ben's count: " + M.StirsLeft); Switch(ana); Check(M.StirsLeft == 0, "the living have no count");
            Tap(ben, p => p.buttonWest); Check(Said(ben) == "Not yet.", "two in a row: " + Said(ben));

            // ---------- Y breathes on whoever is near ----------
            Run(Veil.Rest); Calm(); Teleport(ana, mid + new Vector3(1.2f, 0, -.9f)); Teleport(ben, mid + new Vector3(.6f, 0, -.9f)); Run(.3f);
            Switch(Host); var cold = M.Brain.Temperature(new P(mid.x + 1.2f, mid.z - .9f), true);
            Tap(ben, p => p.buttonNorth, 0); Everyone(Seeing(6.5f, () => Sounding("veil_sigh")), "the breath");
            Switch(Host); Check(Math.Abs(M.Brain.Temperature(new P(mid.x + 1.2f, mid.z - .9f), true) - cold) < 2, "a breath changed the temperature");

            // ---------- RT blinks the room's light, and it comes back ----------
            Run(Veil.Rest); Calm(); LampOn(0); Teleport(ben, mid + new Vector3(.3f, 0, -.5f));
            Tap(ben, p => p.rightTrigger, 0); var dipped = new List<string>(); var low = Seeing(6.5f, () => World.I.Lights[0].Blink > 0 && World.I.Lights[0].Level < .5f); Everyone(low, "the light dipping");
            Run(1f); foreach (var b in Crew) { Switch(b); Check(World.I.Lights[0].On && World.I.Lights[0].Level > 2, b.Name + ": the light didn't come back: " + World.I.Lights[0].Level); }

            // ---------- not during a hunt, and one on its way is dropped ----------
            Switch(ben); Check(M.StirsLeft <= 1, "three charges: " + M.StirsLeft);
            Run(Veil.Recharge); Calm(); Switch(ben); int had = M.StirsLeft; Check(had >= 1, "nothing came back after a minute");
            Teleport(ben, mid + new Vector3(0, 0, -.9f)); LookAt(ben, new Vector3(mid.x, .1f, mid.z)); Put(candle, mid); Tap(ben, p => p.buttonWest, 0);
            Switch(Host); M.Brain.Mood = Mood.Warning; Set(M.Brain, "modeTime", 8f); var quiet = Seeing(6, () => Sounding("veil_stir")); Check(quiet.Count == 0, "a stir went off over a hunt warning");
            Calm(); Run(.5f); Switch(ben); Check(M.StirsLeft == had, "the dropped one wasn't given back: " + M.StirsLeft + " of " + had);
            Switch(Host); M.Brain.Mood = Mood.Hunting; Set(M.Brain, "modeTime", 2f); Run(.1f); Tap(ben, p => p.buttonWest); Check(Said(ben).StartsWith("Not now"), "during a hunt: " + Said(ben)); Calm(); Run(1f);

            // ---------- nor right after something real ----------
            Run(Veil.Rest); Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Handprint, At = new P(mid.x, mid.z), Word = World.I.Doors[0].Def.name, Clue = true, Target = -1, Voice = -1 }); Run(.5f); Calm();
            Tap(ben, p => p.buttonWest); Check(Said(ben).StartsWith("Not now"), "right after a clue: " + Said(ben));

            // ---------- leaving and coming back refills nothing, and the count comes with them ----------
            Run(Veil.AfterSign + 1); Switch(ben); had = M.StirsLeft; Quit(ben); Run(.5f); Calm(); var again = Join("Ben"); Run(3f);
            Switch(again); Check(M.Running && !M.Me.Alive && P.Dead, "Ben didn't come back dead"); Check(M.StirsLeft >= had && M.StirsLeft <= Math.Min(Veil.Charges, had + 1), "came back with " + M.StirsLeft + ", had " + had);
            Agree("after the dead");
        }
    }
}
