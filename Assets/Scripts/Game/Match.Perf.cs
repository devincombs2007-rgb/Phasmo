using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The questions the host asks every frame, without making anything new to answer them.</summary>
    public partial class Match
    {
        World watched;
        /// <summary>Hands the ghost its way of looking at doors and lamps. Made once for each house.</summary>
        void Watch(World w) { if (watched == w && senses.Closed != null) return; watched = w; senses.Closed = w.DoorClosed; senses.Lit = w.Lit; }
        Soul SoulOf(int id) { foreach (var s in senses.Souls) if (s.Id == id) return s; return null; }
        /// <summary>A switched-on spirit radio in their pockets, or standing close by.</summary>
        bool RadioBy(Mate m) { foreach (var i in Items) if (i.Kind == Gear.Radio && i.On && (i.Holder == m.Id || i.Holder < 0 && Vector3.Distance(i.Pos, m.Pos) < 3)) return true; return false; }
        float LowestSanity() { float low = float.MaxValue; foreach (var m in Mates.Values) low = Mathf.Min(low, m.Sanity); return low; }
        bool NobodyLeft() { foreach (var m in Mates.Values) if (m.Alive) return false; return true; }
    }
}
