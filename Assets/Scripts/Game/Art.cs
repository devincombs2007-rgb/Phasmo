using System;
using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>Loads models, materials and sounds.</summary>
    public static class Art
    {
        class Model { public Dam Data; public Mesh Mesh; public Material[] Mats; }
        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        // Big scenery that nothing collides with or reads back, so only the graphics card needs a copy. Never add a model that gets a MeshCollider.
        static readonly HashSet<string> drawnOnly = new HashSet<string> { "corn", "grass", "dressing", "yard", "barnstuff", "clutter" };
        public static Material Mat(string n) { if (!mats.TryGetValue(n, out var m)) mats[n] = m = Resources.Load<Material>("Mat/" + n); if (m == null) Debug.LogError("Missing material " + n); return m; }
        public static AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("Audio/" + n); if (c == null) Debug.LogWarning("Missing sound " + n); return c; }

        static Model Get(string name)
        {
            if (models.TryGetValue(name, out var m)) return m; var a = Resources.Load<TextAsset>("Models/" + name); if (a == null) { Debug.LogError("Missing model " + name); return null; }
            var d = Dam.Read(a.bytes); Resources.UnloadAsset(a); int n = d.Pos.Length / 3; var mesh = new Mesh { name = name, indexFormat = n > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            var v = new Vector3[n]; var no = new Vector3[n]; var uv = new Vector2[n]; for (int i = 0; i < n; i++) { v[i] = new Vector3(d.Pos[i * 3], d.Pos[i * 3 + 1], d.Pos[i * 3 + 2]); no[i] = new Vector3(d.Nor[i * 3], d.Nor[i * 3 + 1], d.Nor[i * 3 + 2]); uv[i] = new Vector2(d.Uv[i * 2], d.Uv[i * 2 + 1]); }
            mesh.vertices = v; mesh.normals = no; mesh.uv = uv; mesh.subMeshCount = d.Subs.Length; var mm = new Material[d.Subs.Length]; for (int i = 0; i < d.Subs.Length; i++) { mesh.SetTriangles(d.Subs[i].Tris, i, false); mm[i] = Mat(d.Subs[i].Material); }
            if (d.Bones.Length > 0)
            {
                var w = new BoneWeight[n]; for (int i = 0; i < n; i++) { int k = i * 4; w[i] = new BoneWeight { boneIndex0 = d.J[k], boneIndex1 = d.J[k + 1], boneIndex2 = d.J[k + 2], boneIndex3 = d.J[k + 3], weight0 = d.W[k], weight1 = d.W[k + 1], weight2 = d.W[k + 2], weight3 = d.W[k + 3] }; }
                mesh.boneWeights = w; var bp = new Matrix4x4[d.Bones.Length]; for (int i = 0; i < bp.Length; i++) { var b = d.Bones[i].Bind; for (int r = 0; r < 4; r++) bp[i].SetRow(r, new Vector4(b[r * 4], b[r * 4 + 1], b[r * 4 + 2], b[r * 4 + 3])); } mesh.bindposes = bp;
            }
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); if (drawnOnly.Contains(name)) mesh.UploadMeshData(true);
            d.Pos = d.Nor = d.Uv = d.W = null; d.J = null; foreach (var s in d.Subs) s.Tris = null;   // bones and clips are all that's read after this
            return models[name] = new Model { Data = d, Mesh = mesh, Mats = mm };
        }
        public static Mesh MeshOf(string name) => Get(name).Mesh;
        public static GameObject Make(string name, Transform parent = null, Vector3 pos = default, float yaw = 0)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); var m = Get(name); if (m == null) return go;
            go.AddComponent<MeshFilter>().sharedMesh = m.Mesh; go.AddComponent<MeshRenderer>().sharedMaterials = m.Mats; return go;
        }
        public static Puppet MakePuppet(string name)
        {
            var m = Get(name); var go = new GameObject(name); var bones = new Transform[m.Data.Bones.Length]; for (int i = 0; i < bones.Length; i++) { bones[i] = new GameObject(m.Data.Bones[i].Name).transform; bones[i].SetParent(m.Data.Bones[i].Parent < 0 ? go.transform : bones[m.Data.Bones[i].Parent], false); }
            var body = new GameObject("body"); body.transform.SetParent(go.transform, false); var r = body.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m.Mesh; r.sharedMaterials = m.Mats; r.bones = bones; r.rootBone = bones[0]; r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4;
            var p = go.AddComponent<Puppet>(); p.Setup(m.Data, bones, r); return p;
        }
        /// <summary>One-shot 3D sound that cleans up after itself. What it means decides how loud it may be, see Mix.</summary>
        public static AudioSource Play(string clip, Vector3 at, float vol = 1, float range = 14, float pitch = 1, bool flat = false)
        {
            var c = Clip(clip); if (c == null) return null; var go = new GameObject("snd " + clip); go.transform.position = at; var s = go.AddComponent<AudioSource>(); s.clip = c; s.pitch = pitch; s.spatialBlend = flat ? 0 : 1; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = range * .12f; s.maxDistance = range * 2; s.dopplerLevel = 0; var o = go.AddComponent<OneShot>(); o.Set(s, Mix.CueOf(clip), vol, flat);
            s.Play(); Captions.Sound(clip, at, range, flat); UnityEngine.Object.Destroy(go, c.length / Mathf.Max(.1f, Mathf.Abs(pitch)) + .2f); return s;
        }
        /// <summary>Walls and closed doors take the highs out of a sound.</summary>
        public static float Muffle(Vector3 at) { var cam = Camera.main; if (cam == null) return 22000; return Physics.Linecast(cam.transform.position, at + Vector3.up * .1f, 1 << World.SolidLayer | 1 << World.UsableLayer, QueryTriggerInteraction.Ignore) ? 1300 : 22000; }
        public static AudioSource Loop(GameObject on, string clip, float vol, bool flat, float range = 10) { var s = on.AddComponent<AudioSource>(); s.clip = Clip(clip); s.loop = true; s.volume = vol; s.spatialBlend = flat ? 0 : 1; s.minDistance = range * .12f; s.maxDistance = range * 2; s.dopplerLevel = 0; s.playOnAwake = false; return s; }
        public static int Pick(int n) => Random.Range(0, n);
    }

    /// <summary>Decides what you get to hear. Ghost steps, hunt warnings, voices and evidence always come through; everything else makes room.</summary>
    public static class Mix
    {
        static SoundRules rules = new SoundRules(); public static bool Private, Warning; /* set round a Play whose sound tells you how to live */ public static void Reset() => rules = new SoundRules(); public static float Gain(Cue c) => rules.Gain(c) * Prefs.Volume(c); public static bool Allow(Cue c) => rules.Allow(c); public static void Heard(Cue c, float loud) => rules.Heard(c, loud); public static void Still(float seconds) => rules.Still(seconds); public static void Break() => rules.Break();
        public static void Tick() { var m = Match.I; bool on = m != null && m.Running && !m.Over && Player.I; rules.Tick(Time.deltaTime, on && m.Hunting, on && Player.I.Hiding >= 0, on && m.Ghost && m.Ghost.Seen ? Vector3.Distance(m.Ghost.transform.position, Player.I.transform.position) : 99); }
        public static Cue CueOf(string clip)
        {
            if (Private) return Cue.PrivateScare; if (Warning) return Cue.HuntWarning; if (clip.StartsWith("amb_")) return Cue.Ambience; if (clip.StartsWith("say_") || clip == "beep5") return Cue.Evidence; if (clip.StartsWith("ghoststep")) return Cue.GhostSteps; if (clip.StartsWith("step")) return Cue.OwnSteps; if (clip.StartsWith("beep")) return Cue.Tool; if (clip.StartsWith("whisper")) return Cue.GhostNear;
            switch (clip) { case "riser": case "scream": case "kill": case "slam": case "hum": return Cue.HuntWarning; case "cry": case "heart": case "breath": return Cue.GhostNear; case "salt": case "match": case "blow": case "scribble": case "pickup": return Cue.Tool; default: return Cue.House; }
        }
    }
    public class OneShot : MonoBehaviour
    {
        AudioSource s; Cue cue; float vol, t; AudioLowPassFilter lp; public void Set(AudioSource a, Cue c, float v, bool flat) { s = a; cue = c; vol = v; s.volume = v * Mix.Gain(c); if (!flat) { lp = gameObject.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = Art.Muffle(transform.position); } if (c == Cue.Evidence) Mix.Heard(c, v); }
        void Update() { s.volume = vol * Mix.Gain(cue); if (cue == Cue.Evidence && s.isPlaying) Mix.Heard(cue, vol); if (lp && (t += Time.deltaTime) > .15f) { t = 0; lp.cutoffFrequency = Mathf.Lerp(lp.cutoffFrequency, Art.Muffle(transform.position), .6f); } }
    }

    /// <summary>Plays the animation baked in Blender, with cross-fades.</summary>
    public class Puppet : MonoBehaviour
    {
        Dam data; Transform[] bones; Vector3[] fromP; Quaternion[] fromR; int cur = -1; float time, fade, fadeLen = .2f; public float Speed = 1; public SkinnedMeshRenderer Skin { get; private set; } public Transform Head { get; private set; } public Transform Hand { get; private set; } public Vector2 Look; public string Playing => cur < 0 ? "" : data.Clips[cur].Name;
        public void Setup(Dam d, Transform[] b, SkinnedMeshRenderer s) { data = d; bones = b; Skin = s; fromP = new Vector3[b.Length]; fromR = new Quaternion[b.Length]; foreach (var t in b) { if (t.name == "head") Head = t; if (t.name == "handR") Hand = t; } Play(d.Clips[0].Name, 0); Pose(); }
        public void Play(string clip, float blend = .2f, bool restart = false)
        {
            int k = -1; for (int i = 0; i < data.Clips.Length; i++) if (data.Clips[i].Name == clip) { k = i; break; }   // every character, every frame: no closure
            if (k < 0 || k == cur && !restart) return; for (int i = 0; i < bones.Length; i++) { fromP[i] = bones[i].localPosition; fromR[i] = bones[i].localRotation; } cur = k; time = 0; fadeLen = Mathf.Max(.001f, blend); fade = blend > 0 ? 0 : 1;
        }
        void LateUpdate() { time += Time.deltaTime * Speed; fade = Mathf.Min(1, fade + Time.deltaTime / fadeLen); Pose(); }
        void Pose()
        {
            var c = data.Clips[cur]; float f = Mathf.Max(0, time * 30); int a, b; if (c.Loop) { f %= c.Frames; a = Mathf.Min(c.Frames - 1, (int)f); b = (a + 1) % c.Frames; } else { f = Mathf.Min(f, c.Frames - 1.001f); a = Mathf.Max(0, (int)f); b = Mathf.Min(c.Frames - 1, a + 1); } float t = f - (int)f; var k = c.Keys; int n = bones.Length;
            for (int i = 0; i < n; i++)
            {
                int x = (a * n + i) * 7, y = (b * n + i) * 7; var p = Vector3.Lerp(new Vector3(k[x], k[x + 1], k[x + 2]), new Vector3(k[y], k[y + 1], k[y + 2]), t); var q = Quaternion.Slerp(new Quaternion(k[x + 3], k[x + 4], k[x + 5], k[x + 6]), new Quaternion(k[y + 3], k[y + 4], k[y + 5], k[y + 6]), t);
                if (fade < 1) { float s = Mathf.SmoothStep(0, 1, fade); p = Vector3.Lerp(fromP[i], p, s); q = Quaternion.Slerp(fromR[i], q, s); } bones[i].localPosition = p; bones[i].localRotation = q;
            }
            if (Look != Vector2.zero && Head != null) Head.rotation = Quaternion.AngleAxis(Look.x, Vector3.up) * Quaternion.AngleAxis(Look.y, transform.right) * Head.rotation;
        }
    }
}
