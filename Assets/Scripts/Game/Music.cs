using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// The music: a loop behind the menus, a quieter one in the hideout, and a short cue over the drive in and each ending.
    /// None of it plays during a job. It is all Cue.Music, so it makes room for voices and warnings like the rest of the background.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        const float MenuLevel = .5f, HideoutLevel = .12f, UnderALine = .35f;
        static Music now;
        AudioSource menu, hideout, cue; float cueLevel; bool arrivalOnly;

        void Awake()
        {
            now = this;
            menu = Loop(Art.Has("mus_menu") ? "mus_menu" : "house"); hideout = Loop("mus_hideout");
            cue = gameObject.AddComponent<AudioSource>(); cue.spatialBlend = 0; cue.bypassReverbZones = true; cue.playOnAwake = false; cue.ignoreListenerPause = true;
        }
        AudioSource Loop(string clip) { var s = Art.Loop(gameObject, clip, 0, true); s.ignoreListenerPause = true; s.Play(); return s; }

        /// <summary>A short cue, once. It outlasts the scene that asked for it, except the drive in, which it ends with.</summary>
        public static void Play(string clip, float volume, bool arrival = false)
        {
            var c = Art.Clip(clip); if (now == null || c == null) return;
            now.cueLevel = volume; now.arrivalOnly = arrival; now.cue.clip = c; now.cue.volume = volume * Level(); now.cue.Play();
        }
        public static void Stop() { if (now != null) now.cue.Stop(); }

        // What the mix allows just now (the Atmosphere slider is part of it), and lower while a character is speaking.
        static float Level() => Mix.Gain(Cue.Music) * (Barks.Speaking && Barks.Speaking.isPlaying ? UnderALine : 1);

        public void Tick(bool inMenus, bool inHideout, bool quiet, float dt)
        {
            float level = Level();
            if (cue.isPlaying)
            {
                // The drive in can be skipped or cut short, and its music goes with it.
                if (arrivalOnly && !(Cutscene.Current is ArrivalScene)) { cueLevel = Mathf.MoveTowards(cueLevel, 0, dt * .5f); if (cueLevel <= 0) cue.Stop(); }
                cue.volume = cueLevel * level;
            }
            // One piece at a time: the loops wait for a cue to finish.
            bool free = !quiet && !cue.isPlaying;
            Ease(menu, inMenus && free ? MenuLevel * level : 0, dt); Ease(hideout, inHideout && free ? HideoutLevel * level : 0, dt);
        }
        static void Ease(AudioSource s, float want, float dt) => s.volume = Mathf.MoveTowards(s.volume, want, dt);
    }
}
