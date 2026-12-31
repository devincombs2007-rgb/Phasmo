namespace Phasmo.Core
{
    public partial class GhostBrain
    {
        /// <summary>A ward close by turns a hunt away before it starts, and is spent doing it.</summary>
        bool Warded(Senses s)
        {
            foreach (var w in s.Wards) if (P.Dist(w, Pos) < Reach(CareerTool.Ward) && usedWards.Add(w)) { cooldown = 25; Emit(Act.Repelled, w, "ward"); return true; }
            return false;
        }
    }
}
