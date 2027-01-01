using System.Linq;
using UnityEngine;
namespace Phasmo
{
    /// <summary>What a player leaves behind: their gear and their body.</summary>
    public partial class Match
    {
        /// <summary>Someone died on this job, whether or not they're still connected.</summary>
        public bool Casualty;
        /// <summary>
        /// In the truck, on its ramp or a step either side of it. Going by distance alone would count the rooms nearest
        /// the truck, and drive off with someone still in the house.
        /// </summary>
        static bool Aboard(Mate m) { var p = World.I.Van.InverseTransformPoint(m.Pos); return Mathf.Abs(p.x) < 2 && p.z > -5 && p.z < 2.5f; }
        /// <summary>
        /// Where someone's things (and they) end up if they drop now. Out of a hiding place they land in front of
        /// its doors: inside it, the doors take the A button and nothing could ever be picked up again.
        /// </summary>
        static Vector3 FallsAt(Mate m)
        {
            if (m.Hidden) foreach (var h in World.I.Hides) if (new Vector2(h.Inside.x - m.Pos.x, h.Inside.z - m.Pos.z).magnitude < .7f) return h.Out;
            return m.Pos;
        }
        /// <summary>Host: everything in their pockets hits the floor, switched off.</summary>
        void Spill(Mate m)
        {
            var at = FallsAt(m);
            foreach (var i in Items.Where(i => i.Holder == m.Id).ToList())
            {
                i.Holder = -1; i.On = false; i.Pos = OffTheHole(at + new Vector3(Random.Range(-.25f, .25f), .03f, Random.Range(-.25f, .25f))); SendItem(i);
            }
        }
    }
}
