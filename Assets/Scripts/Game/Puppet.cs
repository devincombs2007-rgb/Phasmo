using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// Plays the animation baked by Tools/anim/bake.py on a character made with Art.MakePuppet.
    ///
    ///   Play("walk", .2f)   cross-fade to a clip; both keep moving while they mix, and one gait picks up the other's step
    ///   Speed               how fast it runs (negative walks backwards); for a gait, ground speed / Stride(clip)
    ///   Look                x turns and y tips the chest, neck and head (degrees; +y looks down)
    ///   Twist               turns the hips and legs under a chest that keeps facing forward, for walking sideways
    ///   Hold("hold")        lays a clip's arms over whatever the body is doing; null lets them go
    ///   Poke()              a short movement of the right forearm: a button pressed, a switch thrown
    ///
    /// Everything is worked out from what is passed in, so the same calls look the same on every console.
    /// </summary>
    public class Puppet : MonoBehaviour
    {
        Dam data; Transform[] bones;
        int cur = -1, prev = -1; float time, prevTime, prevSpeed, fade = 1, fadeLen = .2f;
        int posedFrame; Vector3[] baseP, fromP; Quaternion[] baseR, fromR;                              // the clip's pose, before anything is laid over it
        public float Speed = 1, Twist; public Vector2 Look;
        public SkinnedMeshRenderer Skin { get; private set; } public Transform Head { get; private set; } public Transform Hand { get; private set; }
        /// <summary>Called once this frame's pose is on the bones: the moment to put something in a hand.</summary>
        public System.Action Posed;

        // ---------- the arms laid over the top ----------
        int hold = -1; float rightWeight, leftWeight, poke = 1; int[] arms; bool[] rightArm, upperArm, armed; Quaternion[] laid; bool laying;
        Transform hips, spine1, spine2, neck, leftClavicle, rightClavicle, rightForearm;
        static readonly Dictionary<Dam.Clip, float> strides = new Dictionary<Dam.Clip, float>();

        public void Setup(Dam d, Transform[] b, SkinnedMeshRenderer s)
        {
            data = d; bones = b; Skin = s; int n = b.Length; baseP = new Vector3[n]; fromP = new Vector3[n]; baseR = new Quaternion[n]; fromR = new Quaternion[n];
            var list = new List<int>(); rightArm = new bool[n]; upperArm = new bool[n]; laid = new Quaternion[n]; armed = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var t = b[i]; var name = t.name;
                if (name == "head") Head = t; else if (name == "handR") Hand = t; else if (name == "hips") hips = t; else if (name == "Spine1") spine1 = t; else if (name == "Spine2") spine2 = t;
                else if (name == "Neck") neck = t; else if (name == "L Clavicle") leftClavicle = t; else if (name == "R Clavicle") rightClavicle = t;
                if (name == "R Forearm") rightForearm = t;
                bool right = name == "handR" || name == "R UpperArm" || name == "R Forearm" || name.StartsWith("R Finger"), left = name == "handL" || name == "L UpperArm" || name == "L Forearm" || name.StartsWith("L Finger");
                if (right || left) { list.Add(i); rightArm[i] = right; upperArm[i] = name.EndsWith("UpperArm"); }
            }
            arms = list.ToArray(); Play(d.Clips[0].Name, 0); Pose(0);
        }

        int Find(string clip) { for (int i = 0; i < data.Clips.Length; i++) if (data.Clips[i].Name == clip) return i; return -1; }   // every character, every frame: no closure
        public bool Has(string clip) => Find(clip) >= 0;
        public string Playing => cur < 0 ? "" : data.Clips[cur].Name;
        /// <summary>How long a clip runs at normal speed, in seconds.</summary>
        public float Length(string clip) { int k = Find(clip); return k < 0 ? 0 : data.Clips[k].Frames / 30f; }
        /// <summary>Seconds into the current clip.</summary>
        public float At { get => time; set => time = value; }
        /// <summary>How far round its cycle the current clip is, 0 to 1. Gaits start on the left foot and reach the right at a half.</summary>
        public float Phase => cur < 0 ? 0 : Mathf.Repeat(time * 30 / data.Clips[cur].Frames, 1);
        /// <summary>The ground speed a gait was captured at, for a character of normal size. 0 if the clip doesn't travel.</summary>
        public float Stride(string clip) { int k = Find(clip); return k < 0 ? 0 : Stride(k); }
        float Stride(int k) { var c = data.Clips[k]; if (!strides.TryGetValue(c, out var v)) strides[c] = v = Gaits.GroundSpeed(data, c); return v; }

        public void Play(string clip, float blend = .2f, bool restart = false)
        {
            int k = Find(clip); if (k < 0 || k == cur && !restart) return;
            float step = cur >= 0 && Stride(cur) > 0 && Stride(k) > 0 ? Phase : -1;          // one gait into another keeps the same foot forward
            if (blend > 0 && cur >= 0)
            {
                bool live = enabled && Time.frameCount - posedFrame <= 1;                         // false once something else has had the bones
                if (live && fade >= 1) { prev = cur; prevTime = time; prevSpeed = Speed; }        // the old clip carries on while it fades
                else
                {
                    // Mid-fade, or something else has been posing us: fade from the pose as it stands.
                    prev = -1; for (int i = 0; i < bones.Length; i++) { if (live) { fromP[i] = baseP[i]; fromR[i] = baseR[i]; } else { fromP[i] = bones[i].localPosition; fromR[i] = bones[i].localRotation; } }
                }
                fade = 0; fadeLen = blend;
            }
            else { fade = 1; prev = -1; }
            cur = k; time = step >= 0 ? step * data.Clips[k].Frames / 30f : 0;
        }

        /// <summary>A clip whose arms to lay over the body ("hold", "holdcam", ...). Null or "" for empty hands.</summary>
        public void Hold(string clip)
        {
            int k = string.IsNullOrEmpty(clip) ? -1 : Find(clip);
            if (k >= 0 && k != hold) hold = k; laying = k >= 0;
        }
        public void Poke() => poke = 0;

        void LateUpdate() { float dt = Time.deltaTime; time += dt * Speed; if (prev >= 0) prevTime += dt * prevSpeed; fade = Mathf.Min(1, fade + dt / fadeLen); Pose(dt); Posed?.Invoke(); }

        void Frames(int clip, float at, out int a, out int b, out float t)
        {
            var c = data.Clips[clip]; float f = at * 30;
            if (c.Loop) { f = Mathf.Repeat(f, c.Frames); a = Mathf.Min(c.Frames - 1, (int)f); b = (a + 1) % c.Frames; }
            else { f = Mathf.Max(0, Mathf.Min(f, c.Frames - 1.001f)); a = (int)f; b = Mathf.Min(c.Frames - 1, a + 1); }
            t = f - (int)f;
        }
        static Vector3 P(float[] k, int i) => new Vector3(k[i], k[i + 1], k[i + 2]);
        static Quaternion Q(float[] k, int i) => new Quaternion(k[i + 3], k[i + 4], k[i + 5], k[i + 6]);

        void Pose(float dt)
        {
            posedFrame = Time.frameCount; int n = bones.Length; var k = data.Clips[cur].Keys; Frames(cur, time, out int a, out int b, out float t);
            float mix = fade < 1 ? Mathf.SmoothStep(0, 1, fade) : 1; float[] old = null; int oa = 0, ob = 0; float ot = 0;
            if (mix < 1 && prev >= 0) { old = data.Clips[prev].Keys; Frames(prev, prevTime, out oa, out ob, out ot); }
            for (int i = 0; i < n; i++)
            {
                int x = (a * n + i) * 7, y = (b * n + i) * 7; var p = Vector3.Lerp(P(k, x), P(k, y), t); var q = Quaternion.Slerp(Q(k, x), Q(k, y), t);
                if (mix < 1)
                {
                    Vector3 fp; Quaternion fq;
                    if (old != null) { int u = (oa * n + i) * 7, v = (ob * n + i) * 7; fp = Vector3.Lerp(P(old, u), P(old, v), ot); fq = Quaternion.Slerp(Q(old, u), Q(old, v), ot); }
                    else { fp = fromP[i]; fq = fromR[i]; }
                    p = Vector3.Lerp(fp, p, mix); q = Quaternion.Slerp(fq, q, mix);
                }
                baseP[i] = p; baseR[i] = q; bones[i].localPosition = p; bones[i].localRotation = q;
            }
            if (mix >= 1) prev = -1;
            if (Twist != 0 && hips != null && spine1 != null && spine2 != null)
            {
                // The legs hang from the lowest spine bone in this skeleton, so the chest is turned back above them.
                hips.rotation = Quaternion.AngleAxis(Twist, transform.up) * hips.rotation;
                spine1.rotation = Quaternion.AngleAxis(-Twist * .6f, transform.up) * spine1.rotation; spine2.rotation = Quaternion.AngleAxis(-Twist * .4f, transform.up) * spine2.rotation;
            }
            Arms(dt); Aim();
        }

        /// <summary>The held item's arms. The upper arm is set against the body, not the chest, so a stoop doesn't drop the thing to the floor.</summary>
        void Arms(float dt)
        {
            bool both = false; if (hold >= 0) { var name = data.Clips[hold].Name; both = name == "holdcam" || name == "holdbook"; }
            rightWeight = Mathf.MoveTowards(rightWeight, laying ? 1 : 0, dt * 4.5f); leftWeight = Mathf.MoveTowards(leftWeight, laying && both ? 1 : 0, dt * 4.5f);
            if (hold >= 0 && (rightWeight > 0 || leftWeight > 0))
            {
                var keys = data.Clips[hold].Keys; float ease = 1 - Mathf.Exp(-dt * 12);
                for (int j = 0; j < arms.Length; j++)
                {
                    int i = arms[j]; float w = rightArm[i] ? rightWeight : leftWeight;
                    var want = upperArm[i] ? Model(keys, i) : Q(keys, i * 7);
                    if (w <= 0) { armed[i] = false; continue; }
                    laid[i] = armed[i] ? Quaternion.Slerp(laid[i], want, ease) : want; armed[i] = true;      // one hold to another slides across
                    float s = Mathf.SmoothStep(0, 1, w);
                    if (upperArm[i]) bones[i].rotation = Quaternion.Slerp(bones[i].rotation, transform.rotation * laid[i], s);
                    else bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, laid[i], s);
                }
            }
            else System.Array.Clear(armed, 0, armed.Length);            // hands empty: the next hold starts from its own pose
            if (poke < 1) { poke = Mathf.Min(1, poke + dt * 2.6f); if (rightForearm != null) rightForearm.rotation = Quaternion.AngleAxis(-22 * Mathf.Sin(poke * Mathf.PI), transform.right) * rightForearm.rotation; }
        }
        /// <summary>A bone's rotation against the character in the first frame of a clip.</summary>
        Quaternion Model(float[] keys, int bone)
        {
            var q = Q(keys, bone * 7); for (int b = data.Bones[bone].Parent; b >= 0; b = data.Bones[b].Parent) q = Q(keys, b * 7) * q; return q;
        }

        void Aim()
        {
            if (Look == Vector2.zero || Head == null) return;
            Turn(spine2, .15f);
            if (neck != null)
            {
                // the shoulders hang off the neck in this skeleton, and mustn't swing with it
                var l = leftClavicle != null ? leftClavicle.rotation : Quaternion.identity; var r = rightClavicle != null ? rightClavicle.rotation : Quaternion.identity;
                Turn(neck, .3f); if (leftClavicle != null) leftClavicle.rotation = l; if (rightClavicle != null) rightClavicle.rotation = r;
            }
            Turn(Head, .55f);
        }
        void Turn(Transform b, float share) { if (b != null) b.rotation = Quaternion.AngleAxis(Look.x * share, transform.up) * Quaternion.AngleAxis(Look.y * share, transform.right) * b.rotation; }
    }
}
