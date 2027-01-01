// The object model: game objects, components, transforms, the frame loop and coroutines, behaving as Unity does where the game can tell.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection;
namespace UnityEngine
{
    /// <summary>Everything one running copy of the game has that a real console would: its objects, clock, pad and saved values.</summary>
    public sealed class Sim
    {
        public static Sim Cur;
        public string Name = "?";
        public readonly List<GameObject> Objects = new List<GameObject>();
        public readonly List<MonoBehaviour> Behaviours = new List<MonoBehaviour>();
        public readonly List<Object> Doomed = new List<Object>();
        public readonly List<(float at, Object what)> Later = new List<(float, Object)>();
        public readonly Dictionary<string, object> Prefs = new Dictionary<string, object>();
        public readonly List<string> Problems = new List<string>();
        public float time, unscaledTime, deltaTime, unscaledDeltaTime, timeScale = 1; public int frameCount;
        public System.Random Rng = new System.Random(1);
        public InputSystem.Gamepad Pad = new InputSystem.Gamepad(); public InputSystem.Keyboard Keys = new InputSystem.Keyboard(); public InputSystem.Mouse Mouse = new InputSystem.Mouse();
        public Light Sun; public float Volume = 1; public bool ListenerPaused; public CursorLockMode Cursor; public bool MicPlugged; public int MicAt;
        public Component Ground;
        public void Problem(string what) { Problems.Add("[" + Name + " f" + frameCount + "] " + what); }

        void Guard(Action a, object who) { try { a(); } catch (Exception e) { if (e is TargetInvocationException t && t.InnerException != null) e = t.InnerException; Problem(who.GetType().Name + ": " + e.GetType().Name + ": " + e.Message + "\n" + Trim(e.StackTrace)); } }
        static string Trim(string s) => string.Join("\n", (s ?? "").Split('\n').Where(l => !l.Contains("System.Reflection") && !l.Contains("RuntimeMethodHandle")).Take(7));

        public void Frame(float dt)
        {
            frameCount++; unscaledDeltaTime = dt; unscaledTime += dt; deltaTime = dt * timeScale; time += deltaTime;
            Pad.Latch(); Keys.Latch(); Mouse.Latch(); if (MicPlugged) MicAt += (int)(16000 * dt);
            var live = Behaviours.Where(b => !b.dead && b.gameObject.activeInHierarchy && b.enabled).ToArray();
            foreach (var b in live) if (!b.started && !b.dead) { b.started = true; Guard(() => b.Message("Start"), b); }
            foreach (var b in live) if (b.Runs) Guard(() => b.Message("Update"), b);
            foreach (var b in Behaviours.ToArray()) if (!b.dead && b.gameObject.activeInHierarchy) b.StepCoroutines(e => Guard(() => throw e, b));
            foreach (var b in Behaviours.ToArray().OrderBy(b => b.GetType().GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0)) if (b.Runs && b.started) Guard(() => b.Message("LateUpdate"), b);
            if (dt > 0) foreach (var b in Behaviours.ToArray()) if (b.Runs) Guard(() => b.Sound(dt), b);
            foreach (var b in Behaviours.ToArray()) if (b.Runs && b.started) Guard(() => b.Message("OnGUI"), b);
            for (int i = Later.Count - 1; i >= 0; i--) if (time >= Later[i].at) { var o = Later[i].what; Later.RemoveAt(i); Object.Kill(o); }
            Flush();
        }
        public void Flush()
        {
            for (int guard = 0; Doomed.Count > 0 && guard < 100; guard++) { var d = Doomed.ToArray(); Doomed.Clear(); foreach (var o in d) Guard(() => Object.Kill(o), o); }
            Behaviours.RemoveAll(b => b.dead); Objects.RemoveAll(g => g.dead);
        }
    }

    public class DefaultExecutionOrder : Attribute { public int order { get; } public DefaultExecutionOrder(int order) { this.order = order; } }
    public class MissingReferenceException : Exception { public MissingReferenceException(string what) : base(what) { } }

    public class Object
    {
        internal bool dead; protected string objectName = "";
        public virtual string name { get { Alive(); return objectName; } set { Alive(); objectName = value; } }
        internal void Alive() { if (dead) throw new MissingReferenceException("The object of type '" + GetType().Name + "' (" + objectName + ") has been destroyed but you are still trying to access it."); }
        public static void Destroy(Object o, float t = 0) { if (ReferenceEquals(o, null) || o.dead) return; if (t > 0) Sim.Cur.Later.Add((Sim.Cur.time + t, o)); else Sim.Cur.Doomed.Add(o); }
        public static void DestroyImmediate(Object o) { if (ReferenceEquals(o, null)) return; Kill(o); }
        internal static void Kill(Object o)
        {
            if (o.dead) return;
            if (o is GameObject g)
            {
                foreach (var c in g.transform.children.ToArray()) Kill(c.gameObject);
                foreach (var c in g.components.ToArray()) if (!(c is Transform)) KillComponent(c);
                g.transform.Detach(); g.transform.dead = true; g.dead = true;
            }
            else if (o is Transform) throw new InvalidOperationException("Can't destroy a Transform");
            else if (o is Component c) { KillComponent(c); if (!c.go.dead) c.go.components.Remove(c); }
            else o.dead = true;
        }
        static void KillComponent(Component c)
        {
            if (c.dead) return;
            if (c is MonoBehaviour m) { m.StopAllCoroutines(); if (m.awake) try { m.Message("OnDestroy"); } catch (Exception e) { if (e is TargetInvocationException t && t.InnerException != null) e = t.InnerException; Sim.Cur.Problem(m.GetType().Name + ".OnDestroy: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); } }
            c.dead = true;
        }
        public static T Instantiate<T>(T original) where T : Object => original;
        public static void DontDestroyOnLoad(Object o) { }
        public static T[] FindObjectsByType<T>() where T : Object => Sim.Cur.Objects.Where(g => !g.dead).SelectMany(g => g.components).OfType<T>().Where(c => !c.dead).ToArray();
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null) && !o.dead;
        public static bool operator ==(Object a, Object b) { bool an = ReferenceEquals(a, null) || a.dead, bn = ReferenceEquals(b, null) || b.dead; return an && bn || ReferenceEquals(a, b); }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o); public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject => (T)Activator.CreateInstance(typeof(T)); }

    public class Component : Object
    {
        internal GameObject go;
        public Transform transform { get { Alive(); return go.tr; } }
        public GameObject gameObject { get { Alive(); return go; } }
        public T GetComponent<T>() { Alive(); return go.GetComponent<T>(); }
        public override string name { get => gameObject.name; set => gameObject.name = value; }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) { Alive(); return go.GetComponentsInChildren<T>(includeInactive); }
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
    }
    public class Behaviour : Component { bool on = true; public bool enabled { get { Alive(); return on; } set { Alive(); on = value; } } internal bool Runs => !dead && on && go.activeInHierarchy; }
    public class Coroutine { internal readonly Stack<IEnumerator> stack = new Stack<IEnumerator>(); internal float until, untilReal; internal bool done; }
    public class YieldInstruction { } public class WaitForSeconds : YieldInstruction { internal float s; public WaitForSeconds(float s) { this.s = s; } } public class WaitForSecondsRealtime : YieldInstruction { internal float s; public WaitForSecondsRealtime(float s) { this.s = s; } } public class AsyncOperation : YieldInstruction { }

    public class MonoBehaviour : Behaviour
    {
        public bool useGUILayout;
        internal bool awake, started; readonly List<Coroutine> running = new List<Coroutine>();
        static readonly Dictionary<(Type, string), MethodInfo> methods = new Dictionary<(Type, string), MethodInfo>();
        /// <summary>The sound card asking a playing source's filter for the next stretch: a clip of ones, as the game's carrier is.</summary>
        internal void Sound(float dt)
        {
            var type = GetType(); if (!filters.TryGetValue(type, out var f)) filters[type] = f = type.GetMethod("OnAudioFilterRead", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return; var source = GetComponent<AudioSource>(); if (source == null || !source.enabled || !source.isPlaying || Sim.Cur.ListenerPaused && !source.ignoreListenerPause) return;
            var data = new float[(int)Math.Round(AudioSettings.outputSampleRate * dt) * 2]; Array.Fill(data, 1f); f.Invoke(this, new object[] { data, 2 });
        }
        static readonly Dictionary<Type, MethodInfo> filters = new Dictionary<Type, MethodInfo>();
        internal void Message(string name)
        {
            var key = (GetType(), name);
            if (!methods.TryGetValue(key, out var m)) { for (var t = GetType(); t != null && t != typeof(MonoBehaviour) && m == null; t = t.BaseType) m = t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, name == "OnApplicationFocus" ? new[] { typeof(bool) } : Type.EmptyTypes, null); methods[key] = m; }
            if (m == null) return;
            var result = m.Invoke(this, null); if (result is IEnumerator e) StartCoroutine(e);
        }
        public Coroutine StartCoroutine(IEnumerator e)
        {
            Alive(); if (!go.activeInHierarchy) throw new InvalidOperationException("Coroutine couldn't be started because the game object '" + go.name + "' is inactive!");
            var c = new Coroutine(); c.stack.Push(e); running.Add(c); Step(c); return c;
        }
        public void StopAllCoroutines() { foreach (var c in running) c.done = true; running.Clear(); }
        public void StopCoroutine(Coroutine c) { if (c == null) throw new ArgumentNullException("routine"); c.done = true; running.Remove(c); }
        void Step(Coroutine c)
        {
            var sim = Sim.Cur;
            while (c.stack.Count > 0 && !c.done)
            {
                var top = c.stack.Peek(); if (!top.MoveNext()) { c.stack.Pop(); continue; }
                var y = top.Current;
                if (y is IEnumerator nested) { c.stack.Push(nested); continue; }
                if (y is WaitForSeconds w) c.until = sim.time + w.s; else if (y is WaitForSecondsRealtime r) c.untilReal = sim.unscaledTime + r.s;
                return;
            }
            c.done = true; running.Remove(c);
        }
        internal void StepCoroutines(Action<Exception> error)
        {
            foreach (var c in running.ToArray())
            {
                if (c.done || Sim.Cur.time < c.until || Sim.Cur.unscaledTime < c.untilReal) continue;
                try { Step(c); } catch (Exception e) { c.done = true; running.Remove(c); error(e); }
                if (dead) return;
            }
        }
        internal void Deactivated() => StopAllCoroutines();
    }

    public class GameObject : Object
    {
        internal readonly List<Component> components = new List<Component>(); internal Transform tr; bool self = true; public int layer; string tagName = "Untagged";
        public string tag { get { Alive(); return tagName; } set { Alive(); tagName = value; } }
        public GameObject() : this("New Game Object") { }
        public GameObject(string n) { objectName = n; tr = new Transform { go = this }; components.Add(tr); Sim.Cur.Objects.Add(this); }
        public Transform transform { get { Alive(); return tr; } }
        public bool activeSelf { get { Alive(); return self; } }
        public bool activeInHierarchy { get { for (var t = tr; t != null; t = t.up_) if (!t.go.self) return false; return true; } }
        public void SetActive(bool b)
        {
            Alive(); if (self == b) return; self = b;
            foreach (var m in Below(this).SelectMany(g => g.components).OfType<MonoBehaviour>().ToArray()) if (b) Wake(m); else m.Deactivated();
        }
        static IEnumerable<GameObject> Below(GameObject g) { yield return g; foreach (var c in g.tr.children) foreach (var x in Below(c.go)) yield return x; }
        static void Wake(MonoBehaviour m) { if (m.awake || !m.go.activeInHierarchy) return; m.awake = true; m.Message("Awake"); m.Message("OnEnable"); }
        public T AddComponent<T>() where T : Component
        {
            Alive(); var c = (T)Activator.CreateInstance(typeof(T)); c.go = this; components.Add(c);
            if (c is TextMesh && GetComponent<MeshRenderer>() == null) AddComponent<MeshRenderer>();
            if (c is BoxCollider box) { var mf = GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) { box.center = mf.sharedMesh.bounds.center; box.size = mf.sharedMesh.bounds.size; } }
            if (c is MonoBehaviour m) { Sim.Cur.Behaviours.Add(m); try { Wake(m); } catch (TargetInvocationException e) { Sim.Cur.Problem(typeof(T).Name + ".Awake: " + e.InnerException); } }
            return c;
        }
        public T GetComponent<T>() { Alive(); foreach (var c in components) if (!c.dead && c is T t) return t; return default; }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false)
        {
            Alive(); var found = new List<T>(); void Walk(GameObject g) { if (!includeInactive && !g.self) return; foreach (var c in g.components) if (!c.dead && c is T t) found.Add(t); foreach (var k in g.tr.children) Walk(k.go); }
            Walk(this); return found.ToArray();
        }
        public static GameObject CreatePrimitive(PrimitiveType t)
        {
            var g = new GameObject(t.ToString()); g.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = t.ToString(), bounds = new Bounds(Vector3.zero, t == PrimitiveType.Quad ? new Vector3(1, 1, .001f) : Vector3.one) }; g.AddComponent<MeshRenderer>().sharedMaterial = new Material((Material)null);
            if (t == PrimitiveType.Quad) g.AddComponent<MeshCollider>(); else g.AddComponent<BoxCollider>(); return g;
        }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class Transform : Component, IEnumerable
    {
        internal Transform up_; internal readonly List<Transform> children = new List<Transform>();
        Vector3 lp; Quaternion lr = Quaternion.identity; Vector3 ls = Vector3.one;
        static void Finite(Vector3 v, string what) { if (float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z)) throw new InvalidOperationException("transform." + what + " was given " + v); }
        public Vector3 localPosition { get { Alive(); return lp; } set { Alive(); Finite(value, "position"); lp = value; } }
        public Quaternion localRotation { get { Alive(); return lr; } set { Alive(); Finite(new Vector3(value.x, value.y, value.z), "rotation"); lr = value; } }
        public Vector3 localScale { get { Alive(); return ls; } set { Alive(); Finite(value, "scale"); ls = value; } }
        public Vector3 position { get { Alive(); return up_ == null ? lp : up_.TransformPoint(lp); } set { Alive(); Finite(value, "position"); lp = up_ == null ? value : up_.InverseTransformPoint(value); } }
        public Quaternion rotation { get { Alive(); return up_ == null ? lr : up_.rotation * lr; } set { Alive(); Finite(new Vector3(value.x, value.y, value.z), "rotation"); lr = up_ == null ? value : up_.rotation.Inverse * value; } }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value.x, value.y, value.z); }
        public Vector3 forward => rotation * Vector3.forward; public Vector3 right => rotation * Vector3.right; public Vector3 up => rotation * Vector3.up;
        public Transform parent { get { Alive(); return up_; } }
        public int childCount { get { Alive(); return children.Count; } }
        public Transform GetChild(int index) { Alive(); return children[index]; }
        public void SetParent(Transform p, bool worldPositionStays = true)
        {
            Alive(); if (p != null) p.Alive(); var at = position; var rot = rotation;
            Detach(); up_ = ReferenceEquals(p, null) ? null : p; if (up_ != null) up_.children.Add(this);
            if (worldPositionStays) { position = at; rotation = rot; }
        }
        internal void Detach() { up_?.children.Remove(this); up_ = null; }
        static Vector3 Mul(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public Vector3 TransformPoint(Vector3 v) { Alive(); var p = lr * Mul(v, ls) + lp; return up_ == null ? p : up_.TransformPoint(p); }
        public Vector3 InverseTransformPoint(Vector3 v) { Alive(); if (up_ != null) v = up_.InverseTransformPoint(v); var p = lr.Inverse * (v - lp); return new Vector3(ls.x == 0 ? 0 : p.x / ls.x, ls.y == 0 ? 0 : p.y / ls.y, ls.z == 0 ? 0 : p.z / ls.z); }
        public Vector3 InverseTransformDirection(Vector3 v) => rotation.Inverse * v;
        public void Rotate(float x, float y, float z) { Alive(); lr = lr * Quaternion.Euler(x, y, z); }
        public Transform Find(string n) { Alive(); return children.FirstOrDefault(c => c.go.name == n); }
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public IEnumerator GetEnumerator() { Alive(); return children.ToArray().GetEnumerator(); }
    }
}
