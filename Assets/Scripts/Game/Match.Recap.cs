using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The story of the night: the host writes it down as it happens and hands everyone a copy at the end.</summary>
    public partial class Match
    {
        Recap diary;
        /// <summary>Filled in on every machine when the job ends.</summary>
        public Recap Story;

        void Note(RecapKind kind, int player = Recap.Nobody, int detail = 0) { if (Hosting && !Over) (diary ?? (diary = new Recap())).Add(Clock, kind, player, detail); }
        void Sign(Evidence sign, int player = Recap.Nobody) => Note(RecapKind.Sign, player, (int)sign);

        void Chronicle(Happening e)
        {
            switch (e.Act)
            {
                case Act.StartHunt: Note(RecapKind.Hunt); break;
                case Act.EndHunt: Note(RecapKind.HuntOver); break;
                case Act.Kill: Note(RecapKind.Death, e.Target); break;
                case Act.Writing: Sign(Evidence.GraveScript); break;
                case Act.Speak: if (e.Clue) Sign(Evidence.SpiritVoice); break;
            }
        }
        /// <summary>A side-job report from a player is also the moment a sign was first seen.</summary>
        void Chronicle(string did, int player)
        {
            if (did == "emf5") Sign(Evidence.Surge, player); else if (did == "freezing") Sign(Evidence.KillingCold, player);
            else if (did == "uv") Sign(Evidence.Handprints, player); else if (did == "lights") Sign(Evidence.DriftingLights, player);
        }
        /// <summary>Host, every frame: who is near it and who is running.</summary>
        void RecapTick(float dt)
        {
            if (diary == null) diary = new Recap();
            var at = Brain.Pos;
            foreach (var m in Mates.Values) diary.Sample(m.Id, dt, m.Inside ? Vector2.Distance(new Vector2(m.Pos.x, m.Pos.z), new Vector2(at.x, at.z)) : -1, m.Run, m.Alive);
        }
        void SendStory() { if (diary != null) Emit(new Fx { K = Msg.Recap, S = diary.ToText() }); }
    }
}
