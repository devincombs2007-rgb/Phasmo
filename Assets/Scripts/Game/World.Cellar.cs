using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The floor under the farm. Rooms below ground come from the same layout file; this stands them up.</summary>
    public partial class World
    {
        /// <summary>A spot on whatever floor is there: the boards, the stairs or the cellar's earth.</summary>
        public Vector3 OnFloor(float x, float z, float up = 0) => new Vector3(x, House.FloorAt(x, z) + up, z);
        /// <summary>The room someone at this spot is really in. Null outdoors, including the yard over the cellar.</summary>
        public Room Here(Vector3 p) => House.RoomAt(p.x, p.y, p.z);
        public bool Underground(Vector3 p) { var r = Here(p); return r != null && r.below; }
        float CeilingOf(Room r) => r.height > 0 ? r.height : House.ceiling;

        /// <summary>The middle of the ritual circle, in wedges that can fall into the pit, and the flat collider you stand on while they haven't.</summary>
        public Transform[] Plug; public Collider PlugFloor;
        void BuildCellar()
        {
            bool any = false; foreach (var r in House.rooms) any |= r.below; if (!any) return;
            var root = transform;
            var stone = Art.Make("cellar", root); stone.layer = SolidLayer; stone.AddComponent<MeshCollider>().sharedMesh = Art.MeshOf("cellar"); stone.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            Art.Make("cellarsteps", root); Art.Make("cellardress", root);
            Plug = new Transform[8]; for (int i = 0; i < Plug.Length; i++) Plug[i] = Art.Make("ritualfloor" + i, root).transform;
            { var cap = new GameObject("ritual floor"); cap.layer = SolidLayer; cap.transform.SetParent(root, false); cap.transform.position = OnFloor(House.ritualX, House.ritualZ, -.05f); var box = cap.AddComponent<BoxCollider>(); box.size = new Vector3(2.6f, .1f, 2.6f); PlugFloor = box; }
            foreach (var r in House.rooms)
            {
                if (r.rb > r.ra)
                {
                    // Feet (yours and nobody else's) go down a smooth ramp hidden in the treads.
                    float run = r.rb - r.ra, drop = r.y - r.y1, pitch = Mathf.Atan2(drop, run) * Mathf.Rad2Deg, long_ = Mathf.Sqrt(run * run + drop * drop), c = Mathf.Cos(pitch * Mathf.Deg2Rad), s = Mathf.Sin(pitch * Mathf.Deg2Rad);
                    var ramp = new GameObject("stair ramp"); ramp.layer = SolidLayer; ramp.transform.SetParent(root, false); ramp.transform.position = new Vector3(r.CX, (r.y + r.y1) / 2 - .15f * c, (r.ra + r.rb) / 2 - .15f * s); ramp.transform.rotation = Quaternion.Euler(pitch, 0, 0); ramp.AddComponent<BoxCollider>().size = new Vector3(r.x1 - r.x0, .3f, long_);
                }
                // Rooms with a lamp get their reflections along with it; the rest still need their own, or the iron mirrors the sky.
                if (r.below && !HasLamp(r)) MirrorRoom(r);
            }
            Cellar.Create(this);
        }
        bool HasLamp(Room r) { foreach (var l in House.lights) if (l.room == r.name) return true; return false; }
        UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData MirrorRoom(Room r)
        {
            if (!r.below) return Gfx.Mirror(transform, new Vector3(r.CX, 1.45f, r.CZ), new Vector3(r.x1 - r.x0, House.ceiling + .2f, r.z1 - r.z0));
            float lo = Mathf.Min(r.y, r.rb > r.ra ? r.y1 : r.y), hi = Mathf.Max(r.y, r.rb > r.ra ? r.y1 : r.y) + CeilingOf(r);
            return Gfx.Mirror(transform, new Vector3(r.CX, (lo + hi) / 2, r.CZ), new Vector3(r.x1 - r.x0, hi - lo + .2f, r.z1 - r.z0));
        }
    }
}
