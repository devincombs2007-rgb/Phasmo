// Whose mouth moves: everyone who can be heard, on everyone else's screen, and nobody else.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static Mouth MouthOf(Box on, int who) { Switch(on); return UnityEngine.Object.FindObjectsByType<Mouth>().FirstOrDefault(m => m.Who == who); }
        static Transform JawOf(Mouth m) { Transform Find(Transform t) { if (t.name == "jaw") return t; for (int i = 0; i < t.childCount; i++) { var f = Find(t.GetChild(i)); if (f != null) return f; } return null; } return Find(m.transform); }
        static float Apart(Quaternion a, Quaternion b) => (float)(2 * Math.Acos(Math.Min(1, Math.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * 180 / Math.PI);

        /// <summary>Four seconds, long enough for a burst of talk and a silence: how wide and how shut each console saw that mouth, and how far its jaw really swung.</summary>
        static Dictionary<Box, (float most, float least, float swing)> Watch(int who, IEnumerable<Box> on, Action each = null)
        {
            var seen = on.ToDictionary(b => b, b => (most: 0f, least: 1f, swing: 0f)); var shut = new Dictionary<Box, Quaternion>();
            for (int i = 0; i < 80; i++)
            {
                each?.Invoke(); Run(Dt);
                foreach (var b in seen.Keys.ToArray())
                {
                    var m = MouthOf(b, who); if (m == null) { Fail(b.Name + " has no mouth for " + who); return seen; }
                    var jaw = JawOf(m).localRotation; if (!shut.ContainsKey(b) && m.Open == 0) shut[b] = jaw;
                    var s = seen[b]; seen[b] = (Math.Max(s.most, m.Open), Math.Min(s.least, m.Open), shut.ContainsKey(b) ? Math.Max(s.swing, Apart(jaw, shut[b])) : s.swing);
                }
            }
            return seen;
        }
        static void Talks(int who, IEnumerable<Box> on, string when)
        {
            foreach (var s in Watch(who, on)) Check(s.Value.most > .6f && s.Value.least == 0 && s.Value.swing > 6 && s.Value.swing <= Mouth.Widest + .1f, $"{when}: on {s.Key.Name} their mouth went {s.Value.least:0.00} to {s.Value.most:0.00}, jaw {s.Value.swing:0.0} degrees");
        }
        static void Still(int who, IEnumerable<Box> on, string when, Action each = null)
        {
            foreach (var s in Watch(who, on, each)) Check(s.Value.most == 0, $"{when}: on {s.Key.Name} their mouth moved to {s.Value.most:0.00}");
        }

        static void Kill(int who) { var id = who; Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Kill, Target = id, Voice = -1 }); }

        static void Mouths()
        {
            // Ben is the one with something to say. Ana hosts, so one of the consoles watching is the host's.
            MakeHost("Ana"); var ben = Join("Ben", true); var cat = Join("Cat"); var ana = Host; var others = new[] { ana, cat };
            int b = IdOf(ben), a = IdOf(ana); Run(1.5f);
            Switch(ana); Check(Hideout.Open, "no hideout to stand in");
            Talks(b, others, "in the hideout");
            Still(a, new[] { ben, cat }, "someone with no headset");
            // with a ball in his hands the basketball animation has his head, jaw and all
            Switch(ben); var free = M.Court.Ball[0]; Walk(ben, new H3(free.Pos.X, 0, free.Pos.Z)); Run(.3f); Switch(ben); M.HideoutDo(HideoutWire.Do.Pick, 0); Run(.8f);
            Check(MouthOf(ana, b).GetComponent<BallerRig>().Active, "no ball in Ben's hands on the host"); Talks(b, others, "holding a ball");

            Drive(0, 5, watch: true);
            Switch(ana); Check(Cutscene.Showing, "no drive in");
            Talks(b, others, "during the drive in");
            foreach (var box in Crew) SkipScene(box);
            Talks(b, others, "in the van");
            Teleport(ben, RoomSpot(0)); Run(.5f);
            Talks(b, others, "in the house");
            Switch(ben); ben.Sim.Pad.leftTrigger.Want = true; Talks(b, others, "on the walkie"); ben.Sim.Pad.leftTrigger.Want = false;

            // a muted mic sends nothing; someone turned down to nothing is still sent but must not mime
            Switch(ben); VoiceChat.I.MicMuted = true; Run(1f); Still(b, others, "their mic muted");
            Switch(ben); VoiceChat.I.MicMuted = false; Run(.5f);
            Switch(cat); VoiceChat.I.Turn("Ben", 1); Check(VoiceChat.I.People.Level("Ben") == 0, "couldn't mute Ben"); Run(1f);
            Still(b, new[] { cat }, "muted by the listener"); Talks(b, new[] { ana }, "muted by somebody else");
            Switch(cat); VoiceChat.I.Turn("Ben", -1); Run(1f); Talks(b, others, "unmuted");

            // the ghost borrows Ben's voice while Ben says nothing
            Switch(ben); VoiceChat.I.MicMuted = true; Run(1f);
            var pcm = Enumerable.Range(0, VoiceCodec.Frame).Select(i => .3f * (float)Math.Sin(i * .17)).ToArray(); var frame = VoiceCodec.Encode(pcm, 0, pcm.Length); ushort seq = 0; bool heard = false;
            Still(b, others, "the ghost using their voice", () => { Switch(ana); var at = new Vector3(7, 1.6f, 3); Call(M, "Voice", VoiceMix.Borrowed + b, (byte)4, seq++, at, frame); heard |= VoiceChat.I.Talking(VoiceMix.Borrowed + b); });
            Check(heard, "the borrowed voice never played");
            Switch(ben); VoiceChat.I.MicMuted = false; Run(1f);

            // the dead don't mouth along, to the living or to each other
            Kill(b); Run(1.5f); Switch(cat); Check(!M.Mates[b].Alive, "Ben didn't die");
            Still(b, others, "dead");
            var c = IdOf(cat); Kill(c); Run(1.5f);
            heard = false; Still(b, new[] { cat }, "dead, heard by the dead", () => { Switch(cat); heard |= VoiceChat.I.Talking(b); });
            Check(heard, "the dead should still hear each other");
        }
    }
}
