using Phasmo.Core;
using UnityEngine;

namespace Phasmo
{
    /// <summary>The investigator's own voice. It watches what is happening to this player and now and then he says something.</summary>
    public sealed class Barks : MonoBehaviour
    {
        Chatter talk = new Chatter(); Match job; bool power, hunting; float sanity, idle; int living;

        /// <summary>The line being said on this console, so the music can get out of its way.</summary>
        public static AudioSource Speaking;

        /// <summary>Says one recorded line, with its subtitle. Cutscenes pass loud so nothing holds it back.</summary>
        public static AudioSource Say(string id, float volume = .8f, bool loud = false)
        {
            int who = Cast.Clamp(Prefs.S.Character);
            if (id == "radio") who = (who + 1) % Cast.Models.Length;   // whoever is calling on the radio, it isn't you
            if (id == null || !Prefs.S.HisVoice || !Art.Has(Cast.Clip(who, id))) return null;
            Mix.Warning = loud; var s = Art.Play(Cast.Clip(who, id), Vector3.zero, volume, 4, 1, true); Mix.Warning = false;
            if (s != null) { Speaking = s; Captions.Log.Add("\"" + Chatter.Text(id) + "\"", "", true, s.clip.length + .8f); }
            return s;
        }

        /// <summary>Says it here, and tells the others so they hear it come out of your mouth.</summary>
        void Remark(Moment m)
        {
            if (!Prefs.S.HisVoice) return;
            var id = talk.Pick(m, Time.time); if (id == null) return;
            Say(id);
            Match.I.Do(new Fx { K = Msg.Bark, B = System.Array.FindIndex(Chatter.Lines, l => l.id == id) });
        }

        void Update()
        {
            var m = Match.I; var p = Player.I; var w = World.I;
            if (m == null || !m.Running || m.Over || p == null || p.Dead || w == null || m.Me == null) { job = null; return; }
            if (m != job) { job = m; talk = new Chatter(); power = w.Power; hunting = m.Hunting; sanity = m.Me.Sanity; living = Living(m); idle = Random.Range(100, 200); return; }

            int now = Living(m); if (now < living) Remark(Moment.Lost); living = now;
            if (m.Hunting != hunting) { hunting = m.Hunting; if (m.Me.Inside) Remark(hunting ? Moment.Hunt : Moment.After); }
            if (w.Power != power) { power = w.Power; if (!power && m.Me.Inside) Remark(Moment.Power); }
            float s = m.Me.Sanity; if (sanity >= 55 && s < 55) Remark(Moment.Uneasy); if (sanity >= 25 && s < 25) Remark(Moment.Breaking); sanity = s;
            if (hunting || !m.Me.Inside) return;   // in a hunt he holds his tongue

            if (w.Underground(p.Head)) Remark(Moment.Cellar);
            else if (w.Here(p.Head) != null) Remark(w.House.Farm ? Moment.Enter : Moment.EnterWard);
            if (m.Ghost != null && m.Ghost.Seen) { var d = m.Ghost.transform.position + Vector3.up - p.Head; if (d.magnitude < 9 && Vector3.Angle(p.Cam.transform.forward, d) < 40) Remark(Moment.Seen); }
            if ((idle -= Time.deltaTime) <= 0) { idle = Random.Range(160, 260); Remark(Moment.Idle); }
        }

        static int Living(Match m) { int n = 0; foreach (var q in m.Mates.Values) if (q.Alive) n++; return n; }
    }
}
