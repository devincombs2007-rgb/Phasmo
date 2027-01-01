using System;
using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;

namespace Phasmo
{
    /// <summary>The investigator's own voice. It watches what is happening to this player and now and then he says something.</summary>
    public sealed class Barks : MonoBehaviour
    {
        /// <summary>What has been said lately, kept from job to job so the next one doesn't open with the same words.</summary>
        static readonly List<string> heard = new List<string>();
        Chatter talk; Match job; bool power, hunting; float sanity, idle, apart; int living;
        // Something just happened that is worth a word once its own sound is over.
        Moment next; float due = -1, drop;

        /// <summary>The line being said on this console, so the music can get out of its way.</summary>
        public static AudioSource Speaking;

        static float until;
        /// <summary>One of the crew is saying a recorded line within earshot.</summary>
        public static bool Talking => Time.time < until;
        public static void Spoke(float seconds) => until = Mathf.Max(until, Time.time + seconds);
        /// <summary>A new job or a cutscene: nothing is being said any more.</summary>
        public static void Hush() => until = 0;

        /// <summary>Says one recorded line, with its subtitle. Cutscenes pass loud so nothing holds it back.</summary>
        public static AudioSource Say(string id, float volume = .8f, bool loud = false)
        {
            int who = Cast.Clamp(Prefs.S.Character);
            if (id != null && id.StartsWith("radio", StringComparison.Ordinal)) who = (who + 1) % Cast.Models.Length;   // whoever is calling on the radio, it isn't you
            return Play(who, id, volume, loud, "");
        }

        /// <summary>A line in one character's voice, heard flat: your own, or a cutscene's.</summary>
        public static AudioSource Play(int look, string id, float volume, bool loud, string name)
        {
            if (id == null || !Prefs.S.HisVoice || !Art.Has(Cast.Clip(look, id))) return null;
            Mix.Warning = loud; var s = Art.Play(Cast.Clip(look, id), Vector3.zero, volume, 4, 1, true); Mix.Warning = false;
            if (s != null) { Speaking = s; Spoke(s.clip.length); Captions.Log.Add((name.Length > 0 ? name + ": " : "") + "\"" + Chatter.Text(look, id) + "\"", "", true, s.clip.length + .8f); }
            return s;
        }

        /// <summary>Somebody is using their mic, so the characters keep quiet.</summary>
        static bool Live(Match m)
        {
            if (VoiceChat.I == null) return false;
            if (VoiceChat.I.Sending) return true;
            foreach (var q in m.Mates.Values) if (q.Id != m.MeId && VoiceChat.I.Talking(q.Id)) return true;
            return false;
        }

        /// <summary>Says it here, and tells the others so they hear it come out of your mouth. False if now is no time for it.</summary>
        bool Remark(Moment m)
        {
            if (!Prefs.S.HisVoice) return false;
            // A hunt starting or a friend gone can't wait. Anything else stays off other voices and sounds that matter.
            if (m != Moment.Hunt && m != Moment.Lost && (Talking || Mix.Busy || Live(Match.I))) return false;
            var id = talk.Pick(m, Time.time); if (id == null) return false;
            Say(id);
            Match.I.Do(new Fx { K = Msg.Bark, B = Array.FindIndex(Chatter.Lines, l => l.id == id) });
            return true;
        }

        void Later(Moment m, float delay) { if (due >= 0 || !talk.Ready(m, Time.time + delay)) return; next = m; due = Time.time + delay; drop = due + 5; }

        /// <summary>What the ghost just did, if it was close enough to notice.</summary>
        void Noticed(Happening e)
        {
            var m = Match.I; var p = Player.I; if (m == null || p == null || p.Dead || m.Hunting || m.Me == null || !m.Me.Inside) return;
            var d = new Vector2(e.At.x - p.Head.x, e.At.z - p.Head.z).magnitude; if (d > 9) return;
            float odds = UnityEngine.Random.value;
            switch (e.Act)
            {
                case Act.DoorMove: case Act.DoorCreep: case Act.DoorShut: case Act.DoorOpen: case Act.DoorBang: case Act.SlamAll: case Act.DoorEase: if (odds < .5f) Later(Moment.Door, 1.4f); break;
                case Act.Knock: case Act.Rap: case Act.Footsteps: case Act.Scratch: case Act.WetStep: case Act.TapOn: case Act.Throw: case Act.Whisper: if (odds < .45f) Later(Moment.Noise, 2.6f); break;
                case Act.LightFlip: case Act.LightOut: case Act.BulbPop: case Act.CandleOut: if (odds < .6f) Later(Moment.Light, 1.6f); break;
                case Act.Speak: if (odds < .7f) Later(Moment.Answer, 3.4f); break;
                case Act.Writing: if (d < 5) Later(Moment.Writing, 2.2f); break;
            }
        }

        void Follow(Match m)
        {
            if (job != null) job.OnGhost -= Noticed;
            job = m; if (m != null) m.OnGhost += Noticed;
        }
        void OnDestroy() => Follow(null);

        void Update()
        {
            var m = Match.I; var p = Player.I; var w = World.I;
            if (m == null || !m.Running || m.Over || p == null || p.Dead || w == null || m.Me == null) { if (job != null) Follow(null); return; }
            if (m != job) { Follow(m); talk = new Chatter(new System.Random(Environment.TickCount), heard); Hush(); power = w.Power; hunting = m.Hunting; sanity = m.Me.Sanity; living = Living(m); idle = UnityEngine.Random.Range(60, 110); due = -1; apart = 0; return; }

            int now = Living(m); if (now < living) Remark(Moment.Lost); living = now;
            if (m.Hunting != hunting) { hunting = m.Hunting; due = -1; if (m.Me.Inside) Remark(hunting ? Moment.Hunt : Moment.After); }
            if (w.Power != power) { power = w.Power; if (m.Me.Inside) { if (power) Later(Moment.PowerBack, 1); else Remark(Moment.Power); } }
            float s = m.Me.Sanity; if (sanity >= 55 && s < 55) Remark(Moment.Uneasy); if (sanity >= 25 && s < 25) Remark(Moment.Breaking); sanity = s;
            if (hunting || !m.Me.Inside) return;   // in a hunt he holds his tongue

            if (w.Underground(p.Head)) Remark(Moment.Cellar);
            else if (w.Here(p.Head) != null) Remark(w.House.Farm ? Moment.Enter : Moment.EnterWard);
            if (m.Ghost != null && m.Ghost.Seen) { var d = m.Ghost.transform.position + Vector3.up - p.Head; if (d.magnitude < 9 && Vector3.Angle(p.Cam.transform.forward, d) < 40) Remark(Moment.Seen); }
            Tool(m, p, w);
            Apart(m, p);
            if (due >= 0 && Time.time >= due && (Remark(next) || Time.time > drop)) due = -1;
            if ((idle -= Time.deltaTime) <= 0) idle = Remark(Moment.Idle) ? UnityEngine.Random.Range(85, 150) : 12;
        }

        /// <summary>What the thing in your hand is telling you.</summary>
        void Tool(Match m, Player p, World w)
        {
            if (p.Held < 0 || p.Held >= m.Items.Count) return; var i = m.Items[p.Held]; if (!i.On || i.View == null) return;
            if (i.Kind == Gear.Emf && i.View.EmfNow == 5) Later(Moment.Emf, 1.3f);
            else if (i.Kind == Gear.Thermometer && i.View.TempNow < 0) Later(Moment.Cold, 1);
            else if (i.Kind == Gear.Uv)
                foreach (var k in m.Prints)
                {
                    if (k.Value <= Time.time || k.Key < 0 || !w.Doors[k.Key].Pivot) continue; var d = w.Doors[k.Key].Pivot.position + Vector3.up - p.Head;
                    if (d.magnitude < 3 && Vector3.Angle(p.Cam.transform.forward, d) < 40) Later(Moment.Print, .8f);
                }
        }

        /// <summary>A while on your own, with others still out there, and you call for them.</summary>
        void Apart(Match m, Player p)
        {
            bool others = false, near = false;
            foreach (var q in m.Mates.Values) { if (q.Id == m.MeId || !q.Alive) continue; others = true; near |= Vector3.Distance(q.Pos, p.transform.position) < 10; }
            apart = others && !near ? apart + Time.deltaTime : 0;
            if (apart > 30 && Remark(Moment.Alone)) apart = -60;
        }

        static int Living(Match m) { int n = 0; foreach (var q in m.Mates.Values) if (q.Alive) n++; return n; }
    }
}
