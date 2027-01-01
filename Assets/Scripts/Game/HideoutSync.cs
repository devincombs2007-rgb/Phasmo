using System;
using System.IO;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The hideout over the network. The host's court is the true one; positions use the same packet as a job.</summary>
    public partial class Match
    {
        /// <summary>The balls and darts while the crew is in the hideout.</summary>
        public HideoutCourt Court;
        /// <summary>The night the picked contract asks for. Zero means a random one.</summary>
        public int NextSeed;
        /// <summary>The map the picked contract is on, and the one this job is running on (see MapBook).</summary>
        public int NextMap, MapId;
        public int BoardSeed, Posting; public bool BoardHeard; float crewSendT;

        H3 Feet(Mate m) { var p = m.Pos - Hideout.Origin; return new H3(p.x, p.y, p.z); }

        void HideoutGot(int from, byte[] d)
        {
            if (Running || Court == null || !HideoutWire.Mine(d)) return;
            if (Hosting) { if (d[0] == HideoutWire.Ask && Mates.TryGetValue(from, out var m)) HideoutWire.Serve(Court, d, from, Feet(m)); }
            else if (d[0] == HideoutWire.State) { if (HideoutWire.ReadSnapshot(Court, d, MeId, out int seed, out int pick)) { BoardSeed = seed; Posting = Mathf.Clamp(pick, 0, 2); BoardHeard = true; } }
            else if (d[0] == HideoutWire.News && HideoutWire.ReadEvent(d, out var e)) Hideout.I?.News(e);
        }

        /// <summary>I want to do something with a ball or a dart. The host does it; a joiner also acts at once so it feels right.</summary>
        public void HideoutDo(HideoutWire.Do what, int ball = 0, H3 from = default, H3 velocity = default)
        {
            var me = Me; if (me == null || Court == null) return;
            if (!Hosting) Net.Send(HideoutWire.Request(what, ball, from, velocity), true);
            // games are the host's to run
            if (what == HideoutWire.Do.Start) { if (Hosting) Court.Start(MeId, (HoopMode)ball); return; }
            if (what == HideoutWire.Do.Stop) { if (Hosting) Court.StopGame(MeId); return; }
            if (what == HideoutWire.Do.Throw && !Hosting) return;                              // the host says where it stuck
            var mine = Court.HeldBy(MeId); var feet = Feet(me);
            bool did = what == HideoutWire.Do.Pick ? Court.Pick(MeId, ball, feet) : what == HideoutWire.Do.Drop ? Court.Drop(MeId, feet) : what == HideoutWire.Do.Shoot ? Court.Shoot(MeId, from, velocity, feet) : Court.Throw(MeId, from, velocity, feet);
            if (did && !Hosting) { var b = what == HideoutWire.Do.Pick ? Court.Ball[ball] : mine; if (b != null) b.Pending = .6f; }
        }

        /// <summary>Host: news the joiners can't work out for themselves.</summary>
        public void HideoutTell(CourtEvent e) { if (Hosting && Net != null && e.Cue >= CourtCue.Make) Net.Send(HideoutWire.Event(e), true); }

        public void HideoutSend(float dt)
        {
            var me = Me; if (Net == null || me == null || (crewSendT -= dt) > 0) return; me.Look = Cast.Clamp(Prefs.S.Character); crewSendT = .05f;
            if (Hosting)
            {
                Net.SendLatest(0, Pack(2, w => { w.Write((byte)Mates.Count); foreach (var m in Mates.Values) WriteMate(w, m); }));
                if (Court != null) Net.SendLatest(HideoutWire.Channel, HideoutWire.Snapshot(Court, BoardSeed, Posting));
            }
            else if (Net.Connected) Net.SendLatest(0, Pack(2, w => { w.Write((byte)1); WriteMate(w, me); }));
        }

        /// <summary>Off to a job (or anywhere else): nobody is holding a ball any more.</summary>
        public void HideoutLeave() { Court = null; foreach (var m in Mates.Values) m.Held = -1; }
    }
}
