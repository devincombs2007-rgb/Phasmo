using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The sound of a hunt: a hit as it starts, sinister music that swells as it closes on you, and your heart. See <see cref="HuntMix"/>.</summary>
    public sealed class HuntScore : MonoBehaviour
    {
        AudioSource bed, rush, peak, heart, hit; float beat, since; bool was;

        void Awake()
        {
            bed = Loop("hunt"); rush = Loop("hunt_rush"); peak = Loop("hunt_close");
            heart = One(Art.Has("heart_deep") ? "heart_deep" : "heart"); hit = One(Art.Has("hunt_hit") ? "hunt_hit" : "sting");
        }
        AudioSource Loop(string clip) => Art.Has(clip) ? Art.Loop(gameObject, clip, 0, true) : null;
        AudioSource One(string clip) { var s = Art.Loop(gameObject, clip, 0, true); s.loop = false; return s; }

        void Update()
        {
            float dt = Time.deltaTime; var m = Match.I; var p = Player.I;
            bool hunting = m != null && m.Running && !m.Over && (m.Dreadful ? m.Hell && m.Hell.Shown : m.Hunting && m.Ghost) && p && m.Me != null && m.Me.Alive && !p.Dead;
            var f = new HuntFacts { Hunting = hunting, Alive = hunting };
            if (hunting)
            {
                if (!was) { since = 0; beat = 0; if (m.Me.Inside) { hit.volume = .75f * Prefs.S.Effects; hit.Play(); } }
                since += dt;
                f.Inside = m.Me.Inside; f.Hidden = p.Hiding >= 0; f.Listening = !m.Dreadful && m.Ghost.Quiet; f.Distance = Vector3.Distance(m.Dreadful ? m.Hell.Stands : m.Ghost.transform.position, p.transform.position); f.Since = since;
                f.Stepping = Mix.Stepping; f.Speaking = Mix.Speaking; f.Clue = Mix.Clue;
            }
            was = hunting;
            var l = HuntMix.At(f);
            Ease(bed, l.Bed, dt); Ease(rush, l.Rush, dt); Ease(peak, l.Peak, dt);
            if (l.Beat <= 0) return;
            if ((beat -= dt) > 0) return; beat = l.Gap; heart.volume = l.Beat * Prefs.S.Effects; heart.Play();
            float near = HuntMix.Closeness(f.Distance); if (Haunting.I) Haunting.I.Pulse = Mathf.Max(Haunting.I.Pulse, .4f + .6f * near); if (near > .6f) Pad.Rumble(.22f * near, 0, .09f);
        }
        static void Ease(AudioSource s, float level, float dt)
        {
            if (!s) return; float want = level * Prefs.S.Effects;
            s.volume = Mathf.MoveTowards(s.volume, want, dt * (want < s.volume ? 2.2f : .8f));
            if (s.volume > .002f || want > 0) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop();
        }
    }
}
