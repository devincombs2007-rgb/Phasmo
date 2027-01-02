using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
#if UNITY_WSA || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine.Windows.Speech;
#endif
namespace Phasmo
{
    /// <summary>Your mic: proximity chat, walkie-talkie, how loud the ghost thinks you are, and the words it understands.</summary>
    public class VoiceChat : MonoBehaviour
    {
        public static VoiceChat I; public float Level { get; private set; } public bool MicOk, Listening, Sending; /* frames heard from someone it was wearing */ public int Warped; public string Problem = "Starting the mic...", LastHeard = ""; AudioClip mic; int read, head; float[] hold = new float[VoiceCodec.Frame]; int fill; float hang, moved; ushort seq, loop; public bool Monitor; const int Myself = 249; MicFilter filter; float[] raw = new float[0], clean = new float[0]; bool walkie, wordsStarted; byte[] before; readonly Dictionary<int, Speaker> speakers = new Dictionary<int, Speaker>();
        float gain = 1; public float Gain { get => gain; set { gain = value; PlayerPrefs.SetFloat("micgain", value); } }
        public static void Create() => I = new GameObject("VoiceChat").AddComponent<VoiceChat>();
        VoiceMix people; bool? muted;
        /// <summary>How loud each person is for you.</summary>
        public VoiceMix People => people ?? (people = VoiceMix.Parse(PlayerPrefs.GetString("voicemix", "")));
        public void Turn(string name, int dir) { People.Turn(name, dir); PlayerPrefs.SetString("voicemix", People.ToText()); PlayerPrefs.Save(); }
        /// <summary>Your crew stops hearing you. The ghost doesn't.</summary>
        public bool MicMuted { get => muted ?? (muted = PlayerPrefs.GetInt("micmute", 0) != 0).Value; set { muted = value; PlayerPrefs.SetInt("micmute", value ? 1 : 0); PlayerPrefs.Save(); } }
        /// <summary>Plugging in a headset restarts the sound system, which stops every source and empties clips made in code.</summary>
        void Reconfigured(bool deviceWasChanged)
        {
            foreach (var s in speakers.Values) if (s) Destroy(s.gameObject); speakers.Clear(); Speaker.Rebuild();   // made again at the next word
            if (deviceWasChanged) StopMic();                                                                      // picked up again within three seconds
        }
        /// <summary>Keeps the mic alive: waits for permission, notices a headset being plugged in or pulled out, and restarts a recording that has stopped moving.</summary>
        IEnumerator Start()
        {
            gain = PlayerPrefs.GetFloat("micgain", 1); AudioSettings.OnAudioConfigurationChanged += Reconfigured; yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            while (true)
            {
                if (!Application.HasUserAuthorization(UserAuthorization.Microphone)) { StopMic(); Problem = "Mic access is off for this app."; }
                else
                {
                    // Not until the picture is up: Windows speech is native code, and this way a crash in it has a name of its own.
                    if (!wordsStarted && Health.Log.Ready && !Health.Holding && !Warmup.Busy) { wordsStarted = true; Health.Stage("starting word recognition"); StartWords(); Health.Stage("word recognition " + (Listening ? "started" : "not available")); }
                    if (MicOk && (Microphone.devices.Length == 0 || !Microphone.IsRecording(null) || Time.unscaledTime - moved > 4)) { StopMic(); Problem = "Plug in a headset to talk to the ghost."; }
                    if (!MicOk) TryMic();
                }
                yield return new WaitForSecondsRealtime(3);
            }
        }
        void TryMic()
        {
            try
            {
                if (Microphone.devices.Length == 0) { Problem = "Plug in a headset to talk to the ghost."; return; }
                Microphone.GetDeviceCaps(null, out int lo, out int hi); int rate = hi == 0 ? 16000 : Mathf.Clamp(16000, lo, hi); mic = Microphone.Start(null, true, 1, rate); read = head = 0; fill = 0; before = null; moved = Time.unscaledTime;
                if (mic != null) { filter = new MicFilter(mic.frequency); raw = new float[Mathf.Max(1, mic.frequency / 100) * mic.channels]; }   // read in 10 ms bites, so nothing is allocated while playing
                MicOk = mic != null; Problem = MicOk ? "" : "The mic wouldn't start.";
            }
            catch (Exception e) { StopMic(); Problem = "Mic error: " + e.Message; }
        }
        void StopMic() { if (mic != null) { Microphone.End(null); Destroy(mic); mic = null; } MicOk = false; hang = 0; before = null; }
#if UNITY_WSA || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        KeywordRecognizer words;
        void StartWords()
        {
            // Windows speech is native code. If starting it ever took the whole game down, the mark is still here: leave it off for this build.
            var mark = "died in " + Application.buildGUID; if (PlayerPrefs.GetString("speech", "") == mark) { Debug.LogError("Word recognition is off: it closed the game last time."); return; }
            PlayerPrefs.SetString("speech", mark); PlayerPrefs.Save();
            try
            {
                if (PhraseRecognitionSystem.isSupported)
                {
                    PhraseRecognitionSystem.OnError += error => { Listening = false; Debug.LogError("Word recognition stopped: " + error); };
                    words = new KeywordRecognizer(Speech.Phrases.Concat(Ouija.Spoken).Append(Speech.Clean(Summoning.CallRow)).Distinct().ToArray(), ConfidenceLevel.Low); words.OnPhraseRecognized += a => { if (Prefs.S.MicOn) Said(a.text); }; words.Start(); Listening = words.IsRunning;
                }
            }
            catch (Exception e) { Debug.LogWarning("Speech recognition is unavailable: " + e.Message); Listening = false; }
            PlayerPrefs.SetString("speech", ""); PlayerPrefs.Save();
        }
        void OnDestroy() { if (words != null) { words.Dispose(); words = null; } }
#else
        void StartWords() { }
#endif
        /// <summary>Something was said out loud, or picked from the question list.</summary>
        public void Said(string text) { var m = Match.I; if (m == null || !m.Running || m.Me == null || !m.Me.Alive || App.I.Frozen) return; LastHeard = text; Captions.Said(text); m.Do(new Fx { K = Msg.Say, S = text }); }

        void Update()
        {
            bool push = Pad.Walkie && Match.I != null && Match.I.Running && !App.I.Busy; if (push != walkie) { walkie = push; if (Match.I != null && Match.I.Running) Art.Play("switch", Vector3.zero, .3f, 4, push ? 1.6f : 1.2f, true); }
            Level = Mathf.MoveTowards(Level, 0, Time.unscaledDeltaTime * 1.6f); Sending = hang > 0 && !MicMuted; hang -= Time.unscaledDeltaTime; if (!MicOk || mic == null) return;
            int at = Microphone.GetPosition(null); if (at < 0) return; if (at != head) { head = at; moved = Time.unscaledTime; }      // a dead device stops moving
            if (at == read) return;
            int channels = mic.channels, step = raw.Length / channels, ready = (at - read + mic.samples) % mic.samples;
            for (; ready >= step; ready -= step)
            {
                mic.GetData(raw, read); read = (read + step) % mic.samples; for (int i = 0; i < step; i++) raw[i] = MicFilter.Boost(raw[i * channels], Gain);
                int need = filter.MaxOutput(step) + 2; if (clean.Length < need) clean = new float[need]; int got = filter.Process(raw, 0, step, clean);
                for (int i = 0; i < got; i++) { hold[fill++] = clean[i]; if (fill == hold.Length) { Push(); fill = 0; } }
            }
        }
        /// <summary>A 40 ms frame is ready. The one before speech was noticed goes too, or first syllables get clipped.</summary>
        void Push()
        {
            if (!Prefs.S.MicOn) { before = null; Level = 0; hang = 0; return; }   // muted: nothing is sent, and nothing hears you
            Level = Mathf.Max(Level, filter.Level); if (filter.Talking) hang = .1f; var m = Match.I; var frame = VoiceCodec.Encode(hold, 0, hold.Length);
            if (Monitor && hang > 0) Hear(Myself, loop++, frame, false, false, true, Vector3.zero);   // the mic test in settings
            if (hang <= 0 || m == null || m.Net == null && !m.Running) { before = frame; return; }
            if (MicMuted) { before = null; return; }          // the ghost has already had the words and the loudness
            if (before != null) { m.SendVoice(before, walkie, seq++); before = null; }
            m.SendVoice(frame, walkie, seq++);
        }

        public void Hear(int who, ushort seq, byte[] frame, bool stolen, bool radio, bool dead, Vector3 pos, bool warped = false)
        {
            if (!speakers.TryGetValue(who, out var s) || !s) speakers[who] = s = Speaker.Create(who, who == Myself); var m = Match.I; var me = m != null ? m.Me : null; Mate mate = null; m?.Mates.TryGetValue(who, out mate); if (mate != null) { mate.Seen = Time.time; mate.Walkie = radio; } bool lobby = (m == null || !m.Running || m.Over) && !Hideout.Open;
            // Turned down or muted: that goes for their borrowed voice too.
            int owner = VoiceMix.Owner(who); float level = 1; if (m != null && owner != m.MeId && m.Mates.TryGetValue(owner, out var from)) level = People.Level(from.Name);
            if (!dead && level > 0) Mix.Heard(radio ? Cue.Radio : Cue.Voice, 1); var pcm = VoiceCodec.Decode(frame); if (warped) { VoiceWarp.Apply(pcm); Warped++; } s.Push(seq, pcm, pos + (stolen ? Vector3.zero : Vector3.up * 1.6f), stolen, radio && !lobby && !dead, dead || lobby, level);
        }
        /// <summary>New crew, clean lines: nothing from the last job may play again.</summary>
        public void Forget() { foreach (var s in speakers.Values) if (s) s.Forget(); }
        public bool Talking(int who) => speakers.TryGetValue(who, out var s) && s && s.Active;
        /// <summary>How that person's voice sounds on this console right now, for their mouth. Borrowed voices have ids of their own.</summary>
        public void Heard(int who, out float loud, out float bright) { if (speakers.TryGetValue(who, out var s) && s) s.Heard(out loud, out bright); else loud = bright = 0; }
    }

    /// <summary>Plays one person's voice, both in the room and over the walkie.</summary>
    public class Speaker : MonoBehaviour
    {
        readonly JitterBuffer near = new JitterBuffer(), far = new JitterBuffer(); float[] thin = new float[VoiceCodec.Frame];
        AudioSource room, radio; VoiceFeed feed; VoiceReverb echo; int beat; float beatAt = -9; AudioLowPassFilter wall; float last, lp, hp, wallT; System.Random rng = new System.Random(); public bool Active => Time.time - last < .3f;
        public static void Rebuild() { if (ones) Destroy(ones); ones = null; }
        public static Speaker Create(int id, bool mirror = false)
        {
            var g = new GameObject("voice " + id); var s = g.AddComponent<Speaker>(); var a = new GameObject("room"); a.transform.SetParent(g.transform, false); s.room = Src(a, s.near, 1); s.room.rolloffMode = AudioRolloffMode.Linear; s.room.minDistance = 1; s.room.maxDistance = 15; s.feed = a.GetComponent<VoiceFeed>(); s.wall = a.AddComponent<AudioLowPassFilter>(); s.echo = new VoiceReverb(AudioSettings.outputSampleRate); s.feed.Echo = s.echo; var b = new GameObject("walkie"); b.transform.SetParent(g.transform, false); s.radio = Src(b, s.far, 0); s.radio.volume = .75f; s.room.ignoreListenerPause = mirror; return s;   // the mic test plays while a solo game is paused
        }
        // A streamed clip makes Unity read half a second ahead. Instead each source loops a clip of ones, and VoiceFeed
        // multiplies the voice in at the last moment: the engine still does distance and direction, delay stays short.
        static AudioClip ones;
        static AudioSource Src(GameObject g, JitterBuffer p, float blend)
        {
            int rate = AudioSettings.outputSampleRate; if (!ones) { ones = AudioClip.Create("voice carrier", rate, 1, rate, false); var d = new float[rate]; for (int i = 0; i < d.Length; i++) d[i] = 1; ones.SetData(d, 0); }
            var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.clip = ones; a.loop = true; a.spatialBlend = blend; a.dopplerLevel = 0; a.priority = 0; a.bypassReverbZones = true;   // a voice gets its echo from VoiceReverb
            g.AddComponent<VoiceFeed>().Set(p, rate); a.Play(); return a;          // the filter must be on before anything sounds, and before the wall's low-pass
        }
        public void Forget() { near.Reset(); far.Reset(); last = -9; }
        /// <summary>Nothing if you've turned them off, or the sound card has stopped asking for this voice.</summary>
        public void Heard(out float loud, out float bright)
        {
            loud = bright = 0; var tap = feed ? feed.Tap : null; if (tap == null) return;
            if (tap.Beats != beat) { beat = tap.Beats; beatAt = Time.unscaledTime; }
            if (Time.unscaledTime - beatAt > .15f || room.volume <= 0) return; loud = tap.Loudness; bright = tap.Brightness;
        }
        public void Push(ushort seq, float[] pcm, Vector3 pos, bool stolen, bool walkie, bool everywhere, float level = 1)
        {
            last = Time.time; transform.position = pos; room.spatialBlend = everywhere ? 0 : 1; room.pitch = 1; near.Push(seq, pcm); room.volume = Prefs.S.Voices * level; if (!walkie) return; radio.volume = .75f * Prefs.S.Voices * level * (Player.I ? Mathf.Clamp01((Vector3.Distance(Player.I.Head, pos) - 3) / 6) : 1);
            // The walkie: thin, crunchy, and worse the closer either end is to the ghost.
            float mess = .02f; var m = Match.I; if (m != null && m.Ghost && Player.I) { float d = Mathf.Min(Vector3.Distance(m.Ghost.transform.position, pos), Vector3.Distance(m.Ghost.transform.position, Player.I.transform.position)); mess += Mathf.Clamp01(1 - d / 8) * (m.Hunting ? 1 : .35f); } bool cut = rng.NextDouble() < mess * .55f;
            if (thin.Length != pcm.Length) thin = new float[pcm.Length]; for (int i = 0; i < pcm.Length; i++) { float v = pcm[i]; lp += (v - lp) * .62f; hp += (lp - hp) * .16f; float x = (lp - hp) * 3.2f; x = Mathf.Round(Mathf.Clamp(x, -1, 1) * 24) / 24 * (cut ? .1f : 1); thin[i] = Mathf.Clamp(x + ((float)rng.NextDouble() - .5f) * (mess * .8f + .015f), -1, 1) * .8f; } far.Push(seq, thin);
        }
        void Update()
        {
            if ((wallT -= Time.deltaTime) > 0) return; wallT = .12f; bool near = room.spatialBlend >= .5f;
            wall.cutoffFrequency = Mathf.Lerp(wall.cutoffFrequency, near ? Art.Muffle(transform.position, 12, true) : 22000, .6f);
            // The echo is of the room they are standing in. Nobody echoes from beyond the grave or on the walkie.
            if (!near) { echo.Set(0, .5f); return; }
            var tone = Soundscape.ToneAt(transform.position); echo.Set(tone.Wet * (Camera.main && Soundscape.Together(Camera.main.transform.position, transform.position) ? 1 : .7f), tone.Decay);
        }
    }

    /// <summary>Audio-thread end of a Speaker.</summary>
    public class VoiceFeed : MonoBehaviour
    {
        VoiceTap tap; int rate; public VoiceTap Tap => tap; /// <summary>The room round the voice, if it is heard in one.</summary>
        public VoiceReverb Echo;
        public void Set(JitterBuffer from, int outRate) { rate = outRate; tap = new VoiceTap(from); }
        void OnAudioFilterRead(float[] data, int channels) { if (tap != null) tap.Apply(data, channels, rate); else Array.Clear(data, 0, data.Length); Echo?.Process(data, channels); }
    }
}
