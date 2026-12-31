using System;
using System.IO;
using System.Text;
namespace Phasmo.Core
{
    /// <summary>Reads the .dam models that the Blender scripts export (Unity axes, baked 30 fps animation).</summary>
    public class Dam
    {
        public class Sub { public string Material; public int[] Tris; } public class Bone { public string Name; public int Parent; public float[] Bind; } public class Clip { public string Name; public int Frames; public bool Loop; public float[] Keys; }
        public float[] Pos, Nor, Uv, W; public int[] J; public Sub[] Subs; public Bone[] Bones = new Bone[0]; public Clip[] Clips = new Clip[0];
        public static Dam Read(byte[] b)
        {
            var r = new BinaryReader(new MemoryStream(b)); if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "DAM1") throw new InvalidDataException("not a DAM1 model");
            float[] F(int n) { var a = new float[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, a, 0, n * 4); return a; } int[] I(int n) { var a = new int[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, a, 0, n * 4); return a; } string S() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
            int v = r.ReadInt32(); var d = new Dam { Subs = new Sub[r.ReadInt32()] }; d.Pos = F(v * 3); d.Nor = F(v * 3); d.Uv = F(v * 2);
            for (int i = 0; i < d.Subs.Length; i++) { var s = d.Subs[i] = new Sub { Material = S() }; s.Tris = I(r.ReadInt32()); }
            int n = r.ReadInt32(); if (n == 0) return d; d.Bones = new Bone[n]; for (int i = 0; i < n; i++) { var q = d.Bones[i] = new Bone { Name = S() }; q.Parent = r.ReadInt32(); q.Bind = F(16); }
            d.J = I(v * 4); d.W = F(v * 4); d.Clips = new Clip[r.ReadInt32()]; for (int i = 0; i < d.Clips.Length; i++) { var c = d.Clips[i] = new Clip { Name = S() }; c.Frames = r.ReadInt32(); c.Loop = r.ReadInt32() != 0; c.Keys = F(c.Frames * n * 7); } return d;
        }
    }
}
