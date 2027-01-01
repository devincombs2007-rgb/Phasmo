using System.Collections;
using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace Phasmo
{
    /// <summary>
    /// Spreads the cost of starting over many frames, so the console never has to do it all at once. The house is loaded
    /// a few models to a frame, the heavy parts of the picture come on one at a time, and the room mirrors are drawn one
    /// after another instead of all in the same frame. Each step is written down first, so a photo of the next start's
    /// screen names the one that closed the game.
    /// </summary>
    public sealed class Warmup : MonoBehaviour
    {
        /// <summary>How long a frame of loading may take before the screen gets a turn.</summary>
        public static int BudgetMs = 50;
        const int Settle = 30, PerPart = 20, PerMirror = 8; const float PartSeconds = .4f;
        static Warmup I;
        readonly Queue<HDAdditionalReflectionData> mirrors = new Queue<HDAdditionalReflectionData>();
        bool running, done, drawing; int wait;

        static Warmup Get()
        {
            if (!I) { var g = new GameObject("warmup"); DontDestroyOnLoad(g); I = g.AddComponent<Warmup>(); }
            return I;
        }
        /// <summary>The picture is still coming on.</summary>
        public static bool Busy => I && I.running && !I.done;

        public static IEnumerable Load(MapInfo map)
        {
            var house = JsonUtility.FromJson<House>(Resources.Load<TextAsset>(map.Layout).text); var names = World.Models(house);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < names.Count; i++)
            {
                // Written down before each one, in case that is the last thing this process does.
                Health.Step("loading " + names[i] + " (" + (i + 1) + " of " + names.Count + ")");
                Art.Warm(names[i]);
                if (watch.ElapsedMilliseconds < BudgetMs) continue;
                yield return null; watch.Restart();
            }
        }

        /// <summary>A mirror waits its turn to be drawn.</summary>
        public static void Mirror(HDAdditionalReflectionData p) => Get().mirrors.Enqueue(p);

        public static void Begin() { var w = Get(); if (w.running) return; w.running = true; w.StartCoroutine(w.Ramp()); }

        IEnumerator Ramp()
        {
            Health.Stage("first frames of the house");
            for (int i = 0; i < Settle; i++) yield return null;
            foreach (var part in StartPlan.Parts)
            {
                if (!Health.Plan.Allows(part)) continue;
                Health.Turning(part);
                if (part == StartPlan.Mirrors) { drawing = true; while (mirrors.Count > 0) yield return null; }
                else if (App.I && App.I.Cam) Gfx.Part(App.I.Cam, part, true);
                float until = Time.unscaledTime + PartSeconds;
                for (int i = 0; i < PerPart || Time.unscaledTime < until; i++) yield return null;
                Health.Turned();
            }
            done = true; Health.Stage("full start done");
        }

        void Update()
        {
            // Nothing is drawn until the ramp reaches the mirrors. After that, new houses queue up here too.
            if (!drawing || mirrors.Count == 0 || --wait > 0) return;
            var p = mirrors.Dequeue(); if (!p) return; wait = PerMirror; p.RequestRenderNextUpdate();
        }
    }
}
