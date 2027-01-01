using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>Which map is standing. Only ever one: loading another takes the last one away first.</summary>
    public partial class World
    {
        public MapInfo Map;
        static int standing;
        /// <summary>The map this job is on, built if it isn't the one already there.</summary>
        public static World Load(int map)
        {
            var info = MapBook.At(map); if (I != null && I.Map == info) return I;
            if (I != null) { if (Player.I) Player.I.transform.SetParent(null); DestroyImmediate(I.gameObject); I = null; }
            Build(info.Id); Resources.UnloadUnusedAssets(); return I;
        }
        static void Forget(MapInfo next) { if (next.Id != standing) Art.Purge(); standing = next.Id; }
        /// <summary>How far along x the front door is from the farm's, which is where the cutscene cameras were first set up.</summary>
        public float FrontShift { get { var d = House.FrontDoor; return d == null ? 0 : d.x - 7; } }
    }
}
