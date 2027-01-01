// The voices: a new player is briefed by the crew on the way in, the crew talk to each other on every screen, and the
// ghost answers in its own voice.
using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void Note(Box b, HashSet<string> into) { Switch(b); foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>()) if (s.clip != null) into.Add(s.clip.name); }
        static int TalkOn(Box b) { Switch(b); return M.Talk; }
        static void ForceTalk() { Switch(Host); var d = Get<BanterDirector>(M, "banter"); Set(d, "next", 0f); Set(d, "ghostAt", -999f); Set(d, "voiceAt", -999f); }

        static void Voices()
        {
            MakeHost("Ana"); var ben = Join("Ben"); var ana = Host; Pick(ana, 0); Pick(ben, 2); Run(1f);
            // Ana has never done this; Ben has
            ana.Sim.Prefs["tutorial"] = 0;
            Drive(1, 7, watch: true);
            Switch(ana); var scene = Cutscene.Current as ArrivalScene; Check(scene != null && scene.Briefed, "a new player got no briefing");
            Switch(ben); var other = Cutscene.Current as ArrivalScene; Check(other != null && !other.Briefed, "an old hand was sat down for the briefing again");
            var said = new HashSet<string>(); var short_ = new HashSet<string>(); float took = 0;
            while (took < 90 && Scene(ana) != "") { Run(.2f); took += .2f; Note(ana, said); Note(ben, short_); }
            Check(Scene(ana) == "" && took > 25 && took < 80, "the briefing took " + took + "s"); OwnAgain(ana, "after the briefing"); Check(VanDrawn(ana), "no truck after the briefing");
            foreach (var (_, id, who) in Briefing.Casting(2, 0))
                Check(said.Any(c => c == "vo_" + id || c == "vo_3_" + id), "the briefing skipped " + id);
            Check(said.Any(c => c.StartsWith("vo_br_")) && said.Any(c => c.StartsWith("vo_3_br_")), "only one of them spoke: " + string.Join(" ", said.Where(c => c.StartsWith("vo_"))));
            Check(short_.Any(c => c.Contains("arrive")) && !short_.Any(c => c.Contains("br_")), "the short drive in: " + string.Join(" ", short_.Where(c => c.StartsWith("vo_"))));
            Agree("after the briefing");

            // standing together by the truck, they get talking, and both screens hear the same words
            foreach (var b in Crew) Teleport(b, World.I.VanSpot + Vector3.right * .4f * IdOf(b)); Run(.5f);
            ForceTalk(); Until(() => TalkOn(ana) >= 0, 12, "the crew to get talking", ana); int talk = TalkOn(ana); Check(TalkOn(ben) == talk, "Ben is having a different conversation");
            if (talk >= 0)
            {
                var t = Banter.All[talk]; var onAna = new HashSet<string>(); var onBen = new HashSet<string>(); float long_ = 0;
                while (long_ < 40 && TalkOn(ana) >= 0) { Run(.2f); long_ += .2f; Note(ana, onAna); Note(ben, onBen); }
                for (int i = 0; i < t.Says.Length; i++) Check(onAna.Contains(t.Clip(i)) && onBen.Contains(t.Clip(i)), $"turn {i} of {t.Id} wasn't heard by both");
            }
            // and a hunt shuts them up
            ForceTalk(); Until(() => TalkOn(ana) >= 0 && TalkOn(ben) >= 0, 12, "a second conversation", ana); Check(TalkOn(ana) != talk, "the same talk twice running");
            StartHunt(.5f); Run(.5f); Check(TalkOn(ana) < 0 && TalkOn(ben) < 0, "still chatting during a hunt"); EndHunt(); Run(1f);

            // the ghost: its own voice on the radio, another when it's furious, and a laugh in the room
            Switch(ben); var voice = GhostVoices.Of(M.Who); var at = new P(World.I.VanSpot.x, World.I.VanSpot.z);
            foreach (var (act, word, clip) in new[] { (Act.Speak, "see_you", "say_" + voice + "_see_you"), (Act.Speak, GhostVoices.Angry("die"), "say_d_die"), (Act.Speak, "laugh", "say_" + voice + "_laugh"), (Act.Giggle, (string)null, "ghost_" + voice + "_laugh") })
            {
                Switch(Host); M.Brain.Events.Add(new Happening { Act = act, At = at, Word = word, Target = -1, Voice = -1 });
                var got = new HashSet<string>(); for (int k = 0; k < 5; k++) { Run(.2f); Note(ben, got); }
                Check(got.Contains(clip), "Ben didn't hear " + clip);
            }
            Agree("after all that talk");
        }
    }
}
