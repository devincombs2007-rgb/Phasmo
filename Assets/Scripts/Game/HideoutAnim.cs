using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
namespace Phasmo
{
    /// <summary>One basketball animation: bone poses at 30 a second, and where the ball is in each of them.</summary>
    public sealed class BallerClip
    {
        public string Name; public int Frames; public bool Loop; public float Release = -1; public float[] Keys; public Vector3[] Ball;
        public float Length => (Frames - 1) / 30f;
    }

    /// <summary>Anim/baller, written by Tools/blender/shot.py from captured jump shots and dribbling.</summary>
    public static class Baller
    {
        public static string[] Bones = new string[0];
        static readonly Dictionary<string, BallerClip> clips = new Dictionary<string, BallerClip>(); static bool tried;

        public static BallerClip Clip(string name) { Load(); return clips.TryGetValue(name, out var c) ? c : null; }
        static void Load()
        {
            if (tried) return; tried = true; var asset = Resources.Load<TextAsset>("Anim/baller"); if (asset == null) { Debug.LogError("Missing Anim/baller"); return; }
            using (var r = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "HAN1") return;
                string Text() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
                Bones = new string[r.ReadInt32()]; for (int i = 0; i < Bones.Length; i++) Bones[i] = Text();
                int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    var c = new BallerClip { Name = Text(), Frames = r.ReadInt32(), Loop = r.ReadInt32() != 0, Release = r.ReadSingle() };
                    c.Keys = new float[c.Frames * Bones.Length * 7]; for (int k = 0; k < c.Keys.Length; k++) c.Keys[k] = r.ReadSingle();
                    c.Ball = new Vector3[c.Frames]; for (int f = 0; f < c.Frames; f++) c.Ball[f] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    clips[c.Name] = c;
                }
            }
            Resources.UnloadAsset(asset);
        }
    }

    /// <summary>
    /// Takes over an investigator's bones while there's a ball in their hands, then hands them back to the usual walk and idle.
    /// Works for your own arms and for your friends.
    /// </summary>
    public class BallerRig : MonoBehaviour
    {
        /// <summary>What the hands are doing. Sent to the others as is.</summary>
        public const int Empty = -1, Winding = 1, PullUp = 2, Holding = 3;
        const float Top = .02f;
        Puppet pup; Transform[] map; Vector3[] fromP; Quaternion[] fromR; Vector3 fromBall; BallerClip clip; float time, fade = 1, blend = .12f, speed = 1, held, grace, lastY; int code = Empty; bool own, moving, falling, letting; Mesh arms;

        public bool Active => clip != null;
        /// <summary>The jump shot is on, from the gather to the end of the follow-through.</summary>
        public bool Gun => clip != null && clip.Release >= 0;
        /// <summary>Following through: the ball has gone but the arm is still up.</summary>
        public bool Shooting => Gun && code == Empty;
        public float Clock => time;
        public float ReleaseAt => Gun ? clip.Release : 0;
        public string ClipName => clip?.Name;
        /// <summary>Let go, and the arms have got to the top: now the ball can leave.</summary>
        public bool Ready => !Gun || time >= clip.Release - Top - .001f;
        /// <summary>The dribble met the floor on this frame.</summary>
        public bool Bounced { get; private set; }

        public void Setup(Puppet puppet, bool firstPerson)
        {
            pup = puppet; own = firstPerson; var byName = new Dictionary<string, Transform>(); foreach (var b in puppet.Skin.bones) byName[b.name] = b;
            Baller.Clip("hold"); map = new Transform[Baller.Bones.Length];
            for (int i = 0; i < map.Length; i++) byName.TryGetValue(Baller.Bones[i], out map[i]);
            fromP = new Vector3[map.Length]; fromR = new Quaternion[map.Length];
        }

        /// <summary>Your own head and body would only be in the way of the camera: keep the arms and hands, nothing else.</summary>
        public void ArmsOnly()
        {
            var mesh = arms = Instantiate(pup.Skin.sharedMesh); var bones = pup.Skin.bones; var arm = new bool[bones.Length];
            for (int i = 0; i < arm.Length; i++) { var n = bones[i].name; arm[i] = n.Contains("UpperArm") || n.Contains("Forearm") || n.Contains("hand") || n.Contains("Finger"); }
            var w = mesh.boneWeights;
            bool On(int v) { var k = w[v]; return (arm[k.boneIndex0] ? k.weight0 : 0) + (arm[k.boneIndex1] ? k.weight1 : 0) + (arm[k.boneIndex2] ? k.weight2 : 0) + (arm[k.boneIndex3] ? k.weight3 : 0) > .5f; }
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s); var keep = new List<int>();
                for (int i = 0; i + 2 < t.Length; i += 3) if (On(t[i]) && On(t[i + 1]) && On(t[i + 2])) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
                mesh.SetTriangles(keep.ToArray(), s, false);
            }
            pup.Skin.sharedMesh = mesh; pup.Skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void OnDestroy() { if (arms) Destroy(arms); }

        static bool Dribbles(BallerClip c) => c.Name == "dribble" || c.Name == "walkball";

        void Start_(string name, float over)
        {
            var next = Baller.Clip(name); if (next == null) return;
            if (clip == null && own) over = 0;                 // the arms have been out of sight: nothing to blend from
            fromBall = clip == null ? next.Ball[0] : BallLocal;
            for (int i = 0; i < map.Length; i++) if (map[i] != null) { fromP[i] = map[i].localPosition; fromR[i] = map[i].localRotation; }
            // standing to walking and back keeps the dribble's beat
            float at = clip != null && Dribbles(clip) && Dribbles(next) ? time / (clip.Frames / 30f) % 1 * (next.Frames / 30f) : 0;
            clip = next; time = at; speed = 1; blend = over; fade = over > 0 ? 0 : 1; letting = falling = false; lastY = 0; pup.enabled = false;
        }

        /// <summary>The button came up: run the arms on to the top, quickly if they weren't there yet.</summary>
        public void LetGo() { if (!Gun || letting) return; letting = true; speed = Mathf.Max(1, (clip.Release - time) / .09f); }

        /// <summary>Call once a frame with what the hands are doing and how fast the body is moving.</summary>
        public void Drive(int now, float pace, float dt)
        {
            Bounced = false; moving = moving ? pace > .3f : pace > .7f;
            bool was = code == Winding || code == PullUp;
            if (now == code) grace = 0;
            else if (now == Winding || now == PullUp) { if (!was) Start_(now == PullUp ? "pullup" : "shoot", .1f); code = now; }
            else if (now == Empty)
            {
                if (Gun && time > .2f) { LetGo(); code = Empty; }       // the shot's away
                else Stop();                                            // or thought better of
            }
            else if (was && !own && (grace += dt) < .3f) { }            // word that the ball has gone can trail word that the button is up
            else { held = 0; code = now; }
            if (code == Holding)
            {
                held += dt; string want = moving ? "walkball" : held < .7f ? "hold" : "dribble";
                if (clip == null || clip.Name != want) Start_(want, .18f);
                speed = want == "walkball" ? Mathf.Clamp(pace / 1.5f, .75f, 1.7f) : 1;
            }
            if (code == Empty && Shooting && moving && time > clip.Release + .5f) Stop();      // walking off ends the held follow-through
            if (clip == null) return;
            time += dt * speed; fade = Mathf.Min(1, fade + (blend > 0 ? dt / blend : 1));
            if (clip.Loop) { float length = clip.Frames / 30f; if (time >= length) time %= length; }
            else
            {
                if ((code == Winding || code == PullUp) && time > clip.Release - Top) time = clip.Release - Top;   // wait at the top for the button
                if (code == Empty && time >= clip.Release - Top) speed = 1;
                if (code == Empty && time >= (own ? clip.Release + .65f : clip.Length)) Stop();
            }
            if (clip != null && Dribbles(clip) && fade >= 1)
            {
                float y = BallLocal.y;
                if (y < lastY - .002f) falling = true;
                else if (falling && y > lastY + .002f) { falling = false; Bounced = lastY < .45f; }
                lastY = y;
            }
        }

        public void Stop()
        {
            code = Empty; letting = false; grace = 0; if (clip == null) return; clip = null;
            if (!own) { pup.enabled = true; pup.Play("idle", .2f, true); }
        }

        /// <summary>Where the ball sits, seen from the feet: in the hands, or on its way between them and the floor.</summary>
        public Vector3 BallLocal
        {
            get
            {
                if (clip == null) return new Vector3(.12f, 1.1f, .35f);
                Frame(out int a, out int b, out float t); var at = Vector3.Lerp(clip.Ball[a], clip.Ball[b], t);
                return fade < 1 ? Vector3.Lerp(fromBall, at, Mathf.SmoothStep(0, 1, fade)) : at;
            }
        }
        public Vector3 BallAt => transform.TransformPoint(BallLocal);
        /// <summary>Where the ball is at a moment of a clip.</summary>
        public static Vector3 BallIn(string name, float at)
        {
            var c = Baller.Clip(name); if (c == null) return new Vector3(.12f, 1.1f, .35f);
            float f = Mathf.Clamp(at * 30, 0, c.Frames - 1); int a = (int)f; return Vector3.Lerp(c.Ball[a], c.Ball[Mathf.Min(c.Frames - 1, a + 1)], f - a);
        }

        /// <summary>Where the ball is at the top of a clip's bounce.</summary>
        public static Vector3 BallTop(string name)
        {
            var c = Baller.Clip(name); if (c == null) return new Vector3(.12f, 1.1f, .35f);
            var top = c.Ball[0]; foreach (var at in c.Ball) if (at.y > top.y) top = at;
            return top;
        }

        void Frame(out int a, out int b, out float t)
        {
            float f = Mathf.Max(0, time * 30);
            if (clip.Loop) { f %= clip.Frames; a = Mathf.Min(clip.Frames - 1, (int)f); b = (a + 1) % clip.Frames; }
            else { f = Mathf.Min(f, clip.Frames - 1.001f); a = Mathf.Max(0, (int)f); b = Mathf.Min(clip.Frames - 1, a + 1); }
            t = f - (int)f;
        }

        void LateUpdate()
        {
            if (clip == null) return; if (pup.enabled) pup.enabled = false;
            Frame(out int a, out int b, out float t); var k = clip.Keys; int n = map.Length;
            for (int i = 0; i < n; i++)
            {
                if (map[i] == null) continue; int x = (a * n + i) * 7, y = (b * n + i) * 7;
                var p = Vector3.Lerp(new Vector3(k[x], k[x + 1], k[x + 2]), new Vector3(k[y], k[y + 1], k[y + 2]), t);
                var q = Quaternion.Slerp(new Quaternion(k[x + 3], k[x + 4], k[x + 5], k[x + 6]), new Quaternion(k[y + 3], k[y + 4], k[y + 5], k[y + 6]), t);
                if (fade < 1) { float s = Mathf.SmoothStep(0, 1, fade); p = Vector3.Lerp(fromP[i], p, s); q = Quaternion.Slerp(fromR[i], q, s); }
                map[i].localPosition = p; map[i].localRotation = q;
            }
        }
    }
}
