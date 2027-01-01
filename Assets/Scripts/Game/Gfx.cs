using System;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Layer = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;
namespace Phasmo
{
    /// <summary>All the HDRP work in one place: real fog, bounced light, reflections, soft shadows and the camera look.</summary>
    public static class Gfx
    {
        // Lights are in candela. The camera sits at a fixed night-time exposure, so these are chosen to look right at EV 0.
        const float Pi = Mathf.PI; static Vignette vig; static FilmGrain grain; static ChromaticAberration chroma; static ColorAdjustments color; static LensDistortion lens; static Fog fog; static GlobalIllumination gi; static ScreenSpaceReflection ssr; static ContactShadows contact; static Texture2D beam; public static bool Best = true; public static float Brightness; static MotionBlur motion; static HDRISky night; static VisualEnvironment around; static GradientSky glow; static bool crimson; /* set by the weather */ public static float Murk, Frost;
        public static void Blur(bool on) { if (motion != null) motion.intensity.Override(on ? .28f : 0); }

        public static Light Lamp(GameObject g, LightType type, Color c, float power, float range, bool shadows, float size = .03f, float haze = 1)
        {
            var d = g.AddHDLight(type); var l = g.GetComponent<Light>(); l.color = c; l.useColorTemperature = false; l.intensity = power * Pi; l.range = range; d.affectsVolumetric = haze > 0; d.volumetricDimmer = haze; l.shapeRadius = size; d.shadowNearPlane = .08f; d.SetShadowResolutionOverride(false); d.SetShadowResolutionLevel(type == LightType.Spot ? 3 : 2); d.EnableShadows(shadows); if (shadows) Contact(d, true); d.lightlayersMask = Layer.RenderingLayer1 | Layer.RenderingLayer2; return l;
        }
        public static void Power(Light l, float p) => l.intensity = p * Pi;
        /// <summary>The short shadow where a thing meets what it stands on. Off unless a light asks for it.</summary>
        static void Contact(HDAdditionalLightData d, bool on) { d.useContactShadow.useOverride = true; d.useContactShadow.@override = on; }
        /// <summary>Turns a light's shadows on or off, both kinds.</summary>
        public static void Shadowed(Light l, bool on) { var want = on ? LightShadows.Soft : LightShadows.None; if (l.shadows == want) return; l.shadows = want; Contact(l.GetComponent<HDAdditionalLightData>(), on); }
        public static Light Torch(GameObject g, float power)
        {
            var l = Lamp(g, LightType.Spot, new Color(1, .94f, .82f), power, 24, true, .012f, 1.25f); l.spotAngle = 58; l.innerSpotAngle = 10; var d = g.GetComponent<HDAdditionalLightData>(); d.SetCookie(Beam()); d.lightlayersMask = Layer.RenderingLayer1; g.AddComponent<BeamEase>(); g.AddComponent<TorchBounce>(); return l;
        }
        public static Light Moon(GameObject g) { var l = Lamp(g, LightType.Directional, new Color(.55f, .68f, 1), .24f, 10, true, 0, .8f); var d = g.GetComponent<HDAdditionalLightData>(); d.angularDiameter = .8f; d.interactsWithSky = false; return l; }
        /// <summary>What you hold gets a dim light of its own, because the flashlight is far too close to it.</summary>
        public static Light HandLight(GameObject g) { var l = Lamp(g, LightType.Point, new Color(1, .93f, .82f), .05f, 1.6f, false, .1f, 0); g.GetComponent<HDAdditionalLightData>().lightlayersMask = Layer.RenderingLayer2; return l; }
        public static void InHand(Renderer r, bool held) { r.renderingLayerMask = held ? 2u : 1u; r.shadowCastingMode = held ? ShadowCastingMode.Off : ShadowCastingMode.On; }

        /// <summary>Every room mirrors itself, so shiny things show the wallpaper behind you and not the night sky. Redrawn only when its light changes.</summary>
        public static HDAdditionalReflectionData Mirror(Transform root, Vector3 centre, Vector3 size)
        {
            var g = new GameObject("room mirror"); g.transform.SetParent(root, false); g.transform.position = centre; g.AddComponent<ReflectionProbe>(); var p = g.AddComponent<HDAdditionalReflectionData>(); p.mode = ProbeSettings.Mode.Realtime; p.realtimeMode = ProbeSettings.RealtimeMode.OnDemand; p.influenceVolume.shape = InfluenceShape.Box; p.influenceVolume.boxSize = size; p.influenceVolume.boxBlendDistancePositive = p.influenceVolume.boxBlendDistanceNegative = Vector3.one * .08f; g.AddComponent<ProbeTextures>().Probe = p;
            // A face to a frame, and one mirror after another: all six sides of every room at once is dozens of extra views in one frame.
            p.timeSlicing = true; if (Health.Plan.Allows(StartPlan.Mirrors)) Warmup.Mirror(p); else g.SetActive(false); return p;
        }

        /// <summary>The uneven rings and scratches a cheap flashlight throws on the wall.</summary>
        static Texture2D Beam()
        {
            if (beam) return beam; const int n = 512; beam = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u); float hot = Mathf.Exp(-r * r * 15), spill = Mathf.Clamp01((.97f - r) * 9) * .34f, ring = Mathf.Exp(-Mathf.Pow((r - .47f - .012f * Mathf.Sin(a * 3)) * 17, 2)) * .20f - Mathf.Exp(-Mathf.Pow((r - .31f) * 21, 2)) * .09f, dirt = .90f + .20f * Mathf.PerlinNoise(u * 4 + 9, v * 4 + 3); float b = Mathf.Clamp01((hot + spill + ring) * dirt * Mathf.Clamp01((.98f - r) * 14)); px[y * n + x] = new Color(b, b * .985f, b * .95f, 1); } beam.SetPixels(px); beam.Apply(true); return beam;
        }

        /// <summary>The camera starts without the heavy parts of the picture; <see cref="Warmup"/> switches them on one at a time.</summary>
        public static void Camera(Camera c)
        {
            var d = c.gameObject.AddComponent<HDAdditionalCameraData>(); d.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky; d.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; d.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; d.taaSharpenStrength = .55f; d.dithering = true; d.volumeLayerMask = ~0; d.customRenderingSettings = true;
            foreach (var f in new[] { FrameSettingsField.SSGI, FrameSettingsField.SSR, FrameSettingsField.SSAO, FrameSettingsField.Volumetrics, FrameSettingsField.ReprojectionForVolumetrics, FrameSettingsField.ContactShadows, FrameSettingsField.SubsurfaceScattering, FrameSettingsField.LightLayers }) { d.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; d.renderingPathCustomFrameSettings.SetEnabled(f, f == FrameSettingsField.LightLayers && Health.Safe < 2); }
            if (Health.Safe > 0) QualitySettings.globalTextureMipmapLimit = 1;
            if (Health.Safe > 1) d.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
        }
        /// <summary>Switches one of <see cref="StartPlan.Parts"/> on or off for a camera.</summary>
        public static void Part(Camera c, string part, bool on)
        {
            var d = c.GetComponent<HDAdditionalCameraData>(); if (!d) return;
            switch (part)
            {
                case StartPlan.Skin: d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SubsurfaceScattering, on); break;
                case StartPlan.Contact: d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ContactShadows, on); break;
                case StartPlan.Shade: d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSAO, on); break;
                case StartPlan.Fog: d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Volumetrics, on); d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ReprojectionForVolumetrics, on); break;
                case StartPlan.Reflections: d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSR, on); break;
                case StartPlan.Bounce: d.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSGI, on); break;
            }
        }

        public static void Look()
        {
            var v = new GameObject("Look").AddComponent<Volume>(); UnityEngine.Object.DontDestroyOnLoad(v.gameObject); v.isGlobal = true; v.priority = 10; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p; const int high = (int)ScalableSettingLevelParameter.Level.High;
            var ex = p.Add<Exposure>(); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(0);
            var env = around = p.Add<VisualEnvironment>(); env.skyType.Override((int)SkyType.Gradient); env.skyAmbientMode.Override(SkyAmbientMode.Dynamic); var stars = Resources.Load<Cubemap>("Sky/night"); if (stars) { env.skyType.Override((int)SkyType.HDRI); var hd = night = p.Add<HDRISky>(); hd.hdriSky.Override(stars); hd.skyIntensityMode.Override(SkyIntensityMode.Multiplier); hd.multiplier.Override(.055f); hd.rotation.Override(140); } var sky = glow = p.Add<GradientSky>(); sky.top.Override(new Color(.010f, .016f, .034f)); sky.middle.Override(new Color(.030f, .042f, .070f)); sky.bottom.Override(new Color(.004f, .005f, .007f)); sky.gradientDiffusion.Override(1.6f);
            fog = p.Add<Fog>(); fog.quality.Override(high); fog.enabled.Override(true); fog.meanFreePath.Override(34); fog.baseHeight.Override(0); fog.maximumHeight.Override(9); fog.enableVolumetricFog.Override(true); fog.albedo.Override(new Color(.80f, .86f, .95f)); fog.anisotropy.Override(.55f); fog.globalLightProbeDimmer.Override(.7f); fog.depthExtent.Override(28); fog.denoisingMode.Override(FogDenoisingMode.Gaussian);
            gi = p.Add<GlobalIllumination>(); gi.quality.Override(high); gi.enable.Override(true); gi.tracing.Override(RayCastingMode.RayMarching); ssr = p.Add<ScreenSpaceReflection>(); ssr.quality.Override(high); ssr.enabled.Override(true); ssr.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation);
            var ao = p.Add<ScreenSpaceAmbientOcclusion>(); ao.quality.Override(high); ao.intensity.Override(1.5f); ao.radius.Override(1.1f); ao.directLightingStrength.Override(.25f); var cs = contact = p.Add<ContactShadows>(); cs.quality.Override(high); cs.enable.Override(true); var micro = p.Add<MicroShadowing>(); micro.enable.Override(true); micro.opacity.Override(.85f); cs.length.Override(.12f); cs.maxDistance.Override(14); var sh = p.Add<HDShadowSettings>(); sh.maxShadowDistance.Override(42); sh.cascadeShadowSplitCount.Override(3);
            vig = p.Add<Vignette>(); vig.color.Override(Color.black); vig.smoothness.Override(.55f); grain = p.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Medium3); grain.response.Override(.65f); chroma = p.Add<ChromaticAberration>(); color = p.Add<ColorAdjustments>(); lens = p.Add<LensDistortion>(); var bloom = p.Add<Bloom>(); bloom.quality.Override(high); bloom.threshold.Override(0); bloom.intensity.Override(.19f); bloom.scatter.Override(.72f); bloom.anamorphic.Override(false); p.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            motion = p.Add<MotionBlur>(); motion.quality.Override(high); Blur(true); var skin = Resources.Load<DiffusionProfileSettings>("Skin"); if (skin) p.Add<DiffusionProfileList>().diffusionProfiles.Override(new[] { skin }); Quality(PlayerPrefs.GetInt("best", 1) != 0);
        }
        /// <summary>Best keeps everything on at 1440p. Smoother drops bounced light and runs at 1080p.</summary>
        public static void Quality(bool best) { Best = best; PlayerPrefs.SetInt("best", best ? 1 : 0); gi.enable.Override(best); contact.enable.Override(best); fog.quality.Override((int)(best ? ScalableSettingLevelParameter.Level.High : ScalableSettingLevelParameter.Level.Medium)); ssr.usedAlgorithm.Override(best ? ScreenSpaceReflectionAlgorithm.PBRAccumulation : ScreenSpaceReflectionAlgorithm.Approximation); Screen.SetResolution(best ? 2560 : 1920, best ? 1440 : 1080, true); }

        /// <summary>A red night. "sky" is how far the sky itself has turned; "air" is how much of the moonlight and haze where you are has gone with it.</summary>
        public static void RedSky(float air, float sky)
        {
            if (glow == null) return;
            fog.albedo.Override(Color.Lerp(new Color(.80f, .86f, .95f), new Color(.95f, .36f, .30f), air));
            if (RenderSettings.sun) RenderSettings.sun.color = Color.Lerp(new Color(.55f, .68f, 1), new Color(1, .16f, .10f), air);
            bool on = sky > .5f; if (on == crimson) return; crimson = on;
            glow.top.Override(on ? new Color(.050f, .002f, .002f) : new Color(.010f, .016f, .034f));
            glow.middle.Override(on ? new Color(.170f, .012f, .006f) : new Color(.030f, .042f, .070f));
            glow.bottom.Override(on ? new Color(.030f, .003f, .002f) : new Color(.004f, .005f, .007f));
            if (night != null) around.skyType.Override((int)(on ? SkyType.Gradient : SkyType.HDRI));   // no stars through it
        }
        /// <summary>Lightning lights the whole sky for a blink.</summary>
        public static void SkyFlash(float e) { if (night != null) night.multiplier.Override(.055f + e * .3f); }

        public static void Mood(bool night, bool dead, float mad, float fear, float beat)
        {
            vig.intensity.Override(night ? .46f : .26f + mad * .16f + beat * .10f); grain.intensity.Override(night ? 1 : .24f + mad * .32f); chroma.intensity.Override(night ? .35f : Mathf.Clamp01(mad * .30f + fear)); lens.intensity.Override(night ? .20f : -.05f - fear * .28f - mad * .06f * Mathf.Sin(Time.time * .8f)); color.postExposure.Override((night ? 3.4f : dead ? 1.1f : .45f) + Brightness); color.saturation.Override(night ? -100 : dead ? -70 : -12 - mad * 26); color.contrast.Override(night ? 6 : 10); color.colorFilter.Override(night ? new Color(.45f, 1, .52f) : dead ? new Color(.62f, .78f, 1) : Color.Lerp(Color.white, new Color(.84f, .92f, 1), Frost)); fog.meanFreePath.Override(dead ? 12 : Mathf.Lerp(Mathf.Lerp(34, 19, mad), 9, Murk));
        }

        /// <summary>A cloud of real lit fog: smoke from the bundle, or cold breath hanging in a room.</summary>
        public static Cloud Smoke(Transform on) { var g = new GameObject("smoke"); g.transform.SetParent(on, false); return g.AddComponent<Cloud>(); }
    }
    /// <summary>HDRP only frees a realtime probe's own textures in the editor. In a build every rebuilt house would leave a set behind on the console.</summary>
    public class ProbeTextures : MonoBehaviour
    {
        public HDAdditionalReflectionData Probe;
        void OnDestroy() { if ((object)Probe == null) return; Free(Probe.realtimeTexture); Free(Probe.realtimeDepthTexture); }
        static void Free(RenderTexture t) { if (t) { t.Release(); Destroy(t); } }
    }
    /// <summary>Stands in for your eyes adjusting: a beam that is right up against something eases off, so a close wall keeps its colour instead of burning white.</summary>
    public class BeamEase : MonoBehaviour
    {
        HDAdditionalLightData d; Light l; float dim = 1;
        void Awake() { d = GetComponent<HDAdditionalLightData>(); l = GetComponent<Light>(); }
        void LateUpdate()
        {
            if (!l.enabled) return;
            float want = Physics.Raycast(transform.position, transform.forward, out var hit, 3.4f, 1 << World.SolidLayer | 1 << World.UsableLayer, QueryTriggerInteraction.Ignore) ? Mathf.Clamp(Mathf.Pow(hit.distance / 3.4f, 1.5f), .14f, 1) : 1;
            // Quick to squint, slower to open up again, like an eye.
            d.lightDimmer = dim = Mathf.Lerp(dim, want, 1 - Mathf.Exp(-Time.deltaTime * (want < dim ? 9 : 3.5f)));
        }
    }
    public class Cloud : MonoBehaviour
    {
        LocalVolumetricFog f; float amount, want; void Awake() { f = gameObject.AddComponent<LocalVolumetricFog>(); Set(); f.enabled = false; }
        public void Play() { want = 1; f.enabled = true; } public void Stop() => want = 0;
        void Set() { var q = f.parameters; q.albedo = new Color(.86f, .84f, .80f); q.meanFreePath = Mathf.Lerp(40, .55f, Mathf.Sqrt(amount)); q.size = Vector3.one * Mathf.Lerp(.5f, 3.4f, amount); q.positiveFade = q.negativeFade = Vector3.one * .48f; q.blendingMode = LocalVolumetricFogBlendingMode.Additive; q.distanceFadeStart = 40; q.distanceFadeEnd = 50; f.parameters = q; }
        void Update() { if (!f.enabled) return; amount = Mathf.MoveTowards(amount, want, Time.deltaTime * (want > 0 ? .5f : .14f)); transform.rotation = Quaternion.identity; Set(); if (amount <= 0 && want <= 0) f.enabled = false; }
    }

    /// <summary>Dust hanging in the air. It only shows where light hits it, so it lives inside your flashlight beam.</summary>
    public class Dust : MonoBehaviour
    {
        const float Box = 5; readonly Transform[] cells = new Transform[8]; public static void Create() { var d = new GameObject("dust").AddComponent<Dust>(); for (int i = 0; i < 8; i++) { var g = Art.Make("motes", d.transform); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; d.cells[i] = g.transform; } }
        void LateUpdate() { var c = UnityEngine.Camera.main; if (!c) return; float t = Time.time; var drift = new Vector3(t * .021f + Mathf.Sin(t * .13f) * .3f, -t * .009f, t * .014f + Mathf.Sin(t * .11f) * .3f); var p = c.transform.position - drift - Vector3.one * Box * .5f; var o = new Vector3(Mathf.Floor(p.x / Box), Mathf.Floor(p.y / Box), Mathf.Floor(p.z / Box)) * Box + drift; for (int i = 0; i < 8; i++) cells[i].position = o + new Vector3(i & 1, i >> 1 & 1, i >> 2) * Box; }
    }
}
