using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    public partial class Match
    {
        byte echoFlags = 4; int echoWho;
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
