using System.Collections.Generic;
using System.Linq;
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
        /// <summary>The models a house is built from, so they can be loaded a few to a frame before it goes up. Keep in step with Build.</summary>
        public static List<string> Models(House h)
        {
            var all = new List<string>(h.Farm ? new[] { "shell", "outside", "farm", "dressing", "grass", "corn", "farm_horizon", "farm_fence", "scarecrow" } : h.shell);
            if (!h.Farm) all.AddRange(h.scenery ?? new string[0]);
            foreach (var f in h.furniture) { all.Add(f.kind); if (f.hide) all.Add(f.kind + "_door"); }
            foreach (var p in h.props) all.Add(p.kind);
            all.AddRange(new[] { "door", "van", "curtain", "rat", "motes" });
            if (all.Contains("clock")) all.AddRange(new[] { "clockcase", "clockdoor", "clockbob" });
            return all.Distinct().ToList();
        }
        static void Forget(MapInfo next) { if (next.Id != standing) Art.Purge(); standing = next.Id; }
        /// <summary>How far along x the front door is from the farm's, which is where the cutscene cameras were first set up.</summary>
        public float FrontShift { get { var d = House.FrontDoor; return d == null ? 0 : d.x - 7; } }
    }
}
