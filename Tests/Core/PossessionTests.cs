using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;

/// <summary>A ghost wearing one of the living: rare, late, always escapable.</summary>
static class PossessionTests
{
    const float Step = .1f;
    static Senses Crew(params P[] at)
    {
        var s = new Senses();
        for (int i = 0; i < at.Length; i++) s.Souls.Add(new Soul { Id = i, At = at[i], Inside = true, Sanity = 30 });
        return s;
    }
    static readonly HashSet<int> None = new HashSet<int>();
    static ICollection<int> Fit(Senses s) => s.Souls.Where(q => q.Alive).Select(q => q.Id).ToList();
    static void Run_(Possession p, Senses s, ref float now, float time, P ghost, bool calm = true, ICollection<int> cross = null)
    {
        for (float t = 0; t < time; t += Step) { now += Step; p.Tick(Step, now, 75, s, ghost, calm, Fit(s), cross ?? None); }
    }
    static Possession Held(Senses s, int id, ref float now) { var p = new Possession(1, 1) { Possible = true }; p.Take(id, Fit(s)); p.Events.Clear(); return p; }

    public static void Run(Action<bool, string> ok)
    {
        var ghost = new P(1, 1);
        // rare, and never on a first night
        int regular = 0, hard = 0, first = 0; for (int i = 0; i < 2000; i++) { if (new Possession(i * 7919, 1).Possible) regular++; if (new Possession(i * 7919, 2).Possible) hard++; if (new Possession(i * 7919, 0).Possible) first++; }
        ok(first == 0 && regular > 450 && regular < 750 && hard > regular && hard < 1100, $"rare: {first} {regular} {hard} of 2000");

        // never in the first minutes
        var s = Crew(ghost, new P(8, 8)); var p = new Possession(1, 1) { Possible = true }; float now = 0;
        Run_(p, s, ref now, Possession.Earliest - 1, ghost); ok(p.Who < 0, "not in the first minutes");
        Run_(p, s, ref now, 200, ghost); ok(p.Who == 0 || p.Used, "later, near it and shaken, it happens");

        // never with nobody to get you back
        var solo = Crew(ghost); var q = new Possession(1, 1) { Possible = true }; now = 0; Run_(q, solo, ref now, 900, ghost);
        ok(q.Who < 0 && !q.Used && !q.Take(0, Fit(solo)), "never alone");
        var two = Crew(ghost, new P(8, 8)); two.Souls[1].Alive = false; Run_(q, two, ref now, 100, ghost); ok(q.Who < 0, "a dead friend can't help, so no");
        // not the brave, the hidden, the outdoors, the far away, or anyone by a raised cross
        foreach (var (what, set) in new (string, Action<Soul>)[] { ("calm", x => x.Sanity = 90), ("hidden", x => x.Hidden = true), ("outside", x => x.Inside = false), ("far", x => x.At = new P(9, 9)) })
        {
            var c = Crew(ghost, new P(20, 20)); set(c.Souls[0]); var r = new Possession(1, 1) { Possible = true }; now = 300; Run_(r, c, ref now, 200, ghost); ok(r.Who != 0, "not the " + what);
        }
        { var c = Crew(ghost, new P(1.5f, 1)); var r = new Possession(1, 1) { Possible = true }; now = 300; Run_(r, c, ref now, 200, ghost, true, new HashSet<int> { 1 }); ok(r.Who < 0, "iron keeps it off"); }
        { var c = Crew(ghost, new P(20, 20)); var r = new Possession(1, 1) { Possible = true }; now = 300; Run_(r, c, ref now, 200, ghost, false); ok(r.Who < 0, "not during a hunt"); }

        // the tells: it comes to the surface again and again, and the crew hears of it after a little
        var s2 = Crew(ghost, new P(8, 8)); now = 300; var h = Held(s2, 0, ref now);
        var seen = new List<(float, PossessAct)>(); for (float t = 0; t < 60; t += Step) { now += Step; h.Tick(Step, now, 75, s2, ghost, true, Fit(s2), None); foreach (var e in h.Events) seen.Add((t, e.Act)); h.Events.Clear(); }
        ok(seen.Count(e => e.Item2 == PossessAct.Surface) >= 4, "surfaces every few seconds");
        ok(seen.Any(e => e.Item2 == PossessAct.Shown && e.Item1 >= Possession.TellsAfter - .2f && e.Item1 < Possession.TellsAfter + 1), "the crew are told, a little after");
        ok(h.Errands.Length == Possession.Wants && h.Errands.Distinct().Count() == Possession.Wants, "three different errands");

        // pulling it out
        var s3 = Crew(ghost, new P(2, 1), new P(4.2f, 1)); now = 300; var a = Held(s3, 0, ref now);
        ok(a.Pull(1, 0, s3, now) == PullOut.Nothing, "nobody pulls before anyone knows");
        Run_(a, s3, ref now, Possession.TellsAfter + 1, ghost);
        ok(a.Pull(0, 1, s3, now) == PullOut.Nothing, "the one it wears can't pull");
        float before = s3.Souls[1].Sanity;
        ok(a.Pull(1, 2, s3, now) == PullOut.Wrong && s3.Souls[1].Sanity < before && s3.Souls[2].Sanity < 30, "the wrong one shakes both");
        ok(a.Pull(1, 0, s3, now) == PullOut.Nothing, "and you can't try again at once");
        ok(a.Pull(2, 0, s3, now) == PullOut.Nothing && a.Who == 0, "out of reach");
        ok(a.Pull(1, 0, s3, now + Possession.AgainAfter + 1) == PullOut.Freed && a.Who < 0, "the right one frees them");
        ok(!a.Take(0, Fit(s3)) || a.Used, "used");
        Run_(a, s3, ref now, 600, ghost); ok(a.Who < 0, "never twice on a job");

        // every other way out, so nobody is ever stuck
        Freed Out(Action<Senses> change, float time = 2, bool calm = true, ICollection<int> cross = null)
        {
            var c = Crew(ghost, new P(2, 1)); float n = 300; var z = Held(c, 0, ref n); change(c); var why = Freed.None;
            for (float t = 0; t < time && z.Who >= 0; t += Step) { n += Step; z.Tick(Step, n, 75, c, ghost, calm, Fit(c), cross ?? None); foreach (var e in z.Events) if (e.Act == PossessAct.Released) why = e.Why; z.Events.Clear(); }
            return why;
        }
        ok(Out(c => { }, Possession.Lasts + 1) == Freed.Faded, "it gets bored");
        ok(Out(c => c.Souls[1].Alive = false) == Freed.Alone, "the last friend dies: it lets go");
        ok(Out(c => c.Souls.RemoveAt(1)) == Freed.Alone, "the last friend leaves: it lets go");
        ok(Out(c => c.Souls[0].Alive = false) == Freed.Died, "they die");
        ok(Out(c => c.Souls.RemoveAt(0)) == Freed.Left, "they leave");
        ok(Out(c => { }, 2, false) == Freed.Hunt, "a hunt begins");
        ok(Out(c => { }, Possession.CrossHold + 1, true, new HashSet<int> { 1 }) == Freed.Cross, "a cross held close");

        // something to do: errands, and fighting it
        var s4 = Crew(new P(1, 1), new P(20, 20)); now = 300; var e4 = new Possession(1, 1); e4.Take(0, Fit(s4)); var first4 = e4.Errands[0];
        e4.Did(first4); e4.Did(first4); ok(e4.Done == 1 && e4.Events.Count(e => e.Act == PossessAct.Errand) == 1, "each errand counts once");
        ok(e4.Fight(1, s4, now) == false, "only the one it wears can fight");
        float nerve = s4.Souls[0].Sanity; ok(e4.Fight(0, s4, now) && e4.Surfacing && s4.Souls[0].Sanity < nerve, "fighting shows it");
        ok(!e4.Fight(0, s4, now + 5), "not again at once");
        bool dark = false; for (int i = 0; i < 40 && !dark; i++) { var s5 = Crew(new P(1, 1), new P(20, 20)); var d = new Possession(i, 1); d.Take(0, Fit(s5)); if (!d.Errands.Contains(Errand.Dark)) continue; float n5 = 300; Run_(d, s5, ref n5, Possession.DarkFor + 1, ghost); ok((d.Done & 1 << Array.IndexOf(d.Errands, Errand.Dark)) != 0, "alone in the dark counts"); dark = true; }
        ok(dark, "the dark errand comes up");

        // the warped voice is audibly different and never louder than the wire can carry
        var pcm = new float[640]; for (int i = 0; i < pcm.Length; i++) pcm[i] = .8f * (float)Math.Sin(i * 2 * Math.PI * 300 / 16000); var was = (float[])pcm.Clone(); VoiceWarp.Apply(pcm);
        ok(pcm.Zip(was, (x, y) => Math.Abs(x - y)).Average() > .15f && pcm.All(x => x >= -1 && x <= 1 && !float.IsNaN(x)), "warped, and in range");
    }
}
