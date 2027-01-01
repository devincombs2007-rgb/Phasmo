// Who everyone is playing: every screen shows each friend as the person they picked, and hears their lines from them.
using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void Pick(Box b, int look) { Switch(b); Prefs.S.Character = look; Prefs.S.HisVoice = true; }
        static void Seen(Box on, int who, int look, string when)
        {
            var m = MouthOf(on, who); var view = m == null ? null : m.GetComponent<MateView>();
            Check(view != null && view.Look == look, $"{when}: on {on.Name}, player {who} should look like {Cast.Models[look]}, was {(view == null ? "nobody" : Cast.Models[view.Look])}");
        }
        static bool Hears(Box on, string clip) { Switch(on); return UnityEngine.Object.FindObjectsByType<AudioSource>().Any(s => s.clip != null && s.clip.name == clip); }

        static void Casting()
        {
            MakeHost("Ana"); var ben = Join("Ben"); var cat = Join("Cat"); var ana = Host; int a = IdOf(ana), b = IdOf(ben), c = IdOf(cat);
            Pick(ana, 1); Pick(ben, 2); Pick(cat, 0); Run(1.5f);
            Seen(ana, b, 2, "in the hideout"); Seen(cat, b, 2, "in the hideout"); Seen(ben, a, 1, "in the hideout"); Seen(cat, a, 1, "in the hideout"); Seen(ana, c, 0, "in the hideout");
            Pick(ben, 3); Run(1f); Seen(ana, b, 3, "after changing in the hideout"); Seen(cat, b, 3, "after changing in the hideout");

            Drive(0, 5); Run(1f);
            Seen(ana, b, 3, "on the job"); Seen(ben, a, 1, "on the job"); Seen(cat, b, 3, "on the job"); Seen(ben, c, 0, "on the job");

            // Cat is the older man, whose lines are recorded: the others hear him say it, and he doesn't hear himself twice
            Check(!Hears(ana, "vo_enter1"), "the line was already playing");
            Switch(cat); M.Do(new Fx { K = Msg.Bark, B = 0 }); Run(.3f);
            Check(Hears(ana, "vo_enter1"), "the host never heard Cat's line"); Check(Hears(ben, "vo_enter1"), "Ben never heard Cat's line"); Check(!Hears(cat, "vo_enter1"), "Cat heard himself come from somebody else");
            Switch(ana); M.Do(new Fx { K = Msg.Bark, B = 1 }); Run(.5f); Switch(ben); M.Do(new Fx { K = Msg.Bark, B = 9999 }); Run(.5f);
        }
    }
}
