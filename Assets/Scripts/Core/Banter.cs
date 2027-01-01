using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>One short conversation. Who says each turn is a character (a look from Cast), so it only happens when
    /// those characters are on the job and standing together.</summary>
    public sealed class Talk
    {
        public readonly string Id; public readonly bool Nervous; public readonly int[] Who; public readonly string[] Says; public readonly int[] Looks;
        internal Talk(string id, bool nervous, string[] turns)
        {
            Id = id; Nervous = nervous; Who = turns.Select(t => "HLAK".IndexOf(t[0])).ToArray(); Says = turns.Select(t => t.Substring(2)).ToArray(); Looks = Who.Distinct().OrderBy(l => l).ToArray();
        }
        /// <summary>The recording of one turn.</summary>
        public string Clip(int turn) => Cast.Clip(Who[turn], "t_" + Id + "_" + turn);
    }

    /// <summary>The crew's conversations. Tools/voice/script.py records them from this table.
    /// H older man, L woman in leather, A young man, K woman in a hoodie. Only ever add to the end: they are sent by number.</summary>
    public static class Banter
    {
        static Talk T(string id, params string[] turns) => new Talk(id, false, turns);
        /// <summary>Only once somebody's nerve is going.</summary>
        static Talk N(string id, params string[] turns) => new Talk(id, true, turns);

        public static readonly Talk[] All =
        {
            T("hl1", "L|How many of these have you done, old man?", "H|Enough to stop counting.", "L|That's not comforting.", "H|Wasn't meant to be."),
            T("hl2", "H|You're awful quiet for once.", "L|I'm listening. You should try it.", "H|Hear anything?", "L|Breathing. More than two of us."),
            N("hl3", "L|If it comes for me, you run.", "H|That's not how this works.", "L|It's how I work.", "H|Then hide faster. We both go home."),
            T("ha1", "A|So what's the plan if it shows up?", "H|Hide. Shut up. Pray.", "A|That's it? That's the whole plan?", "H|Kept me alive this long."),
            T("ha2", "H|Stay on my left, kid.", "A|Why your left?", "H|So I know when you're gone.", "A|Dude. Not cool."),
            N("ha3", "A|I think it knows I'm scared.", "H|Course it does. So am I.", "A|You don't look it.", "H|Practice."),
            T("hk1", "K|The family that lived here. What happened?", "H|Left in the night. Didn't take their shoes.", "K|Who leaves without shoes?", "H|People who couldn't wait."),
            T("hk2", "H|You write everything down, don't you?", "K|Somebody should.", "H|Write that I said be careful.", "K|You never say anything else."),
            N("hk3", "K|Do you think they can hear us?", "H|I think that's all they do.", "K|Then why are we talking?", "H|Because quiet's worse."),
            T("la1", "L|You're shaking.", "A|It's cold.", "L|It's not that cold.", "A|Okay, I'm shaking."),
            T("la2", "A|If I scream, you didn't hear it.", "L|I'm recording it.", "A|You're evil.", "L|Somebody here has to be."),
            N("la3", "A|Is there room for two in that closet?", "L|Get your own closet.", "A|What if mine's taken?", "L|Then ask it nicely to move."),
            T("lk1", "L|You don't believe in this stuff, do you?", "K|I didn't.", "L|And now?", "K|Now I'd like to go home."),
            T("lk2", "K|Your radio's been on this whole time.", "L|Yeah. And?", "K|Somebody keeps breathing into it.", "L|That's not me."),
            N("lk3", "L|Give me something smart to say.", "K|Don't go anywhere alone.", "L|That's not smart. That's obvious.", "K|Then do it."),
            T("ak1", "A|Tell me something normal. Anything.", "K|I had cereal for dinner.", "A|Thank you. That helps.", "K|The milk was bad."),
            N("ak2", "K|Did you just touch my shoulder?", "A|No. I'm over here.", "K|I know where you are.", "A|Oh. Oh, no."),
            T("ak3", "A|Why'd you even take this job?", "K|I heard a voice once. In my house.", "A|And?", "K|I want to know if they're all like that."),
            T("hla1", "A|Okay, vote. Who thinks we leave?", "L|Who thinks you're a baby?", "H|Nobody leaves till we know what it is.", "A|What if it doesn't want us to know?", "H|Then we ask nicer."),
            T("hlk1", "L|Somebody say something that isn't creepy.", "H|Truck's paid off.", "K|There's a kid's drawing on that wall. Of three people.", "L|That was the opposite."),
            N("hak1", "H|Listen close. If I say run, you run.", "A|Which way?", "H|Away from it.", "K|What if it's between us and the door?", "H|Then you hide, and you pray."),
            N("lak1", "A|Group hug. Nobody's allowed to say no.", "L|No.", "K|No.", "A|Wow. When I die, that's on you."),
            T("hlak1", "H|Everybody still got their gear?", "L|Got mine.", "K|Got mine.", "A|I dropped mine. By the thing that moved.", "L|You're going back for it.", "A|I'm really not."),
        };

        static readonly Dictionary<string, string> turns = All.SelectMany(t => t.Says.Select((s, i) => (id: "t_" + t.Id + "_" + i, s))).ToDictionary(x => x.id, x => x.s);
        /// <summary>The words of the recording "t_(talk)_(turn)".</summary>
        public static string Text(string id) => id != null && turns.TryGetValue(id, out var s) ? s : null;
    }

    /// <summary>One crew member as the talk director sees them.</summary>
    public struct Talker { public int Id, Look; public bool Alive; public P At; public int Floor; }

    /// <summary>Host: decides when the crew has a word with each other. It waits for a quiet stretch, picks a talk whose
    /// characters are standing together, and calls it off the moment anything happens.</summary>
    public sealed class BanterDirector
    {
        /// <summary>Nothing before this much of the job has gone by, so the drive in and the first orders are out of the way.</summary>
        public const float First = 70;
        /// <summary>How close the people in a talk have to stand.</summary>
        public const float Near = 7;
        /// <summary>Quiet needed after anything the ghost did, and between two talks.</summary>
        public const float AfterGhost = 14, MinGap = 75, MaxGap = 140;

        readonly Random rng; readonly List<string> heard; float clock, next, ghostAt = -999, voiceAt = -999, until = -1; int playingCast;
        public int Playing { get; private set; } = -1;

        public BanterDirector(int seed, List<string> history = null) { rng = new Random(seed); heard = history ?? new List<string>(); next = First + rng.Next(30); }

        /// <summary>The ghost was heard or seen, or somebody died. Returns true if a talk must be cut off.</summary>
        public bool Disturbed() { ghostAt = clock; if (Playing < 0) return false; Playing = -1; return true; }
        /// <summary>A player is talking on the mic: don't start over them.</summary>
        public void Voices() => voiceAt = clock;

        /// <summary>What Tick returns when the talk under way has to stop.</summary>
        public const int Cut = -2;
        /// <summary>Returns the talk to start now and who plays each character, Cut, or -1 for nothing.</summary>
        public int Tick(float dt, IReadOnlyList<Talker> crew, bool hunting, float lowestSanity, Func<Talk, float> length, out int cast)
        {
            cast = 0; clock += dt;
            if (hunting) ghostAt = clock;
            if (Playing >= 0)
            {
                if (clock >= until) { Playing = -1; return -1; }
                // A hunt, or one of the people in it dying or leaving, ends it there.
                bool all = !hunting; foreach (var look in Banter.All[Playing].Looks) { int id = PlayerFor(playingCast, look); all &= crew.Any(c => c.Id == id && c.Alive); }
                if (all) return -1;
                Playing = -1; return Cut;
            }
            if (clock < next || clock - ghostAt < AfterGhost || clock - voiceAt < 4) return -1;
            var can = new List<(int talk, int cast)>();
            for (int i = 0; i < Banter.All.Length; i++)
            {
                var t = Banter.All[i]; if (t.Nervous != lowestSanity < 65) continue;
                if (Cast_(t, crew, out int who)) can.Add((i, who));
            }
            if (can.Count == 0) { next = clock + 5; return -1; }
            var fresh = can.Where(c => !heard.Contains(Banter.All[c.talk].Id)).ToList();
            if (fresh.Count == 0) fresh = can.OrderBy(c => heard.IndexOf(Banter.All[c.talk].Id)).Take(Math.Max(1, can.Count / 3)).ToList();
            // With three or four together, lean towards the talks that use them all.
            int most = fresh.Max(c => Banter.All[c.talk].Looks.Length); if (most > 2 && rng.Next(2) == 0) fresh = fresh.Where(c => Banter.All[c.talk].Looks.Length == most).ToList();
            var pick = fresh[rng.Next(fresh.Count)]; var talk = Banter.All[pick.talk];
            heard.Remove(talk.Id); heard.Add(talk.Id); Playing = pick.talk; cast = playingCast = pick.cast; float long_ = length(talk); until = clock + long_; next = until + MinGap + (float)rng.NextDouble() * (MaxGap - MinGap);
            return pick.talk;
        }

        /// <summary>Finds a living, nearby player for every character in the talk.</summary>
        public static bool Cast_(Talk t, IReadOnlyList<Talker> crew, out int cast)
        {
            cast = 0;
            // Try each player who could take the first part, and gather the rest around them.
            foreach (var lead in crew)
            {
                if (!lead.Alive || lead.Look != t.Looks[0]) continue;
                int packed = Pack(0, lead.Look, lead.Id); var chosen = new List<Talker> { lead };
                foreach (var look in t.Looks.Skip(1))
                {
                    var found = crew.Where(c => c.Alive && c.Look == look && c.Floor == lead.Floor && chosen.All(o => P.Dist(o.At, c.At) <= Near)).Take(1).ToList();
                    if (found.Count == 0) break; chosen.Add(found[0]); packed = Pack(packed, look, found[0].Id);
                }
                if (chosen.Count == t.Looks.Length) { cast = packed; return true; }
            }
            return false;
        }
        static int Pack(int cast, int look, int id) => cast | (id + 1) << (look * 4);
        /// <summary>The player taking this character's part, or -1.</summary>
        public static int PlayerFor(int cast, int look) => ((cast >> (look * 4)) & 15) - 1;
    }
}
