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

    /// <summary>Anim/baller, written by Tools/blender/shot.py. The jumper is measured from the owner's own shooting form.</summary>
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
    /// Works for your own body and for your friends'.
    /// </summary>
    public class BallerRig : MonoBehaviour
    {
        /// <summary>What the hands are doing. Sent to the others as is.</summary>
        public const int Empty = -1, Winding = 1, PullUp = 2, Holding = 3;
        Puppet pup; Transform[] map; Vector3[] fromP; Quaternion[] fromR; BallerClip clip; float time, fade = 1, speed = 1, held; int code = Empty; Transform head; bool headless, own;

        public bool Active => clip != null;
        /// <summary>Following through: the ball has gone but the arm is still up.</summary>
        public bool Shooting => clip != null && clip.Release >= 0 && code == Empty;
        public float Clock => time;

        public void Setup(Puppet puppet, bool firstPerson)
        {
            pup = puppet; own = firstPerson; var byName = new Dictionary<string, Transform>(); foreach (var b in puppet.Skin.bones) byName[b.name] = b;
            Baller.Clip("hold"); map = new Transform[Baller.Bones.Length];
            for (int i = 0; i < map.Length; i++) byName.TryGetValue(Baller.Bones[i], out map[i]);
            fromP = new Vector3[map.Length]; fromR = new Quaternion[map.Length]; byName.TryGetValue("head", out head);
        }

        void Start_(string name, float blend)
        {
            var next = Baller.Clip(name); if (next == null) return;
            for (int i = 0; i < map.Length; i++) if (map[i] != null) { fromP[i] = map[i].localPosition; fromR[i] = map[i].localRotation; }
            clip = next; time = 0; speed = 1; fade = blend > 0 ? 0 : 1; this.blend = blend;
        }
        float blend = .12f;

        /// <summary>Call once a frame with what the hands are doing and how fast the body is moving.</summary>
        public void Drive(int now, float pace, float dt)
        {
            if (now != code)
            {
                if ((now == Winding || now == PullUp) && code != now) Start_(now == PullUp ? "pullup" : "shoot", .08f);
                else if (now == Empty && clip != null && clip.Release >= 0) { if (time > clip.Release * .4f) time = Mathf.Max(time, clip.Release); else Stop(); }   // let go, or thought better of it
                else if (now == Empty) Stop();
                if (now == Holding) held = 0;
                code = now;
            }
            if (code == Holding)
            {
                held += dt; string want = pace > .5f ? "walkball" : held < .7f ? "hold" : "dribble";
                if (clip == null || clip.Name != want) Start_(want, .15f);
                speed = want == "walkball" ? Mathf.Clamp(pace / 1.35f, .7f, 1.8f) : 1;
            }
            if (code == Empty && Shooting && pace > .4f && time > clip.Release + .5f) Stop();      // walking off ends the held follow-through
            if (clip == null) return;
            time += dt * speed; fade = Mathf.Min(1, fade + (blend > 0 ? dt / blend : 1));
            if (clip.Loop) { if (time >= clip.Frames / 30f) time -= clip.Frames / 30f; }
            else if ((code == Winding || code == PullUp) && time > clip.Release - .02f) time = clip.Release - .02f;   // wait at the top for the trigger
            else if (code == Empty && time >= clip.Length) Stop();
        }

        public void Stop()
        {
            if (clip == null) return; clip = null; code = Empty;
            if (!own) { pup.enabled = true; pup.Play("idle", .2f, true); }
        }

        /// <summary>Where the ball sits in the hands right now, in the world.</summary>
        public Vector3 BallAt
        {
            get
            {
                if (clip == null) return transform.TransformPoint(new Vector3(.12f, 1.1f, .35f));
                Frame(out int a, out int b, out float t); return transform.TransformPoint(Vector3.Lerp(clip.Ball[a], clip.Ball[b], t));
            }
        }
        public float HeadHeight => head != null ? head.position.y - transform.position.y : 1.6f;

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
            if (headless && head != null) head.localScale = Vector3.zero;
        }
        /// <summary>Your own head would only be in the way of the camera.</summary>
        public void HideHead() => headless = true;
    }
}
