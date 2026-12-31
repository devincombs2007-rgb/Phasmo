using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
namespace Phasmo.Core
{
    public enum Intent { None, Hello, AreYouHere, WhereAreYou, HowOld, HowDied, HowLongDead, WhoAreYou, WhatDoYouWant, GiveSign, Knock, Lights, Door, Write, ShowYourself, Leave, Taunt, Kind, Scared, Name }
    public struct Heard { public Intent Intent; public float Anger; public bool Named; }

    /// <summary>Turns what you say into what the ghost understands. The phrase list also feeds the speech recognizer.</summary>
    public static class Speech
    {
        // Order matters: more exact meanings first.
        static readonly (Intent i, float anger, string[] says)[] Table = {
            (Intent.HowLongDead, 1, new[] { "how long have you been dead", "how long ago did you die", "when did you die", "how long have you been here" }),
            (Intent.HowDied, 3, new[] { "how did you die", "what happened to you", "what killed you", "who killed you", "did someone kill you" }),
            (Intent.HowOld, 0, new[] { "how old are you", "what is your age", "are you a child", "are you old", "are you young" }),
            (Intent.WhereAreYou, 1, new[] { "where are you", "what room are you in", "are you close", "are you behind me", "are you near me", "where is the ghost" }),
            (Intent.WhoAreYou, 1, new[] { "what is your name", "who are you", "tell me your name", "are you a man", "are you a woman" }),
            (Intent.WhatDoYouWant, 2, new[] { "what do you want", "why are you here", "do you want us to leave", "do you want to hurt me", "are you angry", "are you friendly" }),
            (Intent.Knock, 1, new[] { "knock on the wall", "knock twice", "knock for me", "make a noise", "make a sound" }),
            (Intent.Lights, 1, new[] { "turn off the light", "turn on the light", "turn off the lights", "turn on the lights", "flicker the lights" }),
            (Intent.Door, 1, new[] { "open the door", "close the door", "open a door", "shut the door", "move the door" }),
            (Intent.Write, 0, new[] { "write in the book", "write something", "write for me", "write your name" }),
            (Intent.ShowYourself, 6, new[] { "show yourself", "show me your face", "come out", "let me see you", "appear" }),
            (Intent.GiveSign, 2, new[] { "give me a sign", "give us a sign", "do something", "touch something", "throw something", "move something" }),
            (Intent.Leave, 7, new[] { "leave this house", "get out of here", "go away", "leave this place" }),
            (Intent.Taunt, 12, new[] { "i am not scared of you", "you are not real", "coward", "come get me", "fight me", "you are weak", "shut up", "i hate you", "is that all you got" }),
            (Intent.Kind, -6, new[] { "i want to help you", "i am sorry", "rest in peace", "we are friendly", "i will not hurt you", "it is okay", "you are safe" }),
            (Intent.Scared, 2, new[] { "i am scared", "oh my god", "what was that", "did you hear that", "run", "hide" }),
            (Intent.AreYouHere, 1, new[] { "is anyone here", "is anybody here", "are you here", "is there anybody in this room", "are you with me", "can you hear me", "can you speak", "talk to me", "speak to me" }),
            (Intent.Hello, 0, new[] { "hello", "hello ghost", "good evening", "hey ghost" }) };

        public static IEnumerable<string> Phrases => Table.SelectMany(t => t.says).Concat(GhostIdentity.AllFirst.Select(s => s.ToLowerInvariant()))
            .Concat(GhostIdentity.AllFirst.SelectMany(f => GhostIdentity.AllLast.Select(l => (f + " " + l).ToLowerInvariant()))).Distinct();

        public static string Clean(string s)
        {
            var b = new StringBuilder(); foreach (char c in (s ?? "").ToLowerInvariant().Replace('\u2019', '\'')) b.Append(char.IsLetter(c) || c == '\'' ? c : ' ');
            var t = " " + string.Join(" ", b.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) + " ";
            foreach (var (a, z) in new[] { (" i'm ", " i am "), (" im ", " i am "), (" what's ", " what is "), (" whats ", " what is "), (" you're ", " you are "), (" youre ", " you are "), (" it's ", " it is "), (" won't ", " will not "), (" ain't ", " am not "), (" isn't ", " is not "), (" y'all ", " you "), (" ya ", " you "), (" who's ", " who is "), (" where's ", " where is "), (" dont ", " do not "), (" don't ", " do not ") }) t = t.Replace(a, z);
            return t.Trim();
        }

        public static Heard Understand(string said, GhostIdentity who = null)
        {
            string s = Clean(said); if (s.Length == 0) return default; string pad = " " + s + " ";
            var best = default(Heard); float top = 0;
            foreach (var (i, anger, says) in Table) foreach (var p in says)
            {
                float score;
                if (pad.Contains(" " + p + " ")) score = 10 + p.Length;
                else
                {
                    var want = p.Split(' '); if (want.Length < 3) continue; var have = s.Split(' ');
                    float hit = want.Where(w => have.Contains(w)).Sum(w => w.Length), all = want.Sum(w => w.Length); score = hit / all >= .8f ? hit / all * 5 : 0;
                }
                if (score > top) { top = score; best = new Heard { Intent = i, Anger = anger }; }
            }
            bool named = who != null && pad.Contains(" " + who.First.ToLowerInvariant() + " ");
            if (named) { if (best.Intent == Intent.None) best.Intent = Intent.Name; best.Anger += 8; best.Named = true; }
            return best;
        }

        /// <summary>The word the ghost says back over the radio. Each maps to a voice clip of the same name.</summary>
        public static string Reply(Intent i, GhostIdentity who, float distance, bool sameRoom, bool lies, Random r)
        {
            string Pick(params string[] o) => o[r.Next(o.Length)];
            switch (i)
            {
                case Intent.WhereAreYou: if (lies) return Pick("far", "close", "upstairs"); return distance < 1.6f ? "behind_you" : distance < 4 ? "close" : sameRoom ? "here" : "far";
                case Intent.HowOld: int a = lies ? 7 : who.Age; return a < 13 ? "child" : a < 30 ? "young" : a < 60 ? "grown" : "old";
                case Intent.HowDied: return lies ? Pick("fire", "water", "murder") : who.Death;
                case Intent.HowLongDead: return who.YearsDead < 20 ? "ten_years" : who.YearsDead < 70 ? "fifty_years" : "hundred_years";
                case Intent.WhoAreYou: return lies ? "no_one" : who.Woman ? "woman" : "man";
                case Intent.WhatDoYouWant: return Pick("you", "leave", "death", "blood", "stay");
                case Intent.AreYouHere: return Pick("yes", "here", "always");
                case Intent.Hello: return Pick("hello", "yes");
                case Intent.Leave: return Pick("no", "mine", "never");
                case Intent.Taunt: return Pick("die", "run", "soon");
                case Intent.Kind: return Pick("liar", "cold", "help_me");
                case Intent.Scared: return Pick("good", "run");
                case Intent.ShowYourself: return Pick("soon", "look");
                case Intent.Name: return Pick("what", "yes", "do_not");
                default: return null;
            }
        }
    }
}
