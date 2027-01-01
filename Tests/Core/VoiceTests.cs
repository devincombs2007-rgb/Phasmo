using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

// The crew's conversations and briefing, and the ghost's voices: everything said has a recording, and nothing is said at the wrong time.
static class VoiceTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var audio = root + "/Assets/Resources/Audio/";
        bool Has(string clip) => File.Exists(audio + clip + ".wav");
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);

        // ---------- words and recordings ----------
        var missing = new List<string>(); var blank = new List<string>();
        for (int look = 0; look < Cast.Models.Length; look++)
        {
            foreach (var id in Chatter.Lines.Select(l => l.id).Concat(Briefing.Ids)) { if (!Has(Cast.Clip(look, id))) missing.Add(Cast.Clip(look, id)); if (string.IsNullOrWhiteSpace(Chatter.Text(look, id))) blank.Add(look + " " + id); }
        }
        foreach (var t in Banter.All) for (int i = 0; i < t.Says.Length; i++)
        {
            if (!Has(t.Clip(i))) missing.Add(t.Clip(i));
            if (Chatter.Text(t.Who[i], "t_" + t.Id + "_" + i) != t.Says[i]) blank.Add(t.Id + " turn " + i);
        }
        ok(missing.Count == 0, "every character line is recorded: " + string.Join(",", missing.Take(8)));
        ok(blank.Count == 0, "and every recording has its subtitle: " + string.Join(",", blank.Take(8)));
        ok(Banter.All.Select(t => t.Id).Distinct().Count() == Banter.All.Length && Banter.All.All(t => t.Looks.Length >= 2 && t.Who.All(w => w >= 0) && t.Says.Length >= 3), "conversations are between people");
        // every pair has something to say, calm or nervous
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
            ok(Banter.All.Count(t => t.Looks.Length == 2 && t.Looks[0] == a && t.Looks[1] == b) >= 3, $"characters {a} and {b} have talks of their own");
        ok(Chatter.Lines.Length >= 60, "plenty to say alone");
        foreach (Moment m in Enum.GetValues(typeof(Moment))) ok(Chatter.For(m).Length >= 1, "a line for " + m);

        // ---------- no quick repeats ----------
        {
            var history = new List<string>(); var said = new List<string>(); float now = 0;
            for (int job = 0; job < 4; job++) { var c = new Chatter(new Random(job), history); for (int k = 0; k < 2; k++) said.Add(c.Pick(Moment.Idle, now += 500)); }
            ok(said.Distinct().Count() == Math.Min(said.Count, Chatter.For(Moment.Idle).Length), "idle lines don't come round again until all have been heard, job after job: " + string.Join(" ", said));
        }

        // ---------- the briefing ----------
        for (int crew = 1; crew <= 4; crew++) for (int first = 0; first < crew; first++)
        {
            var c = Briefing.Casting(crew, first);
            ok(c.All(x => x.speaker >= 0 && x.speaker < crew && x.shot >= 0 && x.shot < Briefing.Shots.Length), "cast within the crew");
            ok(c.Select(x => x.shot).Distinct().Count() == Briefing.Shots.Length, "every shot has words with " + crew);
            ok(crew == 1 ? c.All(x => x.id != "br_why" && x.id != "br_what") : c.Select(x => x.speaker).Distinct().Count() == crew && c.Any(x => x.id == "br_why"), "alone, nobody asks themselves questions; together, everyone speaks");
            foreach (var need in new[] { "br_job", "br_gear", "br_journal", "br_talk", "br_hunt", "br_leave" }) ok(c.Any(x => x.id == need), "the basics are taught: " + need);
        }

        // ---------- conversations ----------
        {
            Talker T(int id, int look, float x = 0) => new Talker { Id = id, Look = look, Alive = true, At = new P(x, 0) };
            float Length(Talk t) => t.Says.Length * 2;
            List<(int talk, int cast, float at)> Listen(BanterDirector d, List<Talker> crew, float seconds, bool hunting = false, float sanity = 100)
            {
                var got = new List<(int, int, float)>();
                for (float t = 0; t < seconds; t += 1) { int pick = d.Tick(1, crew, hunting, sanity, Length, out int cast); if (pick >= 0) got.Add((pick, cast, t)); }
                return got;
            }
            var pair = new List<Talker> { T(0, 2), T(1, 0, 3) };
            var talks = Listen(new BanterDirector(1), pair, 900);
            ok(talks.Count >= 4 && talks[0].at >= BanterDirector.First - 1, "a pair talk now and then, but not straight away: " + talks.Count);
            ok(talks.All(x => { var t = Banter.All[x.talk]; return !t.Nervous && t.Looks.All(l => l == 0 || l == 2) && BanterDirector.PlayerFor(x.cast, 2) == 0 && BanterDirector.PlayerFor(x.cast, 0) == 1; }), "only their own talks, each to the right player");
            ok(talks.Zip(talks.Skip(1), (a, b) => b.at - a.at).All(g => g >= BanterDirector.MinGap), "with room between them");
            ok(talks.Take(2).Select(x => x.talk).Distinct().Count() == 2, "and not the same one twice");
            ok(Listen(new BanterDirector(1), new List<Talker> { T(0, 2) }, 900).Count == 0, "nobody talks to themselves");
            ok(Listen(new BanterDirector(1), new List<Talker> { T(0, 2), T(1, 0, 30) }, 900).Count == 0, "nor across the house");
            ok(Listen(new BanterDirector(1), new List<Talker> { T(0, 1), T(1, 1, 2) }, 900).Count == 0, "two of the same face have no script");
            ok(Listen(new BanterDirector(1), pair, 900, true).Count == 0, "never during a hunt");
            var scared = Listen(new BanterDirector(1), pair, 900, false, 40);
            ok(scared.Count > 0 && scared.All(x => Banter.All[x.talk].Nervous), "different talk once nerves are going");
            var four = Listen(new BanterDirector(3), new List<Talker> { T(0, 0), T(1, 1, 1), T(2, 2, 2), T(3, 3, 3) }, 3000);
            ok(four.Any(x => Banter.All[x.talk].Looks.Length == 4) && four.Any(x => Banter.All[x.talk].Looks.Length == 2), "a full crew get group talks and asides");

            var d2 = new BanterDirector(1); int playing = -1; for (int t = 0; t < 200 && playing < 0; t++) playing = d2.Tick(1, pair, false, 100, Length, out _);
            ok(playing >= 0 && d2.Tick(1, pair, true, 100, Length, out _) == BanterDirector.Cut && d2.Playing < 0, "a hunt cuts a talk off");
            var d3 = new BanterDirector(1); playing = -1; for (int t = 0; t < 200 && playing < 0; t++) playing = d3.Tick(1, pair, false, 100, Length, out _);
            ok(d3.Disturbed() && d3.Playing < 0 && !d3.Disturbed() && Listen(d3, pair, BanterDirector.AfterGhost - 2).Count == 0, "so does the ghost, and they stay quiet for a bit");
            var d4 = new BanterDirector(1); playing = -1; for (int t = 0; t < 200 && playing < 0; t++) playing = d4.Tick(1, pair, false, 100, Length, out _);
            var down = new List<Talker> { pair[0], new Talker { Id = 1, Look = 0, Alive = false, At = pair[1].At } };
            ok(d4.Tick(1, down, false, 100, Length, out _) == BanterDirector.Cut, "and a death");
        }

        // ---------- the ghost's voices ----------
        var lost = new List<string>();
        foreach (var v in GhostVoices.All)
        {
            foreach (var (w, _) in GhostVoices.First.Concat(GhostVoices.More)) if (!Has(GhostVoices.Clip(v, w))) lost.Add(GhostVoices.Clip(v, w));
            foreach (var s in GhostVoices.SoundsOf(v)) { if (!Has(GhostVoices.Clip(v, s))) lost.Add(GhostVoices.Clip(v, s)); if (GhostVoices.Fit(v, s) != s) lost.Add("fit " + v + s); }
            if (!Has(GhostVoices.Giggle(v))) lost.Add(GhostVoices.Giggle(v));
        }
        ok(lost.Count == 0, "every voice can say everything: " + string.Join(",", lost.Take(8)));
        var known = new HashSet<string>(GhostVoices.First.Concat(GhostVoices.More).Select(w => w.id).Concat(GhostVoices.Sounds));
        var unsaid = new HashSet<string>(); var replies = new HashSet<string>();
        foreach (Intent i in Enum.GetValues(typeof(Intent))) for (int k = 0; k < 400; k++) { var w = Speech.Reply(i, new GhostIdentity(new Random(k)), k % 7, k % 2 == 0, k % 5 == 0, new Random(k * 31)); if (w != null) { replies.Add(w); if (!known.Contains(w)) unsaid.Add(w); } }
        ok(unsaid.Count == 0, "no reply without a voice: " + string.Join(",", unsaid));
        ok(replies.Count > 55, "plenty of different answers: " + replies.Count);
        var seen = new HashSet<string>(); for (int k = 0; k < 400; k++) seen.Add(GhostVoices.Of(new GhostIdentity(new Random(k))));
        ok(seen.SetEquals(new[] { "m", "f", "c", "e", "g" }), "man, woman, child, old man and old woman all turn up: " + string.Join("", seen));
        ok(GhostVoices.Read("d:run", "c") == ("d", "run") && GhostVoices.Read("run", "c") == ("c", "run"), "the angry voice travels with the word");
        ok(Speech.Understand("do you want to play hide and seek").Intent == Intent.Play && Speech.Understand("let us play a game").Intent == Intent.Play && Speech.Understand("hide").Intent == Intent.Scared, "it can be asked to play");

        // ---------- "show yourself" ----------
        {
            const float Dt = .05f; var rules = Rules.All[1];
            GhostBrain Make(int seed) => new GhostBrain(h, nav, rules, seed, GhostBook.All.First(g => g.Name == "Haint"));
            (Senses s, Soul me) Room(GhostBrain b, float sanity) { var me = new Soul { Id = 0, At = b.Pos, Inside = true, Sanity = sanity }; var s = new Senses { Closed = d => false, Lit = r => false }; s.Souls.Add(me); return (s, me); }
            // run the ghost on to a given moment without letting it do anything that would need answering
            void Until(GhostBrain b, Senses s, float when) { while (b.Clock < when) { s.Souls[0].Sanity = 100; s.Souls[0].At = b.Pos; b.Tick(Dt, s); b.Events.Clear(); } }
            bool Laughed(GhostBrain b) => b.Events.Any(e => e.Act == Act.Giggle);
            int early = 0, calm = 0, took = 0, hunted = 0, asked = 0, soon = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var b = Make(seed); var (s, me) = Room(b, 10); me.At = b.Pos;
                b.Hear("show yourself", 0, s); if (Laughed(b)) early++;
                b = Make(seed); (s, me) = Room(b, 100); Until(b, s, rules.Grace + 60); me.At = b.Pos; if (b.Mood != Mood.Haunting) continue;
                b.Hear("show yourself", 0, s); if (Laughed(b)) calm++;
                b = Make(seed); (s, me) = Room(b, 100); Until(b, s, rules.Grace + 60); me.At = b.Pos; me.Sanity = 10; if (b.Mood != Mood.Haunting) continue;
                b.Events.Clear(); asked++; b.Hear("show yourself", 0, s); if (!Laughed(b)) continue; took++;
                var saw = new List<Happening>(); b.Events.Clear(); float warned = -1;
                for (float t = 0; t < 12; t += Dt) { me.At = b.Pos; b.Tick(Dt, s); if (warned < 0 && b.Events.Any(e => e.Act == Act.WarnHunt)) warned = t; b.Events.Clear(); }
                if (warned >= 0) hunted++; if (warned >= 0 && warned < GhostBrain.LaughLasts - .1f) soon++;
            }
            ok(early == 0, "never in the grace period");
            ok(calm == 0, "never while nerves hold");
            ok(took > asked / 5 && took < asked * 7 / 10, $"it takes the dare now and then: {took} of {asked}");
            ok(hunted >= took * 9 / 10 && soon == 0, $"it laughs first, then comes: {hunted} of {took}, {soon} too quick");
        }
        // with a radio and the voice for it, the laugh comes down the radio instead, and is evidence like any answer
        {
            const float Dt = .05f; int over = 0;
            var spirit = GhostBook.All.First(g => g.Clues.Contains(Evidence.SpiritVoice));
            for (int seed = 0; seed < 60 && over == 0; seed++)
            {
                var b = new GhostBrain(h, nav, Rules.All[1], seed, spirit); var me = new Soul { Id = 0, At = b.Pos, Inside = true, Sanity = 100, Radio = true }; var s = new Senses { Closed = d => false, Lit = r => false }; s.Souls.Add(me);
                while (b.Clock < Rules.All[1].Grace + 60) { me.Sanity = 100; me.At = b.Pos; b.Tick(Dt, s); b.Events.Clear(); }
                me.Sanity = 10; me.At = b.Pos; if (b.Mood != Mood.Haunting || b.Hear("show yourself", 0, s) != "laugh") continue;
                for (float t = 0; t < 1.5f; t += Dt) { b.Tick(Dt, s); if (b.Events.Any(e => e.Act == Act.Speak && e.Clue && GhostVoices.Read(e.Word, "m").word == "laugh")) over = 1; b.Events.Clear(); }
            }
            ok(over == 1, "it can laugh down the radio");
        }
    }
}
