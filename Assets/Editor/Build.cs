using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Turns the project into an Xbox app with no clicking: makes materials, graphics settings and the scene, then builds.</summary>
public static class PhasmoBuild
{
    [Serializable] class MatDef { public string tex; public float meters, metal, smooth, alpha; public float[] color, glow; }
    const string S = "Assets/Settings/";

    [MenuItem("PHASMO/Set up project")] public static void Setup()
    {
        Directory.CreateDirectory("Assets/Settings"); Directory.CreateDirectory("Assets/Resources/Mat"); AssetDatabase.Refresh(); Pipeline(); Materials(); Scene(); Player_(); AssetDatabase.SaveAssets(); Debug.Log("PHASMO setup done");
    }
    static void Pipeline()
    {
        const string rp = S + "Renderer.asset", ap = S + "Phasmo_URP.asset"; var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ap); if (asset == null)
        {
            var make = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public); var data = (UniversalRendererData)make.Invoke(null, new object[] { rp, RendererType.UniversalRenderer, false, "Renderer" });
            data.renderingMode = RenderingMode.ForwardPlus; var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); ao.name = "Ambient occlusion"; AssetDatabase.AddObjectToAsset(ao, data); data.rendererFeatures.Add(ao); var so = new SerializedObject(ao); void F(string n, float v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.floatValue = v; } F("Intensity", 1.8f); F("Radius", .32f); F("DirectLightingStrength", .3f); so.ApplyModifiedPropertiesWithoutUndo();
            var ds = new SerializedObject(data); var map = ds.FindProperty("m_RendererFeatureMap"); if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out _, out long id)) { map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = id; ds.ApplyModifiedPropertiesWithoutUndo(); } EditorUtility.SetDirty(data);
            asset = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(asset, ap);
        }
        asset.supportsHDR = true; asset.msaaSampleCount = 1; asset.renderScale = 1; asset.shadowDistance = 26; asset.shadowCascadeCount = 2; asset.maxAdditionalLightsCount = 8; asset.supportsCameraDepthTexture = true; var a = new SerializedObject(asset);
        void I(string n, int v) { var p = a.FindProperty(n); if (p == null) { Debug.LogWarning("No URP setting " + n); return; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }
        I("m_MainLightShadowsSupported", 1); I("m_MainLightShadowmapResolution", 2048); I("m_AdditionalLightsRenderingMode", 1); I("m_AdditionalLightShadowsSupported", 1); I("m_AdditionalLightsShadowmapResolution", 4096); I("m_AdditionalLightsShadowResolutionTierHigh", 2048); I("m_AdditionalLightsShadowResolutionTierMedium", 1024); I("m_SoftShadowsSupported", 1); I("m_SoftShadowQuality", 3); a.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);
        GraphicsSettings.defaultRenderPipeline = asset; for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.renderPipeline = asset; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; }
    }
    static Material Make(string name, string shader) { var p = "Assets/Resources/Mat/" + name + ".mat"; var sh = Shader.Find(shader); if (sh == null) throw new Exception("Shader not found: " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh; return m; }
    static void Clear(Material m, bool add) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", add ? 2 : 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_ZWrite", 0); m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent; m.SetShaderPassEnabled("ShadowCaster", false); }
    static void Materials()
    {
        string json = File.ReadAllText("Assets/Resources/materials.json"); Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/" + n + ".png");
        foreach (Match x in Regex.Matches(json, "\"(\\w+)\":\\s*(\\{[^}]*\\})"))
        {
            var d = JsonUtility.FromJson<MatDef>(x.Groups[2].Value); var m = Make(x.Groups[1].Value, "Universal Render Pipeline/Lit"); var c = new Color(d.color[0], d.color[1], d.color[2], 1); m.SetFloat("_Metallic", d.metal); m.SetFloat("_WorkflowMode", 1);
            if (!string.IsNullOrEmpty(d.tex)) { var t = Tex(d.tex); if (t == null) throw new Exception("Texture missing: " + d.tex); m.SetTexture("_BaseMap", t); m.SetTexture("_MainTex", t); m.SetColor("_BaseColor", c); m.SetTexture("_BumpMap", Tex(d.tex + "_n")); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_SmoothnessTextureChannel", 1); m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); m.SetFloat("_Smoothness", 1); }
            else { m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", d.smooth); }
            if (d.glow != null && d.glow.Length == 3) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", new Color(d.glow[0], d.glow[1], d.glow[2]) * 2.2f); }
            if (d.alpha > 0) { c.a = d.alpha; m.SetColor("_BaseColor", c); Clear(m, false); } EditorUtility.SetDirty(m);
        }
        var smoke = Make("fx_smoke", "Universal Render Pipeline/Particles/Unlit"); smoke.SetTexture("_BaseMap", Tex("fx_smoke")); smoke.SetColor("_BaseColor", new Color(.25f, .25f, .26f, .5f)); Clear(smoke, false); var orb = Make("fx_orb", "Universal Render Pipeline/Unlit"); orb.SetColor("_BaseColor", new Color(.55f, .6f, .55f, .7f)); Clear(orb, true); var pr = Make("fx_print", "Universal Render Pipeline/Unlit"); pr.SetTexture("_BaseMap", Tex("fx_print")); Clear(pr, true); pr.SetFloat("_Cull", 0); foreach (var m in new[] { smoke, orb, pr }) EditorUtility.SetDirty(m);
    }
    static void Scene()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .03f; RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Trilight; new GameObject("Boot"); EditorSceneManager.SaveScene(s, "Assets/Settings/Main.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Settings/Main.unity", true) };
    }
    static void Player_()
    {
        PlayerSettings.companyName = "Dev"; PlayerSettings.productName = "PHASMO"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.runInBackground = true; var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ih = ps.FindProperty("activeInputHandler"); if (ih != null) { ih.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png"); if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.WSA.packageName = "PHASMO.Private"; PlayerSettings.WSA.applicationDescription = "A private ghost hunting game"; PlayerSettings.WSA.tileShortName = "PHASMO"; PlayerSettings.WSA.packageVersion = new Version(0, 1, Math.Max(0, int.TryParse(Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER"), out int n) ? n : 0), 0);
        foreach (var c in new[] { PlayerSettings.WSACapability.InternetClient, PlayerSettings.WSACapability.InternetClientServer, PlayerSettings.WSACapability.PrivateNetworkClientServer, PlayerSettings.WSACapability.Microphone }) PlayerSettings.WSA.SetCapability(c, true);
    }
    static void Check(BuildReport r) { if (r.summary.result != BuildResult.Succeeded) { foreach (var s in r.steps) foreach (var m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.LogError(m.content); throw new Exception("Build failed: " + r.summary.result); } Debug.Log("Built " + r.summary.outputPath); }

    public static void Xbox()
    {
        Setup(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.WindowsStoreApps, ScriptingImplementation.IL2CPP); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WSAPlayer, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WSAPlayer, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 }); EditorUserBuildSettings.wsaUWPBuildType = WSAUWPBuildType.D3D; EditorUserBuildSettings.wsaArchitecture = "x64";
        Check(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Settings/Main.unity" }, locationPathName = "Build/Xbox", target = BuildTarget.WSAPlayer, targetGroup = BuildTargetGroup.WSA, options = BuildOptions.None })); Manifest("Build/Xbox");
    }
    public static void Windows() { Setup(); Check(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Settings/Main.unity" }, locationPathName = "Build/PC/PHASMO.exe", target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None })); }

    /// <summary>Asks the Xbox for full game memory and power instead of the small app share.</summary>
    static void Manifest(string dir)
    {
        const string ns = "http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"; var f = Directory.GetFiles(dir, "Package.appxmanifest", SearchOption.AllDirectories).First(); var x = System.Xml.Linq.XDocument.Load(f); System.Xml.Linq.XNamespace r = ns; var root = x.Root; if (root.Attribute(System.Xml.Linq.XNamespace.Xmlns + "rescap") == null) root.Add(new System.Xml.Linq.XAttribute(System.Xml.Linq.XNamespace.Xmlns + "rescap", ns)); var ig = root.Attribute("IgnorableNamespaces"); if (ig == null) root.Add(new System.Xml.Linq.XAttribute("IgnorableNamespaces", "rescap")); else if (!ig.Value.Split(' ').Contains("rescap")) ig.Value += " rescap";
        var caps = root.Elements().First(e => e.Name.LocalName == "Capabilities"); if (!caps.Elements(r + "Capability").Any(e => (string)e.Attribute("Name") == "expandedResources")) { var last = caps.Elements().LastOrDefault(e => e.Name.LocalName == "Capability"); var add = new System.Xml.Linq.XElement(r + "Capability", new System.Xml.Linq.XAttribute("Name", "expandedResources")); if (last != null) last.AddAfterSelf(add); else caps.AddFirst(add); } x.Save(f); Debug.Log("Xbox game resources turned on");
    }
}

class PhasmoImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Textures")) return; var t = (TextureImporter)assetImporter; var n = Path.GetFileNameWithoutExtension(assetPath); t.mipmapEnabled = true; t.anisoLevel = 8; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ; if (n.EndsWith("_n")) t.textureType = TextureImporterType.NormalMap; else { t.sRGBTexture = true; t.alphaIsTransparency = n.StartsWith("fx_"); if (n.StartsWith("fx_")) t.wrapMode = TextureWrapMode.Clamp; }
    }
    void OnPreprocessAudio() { var a = (AudioImporter)assetImporter; a.forceToMono = true; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .75f; a.defaultSampleSettings = s; }
}
