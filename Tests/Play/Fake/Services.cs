// Time, chance, saved values, files, the pad, the screen and the mic.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
namespace UnityEngine
{
    public static class Time
    {
        public static float deltaTime => Sim.Cur.deltaTime; public static float unscaledDeltaTime => Sim.Cur.unscaledDeltaTime; public static float time => Sim.Cur.time; public static float unscaledTime => Sim.Cur.unscaledTime; public static int frameCount => Sim.Cur.frameCount;
        public static float timeScale { get => Sim.Cur.timeScale; set => Sim.Cur.timeScale = value; }
    }
    public static class Random
    {
        static System.Random R => Sim.Cur.Rng;
        public static float Range(float a, float b) => a + (float)R.NextDouble() * (b - a); public static int Range(int a, int b) => b <= a ? a : R.Next(a, b);
        public static float value => (float)R.NextDouble();
        public static Vector3 onUnitSphere { get { while (true) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.magnitude > .01f && v.magnitude <= 1) return v.normalized; } } }
        public static Vector3 insideUnitSphere => onUnitSphere * value;
    }
    public static class Debug
    {
        public static void LogException(Exception e) => Sim.Cur.Problem("LogException: " + e);
        public static void Log(object o) { } public static void LogWarning(object o) => Sim.Cur.Problem("warning: " + o); public static void LogError(object o) => Sim.Cur.Problem("error: " + o);
    }
    public static class PlayerPrefs
    {
        static T Get<T>(string k, T d) => Sim.Cur.Prefs.TryGetValue(k, out var v) && v is T t ? t : d;
        public static float GetFloat(string s, float d) => Get(s, d); public static int GetInt(string s, int d) => Get(s, d); public static string GetString(string s, string d) => Get(s, d);
        public static void SetFloat(string s, float v) => Sim.Cur.Prefs[s] = v; public static void SetInt(string s, int v) => Sim.Cur.Prefs[s] = v; public static void SetString(string s, string v) => Sim.Cur.Prefs[s] = v ?? ""; public static void Save() { }
    }
    public class TextAsset : Object { public byte[] bytes; public string text => System.Text.Encoding.UTF8.GetString(bytes); }
    public static class JsonUtility { public static T FromJson<T>(string s) => JsonSerializer.Deserialize<T>(s, new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = false }); }
    public static class Resources
    { public static object UnloadUnusedAssets() => null;
        public static string Root;
        static readonly HashSet<string> materials = new HashSet<string>();
        static readonly Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
        static string File_(string path, params string[] ext) { foreach (var e in ext) { var f = Path.Combine(Root, path + e); if (File.Exists(f)) return f; } return null; }
        static byte[] Bytes(string f) { if (!files.TryGetValue(f, out var b)) files[f] = b = File.ReadAllBytes(f); return b; }
        public static T Load<T>(string p) where T : Object
        {
            var type = typeof(T); Object o = null;
            if (type == typeof(TextAsset)) { var f = File_(p, ".json", ".txt", ".bytes"); if (f != null) o = new TextAsset { bytes = Bytes(f) }; }
            else if (type == typeof(Font)) { if (File_(p, ".ttf", ".otf") != null) o = new Font { material = new Material((Material)null) }; }
            else if (type == typeof(Material))
            {
                if (materials.Count == 0) { foreach (var list in new[] { "materials.json", "materials_maps.json" }) { using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, list))); foreach (var m in d.RootElement.EnumerateObject()) materials.Add(m.Name); } foreach (var m in new[] { "fx_screen", "fx_rain", "fx_ash", "fx_orb", "fx_print", "fx_breath", "fx_flame", "fx_ember" }) materials.Add(m); }
                if (p.StartsWith("Mat/") && materials.Contains(p.Substring(4))) o = new Material((Material)null);
            }
            else if (type == typeof(AudioClip)) { var f = File_(p, ".wav", ".ogg"); if (f != null) o = new AudioClip { length = WavSeconds(Bytes(f)), channels = 1, frequency = 24000, samples = 24000 }; }
            else if (type == typeof(Cubemap)) { if (File_(p, ".hdr", ".exr", ".png") != null) o = new Cubemap(16, TextureFormat.RGBAHalf, false); }
            if (o == null) return null; o.name = Path.GetFileName(p); return (T)o;
        }
        static float WavSeconds(byte[] b) { if (b.Length < 44 || b[0] != 'R') return 1; int rate = BitConverter.ToInt32(b, 28); return rate > 0 ? (b.Length - 44f) / rate : 1; }
        public static void UnloadAsset(Object o) { }
    }
    public enum LogType { Error, Assert, Warning, Log, Exception } public static class SystemInfo { public static string deviceModel, operatingSystem, graphicsDeviceName; public static Rendering.GraphicsDeviceType graphicsDeviceType; public static int graphicsShaderLevel; public static bool supportsComputeShaders; } public static class Application { public static string version = "0.1.0", unityVersion = "6000.7", buildGUID = "play"; public delegate void LogCallback(string condition, string stackTrace, LogType type); public static event LogCallback logMessageReceived { add { } remove { } } public delegate void LowMemoryCallback(); public static event LowMemoryCallback lowMemory { add { } remove { } } public static int targetFrameRate; public static bool runInBackground; public static AsyncOperation RequestUserAuthorization(UserAuthorization u) => new AsyncOperation(); public static bool HasUserAuthorization(UserAuthorization u) => true; }
    public enum UserAuthorization { Microphone = 2 }
    public static class QualitySettings { public static int globalTextureMipmapLimit; public static int vSyncCount; }
    public static class Screen { public static int width => 1920; public static int height => 1080; public static void SetResolution(int w, int h, bool f) { } }
    public enum CursorLockMode { None, Locked } public static class Cursor { public static CursorLockMode lockState { get => Sim.Cur.Cursor; set => Sim.Cur.Cursor = value; } }
    public enum TouchScreenKeyboardType { Default } public class TouchScreenKeyboard { public enum Status { Visible, Done, Canceled, LostFocus } public Status status; public string text; public static TouchScreenKeyboard Open(string s, TouchScreenKeyboardType t, bool a) => null; }
    public static class Microphone
    {
        public static string[] devices => Sim.Cur.MicPlugged ? new[] { "Headset" } : new string[0];
        public static AudioClip Start(string d, bool loop, int seconds, int rate) => Sim.Cur.MicPlugged ? new AudioClip { length = seconds, samples = rate * seconds, channels = 1, frequency = rate, mic = true } : null;
        public static bool IsRecording(string d) => Sim.Cur.MicPlugged; public static void End(string d) { }
        public static int GetPosition(string d) => Sim.Cur.MicPlugged ? Sim.Cur.MicAt % 16000 : 0;
        public static void GetDeviceCaps(string d, out int a, out int b) { a = b = 0; }
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad } public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}
namespace UnityEngine.Windows.Speech { public enum ConfidenceLevel { High, Medium, Low } public struct PhraseRecognizedEventArgs { public readonly string text; } public enum SpeechError { NoError } public static class PhraseRecognitionSystem { public static bool isSupported => false; public delegate void ErrorDelegate(SpeechError errorCode); public static event ErrorDelegate OnError { add { } remove { } } } public class KeywordRecognizer : IDisposable { public delegate void D(PhraseRecognizedEventArgs a); public event D OnPhraseRecognized; public KeywordRecognizer(string[] k, ConfidenceLevel c) { } public void Start() { } public bool IsRunning; public void Dispose() { } } }
namespace UnityEngine.InputSystem
{
    using Controls;
    public enum Key { None, A, B, C, D, E, F, G, J, Q, R, S, T, V, W, LeftShift, Escape, Enter, Backspace, UpArrow, DownArrow, LeftArrow, RightArrow }
    public class Gamepad
    {
        public static Gamepad current => Sim.Cur.Pad;
        public readonly StickControl leftStick = new StickControl(), rightStick = new StickControl();
        public readonly ButtonControl buttonSouth = new ButtonControl(), buttonNorth = new ButtonControl(), buttonEast = new ButtonControl(), buttonWest = new ButtonControl(), rightTrigger = new ButtonControl(), leftTrigger = new ButtonControl(), rightShoulder = new ButtonControl(), leftShoulder = new ButtonControl(), leftStickButton = new ButtonControl(), rightStickButton = new ButtonControl(), selectButton = new ButtonControl(), startButton = new ButtonControl();
        public readonly DpadControl dpad = new DpadControl();
        public void SetMotorSpeeds(float a, float b) { }
        public IEnumerable<ButtonControl> Buttons => new[] { buttonSouth, buttonNorth, buttonEast, buttonWest, rightTrigger, leftTrigger, rightShoulder, leftShoulder, leftStickButton, rightStickButton, selectButton, startButton, dpad.up, dpad.down, dpad.left, dpad.right };
        internal void Latch() { foreach (var b in Buttons) b.Latch(); }
    }
    public class Keyboard
    {
        public static Keyboard current => Sim.Cur.Keys;
        readonly Dictionary<Key, KeyControl> keys = new Dictionary<Key, KeyControl>();
        public KeyControl this[Key k] { get { if (k == Key.None) throw new ArgumentOutOfRangeException(nameof(k)); if (!keys.TryGetValue(k, out var c)) keys[k] = c = new KeyControl(); return c; } }
        public KeyControl aKey => this[Key.A]; public KeyControl dKey => this[Key.D]; public KeyControl sKey => this[Key.S]; public KeyControl wKey => this[Key.W];
        internal void Latch() { foreach (var k in keys.Values) k.Latch(); }
    }
    public class Mouse { public static Mouse current => Sim.Cur.Mouse; public readonly DeltaControl delta = new DeltaControl(); public readonly ButtonControl leftButton = new ButtonControl(); internal void Latch() => leftButton.Latch(); }
}
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool isPressed, wasPressedThisFrame; public bool Want; int taps; public void Tap() => taps++; internal void Latch() { bool now = Want; if (taps > 0 && !isPressed) { now = true; taps--; } wasPressedThisFrame = now && !isPressed; isPressed = now; } }
    public class KeyControl : ButtonControl { }
    public class StickControl { public Vector2 Value; public Vector2 ReadValue() => Value; public Vector2 ReadUnprocessedValue() => Value; }
    public class DeltaControl { public Vector2 Value; public Vector2 ReadValue() => Value; }
    public class DpadControl { public readonly ButtonControl up = new ButtonControl(), down = new ButtonControl(), left = new ButtonControl(), right = new ButtonControl(); }
}
