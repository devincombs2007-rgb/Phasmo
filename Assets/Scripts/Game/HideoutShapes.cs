using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The handful of shapes the hideout is built from, with texture coordinates in real metres like the Blender models.</summary>
    public static class Kit
    {
        static readonly Dictionary<string, float> tile = new Dictionary<string, float> { { "barn_wood", 2.4f }, { "wood_floor", 1.9f }, { "tin_roof", 2.2f }, { "dark_wood", 1.1f }, { "old_wood", 1.3f }, { "white_paint", 1.5f }, { "paper", .5f }, { "leather", .6f }, { "rug", 1.6f } };
        static readonly Dictionary<string, Material> tints = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        public static Vector3 V(H3 p) => new Vector3(p.X, p.Y, p.Z);
        /// <summary>A material of the game's own, in another colour.</summary>
        public static Material Tint(string name, Color c)
        {
            string key = name + c.r + "," + c.g + "," + c.b;
            if (!tints.TryGetValue(key, out var m) || m == null) { m = tints[key] = new Material(Art.Mat(name)); m.SetColor("_BaseColor", c); }
            return m;
        }
        public static GameObject Empty(Transform parent, string name, Vector3 at = default, float yaw = 0)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g;
        }
        static GameObject Of(Transform parent, Mesh mesh, Material mat, Vector3 at, Quaternion turn)
        {
            var g = new GameObject(mesh.name); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = turn;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g;
        }
        static Mesh Finish(string key, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = key }; m.vertices = v.ToArray(); m.normals = n.ToArray(); m.uv = uv.ToArray(); m.SetTriangles(t.ToArray(), 0, false); m.RecalculateBounds(); m.RecalculateTangents(); return meshes[key] = m;
        }

        public static GameObject Box(Transform parent, Vector3 centre, Vector3 size, Material mat, float metres, Quaternion turn)
        {
            string key = "box " + size.x + " " + size.y + " " + size.z + " " + metres;
            if (!meshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var half = size * .5f;
                void Face(Vector3 normal, Vector3 up)
                {
                    var right = Vector3.Cross(up, -normal); float w = Mathf.Abs(Vector3.Dot(right, size)), h = Mathf.Abs(Vector3.Dot(up, size)), d = Mathf.Abs(Vector3.Dot(normal, half)); int at = v.Count;
                    var c = normal * d; var r = right * (w / 2); var u = up * (h / 2);
                    v.Add(c - r - u); v.Add(c - r + u); v.Add(c + r + u); v.Add(c + r - u);
                    for (int i = 0; i < 4; i++) n.Add(normal);
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, h / metres)); uv.Add(new Vector2(w / metres, h / metres)); uv.Add(new Vector2(w / metres, 0));
                    t.Add(at); t.Add(at + 1); t.Add(at + 2); t.Add(at); t.Add(at + 2); t.Add(at + 3);
                }
                Face(Vector3.right, Vector3.up); Face(-Vector3.right, Vector3.up); Face(Vector3.up, Vector3.forward); Face(-Vector3.up, -Vector3.forward); Face(Vector3.forward, Vector3.up); Face(-Vector3.forward, Vector3.up);
                mesh = Finish(key, v, n, uv, t);
            }
            return Of(parent, mesh, mat, centre, turn);
        }
        public static GameObject Box(Transform parent, Vector3 centre, Vector3 size, Material mat, float metres = 1) => Box(parent, centre, size, mat, metres, Quaternion.identity);
        /// <summary>A box in one of the game's materials, tiled the way that material expects.</summary>
        public static GameObject Box(Transform parent, Vector3 centre, Vector3 size, string mat) => Box(parent, centre, size, Art.Mat(mat), tile.TryGetValue(mat, out var m) ? m : 1);
        /// <summary>A thin bar from one point to another.</summary>
        public static GameObject Bar(Transform parent, Vector3 a, Vector3 b, float thick, Material mat)
        {
            var d = b - a; return Box(parent, (a + b) * .5f, new Vector3(thick, thick, d.magnitude), mat, 1, Quaternion.LookRotation(d));
        }

        /// <summary>A ring lying flat (round the Y axis).</summary>
        public static GameObject Torus(Transform parent, Vector3 centre, float radius, float thick, Material mat, Quaternion turn)
        {
            string key = "torus " + radius + " " + thick;
            if (!meshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                const int around = 36, sides = 8; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int i = 0; i <= around; i++)
                {
                    float a = i * 2 * Mathf.PI / around; var spoke = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    for (int j = 0; j <= sides; j++) { float b = j * 2 * Mathf.PI / sides; var normal = spoke * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b); v.Add(spoke * radius + normal * thick); n.Add(normal); uv.Add(new Vector2((float)i / around * 4, (float)j / sides)); }
                }
                for (int i = 0; i < around; i++) for (int j = 0; j < sides; j++) { int a = i * (sides + 1) + j, b = a + sides + 1; t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b); }
                mesh = Finish(key, v, n, uv, t);
            }
            return Of(parent, mesh, mat, centre, turn);
        }

        /// <summary>A surface of rings stacked up the Y axis: (radius, height) pairs from the bottom. Makes balls, cups, shades and pins.</summary>
        public static GameObject Lathe(Transform parent, string name, Vector3 at, Material mat, params Vector2[] profile)
        {
            string key = "lathe " + name;
            if (!meshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                const int around = 28; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); int rows = profile.Length;
                for (int k = 0; k < rows; k++)
                {
                    var before = profile[Mathf.Max(0, k - 1)]; var after = profile[Mathf.Min(rows - 1, k + 1)]; float out_ = after.x - before.x, up = after.y - before.y;
                    for (int i = 0; i <= around; i++)
                    {
                        float a = i * 2 * Mathf.PI / around; var spoke = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var normal = spoke * up - Vector3.up * out_; normal.Normalize();
                        v.Add(spoke * profile[k].x + Vector3.up * profile[k].y); n.Add(normal); uv.Add(new Vector2((float)i / around * 2, (float)k / (rows - 1)));
                    }
                }
                for (int k = 0; k < rows - 1; k++) for (int i = 0; i < around; i++) { int a = k * (around + 1) + i, b = a + around + 1; t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
                mesh = Finish(key, v, n, uv, t);
            }
            return Of(parent, mesh, mat, at, Quaternion.identity);
        }
        public static GameObject Sphere(Transform parent, Vector3 at, float r, Material mat)
        {
            var p = new Vector2[15]; for (int i = 0; i < p.Length; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / (p.Length - 1); p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return Lathe(parent, "ball " + r, at, mat, p);
        }

        /// <summary>A slice of a ring standing on a wall, facing -Z. Angles run clockwise from straight up, in turns.</summary>
        public static GameObject Sector(Transform parent, Vector3 centre, float inner, float outer, float from, float to, Material mat)
        {
            string key = "sector " + inner + " " + outer + " " + from + " " + to;
            if (!meshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); int steps = Mathf.Max(1, Mathf.RoundToInt((to - from) * 60));
                for (int i = 0; i <= steps; i++)
                {
                    float a = (from + (to - from) * i / steps) * 2 * Mathf.PI; var d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    v.Add(d * inner); v.Add(d * outer); n.Add(-Vector3.forward); n.Add(-Vector3.forward); uv.Add(new Vector2(d.x * inner, d.y * inner)); uv.Add(new Vector2(d.x * outer, d.y * outer));
                }
                for (int i = 0; i < steps; i++) { int a = i * 2; t.Add(a); t.Add(a + 1); t.Add(a + 3); t.Add(a); t.Add(a + 3); t.Add(a + 2); }
                mesh = Finish(key, v, n, uv, t);
            }
            return Of(parent, mesh, mat, centre, Quaternion.identity);
        }

        /// <summary>Lettering. It reads correctly to someone looking along the direction of yaw.</summary>
        public static TextMesh Words(Transform parent, Vector3 at, float yaw, string text, float height, Color colour, Font font, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var g = Empty(parent, "words", at, yaw); var t = g.AddComponent<TextMesh>(); t.font = font; t.fontSize = 64; t.characterSize = height * 10 / 64; t.anchor = anchor; t.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center; t.color = colour; t.text = text;
            g.GetComponent<MeshRenderer>().sharedMaterial = font.material; return t;
        }

        public static void Solid(Transform parent, Vector3 centre, Vector3 size)
        {
            var g = Empty(parent, "solid", centre); g.layer = World.SolidLayer; g.AddComponent<BoxCollider>().size = size;
        }
    }
}
