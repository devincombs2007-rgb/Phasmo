// Several consoles in one process. Each keeps its own copy of every static in the game, swapped in while it runs.
using System; using System.Collections.Generic; using System.Linq; using System.Net; using System.Reflection; using System.Runtime.CompilerServices;
using Phasmo; using Phasmo.Core; using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Harness
{
    /// <summary>The home network, in memory. Packets arrive at the receiver's next look; some can be lost.</summary>
    public sealed class Hub
    {
        public double Now; public double Loss; readonly System.Random rng = new System.Random(5);
        readonly List<Link> links = new List<Link>();
        public Link Open(string ip, int port) { var l = new Link(this, new IPEndPoint(IPAddress.Parse(ip), port)); links.Add(l); return l; }
        public sealed class Link : ILink
        {
            readonly Hub hub; public readonly IPEndPoint At; public bool Unplugged, Closed; readonly Queue<(byte[], IPEndPoint)> inbox = new Queue<(byte[], IPEndPoint)>();
            public Link(Hub h, IPEndPoint at) { hub = h; At = at; }
            public int Port => At.Port;
            public void Send(byte[] d, IPEndPoint to)
            {
                if (Unplugged || Closed || hub.Loss > 0 && hub.rng.NextDouble() < hub.Loss) return;
                foreach (var l in hub.links) if (l != this && !l.Closed && !l.Unplugged && (to.Address.Equals(IPAddress.Broadcast) || l.At.Address.Equals(to.Address)) && l.At.Port == to.Port) l.inbox.Enqueue(((byte[])d.Clone(), At));
            }
            public int Receive(byte[] into, out IPEndPoint from) { from = null; if (inbox.Count == 0 || Unplugged) return -1; var (d, f) = inbox.Dequeue(); from = f; d.CopyTo(into, 0); return d.Length; }
            public void Dispose() => Closed = true;
        }
    }

    public sealed class Box
    {
        public readonly string Name; public readonly int Number; public readonly Sim Sim; internal object[] Statics; public Hub.Link Link;
        public Box(string name, int number) { Name = name; Number = number; Sim = new Sim { Name = name, Rng = new System.Random(100 + number) }; }
    }

    public static partial class Rig
    {
        public const float Dt = .05f;
        public static Hub Net; public static readonly List<Box> Boxes = new List<Box>(); static Box cur;
        static FieldInfo[] fields; static object[] pristine;

        static void Collect()
        {
            if (fields != null) return;
            var types = typeof(Match).Assembly.GetTypes().Where(t => t.Namespace != null && t.Namespace.StartsWith("Phasmo") && !t.ContainsGenericParameters && !t.Name.Contains("<")).ToArray();
            Sim.Cur = new Sim { Name = "setup" };
            foreach (var t in types) RuntimeHelpers.RunClassConstructor(t.TypeHandle);
            fields = types.SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).Where(f => !f.IsLiteral && !f.IsInitOnly && !f.Name.Contains("<>")).ToArray();
            pristine = fields.Select(f => f.GetValue(null)).ToArray();
        }

        public static void Reset()
        {
            Collect(); foreach (var b in Boxes) b.Link?.Dispose(); Boxes.Clear(); cur = null; Net = new Hub();
            for (int i = 0; i < fields.Length; i++) fields[i].SetValue(null, pristine[i]);
        }

        public static void Switch(Box b)
        {
            if (cur == b) return;
            if (cur != null) for (int i = 0; i < fields.Length; i++) cur.Statics[i] = fields[i].GetValue(null);
            cur = b; Sim.Cur = b.Sim;
            for (int i = 0; i < fields.Length; i++) fields[i].SetValue(null, b.Statics[i]);
        }

        /// <summary>A console switched on: the app starts and we wait for the title.</summary>
        public static Box Boot(string name, bool welcomed = true, bool mic = false, bool tutorial = false, Action before = null)
        {
            var b = new Box(name, Boxes.Count); b.Statics = (object[])pristine.Clone();
            for (int i = 0; i < fields.Length; i++) if (fields[i].Name == "S" && fields[i].DeclaringType == typeof(Prefs)) b.Statics[i] = new Settings(); else if (fields[i].Name == "rules" && fields[i].DeclaringType == typeof(Mix)) b.Statics[i] = new SoundRules();
            Boxes.Add(b); b.Sim.Prefs["welcomed"] = welcomed ? 1 : 0; b.Sim.Prefs["name"] = name; b.Sim.Prefs["tutorial"] = tutorial ? 0 : 1; b.Sim.MicPlugged = mic;
            Switch(b); Warmup.BudgetMs = int.MaxValue; /* the house loads in one frame however slow this machine is; "trouble" tries it a model to a frame */ before?.Invoke(); var app = new GameObject("PHASMO").AddComponent<App>(); UnityEngine.Object.DontDestroyOnLoad(app.gameObject);
            Run(.5f);
            return b;
        }

        public static void Step()
        {
            Net.Now += Dt;
            foreach (var b in Boxes) { Switch(b); b.Sim.Frame(Dt); }
        }
        public static void Run(float seconds) { var was = cur; for (int i = 0, n = Math.Max(1, (int)Math.Round(seconds / Dt)); i < n; i++) Step(); if (was != null && Boxes.Contains(was)) Switch(was); }
        /// <summary>Runs until something is true, or gives up and says so.</summary>
        public static bool Until(Func<bool> done, float seconds, string what, Box on = null)
        {
            var was = on ?? cur;
            for (int i = 0, n = (int)(seconds / Dt); i <= n; i++) { if (was != null) Switch(was); if (done()) return true; Step(); }
            Fail("timed out waiting for " + what); if (was != null) Switch(was); return false;
        }

        public static readonly List<string> Failures = new List<string>(); public static string Stage = "";
        public static void Fail(string what) => Failures.Add(Stage + ": " + what);
        public static void Check(bool ok, string what) { if (!ok) Fail(what); }

        // ---------- poking at private things ----------
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static FieldInfo Field(Type t, string n) { for (; t != null; t = t.BaseType) { var f = t.GetField(n, Any | BindingFlags.DeclaredOnly); if (f != null) return f; } throw new MissingFieldException(n); }
        public static T Get<T>(object o, string name) => (T)Field(o.GetType(), name).GetValue(o);
        public static void Set(object o, string name, object value) => Field(o.GetType(), name).SetValue(o, value);
        public static object Call(object o, string name, params object[] args)
        {
            var m = o.GetType().GetMethods(Any).First(x => x.Name == name && x.GetParameters().Length == args.Length);
            try { return m.Invoke(o, args); } catch (TargetInvocationException e) { Sim.Cur.Problem(name + ": " + e.InnerException); return null; }
        }

        public static App App => App.I;
        public static Match M => Match.I;
        public static Player P => Player.I;
        public static string Page(Box b) { Switch(b); return Get<object>(App, "page").ToString(); }

        // ---------- hands on the pad ----------
        public static void Tap(Box b, Func<UnityEngine.InputSystem.Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> button, float after = .15f) { button(b.Sim.Pad).Tap(); Run(after); Switch(b); }
        public static void Hold(Box b, Func<UnityEngine.InputSystem.Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> button, float seconds) { button(b.Sim.Pad).Want = true; Run(seconds); button(b.Sim.Pad).Want = false; Run(.1f); Switch(b); }
        public static void A(Box b) => Tap(b, p => p.buttonSouth);
        public static void Bk(Box b) => Tap(b, p => p.buttonEast);
        public static void X(Box b) => Tap(b, p => p.buttonWest);
        public static void Y(Box b) => Tap(b, p => p.buttonNorth);
        public static void RT(Box b) => Tap(b, p => p.rightTrigger);
        public static void RB(Box b) => Tap(b, p => p.rightShoulder);
        public static void LB(Box b) => Tap(b, p => p.leftShoulder);
        public static void View(Box b) => Tap(b, p => p.selectButton);
        public static void Start(Box b) => Tap(b, p => p.startButton);
        public static void Up(Box b) => Tap(b, p => p.dpad.up);
        public static void Down(Box b) => Tap(b, p => p.dpad.down);
        public static void Left(Box b) => Tap(b, p => p.dpad.left);
        public static void Right(Box b) => Tap(b, p => p.dpad.right);

        /// <summary>Turns the head of whoever is playing on this console toward a spot.</summary>
        public static void LookAt(Box b, Vector3 at)
        {
            Switch(b); var p = P; at = OnFloor(at); var d = at - (p.transform.position + Vector3.up * World.HeadOut);
            p.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
            Set(p, "pitch", -(float)(Math.Asin(d.y / Math.Max(.001f, d.magnitude)) * 180 / Math.PI));
            var st = P; if (b.Sim.Pad.rightStick.Value.sqrMagnitude > 0) b.Sim.Pad.rightStick.Value = Vector2.zero;
            Call(st, "Update"); // puts the camera there before the next press
        }
        /// <summary>Scenarios give heights from the ground floor. Over the cellar, that means from the cellar's floor.</summary>
        public static Vector3 OnFloor(Vector3 at) { float floor = World.I == null ? 0 : World.I.House.FloorAt(at.x, at.z); if (floor < 0 && at.y >= 0) at.y += floor; return at; }
        public static void Teleport(Box b, Vector3 at)
        {
            Switch(b); var p = P; var c = p.GetComponent<CharacterController>(); p.transform.position = OnFloor(at); Run(.1f); Switch(b);
        }
        /// <summary>Stand a step from something, on the floor, and face it.</summary>
        public static void Approach(Box b, Vector3 target, Vector3 fromDirection, float distance = .9f)
        {
            Switch(b); var at = target + fromDirection.normalized * distance; at.y = 0; Teleport(b, at); LookAt(b, target);
        }
    }
}
