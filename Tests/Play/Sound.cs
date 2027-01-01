// What is heard: the room round you, the static, the insects outside and the music of a hunt, on a joiner's console.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void Hearing()
        {
            MakeHost("Ana"); Join("Ben"); var ben = Crew[1];
            Drive(0, Enumerable.Range(300, 4000).First(s => JobSetup.Forecast(s) == WeatherKind.Clear));
            AudioReverbZone Zone() { Switch(ben); return UnityEngine.Object.FindObjectsByType<AudioReverbZone>().Single(); }
            AudioSource Score(string name) { Switch(ben); return Get<AudioSource>(UnityEngine.Object.FindObjectsByType<HuntScore>().Single(), name); }
            List<AudioSource> Insects() { Switch(ben); return UnityEngine.Object.FindObjectsByType<AudioSource>().Where(a => a.clip != null && a.clip.name.StartsWith("insect_")).ToList(); }
            Vector3 Room(string name) { var r = World.I.House.rooms.First(q => q.name == name); return new Vector3(r.CX, r.FloorAt(r.CZ), r.CZ); }

            // out in the yard: dry, and the insects singing
            Switch(ben); Teleport(ben, new Vector3(0, 0, -8)); Run(3f);
            Check(!Zone().enabled, "an echo out of doors");
            Check(Insects().Count >= 5 && Insects().Any(a => a.isPlaying && a.volume > .02f), "no insects on a clear night");
            Switch(ben); Check(Homestead.Step(P.transform.position).StartsWith("step_grass"), "the yard is not grass: " + Homestead.Step(P.transform.position));

            // indoors each room answers differently
            Switch(ben); Teleport(ben, Room("Living Room")); Run(1.5f); var living = Zone().decayTime; Check(Zone().enabled && living > .3f && living < 1.2f, "the living room's echo: " + living);
            Switch(ben); Check(Homestead.Step(new Vector3(3, 0, 2.5f)).StartsWith("step_rug"), "the rug is silent boards");
            Switch(ben); Teleport(ben, Room("Bathroom")); Run(1.5f); var bath = Zone().decayTime;
            Switch(ben); Teleport(ben, Room("Cellar")); Run(1.5f); var cellar = Zone().decayTime;
            Check(bath > living * 1.3f && cellar > bath, $"echo times: living {living}, bathroom {bath}, cellar {cellar}");

            // the reader hisses
            var emf = Find(Gear.Emf, x => x.Holder < 0); Check(Take(ben, emf.Id), "no EMF reader"); Run(.3f); Equip(ben, emf.Id); RT(ben); Run(.4f);
            Switch(ben); Teleport(ben, Room("Living Room")); Run(.5f);
            var hiss = Get<AudioSource>(ItemOn(ben, emf.Id).View, "hiss"); Check(hiss != null && hiss.volume == 0, "static with nothing to read");
            for (int n = 0; n < 20; n++) { Switch(Host); M.Brain.Pos = M.Brain.Nav.Nearest(new P(3, 2.5f)); Call(M.Brain, "Disturb", new P(3, 2.5f)); M.Brain.Events.Add(new Happening { Act = Act.Throw, At = new P(3, 2.5f) }); Run(.3f); Switch(ben); if (ItemOn(ben, emf.Id).View.EmfNow >= 2) break; }
            Run(.3f); Switch(ben); Check(ItemOn(ben, emf.Id).View.EmfNow < 2 || hiss.volume > 0, "the reader reads and stays silent");

            // a hunt: music and heart that follow how close it is
            Switch(ben); Check(Score("rush").volume == 0 && !Score("rush").isPlaying, "hunt music before a hunt");
            StartHunt(1f);
            void Keep(Vector3 at, float seconds) { for (float t = 0; t < seconds; t += .1f) { PutGhost(at); Run(.1f); } }
            var far = Room("Bedroom"); var near = Room("Living Room") + new Vector3(1.2f, 0, 0);
            Keep(far, 3f); Switch(ben); Check(P.Dead == false, "Ben died early"); Switch(Host); Check(M.Hunting, "no hunt");
            var quiet = Score("rush").volume; Check(Score("bed").isPlaying && Score("rush").isPlaying && quiet > 0 && Score("peak").volume < .02f, "the hunt is silent from across the house: " + quiet);
            Check(Insects().All(a => !a.isPlaying), "insects singing through a hunt");
            bool beat = false; float loudest = 0;
            for (int n = 0; n < 12; n++) { Keep(near, .25f); Switch(Host); if (!M.Hunting) break; beat |= Score("heart").isPlaying; loudest = Mathf.Max(loudest, Score("rush").volume + Score("peak").volume); }
            Check(beat, "no heartbeat in the hunt"); Check(loudest > quiet, $"no louder close up: {loudest} against {quiet}");
            Switch(ben); if (!P.Dead) { EndHunt(); Run(4f); Check(!Score("rush").isPlaying && !Score("bed").isPlaying && !Score("peak").isPlaying, "the music outlives the hunt"); }
        }
    }
}
