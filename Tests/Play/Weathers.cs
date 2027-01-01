// Cold nights and red ones: everyone sees and hears everyone's breath in a freeze, and a red sky reaches every screen.
using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static int Clouds(Box on) { Switch(on); return UnityEngine.Object.FindObjectsByType<MeshFilter>().Count(f => f.sharedMesh != null && f.sharedMesh.name == "breath" && f.gameObject.activeSelf); }
        static int Night(WeatherKind kind) => Enumerable.Range(1, 2000).First(s => JobSetup.Forecast(s) == kind);

        static void Cold()
        {
            MakeHost("Ana"); var ben = Join("Ben"); Drive(1, Night(WeatherKind.HardFreeze));
            var crew = Crew.ToList();
            foreach (var b in crew) { Switch(b); Check(M.Sky == WeatherKind.HardFreeze && M.OutdoorC < 0, b.Name + " didn't get the freeze"); Player.I.Place(new Vector3(40 + IdOf(b), 0, 40), 0); }
            var most = new int[crew.Count]; var heard = new bool[crew.Count];
            for (int i = 0; i < 60; i++)
            {
                Run(.2f);
                for (int k = 0; k < crew.Count; k++) { most[k] = System.Math.Max(most[k], Clouds(crew[k])); heard[k] |= Hears(crew[k], "exhale0") || Hears(crew[k], "exhale1") || Hears(crew[k], "exhale2"); }
            }
            for (int k = 0; k < crew.Count; k++) { Check(most[k] >= 1, crew[k].Name + " never saw a breath in a hard freeze"); Check(heard[k], crew[k].Name + " never heard a breath"); }
            // Two people, a breath every four seconds or so: over twelve seconds both clouds are up together now and then or one after another, never piling up
            Check(most.All(n => n <= crew.Count), "breath clouds are piling up");
        }

        static void RedNight()
        {
            MakeHost("Ana"); var ben = Join("Ben"); Drive(1, Night(WeatherKind.RedSky)); Run(3f);
            foreach (var b in Crew.ToList()) { Switch(b); Check(M.Sky == WeatherKind.RedSky, b.Name + " doesn't have the red sky"); }
            Switch(Host); Check(M.Brain.RedSky, "the ghost doesn't know the sky is red");
            Run(20f);
        }
    }
}
