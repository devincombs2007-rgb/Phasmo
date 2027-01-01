using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>The five keepsakes, turned and boxed from the materials already in the house. Each one's origin is where it rests.</summary>
    public static class Keepsakes
    {
        public static GameObject Make(Gear kind)
        {
            var root = new GameObject("keepsake " + kind); var body = new GameObject("body").transform; body.SetParent(root.transform, false);
            switch (kind)
            {
                case Gear.Plumb:   // a brass bob lying on its side on its own coiled line
                    Props.Turned(body, "brass", Vector3.zero, new Vector3(90, 0, 0), 0, -.062f, .02f, -.028f, .025f, -.006f, .024f, .006f, .011f, .012f, .007f, .016f, .007f, .026f, 0, .028f);
                    Props.Turned(body, "canvas", new Vector3(.012f, -.023f, .058f), Vector3.zero, .03f, 0, .034f, .002f, .03f, .004f, .026f, .002f, .03f, 0);
                    break;
                case Gear.Sifter:  // a rusty flour sifter still full of stove ash
                    Props.Turned(body, "rust", Vector3.zero, Vector3.zero, 0, 0, .052f, 0, .056f, .004f, .056f, .092f, .061f, .097f, .052f, .097f, .05f, .062f, 0, .062f);
                    Props.Turned(body, "concrete", Vector3.zero, Vector3.zero, .05f, .07f, .03f, .082f, 0, .086f);
                    Props.Box(body, "black_metal", .05f, .008f, .012f, .002f, new Vector3(.078f, .052f, 0));
                    Props.Turned(body, "old_wood", new Vector3(.108f, .037f, 0), Vector3.zero, 0, 0, .012f, 0, .014f, .015f, .012f, .03f, 0, .03f);
                    break;
                case Gear.Spike:   // a hand-forged spike, built point down so it can stand in a floorboard
                    Props.Turned(body, "black_metal", Vector3.zero, Vector3.zero, 0, -.09f, .008f, -.055f, .0095f, .062f, .02f, .066f, .02f, .078f, .012f, .083f, 0, .083f);
                    Props.Turned(body, "rust", Vector3.zero, Vector3.zero, .0105f, .04f, .0115f, .05f, .0102f, .06f);
                    break;
                case Gear.Bobbin:  // a wooden spool wound with red thread
                    Props.Turned(body, "old_wood", Vector3.zero, Vector3.zero, 0, 0, .033f, 0, .033f, .009f, .013f, .013f, .013f, .062f, .033f, .066f, .033f, .075f, .007f, .075f, .007f, .068f, 0, .068f);
                    Props.Turned(body, "fabric_red", Vector3.zero, Vector3.zero, .013f, .013f, .025f, .018f, .027f, .037f, .025f, .057f, .013f, .062f);
                    break;
                default:           // a dried gourd, corked with a twist of bark
                    Props.Turned(body, "hay", Vector3.zero, Vector3.zero, 0, 0, .03f, .003f, .05f, .03f, .047f, .056f, .022f, .083f, .018f, .097f, .027f, .114f, .023f, .132f, .01f, .143f, 0, .144f);
                    Props.Turned(body, "bark", new Vector3(0, .14f, 0), new Vector3(0, 0, 14), 0, 0, .008f, 0, .006f, .026f, 0, .028f);
                    Props.Turned(body, "leather", Vector3.zero, Vector3.zero, .022f, .084f, .023f, .09f, .021f, .095f);
                    break;
            }
            return root;
        }

        /// <summary>How far above the surface it lies.</summary>
        public static float Rest(Gear g) => g == Gear.Plumb ? .027f : g == Gear.Spike ? .02f : 0;
        /// <summary>The spike lies on the furniture until it's driven in, then stands.</summary>
        public static void Pose(Transform item, bool driven)
        {
            var body = item.Find("body"); if (!body) return;
            body.localRotation = Quaternion.Euler(driven ? 0 : 90, 0, 0); body.localPosition = driven ? Vector3.up * .06f : Vector3.zero;
        }
    }

    /// <summary>What a keepsake's doing that you can see: the line pulling at your hand and the ash under its feet.</summary>
    public class CurioShow : MonoBehaviour
    {
        const float Stride = .55f; const int Most = 80;
        Match m; Transform pivot; Mesh print; Material ash; readonly Queue<GameObject> steps = new Queue<GameObject>(); Vector3 last; bool left, walking; float clear;

        public static CurioShow Create(Match m) { var s = new GameObject("curio show").AddComponent<CurioShow>(); s.m = m; return s; }

        void OnDestroy() { if (pivot) Destroy(pivot.gameObject); foreach (var g in steps) if (g) Destroy(g); if (print) Destroy(print); if (ash) Destroy(ash); }

        void LateUpdate()
        {
            if (m == null || !m.Running) return;
            bool pull = m.Pulled && m.Me != null && m.Me.Alive && !m.Over && Camera.main && m.Known != null;
            if (pull && !pivot) Line(); if (pivot) pivot.gameObject.SetActive(pull); if (pull) Swing();
            Ash();
        }

        void Line()
        {
            var g = new GameObject("plumb line"); pivot = g.transform; pivot.SetParent(Camera.main.transform, false); pivot.localPosition = new Vector3(-.13f, .03f, .42f);
            Props.Box(pivot, "black_metal", .0016f, .16f, .0016f, .0005f, new Vector3(0, -.08f, 0));
            Props.Turned(pivot, "brass", new Vector3(0, -.19f, 0), Vector3.zero, 0, -.032f, .011f, -.012f, .013f, .004f, .008f, .014f, .003f, .018f, .003f, .03f, 0, .03f);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) Gfx.InHand(r, true);
            var lamp = new GameObject("lamp"); lamp.transform.SetParent(pivot, false); lamp.transform.localPosition = new Vector3(.05f, -.1f, -.12f); Gfx.HandLight(lamp);
        }
        void Swing()
        {
            var cam = Camera.main.transform; var lair = m.Known.Lair; var to = new Vector3(lair.CX, 0, lair.CZ) - cam.position; to.y = 0;
            float near = Mathf.Clamp01(to.magnitude / 2.5f); var d = cam.InverseTransformDirection(to.normalized); float wob = Mathf.Sin(Time.time * 4.5f) * 4;
            // Over the spot itself it stops pulling and spins.
            var lean = near > .3f ? Quaternion.Euler(-d.z * 34 * near + wob, 0, d.x * 34 * near) : Quaternion.Euler(Mathf.Sin(Time.time * 9) * 20, 0, Mathf.Cos(Time.time * 9) * 20);
            pivot.localRotation = Quaternion.Slerp(pivot.localRotation, lean, Time.deltaTime * 5);
        }

        void Ash()
        {
            if (!m.Cursing(CurseEffect.AshTrail) || m.Ghost == null)
            {
                walking = false; if (steps.Count > 0 && (clear -= Time.deltaTime) <= 0) { var g = steps.Dequeue(); if (g) Destroy(g); clear = .2f; }
                return;
            }
            clear = 30; var at = m.Ghost.transform.position; if (!walking) { walking = true; last = at; return; }
            var move = at - last; move.y = 0; if (move.magnitude < Stride) return; last = at;
            var from = Art.Mat("fx_ash"); if (from == null) return;
            if (!print) print = Foot(); if (!ash) { ash = new Material(from); ash.SetColor("_UnlitColor", new Color(.075f, .072f, .068f, .85f)); }
            var f = new GameObject("ash step"); f.AddComponent<MeshFilter>().sharedMesh = print; var rend = f.AddComponent<MeshRenderer>(); rend.sharedMaterial = ash; rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var dir = move.normalized; var side = new Vector3(dir.z, 0, -dir.x) * (left ? -.09f : .09f); left = !left;
            var under = World.I.Here(at); float floor = under != null ? under.FloorAt(at.z) + .012f : -.408f;
            f.transform.position = new Vector3(at.x, floor, at.z) + side; f.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + Random.Range(-8f, 8f), 0);
            steps.Enqueue(f); if (steps.Count > Most) { var old = steps.Dequeue(); if (old) Destroy(old); }
        }
        /// <summary>A bare sole and heel with ragged edges, lying flat and pointing along +z.</summary>
        static Mesh Foot()
        {
            const int n = 14; var v = new Vector3[(n + 1) * 2]; var tris = new int[n * 6];
            for (int part = 0; part < 2; part++)
            {
                int c = part * (n + 1); float rx = part == 0 ? .052f : .036f, rz = part == 0 ? .078f : .045f, cz = part == 0 ? .045f : -.085f; v[c] = new Vector3(0, 0, cz);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n, ragged = .82f + .3f * Mathf.PerlinNoise(i * 1.7f, part * 5 + .3f);
                    v[c + 1 + i] = new Vector3(Mathf.Sin(a) * rx * ragged, 0, cz + Mathf.Cos(a) * rz * ragged);
                    int t = (part * n + i) * 3; tris[t] = c; tris[t + 1] = c + 1 + i; tris[t + 2] = c + 1 + (i + 1) % n;
                }
            }
            var mesh = new Mesh { name = "ash foot" }; mesh.vertices = v; mesh.triangles = tris; mesh.RecalculateBounds(); return mesh;
        }
    }
}
