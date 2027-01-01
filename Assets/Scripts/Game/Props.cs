using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// The gear that has no scanned model, built from rounded and turned parts. Drop a model of the same
    /// name in Resources/Models and it is used instead.
    /// </summary>
    public static class Props
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh Bake(string key, System.Func<Shape> make)
        {
            if (meshes.TryGetValue(key, out var m) && m) return m;
            var s = make(); int n = s.Vertices; var v = new Vector3[n]; var no = new Vector3[n]; var uv = new Vector2[n];
            for (int i = 0; i < n; i++) { v[i] = new Vector3(s.Pos[i * 3], s.Pos[i * 3 + 1], s.Pos[i * 3 + 2]); no[i] = new Vector3(s.Nor[i * 3], s.Nor[i * 3 + 1], s.Nor[i * 3 + 2]); uv[i] = new Vector2(s.Uv[i * 2], s.Uv[i * 2 + 1]); }
            m = new Mesh { name = key }; m.vertices = v; m.normals = no; m.uv = uv; m.subMeshCount = 1; m.SetTriangles(s.Tris.ToArray(), 0, false); m.RecalculateBounds(); m.RecalculateTangents(); return meshes[key] = m;
        }
        static GameObject Part(Transform on, string mat, Mesh mesh, Vector3 pos, Vector3 turn = default)
        {
            var g = new GameObject(mat); g.layer = World.UsableLayer; g.transform.SetParent(on, false); g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(turn.x, turn.y, turn.z);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Art.Mat(mat); return g;
        }
        public static GameObject Box(Transform on, string mat, float sx, float sy, float sz, float round, Vector3 pos, Vector3 turn = default) => Part(on, mat, Bake("box " + sx + " " + sy + " " + sz + " " + round + " " + Grain(mat), () => Shape.Box(sx, sy, sz, round, Grain(mat))), pos, turn);
        // Same texture scale as the scanned and modelled things around it.
        static float Grain(string mat) => mat == "old_wood" ? 1.3f : mat == "leather" ? .6f : mat == "paper" ? .5f : 1;
        public static GameObject Turned(Transform on, string mat, Vector3 pos, Vector3 turn, params float[] profile) => Part(on, mat, Bake("turned " + string.Join(" ", profile), () => Shape.Turned(18, profile)), pos, turn);
        public static GameObject Ball(Transform on, string mat, Vector3 pos, Vector3 size) { var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(q.GetComponent<Collider>()); q.transform.SetParent(on, false); q.transform.localPosition = pos; q.transform.localScale = size; q.GetComponent<Renderer>().sharedMaterial = Art.Mat(mat); return q; }
        static GameObject Group(Transform on, string name) { var g = new GameObject(name); g.transform.SetParent(on, false); return g; }

        public static string ModelName(Gear g) => g == Gear.Photo ? "photocam" : g == Gear.Lighter ? "lighter" : g == Gear.Pills ? "pills" : g == Gear.Motion ? "motion" : g == Gear.Listener ? "listener" : g == Gear.Cross ? "cross" : g == Gear.Flask ? "flask" : "tripodcam";
        public static GameObject Make(Gear kind)
        {
            if (GearBook.IsKeepsake(kind)) return Keepsakes.Make(kind);
            string model = ModelName(kind);
            if (kind != Gear.Tripod && Resources.Load<TextAsset>("Models/" + model)) return Art.Make(model);
            var root = new GameObject(model); var t = root.transform;
            switch (kind)
            {
                case Gear.Photo:   // lens points away from you, the counter faces you
                    Box(t, "black_plastic", .132f, .086f, .048f, .012f, Vector3.zero);
                    Box(t, "leather", .034f, .09f, .054f, .012f, new Vector3(.054f, 0, 0));
                    Box(t, "metal", .128f, .012f, .05f, .004f, new Vector3(0, .044f, 0));
                    Turned(t, "black_metal", new Vector3(-.012f, -.004f, .022f), new Vector3(90, 0, 0), 0, 0, .031f, 0, .031f, .016f, .026f, .019f, .026f, .03f, .022f, .033f, .017f, .03f);
                    Turned(t, "screen", new Vector3(-.012f, -.004f, .052f), new Vector3(90, 0, 0), .019f, 0, .012f, .004f, 0, .005f);
                    Box(t, "enamel", .03f, .018f, .006f, .003f, new Vector3(.028f, .03f, .025f));
                    Turned(t, "red_plastic", new Vector3(.046f, .05f, 0), Vector3.zero, .008f, 0, .008f, .007f, .006f, .009f, 0, .009f);
                    Box(t, "screen", .058f, .036f, .003f, .001f, new Vector3(-.018f, -.002f, -.0245f));
                    break;
                case Gear.Lighter:
                    Box(t, "brass", .034f, .056f, .015f, .005f, Vector3.zero);
                    Box(t, "brass", .034f, .02f, .015f, .005f, new Vector3(-.027f, .032f, 0), new Vector3(0, 0, 62));
                    Box(t, "metal", .024f, .018f, .012f, .002f, new Vector3(0, .037f, 0));
                    Turned(t, "black_metal", new Vector3(-.011f, .045f, -.006f), new Vector3(90, 0, 0), .006f, 0, .007f, .002f, .007f, .01f, .006f, .012f, 0, .012f);
                    break;
                case Gear.Pills:
                    Turned(t, "red_plastic", Vector3.zero, Vector3.zero, 0, 0, .023f, 0, .026f, .004f, .026f, .058f, .02f, .066f);
                    Turned(t, "enamel", Vector3.zero, Vector3.zero, .022f, .064f, .022f, .082f, .019f, .085f, 0, .085f);
                    Turned(t, "paper", Vector3.zero, Vector3.zero, .0266f, .014f, .0266f, .047f);
                    break;
                case Gear.Motion:
                    Box(t, "black_plastic", .09f, .028f, .072f, .008f, new Vector3(0, -.014f, 0));
                    Box(t, "enamel", .064f, .044f, .04f, .012f, new Vector3(0, .02f, .004f));
                    Turned(t, "screen", new Vector3(0, .018f, .022f), new Vector3(90, 0, 0), .018f, 0, .016f, .008f, .01f, .014f, 0, .016f);
                    break;
                case Gear.Listener:
                    Turned(t, "black_metal", Vector3.zero, Vector3.zero, 0, 0, .042f, 0, .044f, .008f, .036f, .016f, .036f, .1f, .044f, .106f, .044f, .118f, 0, .124f);
                    for (int i = 0; i < 4; i++) Turned(t, "metal", new Vector3(0, .034f + i * .017f, 0), Vector3.zero, .037f, 0, .0395f, .004f, .037f, .008f);
                    Turned(t, "metal", new Vector3(.024f, .122f, 0), Vector3.zero, .003f, 0, .0016f, .095f, .004f, .098f, 0, .102f);
                    break;
                case Gear.Tripod:
                    var head = Group(t, "head").transform;
                    if (Resources.Load<TextAsset>("Models/" + model)) Art.Make(model, head).layer = World.UsableLayer; else Art.Make("camcorder", head).layer = World.UsableLayer;
                    var legs = Group(t, "legs").transform; const float tilt = 17, top = 1.0f; float len = top / Mathf.Cos(tilt * Mathf.PI / 180);
                    for (int i = 0; i < 3; i++) { var hip = Group(legs, "leg").transform; hip.localPosition = new Vector3(0, top, 0); hip.localRotation = Quaternion.Euler(tilt, i * 120 + 60, 0); Turned(hip, "black_metal", Vector3.zero, Vector3.zero, 0, -len, .007f, -len, .007f, -len * .5f, .011f, -len * .5f, .011f, 0); }
                    Turned(legs, "metal", Vector3.zero, Vector3.zero, .009f, .72f, .009f, .99f, .026f, .99f, .026f, 1.012f, 0, 1.012f);
                    break;
            }
            return root;
        }
    }
}
