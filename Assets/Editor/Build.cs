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
using UnityEngine.Rendering.HighDefinition;

/// <summary>Turns the project into an Xbox app with no clicking: makes materials, graphics settings and the scene, then builds.</summary>
public static class PhasmoBuild
{
    [Serializable] class MatDef { public string tex; public float meters, metal, smooth, alpha; public int own, leaf, two, unlit; public float bright; public string cut; public float[] color, glow; }
    const string S = "Assets/Settings/";

    [MenuItem("PHASMO/Set up project")] public static void Setup()
    {
        Directory.CreateDirectory("Assets/Settings"); Directory.CreateDirectory("Assets/Resources/Mat"); AssetDatabase.Refresh(); Pipeline(); Materials(); Scene(); Player_(); AssetDatabase.SaveAssets(); Debug.Log("PHASMO setup done");
    }
    static void Pipeline()
    {
        const string ap = S + "Phasmo_HDRP.asset"; var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(ap); if (asset == null) { asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>(); AssetDatabase.CreateAsset(asset, ap); }
        var r = asset.currentPlatformRenderPipelineSettings; r.supportSSR = true; r.supportSSGI = true; r.supportSSAO = true; r.supportSubsurfaceScattering = true; r.supportVolumetrics = true; r.supportMotionVectors = true; r.supportShadowMask = false; r.supportRayTracing = false; r.supportLightLayers = true; r.supportWater = false; r.supportDecals = false; r.supportDistortion = false; r.supportVolumetricClouds = false; r.supportCustomPass = false; r.supportScreenSpaceLensFlare = false; r.supportDataDrivenLensFlare = false; r.supportTransparentBackface = false; r.lightProbeSystem = RenderPipelineSettings.LightProbeSystem.LegacyLightProbes;
        r.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R16G16B16A16; r.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly; var h = r.hdShadowInitParams; h.punctualShadowFilteringQuality = HDShadowFilteringQuality.High; h.directionalShadowFilteringQuality = HDShadowFilteringQuality.Medium; h.supportContactShadows = true; h.punctualLightShadowAtlas.shadowAtlasResolution = 8192; r.hdShadowInitParams = h; asset.currentPlatformRenderPipelineSettings = r; EditorUtility.SetDirty(asset);
        GraphicsSettings.defaultRenderPipeline = asset; for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.renderPipeline = asset; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; }
        typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings").GetMethod("Ensure", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, new object[] { true });
        const string sp = "Assets/Resources/Skin.asset"; skin = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(sp); if (skin == null) { skin = ScriptableObject.CreateInstance<DiffusionProfileSettings>(); AssetDatabase.CreateAsset(skin, sp); } skin.scatteringDistance = new Color(.62f, .24f, .17f); skin.transmissionTint = new Color(.75f, .22f, .16f); EditorUtility.SetDirty(skin); AssetDatabase.SaveAssets();
    }
    static DiffusionProfileSettings skin;
    static Material Make(string name, string shader) { var p = "Assets/Resources/Mat/" + name + ".mat"; var sh = Shader.Find(shader); if (sh == null) throw new Exception("Shader not found: " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh; return m; }
    static void Done(Material m) { HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }
    static void Materials()
    {
        string json = File.ReadAllText("Assets/Resources/materials.json") + File.ReadAllText("Assets/Resources/materials_maps.json"); Texture2D Find(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/" + n + ".png"); return t != null ? t : AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Textures/" + n + ".jpg"); } Texture2D Tex(string n) => Find(n) ?? throw new Exception("Texture missing: " + n + ". Run Tools/blender/textures.py first.");
        foreach (Match x in Regex.Matches(json, "\"(\\w+)\":\\s*(\\{[^}]*\\})"))
        {
            var d = JsonUtility.FromJson<MatDef>(x.Groups[2].Value); string n = x.Groups[1].Value;
            if (d.unlit == 1)
            {   // painted with its own light (what is under the ritual circle): brightness over 1 blooms
                var u = Make(n, "HDRP/Unlit"); float b = d.bright > 0 ? d.bright : 1; u.SetColor("_UnlitColor", new Color(d.color[0] * b, d.color[1] * b, d.color[2] * b));
                if (!string.IsNullOrEmpty(d.tex)) u.SetTexture("_UnlitColorMap", Tex(d.tex)); u.SetFloat("_DoubleSidedEnable", 1); Done(u); continue;
            }
            var m = Make(n, "HDRP/Lit"); m.SetColor("_BaseColor", new Color(d.color[0], d.color[1], d.color[2], d.alpha > 0 ? d.alpha : 1));
            if (!string.IsNullOrEmpty(d.cut)) { m.SetTexture("_BaseColorMap", Tex(d.tex)); m.SetFloat("_Smoothness", d.smooth); if (d.cut == "clip") { HDMaterial.SetAlphaClipping(m, true); HDMaterial.SetAlphaCutoff(m, .5f); } if (d.cut == "blend") { HDMaterial.SetSurfaceType(m, true); m.SetFloat("_BlendMode", 0); m.SetFloat("_ReceivesSSRTransparent", 0); } }
            else if (d.own == 1)
            {   // free scanned assets: some come without every map
                m.SetTexture("_BaseColorMap", Tex(d.tex)); var nm = Find(d.tex + "_n"); var mk = Find(d.tex + "_m"); if (nm != null) { m.SetTexture("_NormalMap", nm); m.SetFloat("_NormalScale", 1); } var em = Find(d.tex + "_e"); if (em != null) m.SetTexture("_EmissiveColorMap", em);   // cracks that glow (the demon)
                if (mk != null) { m.SetTexture("_MaskMap", mk); m.SetFloat("_Metallic", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); } else { m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", d.smooth > 0 ? d.smooth : .3f); }
                if (d.two == 1 || d.leaf == 1) { m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 1); } if (d.leaf == 1) { HDMaterial.SetAlphaClipping(m, true); HDMaterial.SetAlphaCutoff(m, .42f); }
            }
            else if (!string.IsNullOrEmpty(d.tex)) { m.SetTexture("_BaseColorMap", Tex(d.tex)); m.SetTexture("_NormalMap", Tex(d.tex + "_n")); m.SetFloat("_NormalScale", 1); m.SetTexture("_MaskMap", Tex(d.tex + "_m")); m.SetFloat("_Metallic", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); }
            else { m.SetFloat("_Metallic", d.metal); m.SetFloat("_Smoothness", d.smooth); }
            if (n == "ghost_head" || n == "ghost_body" || n == "ghostm_head" || n == "ghostm_body" || n.StartsWith("true_") && (n.EndsWith("_head") || n.EndsWith("_body")) || n == "hunter_head" || n == "ghost_skin" || n == "skin_human" || n == "wax" || n == "eye") { m.SetMaterialType(MaterialId.LitSSS); HDMaterial.SetDiffusionProfile(m, skin); m.SetFloat("_SubsurfaceMask", n == "ghost_skin" ? .8f : 1); m.SetFloat("_TransmissionEnable", 0); }
            if (d.glow != null && d.glow.Length == 3) { HDMaterial.SetUseEmissiveIntensity(m, false); HDMaterial.SetEmissiveColor(m, new Color(d.glow[0], d.glow[1], d.glow[2]) * 4); }
            if (d.alpha > 0) HDMaterial.SetSurfaceType(m, true); Done(m);
        }
        var feed = Make("fx_screen", "HDRP/Unlit"); feed.SetColor("_UnlitColor", new Color(.72f, .72f, .72f)); Done(feed);
        var rain = Make("fx_rain", "HDRP/Unlit"); rain.SetColor("_UnlitColor", new Color(.17f, .20f, .26f, .42f)); rain.SetFloat("_DoubleSidedEnable", 1); HDMaterial.SetSurfaceType(rain, true); rain.SetFloat("_BlendMode", 0); Done(rain);
        var breath = Make("fx_breath", "HDRP/Unlit"); breath.SetColor("_UnlitColor", new Color(.3f, .32f, .34f, .3f)); breath.SetFloat("_DoubleSidedEnable", 1); HDMaterial.SetSurfaceType(breath, true); breath.SetFloat("_BlendMode", 0); Done(breath);
        var ash = Make("fx_ash", "HDRP/Unlit"); ash.SetColor("_UnlitColor", new Color(.055f, .052f, .048f, .8f)); ash.SetFloat("_DoubleSidedEnable", 1); HDMaterial.SetSurfaceType(ash, true); ash.SetFloat("_BlendMode", 0); Done(ash);
        var flame = Make("fx_flame", "HDRP/Unlit"); flame.SetTexture("_UnlitColorMap", Tex("fx_flame")); flame.SetColor("_UnlitColor", new Color(2.6f, 2.2f, 1.8f)); flame.SetFloat("_DoubleSidedEnable", 1); HDMaterial.SetSurfaceType(flame, true); flame.SetFloat("_BlendMode", 1); Done(flame);
        var ember = Make("fx_ember", "HDRP/Unlit"); ember.SetColor("_UnlitColor", new Color(5f, 1.5f, .25f)); ember.SetFloat("_DoubleSidedEnable", 1); Done(ember);
        var orb = Make("fx_orb", "HDRP/Unlit"); orb.SetColor("_UnlitColor", new Color(.55f, .6f, .55f, .7f)); var pr = Make("fx_print", "HDRP/Unlit"); pr.SetTexture("_UnlitColorMap", Tex("fx_print")); pr.SetFloat("_DoubleSidedEnable", 1); foreach (var m in new[] { orb, pr }) { HDMaterial.SetSurfaceType(m, true); m.SetFloat("_BlendMode", 1); Done(m); }
    }
    static void Scene()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.fog = false; new GameObject("Boot"); EditorSceneManager.SaveScene(s, "Assets/Settings/Main.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Settings/Main.unity", true) };
    }
    static void Player_()
    {
        PlayerSettings.companyName = "Dev"; PlayerSettings.productName = "PHANTOMIA"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.runInBackground = true;
        // The one scene is empty and everything is made by code, so the build can't see what is used. Stripping would cut things the game asks for
        // at run time (the sphere collider CreatePrimitive adds, for one), and the fields JsonUtility fills.
        PlayerSettings.stripEngineCode = false; PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WindowsStoreApps, ManagedStrippingLevel.Minimal); var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var ih = ps.FindProperty("activeInputHandler"); if (ih != null) { ih.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png"); if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.WSA.packageName = "PHASMO.Private"; PlayerSettings.WSA.applicationDescription = "A private ghost hunting game"; PlayerSettings.WSA.tileShortName = "PHANTOMIA"; PlayerSettings.WSA.packageVersion = new Version(0, 1, Math.Max(0, int.TryParse(Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER"), out int n) ? n : 0), 0);
        foreach (var c in new[] { PlayerSettings.WSACapability.InternetClient, PlayerSettings.WSACapability.InternetClientServer, PlayerSettings.WSACapability.PrivateNetworkClientServer, PlayerSettings.WSACapability.Microphone }) PlayerSettings.WSA.SetCapability(c, true);
    }
    static void Check(BuildReport r) { if (r.summary.result != BuildResult.Succeeded) { foreach (var s in r.steps) foreach (var m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.LogError(m.content); throw new Exception("Build failed: " + r.summary.result); } Debug.Log("Built " + r.summary.outputPath); }

    public static void Xbox()
    {
        Setup();
#if ENABLE_INPUT_SYSTEM
        Debug.Log("PHASMO setup: the Input System is on");
#else
        Debug.LogWarning("PHASMO setup: the Input System was OFF when this editor started; check the controller works");
#endif
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.WindowsStoreApps, ScriptingImplementation.IL2CPP); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WSAPlayer, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.WSAPlayer, new[] { GraphicsDeviceType.Direct3D12 }); EditorUserBuildSettings.wsaUWPBuildType = WSAUWPBuildType.D3D; EditorUserBuildSettings.wsaArchitecture = "x64";
        Check(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Settings/Main.unity" }, locationPathName = "Build/Xbox", target = BuildTarget.WSAPlayer, targetGroup = BuildTargetGroup.WSA, options = BuildOptions.None })); Manifest("Build/Xbox");
    }
    public static void Windows() { Setup(); Check(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Settings/Main.unity" }, locationPathName = "Build/PC/PHASMO.exe", target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None })); }

    /// <summary>Asks the Xbox for full game memory and power instead of the small app share, and makes sure the network and mic permissions are there.</summary>
    static void Manifest(string dir)
    {
        const string ns = "http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"; var f = Directory.GetFiles(dir, "Package.appxmanifest", SearchOption.AllDirectories).First(); var x = System.Xml.Linq.XDocument.Load(f); System.Xml.Linq.XNamespace r = ns; var root = x.Root; if (root.Attribute(System.Xml.Linq.XNamespace.Xmlns + "rescap") == null) root.Add(new System.Xml.Linq.XAttribute(System.Xml.Linq.XNamespace.Xmlns + "rescap", ns)); var ig = root.Attribute("IgnorableNamespaces"); if (ig == null) root.Add(new System.Xml.Linq.XAttribute("IgnorableNamespaces", "rescap")); else if (!ig.Value.Split(' ').Contains("rescap")) ig.Value += " rescap";
        var caps = root.Elements().FirstOrDefault(e => e.Name.LocalName == "Capabilities"); if (caps == null) root.Add(caps = new System.Xml.Linq.XElement(root.Name.Namespace + "Capabilities"));
        bool Has(string name) => caps.Elements().Any(e => (string)e.Attribute("Name") == name);
        // The schema wants Capability elements first and DeviceCapability elements last.
        foreach (var name in new[] { "internetClient", "internetClientServer", "privateNetworkClientServer" }) if (!Has(name)) caps.AddFirst(new System.Xml.Linq.XElement(root.Name.Namespace + "Capability", new System.Xml.Linq.XAttribute("Name", name)));
        if (!Has("microphone")) caps.Add(new System.Xml.Linq.XElement(root.Name.Namespace + "DeviceCapability", new System.Xml.Linq.XAttribute("Name", "microphone")));
        if (!caps.Elements(r + "Capability").Any(e => (string)e.Attribute("Name") == "expandedResources")) { var last = caps.Elements().LastOrDefault(e => e.Name.LocalName == "Capability"); var add = new System.Xml.Linq.XElement(r + "Capability", new System.Xml.Linq.XAttribute("Name", "expandedResources")); if (last != null) last.AddAfterSelf(add); else caps.AddFirst(add); } x.Save(f); Debug.Log("PHASMO setup: manifest asks for " + string.Join(", ", caps.Elements().Select(e => (string)e.Attribute("Name"))));
    }
}

class PhasmoImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.Contains("Resources/Sky")) { var k = (TextureImporter)assetImporter; k.textureShape = TextureImporterShape.TextureCube; k.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; k.sRGBTexture = false; k.mipmapEnabled = true; k.maxTextureSize = 2048; return; }
        if (!assetPath.Contains("Resources/Textures")) return; var t = (TextureImporter)assetImporter; var n = Path.GetFileNameWithoutExtension(assetPath); t.mipmapEnabled = true; t.anisoLevel = 8; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ; if (n.EndsWith("_m")) t.sRGBTexture = false; else if (n.EndsWith("_n")) t.textureType = TextureImporterType.NormalMap; else { t.sRGBTexture = true; bool over = n.StartsWith("fx_") || n.StartsWith("dc_"); t.alphaIsTransparency = over; if (over) t.wrapMode = TextureWrapMode.Clamp; if (n.StartsWith("dc_leaf") || n.StartsWith("dc_hole") || n == "dc_bare" || n.EndsWith("_hair") || File.Exists(Path.ChangeExtension(assetPath, null) + ".leaf")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .5f; } }
    }
    void OnPreprocessAudio() { var a = (AudioImporter)assetImporter; a.forceToMono = true; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .75f; a.defaultSampleSettings = s; }
}
