using System;

namespace Phasmo.Core
{
    // What a map's layout file can say beyond rooms and furniture. The farmhouse's file says none of it: its
    // own details are written into the code that came before there was a second place to go.

    /// <summary>A point, and which way something on it is turned.</summary>
    [Serializable] public class Spot { public float x, y, z, rot; }
    /// <summary>A rectangle of ground. The surface is a <see cref="Surface"/> name.</summary>
    [Serializable] public class Area { public float x0, z0, x1, z1; public string surface; public bool Has(float x, float z) => x >= x0 && x < x1 && z >= z0 && z < z1; }
    [Serializable] public class HumDef { public string clip; public float x, y, z, volume, range; public bool mains; }
    [Serializable] public class StirDef { public float x, y, z, min, max, volume, range, reach; public string[] clips; }
    /// <summary>A stretch of skirting a rat runs along.</summary>
    [Serializable] public class RunDef { public float x0, y0, z0, x1, y1, z1; }
    /// <summary>A small light that isn't on a switch.</summary>
    [Serializable] public class GlowDef { public float x, y, z, r, g, b, power, range, waver, haze; public bool mains, bulb; }

    public partial class Furniture
    {
        /// <summary>How high it stands, for pieces the game has no height of its own for.</summary>
        public float tall;
    }
    public partial class WindowDef
    {
        /// <summary>No curtains at this one.</summary>
        public bool bare;
    }

    public partial class House
    {
        /// <summary>Models you can walk on and into, and models that are only looked at. Empty means the farm's.</summary>
        public string[] shell, scenery;
        /// <summary>Rooms people pass through, where no ghost makes its home.</summary>
        public string[] passages;
        public Spot[] notes, keeps, creep;
        public Area[] ground, roofs;
        public HumDef[] hums; public StirDef[] stirs; public RunDef[] rats; public GlowDef[] glows;
        /// <summary>The room the ending walks through towards the front door, and how far back the camera starts.</summary>
        public string hallRoom; public float hallCam;
        /// <summary>Where the fuse box is, in words.</summary>
        public string fuseRoom;
        /// <summary>As far as anyone can go. An unseen wall runs round it, and the map's fence is drawn where it stands.</summary>
        public Area bounds;

        public bool Bounded => bounds != null && bounds.x1 > bounds.x0;
        /// <summary>Holds a spot inside the map, at least this far from its edge.</summary>
        public void Keep(ref float x, ref float z, float margin = 0)
        {
            if (!Bounded) return;
            x = Math.Min(bounds.x1 - margin, Math.Max(bounds.x0 + margin, x)); z = Math.Min(bounds.z1 - margin, Math.Max(bounds.z0 + margin, z));
        }

        public bool Farm => shell == null || shell.Length == 0;
        public bool Passage(Room r) { if (passages != null) foreach (var p in passages) if (p == r.name) return true; return false; }
        public bool MapGround(float x, float z, out Surface s)
        {
            s = Surface.Grass; if (ground == null || ground.Length == 0) return false;
            foreach (var a in ground) if (a.Has(x, z)) { Enum.TryParse(a.surface, out s); break; }
            return true;
        }
        public bool Roof(float x, float z) { if (roofs != null) foreach (var a in roofs) if (a.Has(x, z)) return true; return false; }
        /// <summary>The way in from outside.</summary>
        public DoorDef FrontDoor { get { foreach (var d in doors) if (d.b == "Outside") return d; return null; } }
    }
}
