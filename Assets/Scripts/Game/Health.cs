using System;
using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using NetLink = Phasmo.Core.Net;
namespace Phasmo
{
    /// <summary>Puts trouble on the screen, because on a console there is no log to read and a failure is otherwise just black.
    /// It stands apart from the rest of the game and draws with the engine's own font, so it still works when nothing else loaded.
    /// Hold both sticks in for the readout: memory, frame rate, controller, mic, address and the last errors.</summary>
    public class Health : MonoBehaviour
    {
        public static readonly TroubleLog Log = new TroubleLog();
        static Health I;
        readonly System.Diagnostics.Stopwatch since = System.Diagnostics.Stopwatch.StartNew();
        bool asApp, accepted, dismissed, readout, latched, closedLastTime, settled; string lastStage = "", lastTrail = "", lastErrors = ""; long lastPeak; float stageIn, peekIn; static long peak; static int errorsSaved; float held, fps = 60, readyFor, fresh; int short_; GUIStyle st; Texture2D white; string report = "";
        double Now => since.Elapsed.TotalSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Watch()
        {
            if (I != null) return; var g = new GameObject("health"); DontDestroyOnLoad(g); I = g.AddComponent<Health>(); I.useGUILayout = false;
            Application.logMessageReceived += Heard; Application.lowMemory += RunningShort;
            // Left behind if the console closed the game before it finished loading, which shows no error of any kind.
            // Only this build's own trouble counts: a new one starts fresh. By the build's id, as the version number never changes.
            bool same = PlayerPrefs.GetString("safeFor", "") == Application.buildGUID;
            I.closedLastTime = same && PlayerPrefs.GetString("booting", "") == "1"; I.lastStage = PlayerPrefs.GetString("stage", ""); I.lastTrail = PlayerPrefs.GetString("trail", ""); I.lastErrors = PlayerPrefs.GetString("errors", ""); I.lastPeak = PlayerPrefs.GetInt("peak", 0);
            // A start that never settled down means the console closed the game, so this one asks less of it.
            Plan = StartPlan.Next(same ? PlayerPrefs.GetInt("safe", 0) : 0, same ? PlayerPrefs.GetString("off", "") : "", I.closedLastTime, same ? PlayerPrefs.GetString("during", "") : ""); Safe = Plan.Safe;
            Memory(out _, out long limit); I.asApp = TroubleLog.RunningAsApp(limit); peak = 0; errorsSaved = 0;
            // Nothing is written over while a screen is waiting to be read, so closing there and starting again shows the same one.
            if (!Holding) Mark();
        }
        /// <summary>From here on, a start that never settles is counted against the console.</summary>
        static void Mark()
        {
            PlayerPrefs.SetString("safeFor", Application.buildGUID); PlayerPrefs.SetInt("safe", Safe); PlayerPrefs.SetString("off", Plan.Saved); PlayerPrefs.SetString("during", "");
            PlayerPrefs.SetString("trail", ""); PlayerPrefs.SetString("errors", ""); PlayerPrefs.SetInt("peak", 0); PlayerPrefs.SetString("booting", "1"); Stage("starting");
        }

        /// <summary>The first and second half of starting up got to their ends.</summary>
        public static void Woke() => Log.Woke = true;
        public static void Ready() { Log.Ready = true; Stage("showing the first screen"); }
        /// <summary>0 for the full picture; 1 or 2 after the game was closed on the way up.</summary>
        public static int Safe;
        public static StartPlan Plan = new StartPlan();
        /// <summary>Written down at once, so it is still there if the console closes the game the next moment.</summary>
        public static void Stage(string what)
        {
            var line = Step(what);
            var trail = PlayerPrefs.GetString("trail", ""); var lines = (trail.Length > 0 ? trail + "\n" : "") + line; var all = lines.Split('\n');
            PlayerPrefs.SetString("trail", all.Length > Trail ? string.Join("\n", all, all.Length - Trail, Trail) : lines); PlayerPrefs.Save();
        }
        const int Trail = 10;
        /// <summary>Like <see cref="Stage"/> for the many small steps, which would crowd the others off the list.</summary>
        public static string Step(string what)
        {
            Memory(out long used, out long limit); Peak(used);
            var line = what + (limit > 0 ? ", using " + (used >> 20) + " of " + (limit >> 20) + " MB" : "") + (I != null ? ", at " + (int)I.Now + " s" : "");
            PlayerPrefs.SetString("stage", line); PlayerPrefs.SetInt("peak", (int)(peak >> 20)); PlayerPrefs.Save(); return line;
        }
        static void Peak(long used) { if (used > peak) peak = used; }
        /// <summary>A heavy part of the picture is about to come on. If the game closes now, the next start leaves it off.</summary>
        public static void Turning(string part) { PlayerPrefs.SetString("during", part); Stage("turning on " + part); }
        public static void Turned() { PlayerPrefs.SetString("during", ""); PlayerPrefs.Save(); }
        /// <summary>Don't load the house yet: there is something to read first.</summary>
        public static bool Holding => I != null && (I.asApp || I.closedLastTime) && !I.accepted;

        static void Heard(string condition, string stack, LogType type)
        {
            if (I == null || type == LogType.Log || type == LogType.Warning) return;
            bool crash = type != LogType.Error; var text = TroubleLog.Line(condition);
            if (crash) { var at = TroubleLog.Line(stack); if (at.Length > 0) text = (text.Length > 110 ? text.Substring(0, 110) : text) + "  @ " + at; }
            int before = Log.Entries.Count; Log.Add(text, crash, I.Now);
            // The first few are kept for the next start, in case this one doesn't get to show them.
            if (Log.Entries.Count > before && errorsSaved < 4) { errorsSaved++; var old = PlayerPrefs.GetString("errors", ""); PlayerPrefs.SetString("errors", (old.Length > 0 ? old + "\n" : "") + text); PlayerPrefs.Save(); }
        }
        static void RunningShort() { if (I == null) return; I.short_++; Stage("the console said memory is running low"); Log.Add("The console said memory is running low.", false, I.Now); Resources.UnloadUnusedAssets(); }

        /// <summary>How much this process is using and may use, in bytes. Zeroes where the console can't say.</summary>
        static void Memory(out long used, out long limit)
        {
            used = limit = 0;
#if ENABLE_WINMD_SUPPORT
            try { used = (long)global::Windows.System.MemoryManager.AppMemoryUsage; limit = (long)global::Windows.System.MemoryManager.AppMemoryUsageLimit; }
            catch (Exception e) { Debug.LogWarning("Memory figures unavailable: " + e.Message); }
#endif
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (dt > 0) fps = Mathf.Lerp(fps, 1 / dt, .05f); if (Log.Ready) readyFor += dt;
            if ((peekIn -= dt) <= 0) { peekIn = .5f; Memory(out long used, out _); Peak(used); }
            if (Log.Ready && !Holding && !settled && !Warmup.Busy && (stageIn -= dt) <= 0)
            {
                stageIn = 2;
                if (readyFor < 20) Step("running for " + (int)readyFor + " seconds");
                else { settled = true; PlayerPrefs.SetString("booting", ""); PlayerPrefs.Save(); }
            }
            var g = Gamepad.current; if (g == null) { held = 0; return; }
            if (g.buttonSouth.wasPressedThisFrame) { if (Holding) { accepted = true; Mark(); } else if (Log.BootFailed(Now)) dismissed = true; }
            bool both = g.leftStickButton.isPressed && g.rightStickButton.isPressed;
            if (!both) { held = 0; latched = false; }
            else if (!latched && (held += dt) > 1) { latched = true; readout = !readout; fresh = 0; }
            if (readout && (fresh -= dt) <= 0) { fresh = .5f; report = Report(); }
        }

        string Device()
        {
            return "PHANTOMIA " + Application.version + "   Unity " + Application.unityVersion + "\n" +
                SystemInfo.deviceModel + "   " + SystemInfo.operatingSystem + "\n" +
                SystemInfo.graphicsDeviceName + "   " + SystemInfo.graphicsDeviceType + "   shader " + SystemInfo.graphicsShaderLevel + (SystemInfo.supportsComputeShaders ? "" : "   NO COMPUTE SHADERS") + "\n" +
                "Picture " + Screen.width + " x " + Screen.height + MemoryLine();
        }
        string MemoryLine()
        {
            Memory(out long used, out long limit); if (limit <= 0) return "   memory unknown";
            Peak(used); return "   memory " + (used >> 20) + " of " + (limit >> 20) + " MB, most " + (peak >> 20) + (short_ > 0 ? "   low-memory warnings " + short_ : "");
        }
        string Report()
        {
            var v = VoiceChat.I; var mics = Microphone.devices;
            var s = Device() + "\nFrames a second " + Mathf.RoundToInt(fps) + "\nController " + (Gamepad.current != null ? "connected" : "none") +
                "\nMicrophones " + mics.Length + (mics.Length > 0 ? " (" + string.Join(", ", mics) + ")" : "") + "   " + (v == null ? "voice never started" : v.MicOk ? v.Listening ? "working, understands words" : "working, no word recognition" : v.Problem) +
                "\nThis console's address " + NetLink.LocalAddress() + "   UDP port " + NetLink.Port + "\nThis start: " + Plan.Describe() + (Warmup.Busy ? ", still coming on" : "") +
                "\n" + PlayerPrefs.GetString("trail", "") + "\n\n" + Problems();
            return s;
        }
        string Problems()
        {
            if (Log.Entries.Count == 0) return "No errors so far.";
            var s = "Errors:"; foreach (var e in Log.Entries) s += "\n" + (e.Count > 1 ? "x" + e.Count + "  " : "") + e.Text;
            return s;
        }

        // ---------- drawing, on a 1920 x 1080 page inside the television's safe area ----------
        void Box(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), white); GUI.color = Color.white; }
        void Say(string text, float x, float y, float w, float h, int size, Color c) { st.fontSize = size; st.normal.textColor = c; GUI.Label(new Rect(x, y, w, h), text, st); }
        void Prepare()
        {
            if (st == null) { st = new GUIStyle { wordWrap = true }; white = Texture2D.whiteTexture; }
            GUI.depth = -1000; float k = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f); GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * k) / 2, (Screen.height - 1080 * k) / 2, 0), Quaternion.identity, new Vector3(k, k, 1));
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (Holding && !asApp)
            {
                // Everything worth knowing on one page, so one photograph is enough.
                Prepare();
                Box(-400, -200, 2720, 1480, Color.black);
                var pale = new Color(.93f, .91f, .85f); var warm = new Color(1, .42f, .34f);
                Say("PHANTOMIA closed last time", 120, 40, 1680, 70, 50, warm);
                Say("Take a photo of this whole screen. Then press A to carry on.", 120, 110, 1680, 45, 30, pale);
                Say("It got as far as: " + lastStage, 120, 165, 1680, 80, 30, Color.white);
                Say(lastTrail + (lastPeak > 0 ? "\nMost memory seen: " + lastPeak + " MB" : ""), 120, 250, 1680, 350, 24, pale);
                Say(lastErrors.Length > 0 ? "Errors:\n" + lastErrors : "No errors were reported before it closed.", 120, 610, 1680, 200, 24, pale);
                Say("This start: " + Plan.Describe() + "\n" + Device(), 120, 830, 1680, 200, 24, pale);
                return;
            }
            double now = Now; bool failed = !dismissed && Log.BootFailed(now); var stuck = Log.Repeating(now); var note = Log.Note(now);
            bool lastTime = closedLastTime && readyFor > 0 && readyFor < 20;
            if (!failed && !Holding && !readout && stuck == null && note == null && !lastTime) return;
            Prepare();
            var white_ = new Color(.93f, .91f, .85f); var red = new Color(1, .42f, .34f);
            if (failed || Holding) Box(-400, -200, 2720, 1480, Color.black);
            if (failed)
            {
                Say("PHANTOMIA couldn't finish starting", 160, 90, 1600, 90, 60, red);
                Say("Take a photo of this screen. Then check in Dev Home that PHANTOMIA's App type is Game, and start it again. A hides this and carries on.", 160, 200, 1600, 90, 30, white_);
                Say("It got as far as: " + PlayerPrefs.GetString("stage", "") + "\n\n" + Problems(), 160, 310, 1600, 470, 28, white_); Say(Device(), 160, 800, 1600, 200, 26, white_);
            }
            else if (Holding)
            {
                Say("PHANTOMIA is running as an app, not a game", 160, 180, 1600, 90, 56, red);
                Say("The Xbox gives an app 1 GB of memory, which is not enough for the house.\n\nClose PHANTOMIA. In Dev Home, highlight it, press View, choose View details, set App type to Game, and start it again. It can be reset after each install.\n\nPress A to try anyway.", 160, 320, 1600, 500, 34, white_);
                Say(Device(), 160, 850, 1600, 160, 24, white_);
            }
            else if (readout)
            {
                Box(60, 40, 1800, 1000, new Color(0, 0, 0, .9f)); Say(report, 96, 60, 1730, 910, 23, white_); Say("Hold both sticks in to close this.", 96, 975, 1000, 40, 26, red);
            }
            else if (stuck != null) { Box(96, 54, 1100, 110, new Color(0, 0, 0, .85f)); Say("Something keeps going wrong. Hold both sticks in to see it.\n" + stuck.Text, 112, 62, 1070, 96, 26, red); }
            else if (note != null) { Box(96, 54, 820, 44, new Color(0, 0, 0, .7f)); Say("Something went wrong. Hold both sticks in to see it.", 112, 60, 800, 36, 26, white_); }
            else { Box(96, 54, 1500, 80, new Color(0, 0, 0, .8f)); Say("Last time the game closed while it was loading. Check that its App type in Dev Home is Game.", 112, 62, 1470, 70, 26, white_); }
            GUI.matrix = Matrix4x4.identity; GUI.color = Color.white;
        }
    }
}
