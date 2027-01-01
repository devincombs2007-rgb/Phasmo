using System;
using System.Collections.Generic;
namespace Phasmo.Core
{
    [Serializable] public class Room { public string name, wall, floor; public float x0, z0, x1, z1;
        /// <summary>The floor: y everywhere, or a flight of stairs running from y at z=ra down to y1 at z=rb. height 0 = the house's ceiling.</summary>
        public float y, y1, ra, rb, height;
        /// <summary>below = under the ground. passage = somewhere to walk through, never a ghost's own room.</summary>
        public bool below, passage;
        public float CX => (x0 + x1) / 2; public float CZ => (z0 + z1) / 2;
        public bool Has(float x, float z) => x >= x0 && x < x1 && z >= z0 && z < z1;
        public float FloorAt(float z) => rb > ra ? y + (y1 - y) * Math.Max(0, Math.Min(1, (z - ra) / (rb - ra))) : y; }
    [Serializable] public class DoorDef { public string name, axis, a, b; public float x, z, width; public bool arch; }
    [Serializable] public partial class WindowDef { public string axis; public float x, z, width; }
    [Serializable] public partial class Furniture { public string kind; public float x, z, rot, sx, sz; public bool hide; }
    [Serializable] public class LightDef { public string room; public float x, z, sx, sz, sr; }
    /// <summary>A model set down or hung up somewhere that isn't furniture the ghost has to walk round.</summary>
    [Serializable] public class Prop { public string kind; public float x, y, z, rot; }
    /// <summary>An unseen box you can't walk through: centre and size.</summary>
    [Serializable] public class Block { public float x, y, z, sx, sy, sz; }
    [Serializable] public partial class House
    {
        public float ceiling, wall, doorHeight, windowSill, windowTop, spawnX, spawnZ, truckX, truckZ, fuseX, fuseZ;
        public Room[] rooms; public DoorDef[] doors; public WindowDef[] windows; public Furniture[] furniture; public LightDef[] lights; public Prop[] props; public Block[] blocks;
        public Room RoomAt(float x, float z) { foreach (var r in rooms) if (r.Has(x, z)) return r; return null; }
        public Room RoomNamed(string n) { foreach (var r in rooms) if (r.name == n) return r; return null; }
        // The map is flat: rooms never share a spot, so (x,z) gives the floor. Only someone standing in the yard over a
        // cellar needs their height to say they aren't in it. Feet or eyes both work.
        public const float Over = 1.9f;
        public float FloorAt(float x, float z) { var r = RoomAt(x, z); return r == null ? 0 : r.FloorAt(z); }
        public bool Above(float x, float y, float z) { var r = RoomAt(x, z); return r != null && r.below && y > r.FloorAt(z) + Over; }
        /// <summary>The room someone at this height is really in, or null for outdoors.</summary>
        public Room RoomAt(float x, float y, float z) { var r = RoomAt(x, z); return r != null && r.below && y > r.FloorAt(z) + Over ? null : r; }
        /// <summary>Candle flames of the ritual, and the middle of its circle.</summary>
        public Prop[] flames; public float ritualX, ritualZ;
    }

    public struct P { public float x, z; public P(float x, float z) { this.x = x; this.z = z; }
        public static float Dist(P a, P b) { float dx = a.x - b.x, dz = a.z - b.z; return (float)Math.Sqrt(dx * dx + dz * dz); } }

    /// <summary>Walkable grid of the house: ghost pathfinding and line of sight, no engine needed.</summary>
    public class NavGrid
    {
        public const float Cell = 0.2f; const float Body = 0.22f;
        public readonly int W, H; readonly bool[] solid, wall; readonly House house;
        public NavGrid(House h)
        {
            house = h; float mx = 0, mz = 0; foreach (var r in h.rooms) { mx = Math.Max(mx, r.x1); mz = Math.Max(mz, r.z1); }
            W = (int)Math.Ceiling(mx / Cell); H = (int)Math.Ceiling(mz / Cell); solid = new bool[W * H]; wall = new bool[W * H];
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                float x = (i + .5f) * Cell, z = (j + .5f) * Cell; int k = j * W + i;
                wall[k] = InWall(x, z, h.wall / 2 + .02f); solid[k] = InWall(x, z, h.wall / 2 + Body);
                if (!solid[k]) foreach (var f in h.furniture) if (f.sx > 0)
                {
                    // sx/sz are already in world axes, rotation is only visual
                    if (Math.Abs(x - f.x) < f.sx / 2 + Body * .6f && Math.Abs(z - f.z) < f.sz / 2 + Body * .6f) { solid[k] = true; break; }
                }
            }
        }
        bool InWall(float x, float z, float t)
        {
            foreach (var r in house.rooms)
            {
                bool near = (Math.Abs(x - r.x0) < t || Math.Abs(x - r.x1) < t) && z > r.z0 - t && z < r.z1 + t
                         || (Math.Abs(z - r.z0) < t || Math.Abs(z - r.z1) < t) && x > r.x0 - t && x < r.x1 + t;
                if (!near) continue;
                foreach (var d in house.doors)
                {
                    if (d.b == "Outside") continue;
                    float along = d.axis == "x" ? x - d.x : z - d.z, across = d.axis == "x" ? z - d.z : x - d.x;
                    float room = Math.Max(d.width / 2 - (t > .15f ? .14f : 0), .3f);
                    if (Math.Abs(along) < room && Math.Abs(across) <= t + .01f) { near = false; break; }
                }
                if (near) return true;
            }
            return false;
        }
        int Idx(P p) { int i = Math.Min(W - 1, Math.Max(0, (int)(p.x / Cell))), j = Math.Min(H - 1, Math.Max(0, (int)(p.z / Cell))); return j * W + i; }
        P Pos(int k) => new P((k % W + .5f) * Cell, (k / W + .5f) * Cell);
        /// <summary>Takes a round patch out of the floor, such as a hole that has opened in it.</summary>
        public void Block(P at, float r) { for (int k = 0; k < solid.Length; k++) if (P.Dist(Pos(k), at) < r + Body) solid[k] = true; }
        public bool Walkable(P p) => p.x >= 0 && p.z >= 0 && p.x < W * Cell && p.z < H * Cell && !solid[Idx(p)];
        int Free(int k)
        {
            if (!solid[k]) return k; int best = -1, bd = int.MaxValue, ci = k % W, cj = k / W;
            for (int j = Math.Max(0, cj - 8); j <= Math.Min(H - 1, cj + 8); j++) for (int i = Math.Max(0, ci - 8); i <= Math.Min(W - 1, ci + 8); i++)
            { int d = (i - ci) * (i - ci) + (j - cj) * (j - cj); if (d < bd && !solid[j * W + i]) { bd = d; best = j * W + i; } }
            return best < 0 ? k : best;
        }
        public P Nearest(P p) => Pos(Free(Idx(p)));

        /// <summary>A clear view between two points. Closed doors are passed in by the game.</summary>
        public bool Sees(P a, P b, Func<DoorDef, bool> closed)
        {
            if (Math.Abs(house.FloorAt(a.x, a.z) - house.FloorAt(b.x, b.z)) > 2.6f) return false;   // a floor in between
            float d = P.Dist(a, b); int n = Math.Max(1, (int)(d / .08f));
            for (int s = 0; s <= n; s++)
            {
                float t = s / (float)n, x = a.x + (b.x - a.x) * t, z = a.z + (b.z - a.z) * t;
                if (x < 0 || z < 0 || x >= W * Cell || z >= H * Cell) continue;
                if (wall[Idx(new P(x, z))]) return false;
                if (closed != null) foreach (var dr in house.doors)
                {
                    if (dr.arch) continue; float al = dr.axis == "x" ? x - dr.x : z - dr.z, ac = dr.axis == "x" ? z - dr.z : x - dr.x;
                    if (Math.Abs(al) < dr.width / 2 && Math.Abs(ac) < .1f && closed(dr)) return false;
                }
            }
            return true;
        }

        public List<P> Path(P from, P to)
        {
            int s = Free(Idx(from)), g = Free(Idx(to)); var res = new List<P>();
            var cost = new float[W * H]; var prev = new int[W * H]; var done = new bool[W * H];
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; prev[i] = -1; }
            var open = new SortedSet<(float f, int k)>(); cost[s] = 0; open.Add((0, s));
            while (open.Count > 0)
            {
                var c = open.Min; open.Remove(c); int k = c.k; if (done[k]) continue; done[k] = true; if (k == g) break;
                int ci = k % W, cj = k / W;
                for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue; int i = ci + di, j = cj + dj; if (i < 0 || j < 0 || i >= W || j >= H) continue;
                    int n = j * W + i; if (solid[n] || done[n]) continue;
                    if (di != 0 && dj != 0 && (solid[cj * W + i] || solid[j * W + ci])) continue;
                    float nc = cost[k] + (di != 0 && dj != 0 ? 1.4142f : 1f); if (nc >= cost[n]) continue;
                    cost[n] = nc; prev[n] = k; float hx = i - g % W, hz = j - g / W; open.Add((nc + (float)Math.Sqrt(hx * hx + hz * hz), n));
                }
            }
            if (g != s && prev[g] < 0) return res;
            for (int k = g; k != -1; k = prev[k]) res.Add(Pos(k)); res.Reverse(); return res;
        }
    }
}
