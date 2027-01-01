// A working stand-in for the parts of Unity's maths the game uses, so the game layer can really run in a test.
using System;
namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1);
        public float sqrMagnitude => x * x + y * y; public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.magnitude > m ? v * (m / v.magnitude) : v;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0); public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public override bool Equals(object o) => o is Vector2 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public Vector3(float x, float y) : this(x, y, 0) { }
        public static Vector3 zero => new Vector3(0, 0, 0); public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 left => new Vector3(-1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() { this = normalized; }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Angle(Vector3 a, Vector3 b) { float m = (float)Math.Sqrt(a.sqrMagnitude * b.sqrMagnitude); if (m < 1e-15f) return 0; return (float)(Math.Acos(Math.Max(-1f, Math.Min(1f, Dot(a, b) / m))) * 180 / Math.PI); }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { var v = b - a; float m = v.magnitude; return m <= d || m < 1e-6f ? b : a + v / m * d; }
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        public static Vector3 ClampMagnitude(Vector3 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b); public static Vector3 operator *(float b, Vector3 a) => a * b; public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public override string ToString() => "(" + x.ToString("0.##") + ", " + y.ToString("0.##") + ", " + z.ToString("0.##") + ")";
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion
    {
        public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float a, Vector3 v) { v = v.normalized; double h = a * Math.PI / 360; float s = (float)Math.Sin(h); return new Quaternion(v.x * s, v.y * s, v.z * s, (float)Math.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion LookRotation(Vector3 f) { f = f.normalized; float yaw = (float)(Math.Atan2(f.x, f.z) * 180 / Math.PI), pitch = (float)(-Math.Asin(Mathf.Clamp(f.y, -1, 1)) * 180 / Math.PI); return Euler(pitch, yaw, 0); }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); return 2 * Vector3.Dot(u, v) * u + (q.w * q.w - Vector3.Dot(u, u)) * v + 2 * q.w * Vector3.Cross(u, v); }
        public Quaternion Inverse => new Quaternion(-x, -y, -z, w);
        Quaternion Normalized { get { float m = (float)Math.Sqrt(x * x + y * y + z * z + w * w); return m < 1e-6f ? identity : new Quaternion(x / m, y / m, z / m, w / m); } }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t); float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; if (d < 0) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            return new Quaternion(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t).Normalized;
        }
        public Vector3 eulerAngles
        {
            get
            {
                var q = Normalized; var f = q * Vector3.forward; var r = q * Vector3.right; var u = q * Vector3.up;
                float pitch = (float)Math.Asin(Mathf.Clamp(-f.y, -1, 1)); float yaw, roll;
                if (Math.Abs(f.y) < .9999f) { yaw = (float)Math.Atan2(f.x, f.z); roll = (float)Math.Atan2(r.y, u.y); } else { yaw = (float)Math.Atan2(-r.z, r.x); roll = 0; }
                const float deg = (float)(180 / Math.PI); return new Vector3((pitch * deg + 360) % 360, (yaw * deg + 360) % 360, (roll * deg + 360) % 360);
            }
        }
    }
    public struct Matrix4x4 { public static Matrix4x4 identity => default; public void SetRow(int i, Vector4 v) { if (i < 0 || i > 3) throw new IndexOutOfRangeException("matrix row"); } public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => default; }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0);
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static Color operator *(Color a, float b) => new Color(a.r * b, a.g * b, a.b * b, a.a * b);
    }
    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; } }
    public static class Mathf
    {
        public const float Rad2Deg = (float)(180 / Math.PI), Deg2Rad = (float)(Math.PI / 180), PI = (float)Math.PI;
        public static float Max(float a, float b) => a > b ? a : b; public static int Max(int a, int b) => a > b ? a : b; public static float Max(params float[] a) { float m = a.Length == 0 ? 0 : a[0]; foreach (var v in a) m = Max(m, v); return m; }
        public static float Min(float a, float b) => a < b ? a : b; public static int Min(int a, int b) => a < b ? a : b;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float a) => Clamp(a, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = -2 * t * t * t + 3 * t * t; return b * t + a * (1 - t); }
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float Abs(float a) => Math.Abs(a); public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
        public static float Sin(float a) => (float)Math.Sin(a); public static float Cos(float a) => (float)Math.Cos(a); public static float Sqrt(float a) => (float)Math.Sqrt(a); public static float Floor(float a) => (float)Math.Floor(a); public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Exp(float a) => (float)Math.Exp(a); public static float Atan2(float a, float b) => (float)Math.Atan2(a, b);
        public static float PerlinNoise(float x, float y) { double v = Math.Sin(x * 1.7 + y * 2.3) * .5 + Math.Sin(x * .53 - y * 1.11 + 2) * .5; return Clamp01((float)(.5 + v * .5)); }
        public static float Repeat(float t, float len) => Clamp(t - Floor(t / len) * len, 0, len);
        public static float Round(float a) => (float)Math.Round(a); public static int RoundToInt(float a) => (int)Math.Round(a); public static int CeilToInt(float a) => (int)Math.Ceiling(a);
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), 1e-5f);
        public static float Sign(float a) => a >= 0 ? 1 : -1;
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static float MoveTowardsAngle(float current, float target, float maxDelta) { float d = DeltaAngle(current, target); return -maxDelta < d && d < maxDelta ? target : MoveTowards(current, current + d, maxDelta); }
    }
}
