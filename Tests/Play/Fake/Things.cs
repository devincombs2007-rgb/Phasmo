// The components: drawing (which does nothing), sound, lights, and enough physics for rays to find boxes.
using System; using System.Collections.Generic; using System.Linq;
namespace UnityEngine
{
    public class Material : Object { public Material(Material m) { } public void SetColor(string n, Color c) { } public void SetTexture(string name, Texture value) { } public void SetTextureOffset(string name, Vector2 value) { } }
    public class Font : Object { public Material material; }
    public struct BoneWeight { public int boneIndex0 { get; set; } public int boneIndex1 { get; set; } public int boneIndex2 { get; set; } public int boneIndex3 { get; set; } public float weight0 { get; set; } public float weight1 { get; set; } public float weight2 { get; set; } public float weight3 { get; set; } }
    public class Mesh : Object
    { public void UploadMeshData(bool noLongerReadable) { }
        public Rendering.IndexFormat indexFormat; Vector3[] v = new Vector3[0]; public Vector3[] normals; public Vector2[] uv; public int subMeshCount = 1; public BoneWeight[] boneWeights; public Matrix4x4[] bindposes; public Bounds bounds; int[][] tris = new int[1][];
        public Vector3[] vertices { get => v; set { foreach (var i in tris) if (i != null && i.Any(k => k >= value.Length)) throw new ArgumentException("Mesh.vertices is too small"); v = value; } }
        public void SetTriangles(int[] t, int s, bool b) { if (s < 0 || s >= subMeshCount) throw new ArgumentException("no such submesh"); if (t.Any(k => k < 0 || k >= v.Length)) throw new ArgumentException("triangle index out of range"); if (tris.Length < subMeshCount) Array.Resize(ref tris, subMeshCount); tris[s] = t; }
        public int[] triangles { get => tris[0] ?? new int[0]; set => SetTriangles(value, 0, true); }
        public int[] GetTriangles(int s) => tris[s];
        public void MarkDynamic() { }
        public void RecalculateBounds() { if (v.Length == 0) return; var lo = v[0]; var hi = v[0]; foreach (var p in v) { lo = new Vector3(Math.Min(lo.x, p.x), Math.Min(lo.y, p.y), Math.Min(lo.z, p.z)); hi = Vector3.Max(hi, p); } bounds = new Bounds((lo + hi) / 2, hi - lo); }
        public void RecalculateTangents() { }
    }
    public class MeshFilter : Component { Mesh m; public Mesh sharedMesh { get { Alive(); return m; } set { Alive(); m = value; } } }
    public class ReflectionProbe : Behaviour { }
    public class Renderer : Component
    {
        public uint renderingLayerMask; bool on = true; public bool enabled { get { Alive(); return on; } set { Alive(); on = value; } }
        Material[] mats = new Material[0]; public Rendering.ShadowCastingMode shadowCastingMode;
        public Material sharedMaterial { get { Alive(); return mats.Length > 0 ? mats[0] : null; } set { Alive(); mats = new[] { value }; } }
        public Material material { get => sharedMaterial; set => sharedMaterial = value; }
        public Material[] sharedMaterials { get { Alive(); return (Material[])mats.Clone(); } set { Alive(); mats = value; } }
    }
    public class MeshRenderer : Renderer { }
    public enum SkinQuality { Auto, Bone1, Bone2, Bone4 = 4 } public class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public Transform[] bones; public Transform rootBone; public bool updateWhenOffscreen; public SkinQuality quality; }

    public class Collider : Component { public bool enabled = true, isTrigger; }
    public class BoxCollider : Collider { public Vector3 center, size = Vector3.one; }
    public class MeshCollider : Collider { public Mesh sharedMesh; }
    public class CapsuleCollider : Collider { public float height = 2, radius = .5f; public Vector3 center; }
    public class CharacterController : Collider
    {
        public float height, radius, stepOffset, skinWidth; public Vector3 center, velocity; public bool isGrounded;
        /// <summary>No walls: it goes where it is told, and the ground is wherever it was last put down.</summary>
        public int Move(Vector3 v)
        {
            Alive(); if (!enabled) throw new InvalidOperationException("CharacterController.Move called on inactive controller");
            var t = transform; var before = t.position; var to = before + new Vector3(v.x, v.y < 0 ? 0 : v.y, v.z); t.position = to; isGrounded = true;
            velocity = Time.deltaTime > 0 ? (to - before) / Time.deltaTime : Vector3.zero; return 4;
        }
    }
    public enum ForceMode { Force, Impulse } public class Rigidbody : Component { public float mass; public void AddForce(Vector3 v, ForceMode m) { } public void AddTorque(Vector3 v, ForceMode m) { } }
    public class Collision { public Vector3 relativeVelocity; }
    public struct RaycastHit { public float distance { get; set; } public Vector3 point, normal; public Collider collider; }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public static class Physics
    {
        public static bool Raycast(Vector3 o, Vector3 d, float max, int mask) => Raycast(o, d, out _, max, mask);
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float max = 0, int mask = 0, QueryTriggerInteraction q = 0)
        {
            hit = default; float best = max <= 0 ? float.MaxValue : max; if (mask == 0) mask = ~(1 << 2); d = d.normalized; bool found = false;
            foreach (var g in Sim.Cur.Objects)
            {
                if (g.dead || (mask & (1 << g.layer)) == 0) continue;
                foreach (var c in g.components)
                {
                    if (!(c is BoxCollider b) || !b.enabled || b.dead || q == QueryTriggerInteraction.Ignore && b.isTrigger || !g.activeInHierarchy) continue;
                    // into the box's own space, as a ray with the same parameter
                    var t = g.transform; var lo = t.InverseTransformPoint(o); var ld = t.InverseTransformPoint(o + d) - lo; var h = b.size * .5f; var from = lo - b.center;
                    float near = float.MinValue, far = float.MaxValue; Vector3 n = Vector3.zero; bool miss = false;
                    for (int a = 0; a < 3; a++)
                    {
                        float p = a == 0 ? from.x : a == 1 ? from.y : from.z, v = a == 0 ? ld.x : a == 1 ? ld.y : ld.z, e = Math.Abs(a == 0 ? h.x : a == 1 ? h.y : h.z);
                        if (Math.Abs(v) < 1e-8f) { if (Math.Abs(p) > e) { miss = true; break; } continue; }
                        float t0 = (-e - p) / v, t1 = (e - p) / v; if (t0 > t1) { var s = t0; t0 = t1; t1 = s; }
                        if (t0 > near) { near = t0; var axis = a == 0 ? Vector3.right : a == 1 ? Vector3.up : Vector3.forward; n = t.rotation * (v > 0 ? -axis : axis); }
                        if (t1 < far) far = t1;
                    }
                    if (miss || near > far || near < 0 || near > best) continue;   // starting inside a box doesn't count, as in Unity
                    best = near; found = true; hit = new RaycastHit { distance = near, point = o + d * near, normal = n, collider = b };
                }
            }
            // the ground: floors are part of the house mesh, which isn't modelled
            float level = o.y < 0 && Phasmo.World.I != null ? Phasmo.World.I.House.FloorAt(o.x, o.z) : 0;   // or the cellar's, if the eye is down there
            if ((mask & (1 << 8)) != 0 && d.y < -1e-4f && o.y > level) { float t = (level - o.y) / d.y; if (t <= best) { found = true; hit = new RaycastHit { distance = t, point = o + d * t, normal = Vector3.up, collider = Floor() }; } }
            return found;
        }
        static MeshCollider Floor() { if (Sim.Cur.Ground == null || !Sim.Cur.Ground) { var g = new GameObject("floor"); g.layer = 8; Sim.Cur.Ground = g.AddComponent<MeshCollider>(); } return (MeshCollider)Sim.Cur.Ground; }
        public static bool Linecast(Vector3 a, Vector3 b, int mask = 0, QueryTriggerInteraction q = 0) { var d = b - a; float m = d.magnitude; return m > 1e-5f && Raycast(a, d, out _, m, mask, q); }
        public static bool Linecast(Vector3 a, Vector3 b, out RaycastHit hit, int mask = 0, QueryTriggerInteraction q = 0) { var d = b - a; float m = d.magnitude; hit = default; return m > 1e-5f && Raycast(a, d, out hit, m, mask, q); }
    }

    public enum LightType { Spot, Directional, Point } public enum LightShadows { None, Hard, Soft }
    public class Light : Behaviour { public LightType type; public Color color; public float range, intensity, shadowStrength, shadowNearPlane, spotAngle, innerSpotAngle; public LightShadows shadows; public Texture cookie; public bool useColorTemperature; public float shapeRadius; }

    public class Texture : Object { public TextureWrapMode wrapMode; } public enum TextureWrapMode { Repeat, Clamp } public enum TextureFormat { RGBA32, RGBAHalf }
    public class Texture2D : Texture
    {
        public readonly int width, height; public Texture2D(int w, int h, TextureFormat f, bool m) { width = w; height = h; }
        public void SetPixel(int x, int y, Color c) { } public void Apply(bool b = true) { }
        public void SetPixels(Color[] c) { if (c.Length != width * height) throw new ArgumentException("SetPixels: wrong array size"); }
        static Texture2D white; public static Texture2D whiteTexture => white ?? (white = new Texture2D(4, 4, TextureFormat.RGBA32, false));
    }
    public enum CubemapFace { A } public class Cubemap : Texture { public Cubemap(int w, TextureFormat f, bool m) { } public void SetPixel(CubemapFace f, int x, int y, Color c) { } public void Apply(bool b) { } }
    public class RenderTexture : Texture { public RenderTexture(int width, int height, int depth) { } public void Release() { } }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }

    public enum FogMode { Linear = 1, Exponential, ExponentialSquared }
    public static class RenderSettings { public static Light sun { get => Sim.Cur.Sun; set => Sim.Cur.Sun = value; } public static Rendering.AmbientMode ambientMode; public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor, fogColor; public static Material skybox; public static bool fog; public static FogMode fogMode; public static float fogDensity; public static Rendering.DefaultReflectionMode defaultReflectionMode; public static Texture customReflectionTexture; }

    public enum CameraClearFlags { SolidColor = 2 }
    public class Camera : Behaviour
    {
        public static Camera main => Sim.Cur.Objects.Where(g => !g.dead && g.tag == "MainCamera" && g.activeInHierarchy).Select(g => g.GetComponent<Camera>()).FirstOrDefault(c => c != null && c.enabled);
        public float fieldOfView = 60, nearClipPlane, farClipPlane; public CameraClearFlags clearFlags; public Color backgroundColor; public RenderTexture targetTexture;
        public Vector3 WorldToScreenPoint(Vector3 p) { var l = transform.rotation.Inverse * (p - transform.position); float z = Math.Abs(l.z) < .001f ? .001f : l.z; float f = 540 / (float)Math.Tan(fieldOfView * Math.PI / 360); return new Vector3(960 + l.x / z * f, 540 + l.y / z * f, l.z); }
    }

    public class AudioListener : Behaviour { public static float volume { get => Sim.Cur.Volume; set => Sim.Cur.Volume = value; } public static bool pause { get => Sim.Cur.ListenerPaused; set => Sim.Cur.ListenerPaused = value; } }
    public class AudioClip : Object
    {
        public float length; public int samples, channels = 1, frequency; internal bool mic;
        public delegate void PCMReaderCallback(float[] d);
        public static AudioClip Create(string n, int l, int c, int f, bool s, PCMReaderCallback p) => Create(n, l, c, f, s);
        public static AudioClip Create(string n, int l, int c, int f, bool s) { if (l <= 0 || c <= 0 || f <= 0) throw new ArgumentException("bad clip"); return new AudioClip { samples = l, channels = c, frequency = f, length = (float)l / f }; }
        public bool SetData(float[] d, int o) => true;
        /// <summary>The fake headset hears someone talking in bursts.</summary>
        public bool GetData(float[] d, int o) { if (o < 0 || o >= samples) throw new ArgumentException("GetData offset"); bool talk = mic && (Sim.Cur.unscaledTime % 3) < 1.6f; for (int i = 0; i < d.Length; i++) d[i] = talk ? .3f * (float)Math.Sin((o + i) * .17) + .1f * (float)Math.Sin((o + i) * .9) : 0; return true; }
    }
    public enum AudioRolloffMode { Logarithmic, Linear }
    public class AudioSource : Behaviour
    {
        public AudioClip clip; public float volume = 1, pitch = 1, spatialBlend, minDistance, maxDistance, dopplerLevel; public int priority; public bool loop, playOnAwake, isPlaying; public int timeSamples; public AudioRolloffMode rolloffMode; public bool ignoreListenerPause, bypassReverbZones; public float reverbZoneMix = 1;
        public void PlayOneShot(AudioClip c, float v) { Alive(); } public void Play() { Alive(); isPlaying = true; } public void Stop() { Alive(); isPlaying = false; }
    }
    public class AudioLowPassFilter : Behaviour { public float cutoffFrequency; }
    public enum AudioReverbPreset { Off, Generic, PaddedCell, Room, Bathroom, Livingroom, Stoneroom, User = 27 } public class AudioReverbZone : Behaviour { public float minDistance, maxDistance, decayTime, decayHFRatio, reflectionsDelay, reverbDelay, HFReference, LFReference, diffusion, density; public int room, roomHF, roomLF, reflections, reverb; public AudioReverbPreset reverbPreset; }
    public static class AudioSettings { public static int outputSampleRate => 48000; public delegate void AudioConfigurationChangeHandler(bool deviceWasChanged); public static event AudioConfigurationChangeHandler OnAudioConfigurationChanged; }

    public class TextMesh : Component
    {
        string words = ""; public string text { get { Alive(); return words; } set { Alive(); words = value; } }
        public float characterSize; public int fontSize; public TextAnchor anchor; public TextAlignment alignment; public Color color; Font f;
        public Font font { get => f; set => f = value; }
    }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter } public enum TextAlignment { Left, Center }
    public class GUIStyleState { public Color textColor; } public class GUIContent { public string text; public GUIContent(string t) { text = t; } }
    public class GUIStyle
    {
        public float CalcHeight(GUIContent c, float width) { var s = c.text ?? ""; int per = Math.Max(1, (int)(width / Math.Max(1, fontSize * .5f))); return s.Split('\n').Sum(l => 1 + l.Length / per) * fontSize * 1.2f; }
        public Vector2 CalcSize(GUIContent c) => new Vector2((c.text ?? "").Length * fontSize * .5f, fontSize * 1.2f);
        public Font font; public int fontSize; public TextAnchor alignment; public bool wordWrap; public GUIStyleState normal = new GUIStyleState();
    }
    public static class GUI
    {
        public static int depth; public static Color color; public static Matrix4x4 matrix;
        static void Need(Texture t) { if (ReferenceEquals(t, null)) throw new ArgumentNullException("texture", "GUI.DrawTexture: null texture passed"); }
        public static void DrawTexture(Rect r, Texture t) => Need(t); public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a) => Need(t); public static void Label(Rect r, string s, GUIStyle g) { }
    }
    public enum EventType { Repaint } public class Event { public static Event current = new Event(); public EventType type = EventType.Repaint; }
    public struct LayerMask { public int value; public static implicit operator LayerMask(int i) => new LayerMask { value = i }; }

    public struct GradientColorKey { public GradientColorKey(Color c, float t) { } } public struct GradientAlphaKey { public GradientAlphaKey(float a, float t) { } } public class Gradient { public void SetKeys(GradientColorKey[] c, GradientAlphaKey[] a) { } } public class AnimationCurve { public static AnimationCurve Linear(float a, float b, float c, float d) => new AnimationCurve(); }
    public enum ParticleSystemSimulationSpace { Local, World } public enum ParticleSystemShapeType { Sphere } public class ParticleSystemRenderer : Renderer { }
    public class ParticleSystem : Component
    {
        public struct MinMaxCurve { public MinMaxCurve(float m, AnimationCurve c) { } public static implicit operator MinMaxCurve(float f) => default; }
        public struct MinMaxGradient { public static implicit operator MinMaxGradient(Color c) => default; public static implicit operator MinMaxGradient(Gradient c) => default; }
        public struct MainModule { public MinMaxCurve startLifetime { set { } } public MinMaxCurve startSpeed { set { } } public MinMaxCurve startSize { set { } } public MinMaxCurve gravityModifier { set { } } public MinMaxGradient startColor { set { } } public ParticleSystemSimulationSpace simulationSpace { set { } } public int maxParticles { set { } } }
        public struct EmissionModule { public MinMaxCurve rateOverTime { set { } } } public struct ShapeModule { public ParticleSystemShapeType shapeType { set { } } public float radius { set { } } }
        public struct SizeOverLifetimeModule { public bool enabled { set { } } public MinMaxCurve size { set { } } } public struct ColorOverLifetimeModule { public bool enabled { set { } } public MinMaxGradient color { set { } } }
        public MainModule main => default; public EmissionModule emission => default; public ShapeModule shape => default; public SizeOverLifetimeModule sizeOverLifetime => default; public ColorOverLifetimeModule colorOverLifetime => default; public void Play() { } public void Stop() { }
    }
}
namespace UnityEngine.Rendering
{
    public enum GraphicsDeviceType { Direct3D11 = 2, Direct3D12 = 18 } public enum IndexFormat { UInt16, UInt32 } public enum ShadowCastingMode { Off, On, TwoSided } public enum AmbientMode { Trilight = 1, Flat = 3 } public enum DefaultReflectionMode { Skybox, Custom }
    public class VolumeParameter<T> { public T value; public void Override(T v) { value = v; } }
    public class VolumeComponent : ScriptableObject
    {
        internal void Fill() { foreach (var f in GetType().GetFields()) if (f.FieldType.IsClass && f.FieldType.Namespace == "UnityEngine.Rendering.HighDefinition" && f.GetValue(this) == null || f.FieldType.IsGenericType && f.GetValue(this) == null) f.SetValue(this, Activator.CreateInstance(f.FieldType)); }
    }
    public class VolumeProfile : ScriptableObject { public System.Collections.Generic.List<VolumeComponent> components = new System.Collections.Generic.List<VolumeComponent>(); public T Add<T>(bool o = false) where T : VolumeComponent { var c = ScriptableObject.CreateInstance<T>(); c.Fill(); components.Add(c); return c; } }
    public class Volume : MonoBehaviour { public float priority; public bool isGlobal; public VolumeProfile sharedProfile; }
}
namespace UnityEngine.Rendering.HighDefinition
{
    public class F : VolumeParameter<float> { } public class C : VolumeParameter<Color> { } public class B : VolumeParameter<bool> { } public class I : VolumeParameter<int> { } public class VQ : VolumeComponent { public I quality; }
    public sealed class ScalableSettingLevelParameter { public enum Level { Low, Medium, High } } public enum ExposureMode { Fixed } public class Exposure : VolumeComponent { public VolumeParameter<ExposureMode> mode; public F fixedExposure; }
    public enum SkyType { HDRI = 1, Gradient = 3 } public enum SkyIntensityMode { Exposure, Lux, Multiplier } public class HDRISky : VolumeComponent { public VolumeParameter<Texture> hdriSky; public VolumeParameter<SkyIntensityMode> skyIntensityMode; public F multiplier, rotation; }
    public enum SkyAmbientMode { Static, Dynamic } public class VisualEnvironment : VolumeComponent { public I skyType; public VolumeParameter<SkyAmbientMode> skyAmbientMode; } public class GradientSky : VolumeComponent { public C top, middle, bottom; public F gradientDiffusion; }
    public enum FogDenoisingMode { None, Gaussian = 2 } public class Fog : VQ { public B enabled, enableVolumetricFog; public F meanFreePath, baseHeight, maximumHeight, anisotropy, globalLightProbeDimmer, depthExtent; public C albedo; public VolumeParameter<FogDenoisingMode> denoisingMode; }
    public enum RayCastingMode { RayMarching = 1 } public class GlobalIllumination : VQ { public B enable; public VolumeParameter<RayCastingMode> tracing; } public enum ScreenSpaceReflectionAlgorithm { Approximation, PBRAccumulation } public class ScreenSpaceReflection : VQ { public B enabled; public VolumeParameter<ScreenSpaceReflectionAlgorithm> usedAlgorithm; }
    public class ScalableSettingValue<T> { public T @override { get; set; } public bool useOverride { get; set; } } public class BoolScalableSettingValue : ScalableSettingValue<bool> { }
    public class MicroShadowing : VolumeComponent { public B enable; public F opacity; }
    public class ScreenSpaceAmbientOcclusion : VQ { public F intensity, radius, directLightingStrength; } public class ContactShadows : VQ { public B enable; public F length, maxDistance; } public class HDShadowSettings : VolumeComponent { public F maxShadowDistance; public I cascadeShadowSplitCount; } public class MotionBlur : VQ { public F intensity; } public class DiffusionProfileSettings : ScriptableObject { } public class DiffusionProfileList : VolumeComponent { public VolumeParameter<DiffusionProfileSettings[]> diffusionProfiles; }
    public class Vignette : VolumeComponent { public C color; public F smoothness, intensity; } public enum FilmGrainLookup { Medium3 } public class FilmGrain : VolumeComponent { public VolumeParameter<FilmGrainLookup> type; public F intensity, response; } public class ChromaticAberration : VQ { public F intensity; } public class ColorAdjustments : VolumeComponent { public F postExposure, contrast, saturation; public C colorFilter; } public class LensDistortion : VolumeComponent { public F intensity; } public class Bloom : VQ { public F threshold, intensity, scatter; public B anamorphic; } public enum TonemappingMode { ACES } public class Tonemapping : VolumeComponent { public VolumeParameter<TonemappingMode> mode; }
    public class HDAdditionalLightData : MonoBehaviour { public float lightDimmer { get; set; } public bool affectsVolumetric { get; set; } public float volumetricDimmer { get; set; } public float shadowNearPlane { get; set; } public float angularDiameter { get; set; } public bool interactsWithSky { get; set; } public void SetShadowResolutionOverride(bool b) { } public void SetShadowResolutionLevel(int i) { } public void EnableShadows(bool b) { } public void SetCookie(Texture t) { } public BoolScalableSettingValue useContactShadow { get; } = new BoolScalableSettingValue(); public RenderingLayerMask lightlayersMask { get; set; } }
    public enum RenderingLayerMask { RenderingLayer1 = 1, RenderingLayer2 = 2 } public enum InfluenceShape { Box } public class InfluenceVolume { public InfluenceShape shape { get; set; } public Vector3 boxSize { get; set; } public Vector3 boxBlendDistancePositive { get; set; } public Vector3 boxBlendDistanceNegative { get; set; } }
    public class ProbeSettings { public enum Mode { Realtime = 2 } public enum RealtimeMode { OnDemand = 2 } }
    public class HDAdditionalReflectionData : MonoBehaviour { public bool timeSlicing { get; set; } public int Drawn; public RenderTexture realtimeTexture => null; public RenderTexture realtimeDepthTexture => null; public ProbeSettings.Mode mode { get; set; } public ProbeSettings.RealtimeMode realtimeMode { get; set; } InfluenceVolume iv = new InfluenceVolume(); public InfluenceVolume influenceVolume => iv; public bool useInfluenceVolumeAsProxyVolume => false; public void RequestRenderNextUpdate() { Alive(); Drawn++; } }
    public static class GameObjectExtension { public static HDAdditionalLightData AddHDLight(this GameObject g, LightType t) { g.AddComponent<Light>().type = t; return g.AddComponent<HDAdditionalLightData>(); } }
    public enum FrameSettingsField { SSGI = 95, SSR = 23, SSAO = 24, Volumetrics = 28, ReprojectionForVolumetrics = 29, ContactShadows = 21, SubsurfaceScattering = 46, LightLayers = 30, MotionBlur = 82, MotionVectors = 10 } public struct BitArray128 { public bool this[uint i] { get => true; set { } } } public struct FrameSettings { public void SetEnabled(FrameSettingsField f, bool b) { } } public struct FrameSettingsOverrideMask { public BitArray128 mask; }
    public class HDAdditionalCameraData : MonoBehaviour { public enum ClearColorMode { Sky } public enum AntialiasingMode { None, TemporalAntialiasing = 2 } public enum TAAQualityLevel { High = 2 } public ClearColorMode clearColorMode; public AntialiasingMode antialiasing; public TAAQualityLevel TAAQuality; public float taaSharpenStrength; public bool dithering, customRenderingSettings; public LayerMask volumeLayerMask; FrameSettings fs; public FrameSettingsOverrideMask renderingPathCustomFrameSettingsOverrideMask; public ref FrameSettings renderingPathCustomFrameSettings => ref fs; }
    public enum LocalVolumetricFogBlendingMode { Overwrite, Additive } public struct LocalVolumetricFogArtistParameters { public Color albedo; public float meanFreePath, distanceFadeStart, distanceFadeEnd; public Vector3 size, positiveFade, negativeFade; public LocalVolumetricFogBlendingMode blendingMode; } public class LocalVolumetricFog : MonoBehaviour { public LocalVolumetricFogArtistParameters parameters; }
}
