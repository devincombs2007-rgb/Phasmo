using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Phasmo.Core;
using When = Phasmo.Core.Script.When;

static class ScriptTests
{
    sealed class Take : Random
    {
        readonly int index;
        public Take(int index) { this.index = index; }
        public override int Next() => index;
    }

    public static void Run(Action<bool, string> ok)
    {
        var ids = new HashSet<string>(Chatter.Lines.Select(l => l.id));
        var words = new HashSet<string>(Chatter.Lines.Select(l => l.text), StringComparer.OrdinalIgnoreCase);
        foreach (var line in Script.Lines)
        {
            ok(ids.Add(line.Id) && Regex.IsMatch(line.Id, "^[a-z]+[0-9]+$"), "new recording id " + line.Id);
            ok(!string.IsNullOrWhiteSpace(line.Text) && line.Text.Length <= 60 && words.Add(line.Text)
                && Script.Text(line.Id) == line.Text, "short, distinct subtitle " + line.Id);
        }
        ok(Script.Text(null) == null && Script.Text("no-such-line") == null, "unknown subtitle stays blank");

        foreach (Evidence clue in Enum.GetValues(typeof(Evidence)))
            ok(Script.Found(clue).ToString() == clue.ToString(), "recognizes " + clue);
        foreach (CursedItem item in Enum.GetValues(typeof(CursedItem)))
            ok(Script.Touched(item).ToString() == item.ToString(), "recognizes " + item);
        ok(Script.Entered(MapBook.Farm) == When.Farm && Script.Entered(MapBook.EastWard) == When.EastWard
            && MapBook.All.All(m => Script.Entered(m.Id) != When.None), "entrances match the job board");

        var reached = new HashSet<string>();
        for (int look = 0; look < Cast.Models.Length; look++)
        {
            var lines = Script.Lines.Where(l => l.Look == look).ToArray();
            ok(lines.Length <= 25, Cast.Labels[look] + " fits in one take");
            foreach (When trigger in Enum.GetValues(typeof(When)))
            {
                if (trigger == When.None) continue;
                var options = lines.Where(l => l.Trigger == trigger).ToArray();
                ok(options.Length > 0, Cast.Labels[look] + " covers " + trigger);
                for (int i = 0; i < options.Length; i++)
                {
                    var script = new Script(new Take(i));
                    var id = script.Pick(look, trigger, 0);
                    ok(id == options[i].Id, "right voice and occasion for " + options[i].Id);
                    reached.Add(id);
                    float delay = Script.Cooldown(trigger);
                    if (float.IsInfinity(delay))
                        ok(script.Pick(look, trigger, 3600) == null, "once per job " + id);
                    else
                    {
                        ok(script.Pick(look, trigger, delay - .1f) == null, "cooldown for " + id);
                        ok(script.Pick(look, trigger, delay) == options[(i + 1) % options.Length].Id,
                            "rotates when ready " + id);
                    }
                }
            }
        }
        ok(reached.Count == Script.Lines.Length, "every recording can play");

        var crew = new Script();
        ok(crew.Pick(0, When.Farm, 0) != null && crew.Pick(1, When.Scored, Chatter.Gap - .1f) == null
            && crew.Pick(1, When.Scored, Chatter.Gap) != null, "shared gap between voices");
        ok(crew.Pick(2, When.Missed, Chatter.Gap + 15) == null, "a miss cannot bypass the basket cooldown");
        foreach (var cue in new[] { Cue.Evidence, Cue.HuntWarning, Cue.Voice, Cue.Radio, Cue.GhostSteps, Cue.GhostNear, Cue.PrivateScare })
        {
            var script = new Script();
            script.Heard(cue, 5);
            script.Heard(cue, 7);
            ok(script.Pick(0, When.SpiritVoice, 7) == null && script.Pick(1, When.TeammateDied, 9) == null
                && script.Pick(0, When.SpiritVoice, 10) != null, cue + " gets quiet before any remark");
        }

        var safe = new Script();
        safe.Heard(Cue.Evidence, float.PositiveInfinity);
        safe.Heard(Cue.Evidence, float.NaN);
        safe.Heard(Cue.Ambience, 0);
        ok(safe.Pick(-1, When.Waiting, 0) == null && safe.Pick(Cast.Models.Length, When.Waiting, 0) == null
            && safe.Pick(0, (When)(-1), 0) == null && safe.Pick(0, Script.Found((Evidence)99), 0) == null
            && safe.Pick(0, Script.Touched((CursedItem)(-1)), 0) == null && safe.Pick(0, Script.Entered(99), 0) == null
            && safe.Pick(0, When.Waiting, float.NaN) == null && safe.Pick(0, When.Waiting, float.PositiveInfinity) == null
            && safe.Pick(0, When.Waiting, 0) != null, "bad inputs and background noise leave the next take alone");
    }
}
