using Phasmo.Core;
using UnityEngine;
using Space = Phasmo.Core.Space;
namespace Phasmo
{
    /// <summary>
    /// Where sound happens: the one reverb zone that follows your ears and changes with the room you are in, what stands
    /// between you and a noise, and the insects round the house that hush when something is about.
    /// </summary>
    public sealed class Soundscape : MonoBehaviour
    {
        static Soundscape now;
        AudioReverbZone zone; Tone tone; World built; NightChorus chorus; AudioSource[] singers; float[] eased;
        /// <summary>The wide crickets' share of their volume: 0 once they have hushed.</summary>
        public static float NightBed => now && now.chorus != null ? now.chorus.Bed : 1;

        void Awake()
        {
            now = this;
            var g = new GameObject("room tone"); DontDestroyOnLoad(g); zone = g.AddComponent<AudioReverbZone>(); zone.minDistance = 500; zone.maxDistance = 600; zone.reverbPreset = AudioReverbPreset.User; zone.enabled = false; tone = Acoustics.Of(Space.Open);
        }

        static Vector3 Ear => Camera.main ? Camera.main.transform.position : Vector3.zero;

        /// <summary>What kind of place this spot is.</summary>
        public static Space SpaceAt(Vector3 p)
        {
            var w = World.I; if (Hideout.Open) return Space.Hideout; if (w == null || w.House == null) return Space.Open;
            return Skies.InVan(w, p) ? Space.Van : Acoustics.At(w.House, p.x, p.y, p.z);
        }
        public static Tone ToneAt(Vector3 p)
        {
            var w = World.I; var s = SpaceAt(p); return s == Space.Hideout || s == Space.Van || s == Space.Open || w == null || w.House == null ? Acoustics.Of(s) : Acoustics.Of(w.House, p.x, p.y, p.z);
        }
        /// <summary>Both in the same room, or both out of doors.</summary>
        public static bool Together(Vector3 a, Vector3 b) { var w = World.I; return w == null || w.House == null || w.House.RoomAt(a.x, a.y, a.z) == w.House.RoomAt(b.x, b.y, b.z); }
        /// <summary>A source's share of the reverb, see <see cref="Acoustics.Send"/>.</summary>
        public static float Send(Vector3 at) { var ear = Ear; return Acoustics.Send(Together(ear, at), Vector3.Distance(ear, at)); }

        static Between Blocked(Vector3 ear, Vector3 at)
        {
            var w = World.I; if (w == null || w.House == null || (at - ear).sqrMagnitude < 4) return Between.Nothing;
            // Aim at about head height, so a table or a bed isn't mistaken for a wall.
            var room = w.House.RoomAt(at.x, at.y, at.z); var to = at; to.y = room != null ? Mathf.Max(at.y, room.y + 1.1f) : at.y + .6f;
            if (!Physics.Linecast(ear, to, out var hit, 1 << World.SolidLayer | 1 << World.UsableLayer, QueryTriggerInteraction.Ignore) || (hit.point - to).sqrMagnitude < .12f) return Between.Nothing;
            var mine = w.House.RoomAt(ear.x, ear.y, ear.z);
            if ((mine != null && mine.below) != (room != null && room.below)) return Between.Floor;
            var u = hit.collider ? hit.collider.GetComponent<Usable>() : null;
            return u != null && (u.Kind == Use.Door || u.Kind == Use.Hide) ? Between.Door : Between.Wall;
        }

        /// <summary>The low-pass and level for a positional sound as you hear it now, see <see cref="Hearing.Shape"/>.</summary>
        public static void Shape(Vector3 at, float range, bool important, out float cutoff, out float gain)
        {
            var cam = Camera.main; if (cam == null) { cutoff = Hearing.Open; gain = 1; return; }
            var ear = cam.transform.position; var d = at - ear; float distance = d.magnitude; d.y = 0; var f = cam.transform.forward; f.y = 0;
            float ahead = d.sqrMagnitude < .36f || f.sqrMagnitude < 1e-4f ? 1 : Vector3.Dot(d.normalized, f.normalized);
            Hearing.Shape(ahead, distance, range, Blocked(ear, at), important, out cutoff, out gain);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime; Room(dt); Night(Time.deltaTime);
        }

        void Room(float dt)
        {
            var want = ToneAt(Ear); bool dry = want.Room <= -9000;
            if (!zone.enabled) { if (dry) return; tone = want; tone.Room = -4000; }   // in at the door: fade the room up, not in from silence
            if (dry) { want = tone; want.Room = -10000; want.Reverb = -10000; want.Reflections = -10000; }
            tone = Tone.Lerp(tone, want, 1 - Mathf.Exp(-dt * 5));
            zone.transform.position = Ear;
            zone.room = (int)tone.Room; zone.roomHF = (int)tone.RoomHF; zone.decayTime = tone.Decay; zone.decayHFRatio = tone.DecayHF;
            zone.reflections = (int)tone.Reflections; zone.reflectionsDelay = tone.ReflectionsDelay; zone.reverb = (int)tone.Reverb; zone.reverbDelay = tone.ReverbDelay; zone.diffusion = tone.Diffusion; zone.density = tone.Density;
            zone.enabled = !(dry && tone.Room <= -6000);
        }

        void Night(float dt)
        {
            var w = World.I; if (w == null || w.House == null) { chorus = null; return; }
            if (w != built || chorus == null) Sing(w);
            var m = Match.I; bool on = m != null && m.Running && !m.Over; bool ghost = on && m.Ghost; var ear = Ear; var g = ghost ? m.Ghost.transform.position : Vector3.zero;
            chorus.Tick(dt, on && (m.Hunted || m.Rising), ear.x, ear.z, ghost, g.x, g.z, w.Chirp);
            var here = w.Here(ear); float shelter = here == null ? 1 : here.below ? 0 : .35f, gain = w.Hush * Mix.Gain(Cue.Ambience) * shelter;
            for (int i = 0; i < singers.Length; i++)
            {
                var s = singers[i]; if (!s) continue; var def = chorus.Singers[i];
                // Unity stops fading past the maximum distance, so fade to nothing here and stop the source.
                float fade = Mathf.Clamp01((def.Range * 2 - Vector3.Distance(s.transform.position, ear)) / def.Range), want = def.Volume * chorus.Level[i] * fade * gain;
                eased[i] = Mathf.MoveTowards(eased[i], want, dt * 1.5f); s.volume = eased[i];
                if (eased[i] > .002f) { if (!s.isPlaying) s.Play(); } else if (s.isPlaying) s.Stop();
            }
        }
        void Sing(World w)
        {
            built = w; chorus = new NightChorus(w.House, w.House.rooms.Length * 31 + 7); singers = new AudioSource[chorus.Singers.Length]; eased = new float[singers.Length];
            for (int i = 0; i < singers.Length; i++)
            {
                var def = chorus.Singers[i]; if (!Art.Has(def.Clip)) continue;
                var g = new GameObject("night " + def.Clip); g.transform.SetParent(w.transform, false); g.transform.position = new Vector3(def.X, .2f, def.Z);
                var s = singers[i] = Art.Loop(g, def.Clip, 0, false, def.Range); s.timeSamples = s.clip.samples * i / singers.Length;   // two of a kind never in step
                Spatial.On(s, def.Range);
            }
        }
    }

    /// <summary>Keeps a looping 3D sound honest: dull behind you and through walls, and echoing like its room. One to a GameObject.</summary>
    public sealed class Spatial : MonoBehaviour
    {
        AudioSource s; AudioLowPassFilter low; float range, wait; bool important, fresh = true;
        public static void On(AudioSource source, float range, bool important = false)
        {
            var a = source.gameObject.AddComponent<Spatial>(); a.s = source; a.range = range; a.important = important;
            a.low = source.gameObject.AddComponent<AudioLowPassFilter>(); a.low.cutoffFrequency = Hearing.Open;
        }
        void Update()
        {
            if (!s.isPlaying) { wait = 0; fresh = true; return; }
            if ((wait -= Time.deltaTime) > 0) return; wait = .15f;
            Soundscape.Shape(transform.position, range, important, out float cut, out _);
            low.cutoffFrequency = fresh ? cut : Mathf.Lerp(low.cutoffFrequency, cut, .6f); fresh = false; s.reverbZoneMix = Soundscape.Send(transform.position);
        }
    }

    /// <summary>Sits with the ears and keeps the whole mix from clipping, see <see cref="Limiter"/>.</summary>
    public sealed class MasterLimiter : MonoBehaviour
    {
        readonly Limiter limiter = new Limiter(); int rate;
        void Awake() { rate = AudioSettings.outputSampleRate; }
        void OnAudioFilterRead(float[] data, int channels) => limiter.Process(data, channels, rate);
    }
}
