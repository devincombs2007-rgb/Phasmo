using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    public partial class Match
    {
        byte echoFlags = 4; int echoWho;
        /// <summary>Lying about in the house: not held, not switched on, not used up.</summary>
        IEnumerable<Item> Loose => Items.Where(i => i.Holder < 0 && !i.On && !i.Spent && World.I.Here(i.Pos) != null);
        /// <summary>Host: the Magpie takes one thing nobody is near or looking at, and it turns up where the ghost said.</summary>
        bool CarryOff(ref Happening e)
        {
            var w = World.I; var to = e.At;
            bool Seen(Vector3 p) => Mates.Values.Any(m => m.Alive && (Vector3.Distance(m.Pos, p) < 4 || w.Nav.Sees(new P(m.Pos.x, m.Pos.z), new P(p.x, p.z), senses.Closed)));
            var there = w.OnFloor(to.x, to.z); if (Seen(there)) return false;
            var take = Loose.Where(i => !Seen(i.Pos) && w.Here(i.Pos) != w.Here(there)).OrderBy(i => (i.Pos - w.OnFloor(Brain.Pos.x, Brain.Pos.z)).sqrMagnitude).FirstOrDefault(); if (take == null) return false;
            take.Pos = there; SendItem(take); e.At = to; return true;
        }
        /// <summary>Host: the nearest loose thing goes across the room. Returns what everyone needs to draw it flying, or nothing if there was nothing to throw.</summary>
        string Toss(Happening e)
        {
            var w = World.I; var from = w.OnFloor(e.At.x, e.At.z);
            var it = Loose.Where(i => (i.Pos - from).sqrMagnitude < ThrowReach * ThrowReach).OrderBy(i => (i.Pos - from).sqrMagnitude).FirstOrDefault(); if (it == null) return null;
            var room = w.Here(it.Pos); var was = it.Pos;
            for (int tries = 0; tries < 12; tries++)
            {
                float a = UnityEngine.Random.Range(0, 6.283f), d = UnityEngine.Random.Range(.9f, 2.2f); var to = new P(was.x + Mathf.Sin(a) * d, was.z + Mathf.Cos(a) * d);
                if (!w.Nav.Walkable(to) || w.House.RoomAt(to.x, to.z) != room) continue;
                it.Pos = w.OnFloor(to.x, to.z); SendItem(it);
                return string.Format(CultureInfo.InvariantCulture, "gear:{0}:{1:F2}:{2:F2}:{3:F2}", it.Id, was.x, was.y, was.z);
            }
            return null;
        }
        const float ThrowReach = 3.5f;
        /// <summary>Everyone: the parts of an act that change what is standing in the house.</summary>
        void Moved(Happening e)
        {
            var q = e.Word?.Split(':'); if (q == null) return;
            if (e.Act == Act.Rearrange && q.Length == 2 && int.TryParse(q[0], out int piece)) World.I.Turn(piece, q[1] == "1");
            if (e.Act == Act.Throw && q.Length == 5 && q[0] == "gear" && int.TryParse(q[1], out int id) && id >= 0 && id < Items.Count)
            {
                float N(int i) => float.Parse(q[i], CultureInfo.InvariantCulture);
                Items[id].View.Tossed(new Vector3(N(2), N(3), N(4)));
            }
        }
        /// <summary>Host: a player did something the ghost might answer.</summary>
        void Noticed(Deed deed, float x, float z, string name = null) => Brain?.Noticed(deed, new P(x, z), name);
        /// <summary>Whose light it is: a switch names its room, since it sits on the wall between two.</summary>
        static Room RoomOf(Happening e) => string.IsNullOrEmpty(e.Word) ? World.I.House.RoomAt(e.At.x, e.At.z) : World.I.House.RoomNamed(e.Word);
        /// <summary>Host: the things the ghost does to the house that everyone has to agree on.</summary>
        void GhostDoes(Happening e)
        {
            var w = World.I;
            switch (e.Act)
            {
                case Act.DoorOpen: case Act.DoorShut: { int d = w.Doors.FindIndex(v => v.Def.name == e.Word); if (d >= 0) Emit(new Fx { K = Msg.DoorSet, A = d, X = e.Act == Act.DoorOpen ? 1 : 0, B = 2 }); break; }
                case Act.SlamAll: for (int i = 0; i < w.Doors.Count; i++) if (w.Doors[i].Pivot != null && w.Doors[i].Def.b != "Outside" && w.Doors[i].Open > .1f) Emit(new Fx { K = Msg.DoorSet, A = i, X = 0, B = 2 }); break;
                case Act.LightOut: case Act.BulbPop: { var r = RoomOf(e); int l = w.Lights.FindIndex(v => v.Room == r); if (l >= 0 && w.Lights[l].On) Emit(new Fx { K = Msg.LightSet, A = l, B = 0 }); break; }
            }
        }
    }
}
