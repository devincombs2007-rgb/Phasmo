using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// A teammate's mouth, moved by their voice as this console is playing it, so it keeps time with what you hear.
    /// The ghost's borrowed voices play under their own ids and never reach it; somebody you can't hear, or who is
    /// dead, keeps theirs shut. Runs after whatever else poses the head.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Mouth : MonoBehaviour
    {
        /// <summary>Degrees the jaw drops at the loudest. Ordinary talk stays well under.</summary>
        public const float Widest = 14;
        Mate m; readonly LipSync lips = new LipSync(); bool moved;
        Transform jaw, upper, upperR, upperL, cornerR, cornerL;
        Quaternion shut; Vector3 hinge, up, side, ahead, upperAt, upperRAt, upperLAt, cornerRAt, cornerLAt;

        /// <summary>A recorded line this mouth is saying.</summary>
        public void Speak(AudioSource s) => line = s;
        AudioSource line; readonly float[] wave = new float[512];
        void Listen(ref float loud, ref float bright)
        {
            if (!line || !line.isPlaying || line.clip == null) return;
            int at = Mathf.Clamp(line.timeSamples - wave.Length / 2, 0, Mathf.Max(0, line.clip.samples - wave.Length));
            if (!line.clip.GetData(wave, at)) return;
            float l = VoiceCodec.Loudness(wave, 0, wave.Length); if (l <= loud) return;
            double energy = 0, detail = 0; for (int i = 1; i < wave.Length; i++) { float d = wave[i] - wave[i - 1]; energy += wave[i] * wave[i]; detail += d * d; }
            loud = l; bright = energy > 1e-6 ? (float)(detail / energy) : 0;   // measured as VoiceTap measures a headset
        }

        public int Who => m.Id;
        public float Open => lips.Open;

        /// <summary>Call while the head is still in a clip's pose: where the face is now is taken as "shut".</summary>
        public static void Give(Puppet p, Mate m)
        {
            Transform jaw = null, upper = null, upperR = null, upperL = null, cornerR = null, cornerL = null;
            foreach (var b in p.Skin.bones)
                switch (b.name)
                {
                    case "jaw": jaw = b; break;
                    case "MUpperLip": upper = b; break;
                    case "RUpperlip": upperR = b; break;
                    case "LUpperlip": upperL = b; break;
                    case "RMouthCorner": cornerR = b; break;
                    case "LMouthCorner": cornerL = b; break;
                }
            if (jaw == null || upper == null || upperR == null || upperL == null || cornerR == null || cornerL == null) { Debug.LogError("This model has no mouth: " + p.name); return; }
            var c = p.gameObject.AddComponent<Mouth>(); c.m = m; c.jaw = jaw; c.upper = upper; c.upperR = upperR; c.upperL = upperL; c.cornerR = cornerR; c.cornerL = cornerL;
            var head = upper.parent; var body = p.transform;
            c.shut = jaw.localRotation; c.hinge = jaw.InverseTransformDirection(body.right);
            c.up = head.InverseTransformDirection(body.up); c.side = head.InverseTransformDirection(body.right); c.ahead = head.InverseTransformDirection(body.forward);
            c.upperAt = upper.localPosition; c.upperRAt = upperR.localPosition; c.upperLAt = upperL.localPosition; c.cornerRAt = cornerR.localPosition; c.cornerLAt = cornerL.localPosition;
        }

        void LateUpdate()
        {
            if (!m.Alive) lips.Shut();
            else { VoiceChat.I.Heard(m.Id, out float loud, out float bright); Listen(ref loud, ref bright); lips.Step(Mathf.Min(Time.unscaledDeltaTime, .1f), loud, bright); }
            Pose();
        }

        void Pose()
        {
            float open = lips.Open; if (open <= 0 && !moved) return; moved = open > 0;     // shut is written once more, in case nothing else poses the head
            float shape = lips.Spread * Mathf.Min(1, open * 3);
            jaw.localRotation = shut * Quaternion.AngleAxis(Widest * open, hinge);
            var lift = up * (open * .0018f + Mathf.Max(0, shape) * .001f);
            upper.localPosition = upperAt + lift; upperR.localPosition = upperRAt + lift * .7f; upperL.localPosition = upperLAt + lift * .7f;
            // The corners draw in and forward for "oo", out and back for "ee".
            var wide = side * (shape * (shape > 0 ? .0028f : .0045f)); var back = ahead * (-shape * .0012f);
            cornerR.localPosition = cornerRAt + wide + back; cornerL.localPosition = cornerLAt - wide + back;
        }
    }
}
