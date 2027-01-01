using System.Collections;
using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;

namespace Phasmo
{
    /// <summary>The crew talking to each other. The host picks the moment and who says what; every console then plays
    /// the same turns in the same order, each out of its own speaker's mouth.</summary>
    public partial class Match
    {
        /// <summary>Talks already had, kept from job to job.</summary>
        static readonly List<string> talked = new List<string>();
        BanterDirector banter; readonly List<Talker> crew = new List<Talker>(); Coroutine talking; AudioSource turn; string turnClip;
        /// <summary>The talk being played on this console, or -1.</summary>
        public int Talk { get; private set; } = -1;

        void BanterTick(float dt)
        {
            banter ??= new BanterDirector(GhostView.Seed, talked);
            crew.Clear(); foreach (var m in Mates.Values) crew.Add(new Talker { Id = m.Id, Look = Cast.Clamp(m.Look), Alive = m.Alive, At = new P(m.Pos.x, m.Pos.z), Floor = Mathf.RoundToInt(m.Pos.y / 2.5f) });
            if (VoiceChat.I != null) foreach (var m in Mates.Values) if (m.Id == MeId ? VoiceChat.I.Sending : VoiceChat.I.Talking(m.Id)) banter.Voices();
            int pick = banter.Tick(dt, crew, Hunting, LowestSanity(), Length, out int who);
            if (pick >= 0) Emit(new Fx { K = Msg.Banter, A = pick, B = who });
            else if (pick == BanterDirector.Cut) Emit(new Fx { K = Msg.Banter, A = -1 });
        }

        /// <summary>The ghost did something. Near any of them, that is the end of the small talk.</summary>
        void BanterStop(Vector3 at)
        {
            if (banter == null) return;
            foreach (var m in Mates.Values)
                if (m.Alive && new Vector2(m.Pos.x - at.x, m.Pos.z - at.z).magnitude < 12) { if (banter.Disturbed()) Emit(new Fx { K = Msg.Banter, A = -1 }); return; }
        }

        const float Breath = .35f;
        static float Length(Talk t)
        {
            float all = 0; for (int i = 0; i < t.Says.Length; i++) { var c = Art.Clip(t.Clip(i)); all += (c ? c.length : 1.5f) + Breath; } return all;
        }

        void Converse(int talk, int who)
        {
            if (talking != null) { StopCoroutine(talking); talking = null; }
            if (turn && turn.clip && turn.clip.name == turnClip) turn.Stop();
            turn = null; if (Talk >= 0) Barks.Hush(); Talk = -1;
            if (talk >= 0 && talk < Banter.All.Length && Running && !Over) talking = StartCoroutine(Turns(talk, who));
        }

        IEnumerator Turns(int talk, int who)
        {
            var t = Banter.All[talk]; Talk = talk;
            for (int i = 0; i < t.Says.Length; i++)
            {
                int player = BanterDirector.PlayerFor(who, t.Who[i]);
                if (!Running || Over || Hunting || !Mates.TryGetValue(player, out var m) || !m.Alive) break;
                var clip = Art.Clip(t.Clip(i)); float length = clip ? clip.length : 1.5f;
                var name = "t_" + t.Id + "_" + i;
                if (player == MeId) { turn = Barks.Play(t.Who[i], name, .8f, false, ""); turnClip = t.Clip(i); }
                else if (m.View) { turn = m.View.Say(name); turnClip = t.Clip(i); }
                yield return new WaitForSeconds(length + Breath);
            }
            Talk = -1; talking = null;
        }
    }
}
