using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>Builds gear that has no scanned model: boxes with rounded edges and turned parts, not raw cubes.</summary>
    public sealed class Shape
    {
        public readonly List<float> Pos = new List<float>(), Nor = new List<float>(), Uv = new List<float>();
        public readonly List<int> Tris = new List<int>();
        public int Vertices => Pos.Count / 3;

        int Vert(float x, float y, float z, float nx, float ny, float nz, float u, float v)
        {
            Pos.Add(x); Pos.Add(y); Pos.Add(z); Nor.Add(nx); Nor.Add(ny); Nor.Add(nz); Uv.Add(u); Uv.Add(v); return Vertices - 1;
        }
        // Winds the triangle so it faces the way its corners' normals point (Unity: clockwise is the front).
        void Tri(int a, int b, int c)
        {
            float ax = Pos[b * 3] - Pos[a * 3], ay = Pos[b * 3 + 1] - Pos[a * 3 + 1], az = Pos[b * 3 + 2] - Pos[a * 3 + 2];
            float bx = Pos[c * 3] - Pos[a * 3], by = Pos[c * 3 + 1] - Pos[a * 3 + 1], bz = Pos[c * 3 + 2] - Pos[a * 3 + 2];
            float cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx;
            if (cx * cx + cy * cy + cz * cz < 1e-18f) return;
            float dot = cx * (Nor[a * 3] + Nor[b * 3] + Nor[c * 3]) + cy * (Nor[a * 3 + 1] + Nor[b * 3 + 1] + Nor[c * 3 + 1]) + cz * (Nor[a * 3 + 2] + Nor[b * 3 + 2] + Nor[c * 3 + 2]);
            Tris.Add(a); Tris.Add(dot >= 0 ? b : c); Tris.Add(dot >= 0 ? c : b);
        }
        void Grid(int start, int cols, int rows)
        {
            for (int j = 0; j < rows - 1; j++) for (int i = 0; i < cols - 1; i++)
            { int a = start + j * cols + i; Tri(a, a + 1, a + cols + 1); Tri(a, a + cols + 1, a + cols); }
        }

        /// <summary>A box of this size, centred, with edges rounded to radius r. uvMetres is how much surface one texture repeat covers.</summary>
        public static Shape Box(float sx, float sy, float sz, float r, float uvMetres = .25f, int steps = 3)
        {
            var s = new Shape(); float[] h = { sx / 2, sy / 2, sz / 2 }; r = Math.Max(0, Math.Min(r, Math.Min(h[0], Math.Min(h[1], h[2])))); if (r <= 0) steps = 1;
            // Sample points across one side: the rounded band, the flat middle, the other band.
            float[] Line(float half) { var l = new List<float>(); for (int i = 0; i <= steps; i++) l.Add(-half + r * i / steps); for (int i = 0; i <= steps; i++) l.Add(half - r + r * i / steps); return l.ToArray(); }
            for (int axis = 0; axis < 3; axis++) for (int side = -1; side <= 1; side += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3; var lu = Line(h[u]); var lv = Line(h[v]); int start = s.Vertices;
                foreach (var b in lv) foreach (var a in lu)
                {
                    var p = new float[3]; p[axis] = side * h[axis]; p[u] = a; p[v] = b;
                    var c = new float[3]; var n = new float[3]; float len = 0;
                    for (int k = 0; k < 3; k++) { c[k] = Math.Max(-h[k] + r, Math.Min(h[k] - r, p[k])); n[k] = p[k] - c[k]; len += n[k] * n[k]; }
                    len = (float)Math.Sqrt(len);
                    if (len < 1e-6f) { n[0] = n[1] = n[2] = 0; n[axis] = side; }
                    else for (int k = 0; k < 3; k++) { n[k] /= len; p[k] = c[k] + n[k] * r; }
                    s.Vert(p[0], p[1], p[2], n[0], n[1], n[2], a / uvMetres, b / uvMetres);
                }
                s.Grid(start, lu.Length, lv.Length);
            }
            return s;
        }

        /// <summary>A part turned around the y axis. The profile is (radius, height) from bottom to top; every corner stays sharp.</summary>
        public static Shape Turned(int sides, params float[] profile)
        {
            if (profile.Length < 4 || profile.Length % 2 != 0) throw new ArgumentException("profile needs pairs");
            var s = new Shape(); float along = 0;
            for (int k = 0; k + 3 < profile.Length; k += 2)
            {
                float r0 = profile[k], y0 = profile[k + 1], r1 = profile[k + 2], y1 = profile[k + 3], dr = r1 - r0, dy = y1 - y0, len = (float)Math.Sqrt(dr * dr + dy * dy);
                if (len < 1e-6f) continue; float nr = dy / len, ny = -dr / len; int start = s.Vertices;
                for (int row = 0; row < 2; row++) for (int i = 0; i <= sides; i++)
                {
                    double a = i * Math.PI * 2 / sides; float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a), rr = row == 0 ? r0 : r1;
                    s.Vert(cos * rr, row == 0 ? y0 : y1, sin * rr, cos * nr, ny, sin * nr, i / (float)sides, along + row * len);
                }
                along += len; s.Grid(start, sides + 1, 2);
            }
            return s;
        }
    }
}
