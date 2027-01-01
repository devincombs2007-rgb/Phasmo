using System;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>"Show yourself" is a dare, and now and then it laughs and takes it. The same gate as any other hunt
    /// stands in front: never in the grace period, never in a cooldown, never with a crew whose nerve is holding.
    /// So asking can bring a hunt sooner, but never one that couldn't have started by itself.</summary>
    public partial class GhostBrain
    {
        /// <summary>Seconds after one taken dare before it will take another, and how often it does.</summary>
        public const float DareEvery = 180;
        public const int DareOdds = 40;
        /// <summary>The laugh is heard out before anything else happens.</summary>
        public const float LaughLasts = 2.2f;
        Random dares; float daredAt = -999, dareT = -1; string dareWord;

        bool Dare(Senses s)
        {
            if (Mood != Mood.Haunting || dareT > 0 || humAt > 0 || Clock < Rules.Grace || cooldown > 0 || Clock - daredAt < DareEvery || !s.Living.Any(q => q.Inside) || TeamSanity(s) > HuntThreshold) return false;
            // Its own dice, so asking never changes what the ghost does otherwise.
            dares ??= new Random(Who.YearsDead * 7919 + Who.Age);
            if (dares.Next(100) >= DareOdds) return false;
            daredAt = Clock; dareT = LaughLasts; return true;
        }

        /// <summary>It laughs: down the radio if that is how it talks and somebody is listening, out in the room if not.</summary>
        void Giggled(Soul me, Senses s)
        {
            float d = P.Dist(me.At, Pos); bool same = house.RoomAt(me.At.x, me.At.z) == house.RoomAt(Pos.x, Pos.z);
            if (me.Radio && Has(Evidence.SpiritVoice) && !Replying && (same || d <= 4) && !me.RoomLit) { dareWord = "laugh"; Soon(.7f, Act.Speak, Pos, dareWord, me.Id, true); }
            else { dareWord = null; Emit(Act.Giggle, Pos, null, false, me.Id); }
        }

        /// <summary>Counts the laugh down. True while it is the only thing happening.</summary>
        bool Daring(float dt, Senses s)
        {
            if (dareT <= 0) return false;
            if ((dareT -= dt) <= 0 && cooldown <= 0 && s.Living.Any(q => q.Inside)) StartHunting(s);
            return true;
        }
    }
}
