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
        public static VoiceChat I; public float Level { get; private set; } public bool MicOk, Listening, Sending; public string Problem = "Starting the mic...", LastHeard = ""; public float Gain = 1; AudioClip mic; int read; float[] hold = new float[VoiceCodec.Frame]; int fill; float phase, prev, hang; bool walkie; readonly Dictionary<int, Speaker> speakers = new Dictionary<int, Speaker>();
        public static void Create() => I = new GameObject("VoiceChat").AddComponent<VoiceChat>();
        IEnumerator Start()
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone); if (!Application.HasUserAuthorization(UserAuthorization.Microphone)) { Problem = "Mic access is off for this app."; yield break; }
            StartWords(); while (true) { if (!MicOk) TryMic(); yield return new WaitForSecondsRealtime(3); if (MicOk && (Microphone.devices.Length == 0 || !Microphone.IsRecording(null))) { MicOk = false; Problem = "Plug in a headset to talk to the ghost."; } }
        }
        void TryMic() { try { if (Microphone.devices.Length == 0) { Problem = "Plug in a headset to talk to the ghost."; return; } Microphone.GetDeviceCaps(null, out int lo, out int hi); int rate = hi == 0 ? 16000 : Mathf.Clamp(16000, lo, hi); mic = Microphone.Start(null, true, 1, rate); read = 0; MicOk = mic != null; Problem = MicOk ? "" : "The mic wouldn't start."; } catch (Exception e) { Problem = "Mic error: " + e.Message; } }
#if UNITY_WSA || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        KeywordRecognizer words;
        void StartWords() { try { if (!PhraseRecognitionSystem.isSupported) return; words = new KeywordRecognizer(Speech.Phrases.ToArray(), ConfidenceLevel.Low); words.OnPhraseRecognized += a => Said(a.text); words.Start(); Listening = words.IsRunning; } catch (Exception e) { Debug.LogWarning("Speech recognition is unavailable: " + e.Message); Listening = false; } }
        void OnDestroy() { if (words != null) { words.Dispose(); words = null; } }
#else
        void StartWords() { }
#endif
        /// <summary>Something was said out loud, or picked from the question list.</summary>
        public void Said(string text) { LastHeard = text; var m = Match.I; if (m == null || !m.Running || m.Me == null || !m.Me.Alive) return; m.Do(new Fx { K = Msg.Say, S = text }); }

        void Update()
        {
            bool push = Pad.Walkie && Match.I != null && Match.I.Running && !App.I.Busy; if (push != walkie) { walkie = push; if (Match.I != null && Match.I.Running) Art.Play("switch", Vector3.zero, .3f, 4, push ? 1.6f : 1.2f, true); }
            Level = Mathf.MoveTowards(Level, 0, Time.deltaTime * 1.6f); Sending = hang > 0; hang -= Time.deltaTime; if (!MicOk || mic == null) return; int at = Microphone.GetPosition(null); if (at < 0 || at == read) return; int n = (at - read + mic.samples) % mic.samples; var b = new float[n * mic.channels]; mic.GetData(b, read); read = at; float ratio = mic.frequency / (float)VoiceCodec.Rate;
            for (int i = 0; i < n; i++) { float s = Mathf.Clamp(b[i * mic.channels] * Gain, -1, 1); phase += 1; while (phase >= ratio) { phase -= ratio; hold[fill++] = Mathf.Lerp(prev, s, 1 - phase / ratio); if (fill == hold.Length) { Push(); fill = 0; } } prev = s; }
        }
        void Push() { float l = VoiceCodec.Loudness(hold, 0, hold.Length); Level = Mathf.Max(Level, Mathf.Clamp01((l - .008f) * 7)); if (l > .012f) hang = .45f; var m = Match.I; if (hang <= 0 || m == null || m.Net == null && !m.Running) return; m.SendVoice(VoiceCodec.Encode(hold, 0, hold.Length), walkie, l); }

        public void Hear(int who, byte[] frame, bool stolen, bool radio, bool dead, Vector3 pos)
        {
            if (!speakers.TryGetValue(who, out var s) || !s) speakers[who] = s = Speaker.Create(who); var m = Match.I; var me = m != null ? m.Me : null; Mate mate = null; m?.Mates.TryGetValue(who, out mate); if (mate != null) { mate.Seen = Time.time; mate.Walkie = radio; } bool lobby = m == null || !m.Running || m.Over; s.Push(VoiceCodec.Decode(frame), pos + (stolen ? Vector3.zero : Vector3.up * 1.6f), stolen, radio && !lobby, dead || lobby);
        }
        public bool Talking(int who) => speakers.TryGetValue(who, out var s) && s && s.Active;
    }

    /// <summary>Plays one person's voice, both in the room and over the walkie.</summary>
    public class Speaker : MonoBehaviour
    {
        class Pipe { public readonly float[] B = new float[16000]; public int R, W; public bool Going; public int Have => (W - R + B.Length) % B.Length; public void Put(float v) { if (Have < B.Length - 2) { B[W] = v; W = (W + 1) % B.Length; } } public void Fill(float[] o) { lock (B) { if (!Going && Have > 1900) Going = true; for (int i = 0; i < o.Length; i++) { if (Going && Have > 0) { o[i] = B[R]; R = (R + 1) % B.Length; } else { o[i] = 0; Going = false; } } } } }
        readonly Pipe near = new Pipe(), far = new Pipe(); AudioSource room, radio; AudioLowPassFilter wall; float last, lp, hp, wallT; System.Random rng = new System.Random(); public bool Active => Time.time - last < .3f;
        public static Speaker Create(int id)
        {
            var g = new GameObject("voice " + id); var s = g.AddComponent<Speaker>(); var a = new GameObject("room"); a.transform.SetParent(g.transform, false); s.room = Src(a, s.near, 1); s.room.rolloffMode = AudioRolloffMode.Linear; s.room.minDistance = 1; s.room.maxDistance = 15; s.wall = a.AddComponent<AudioLowPassFilter>(); var b = new GameObject("walkie"); b.transform.SetParent(g.transform, false); s.radio = Src(b, s.far, 0); s.radio.volume = .75f; return s;
        }
        static AudioSource Src(GameObject g, Pipe p, float blend) { var a = g.AddComponent<AudioSource>(); a.clip = AudioClip.Create("voice", VoiceCodec.Rate, 1, VoiceCodec.Rate, true, p.Fill); a.loop = true; a.spatialBlend = blend; a.dopplerLevel = 0; a.Play(); return a; }
        public void Push(float[] pcm, Vector3 pos, bool stolen, bool walkie, bool everywhere)
        {
            last = Time.time; transform.position = pos; room.spatialBlend = everywhere ? 0 : 1; room.pitch = 1; lock (near.B) foreach (var v in pcm) near.Put(v); if (!walkie) return;
            // The walkie: thin, crunchy, and worse the closer either end is to the ghost.
            float mess = .02f; var m = Match.I; if (m != null && m.Ghost && Player.I) { float d = Mathf.Min(Vector3.Distance(m.Ghost.transform.position, pos), Vector3.Distance(m.Ghost.transform.position, Player.I.transform.position)); mess += Mathf.Clamp01(1 - d / 8) * (m.Hunting ? 1 : .35f); } bool cut = rng.NextDouble() < mess * .55f;
            lock (far.B) foreach (var v in pcm) { lp += (v - lp) * .62f; hp += (lp - hp) * .16f; float x = (lp - hp) * 3.2f; x = Mathf.Round(Mathf.Clamp(x, -1, 1) * 24) / 24 * (cut ? .1f : 1); far.Put(Mathf.Clamp(x + ((float)rng.NextDouble() - .5f) * (mess * .8f + .015f), -1, 1) * .8f); }
        }
        void Update() { if ((wallT -= Time.deltaTime) > 0) return; wallT = .12f; wall.cutoffFrequency = Mathf.Lerp(wall.cutoffFrequency, room.spatialBlend < .5f ? 22000 : Art.Muffle(transform.position), .6f); }
    }
}
