// The trouble screens: the hold when the console runs it as an app, the readout on both sticks, and crash reports.
using System; using System.Linq; using System.Reflection; using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static object Watch(string method, params object[] args) => typeof(Health).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        static object TheHealth => typeof(Health).GetField("I", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        static void Sticks(Box b, bool on) { b.Sim.Pad.leftStickButton.Want = on; b.Sim.Pad.rightStickButton.Want = on; }

        static void Trouble()
        {
            var b = Boot("Ana", mic: true, before: () => { Watch("Watch"); Set(TheHealth, "asApp", true); });
            Run(2f); Switch(b); Check(Page(b) == "Boot" && Health.Holding, "run as an app, it should wait before loading the house");
            Check((string)b.Sim.Prefs["booting"] == "1", "no mark left while loading");
            A(b); Run(1.5f); Switch(b); Check(Page(b) == "Title" && !Health.Holding, "A should carry on loading, page is " + Page(b));
            Run(22f); Switch(b); Check((string)b.Sim.Prefs["booting"] == "", "running fine for a while but the mark stayed");

            // Closed on the way up: the next start says how far it got, waits, and asks less of the console.
            var again = Boot("Ben", mic: true, before: () => { Watch("Watch"); });
            Check(Health.Safe == 0, "a clean start should get the full picture");
            Run(20f); Switch(again); Check(!Warmup.Busy && (string)again.Sim.Prefs["during"] == "", "the picture never finished coming on");
            Check(World.I.GetComponentsInChildren<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>().All(p => p.timeSlicing && p.Drawn > 0), "a room mirror was never drawn");

            // Closed while one part of the picture was coming on: only that part is left off next time, and the photo says which.
            var third = Boot("Cat", mic: true, before: () => { PlayerPrefs.SetString("booting", "1"); PlayerPrefs.SetString("safeFor", Application.buildGUID); PlayerPrefs.SetString("during", StartPlan.Mirrors); PlayerPrefs.SetString("stage", "turning on room mirrors"); Watch("Watch"); });
            Check(Health.Holding && Health.Safe == 0 && !Health.Plan.Allows(StartPlan.Mirrors) && Health.Plan.Allows(StartPlan.Bounce), "only the part that was coming on should be left off: " + Health.Plan.Describe());
            Check((string)third.Sim.Prefs["stage"] == "turning on room mirrors", "the last run's notes were written over before they were read");
            A(third); Run(8f); Switch(third); Check(Page(third) == "Title", "a lighter start should carry on to the title");
            Check(World.I.GetComponentsInChildren<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>(true).All(p => !p.gameObject.activeSelf), "mirrors were left on though they had closed the game");

            var fresh = Boot("Eve", before: () => { PlayerPrefs.SetString("booting", "1"); PlayerPrefs.SetString("safeFor", "an older build"); PlayerPrefs.SetInt("safe", 2); Watch("Watch"); });
            Check(Health.Safe == 0 && !Health.Holding, "a new build should start with the full picture: " + Health.Plan.Describe());

            // A model to a frame still gets to the title.
            var slow = Boot("Dee", before: () => Warmup.BudgetMs = 0); Run(8f); Switch(slow); Check(Page(slow) == "Title", "loading a little at a time never finished, page is " + Page(slow));

            Sticks(b, true); Run(1.6f); Switch(b); Check(Get<bool>(TheHealth, "readout"), "both sticks should open the readout");
            var report = Get<string>(TheHealth, "report"); Check(report.Contains("Controller connected") && report.Contains("Headset") && report.Contains("UDP port 47777"), "readout: " + report);
            Run(1.5f); Switch(b); Check(Get<bool>(TheHealth, "readout"), "holding on should not toggle it straight back");
            Sticks(b, false); Run(.2f); Sticks(b, true); Run(1.6f); Sticks(b, false); Switch(b); Check(!Get<bool>(TheHealth, "readout"), "both sticks again should close it");

            for (int i = 0; i < TroubleLog.Burst; i++) Watch("Heard", "NullReferenceException: every frame", "at Somewhere.Update ()", LogType.Exception);
            Switch(b); Check(Health.Log.Repeating((double)TheHealth.GetType().GetProperty("Now", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(TheHealth)) != null, "a crash storm went unnoticed");
            Run(.3f);
        }
    }
}
