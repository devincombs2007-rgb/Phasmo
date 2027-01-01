using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
namespace Phasmo.Core
{
    // New meanings go on the end so saved numbers keep their sense.
    public enum Intent { None, Hello, AreYouHere, WhereAreYou, HowOld, HowDied, HowLongDead, WhoAreYou, WhatDoYouWant, GiveSign, Knock, Lights, Door, Write, ShowYourself, Leave, Taunt, Kind, Scared, Name, ThisYourHouse, AreYouDead, HurtUs, Alone, Play }
    public struct Heard { public Intent Intent; public float Anger; public bool Named; /* knocks asked for, 0 if no number was said */ public int Count; }

    /// <summary>
    /// Turns what you say into what the ghost understands. The phrase list also feeds the speech recognizer,
    /// which only hears phrases on the list, so it is long. The rules behind it catch other wordings.
    /// </summary>
    public static class Speech
    {
        // ask: how the phrase may be dressed up. 0 as written, 1 a question, 2 a request.
        static readonly (Intent i, float anger, int ask, string says)[] Table = {
            (Intent.HowLongDead, 1, 1, "how long have you been dead|how long ago did you die|when did you die|how long have you been here|how long have you been in this house|what year did you die|when did you pass away|how long have you been gone|how many years have you been dead|have you been here long"),
            (Intent.HowDied, 3, 1, "how did you die|what happened to you|what killed you|who killed you|did someone kill you|were you murdered|how did you pass away|what happened here|did you die here|how were you killed|why did you die|who did this to you|did somebody hurt you|was it an accident|tell me how you died|what was your death"),
            (Intent.HowOld, 0, 1, "how old are you|what is your age|are you a child|are you old|are you young|are you a kid|are you a grown up|are you an adult|are you a baby|how old were you|how old were you when you died|tell me your age|what age are you|are you a little girl|are you a little boy"),
            (Intent.WhereAreYou, 1, 1, "where are you|what room are you in|which room are you in|are you close|are you behind me|are you near me|where is the ghost|are you nearby|are you next to me|are you in this room|are you upstairs|where are you hiding|where do you stay|where is your room|show me where you are|are you close to me|are you standing by me|which way are you|are you far away|can you tell me where you are"),
            (Intent.WhoAreYou, 1, 1, "what is your name|who are you|tell me your name|are you a man|are you a woman|say your name|can you tell me your name|who is there|who is this|who am i talking to|are you male or female|are you male|are you female|are you a boy|are you a girl|what do they call you"),
            (Intent.WhatDoYouWant, 2, 1, "what do you want|why are you here|do you want us to leave|do you want to hurt me|are you angry|are you friendly|why are you still here|what do you want from us|do you want us here|are you mad|are you upset|are you mad at us|are you evil|are you good|are you sad|why are you doing this|is there something you want|what can we do for you|do you need help|do you want something|do you like us|should we leave|why are you haunting this house"),
            (Intent.HurtUs, 4, 1, "are you going to hurt us|are you going to kill us|are you going to kill me|are you going to hurt me|will you hurt us|do you want to kill us|do you want to kill me|are you dangerous|are we in danger|are you going to get us|did you kill someone|have you hurt anyone|have you killed people|are we safe|am i safe|are you going to attack us|are you coming for us"),
            (Intent.ThisYourHouse, 1, 1, "is this your house|is this your home|is this your room|do you live here|did you live here|did you used to live here|is this your farm|are these your things|do you own this house|was this your home|is this your family|where did you live"),
            (Intent.AreYouDead, 2, 1, "are you dead|are you alive|are you a ghost|are you a spirit|are you real|do you know you are dead|did you know you died|are you a demon|are you a person|were you human|are you still alive|is there a demon|who is below|what is below|are you from hell|ashmaw"),
            (Intent.Alone, 1, 1, "are you alone|how many of you are there|is there more than one of you|are there others|are there others with you|how many ghosts are here|are you by yourself|is anyone with you|is anyone else there|are you lonely"),
            (Intent.Knock, 1, 2, "knock on the wall|knock twice|knock for me|make a noise|make a sound|knock on something|knock once|knock for us|knock if you are here|bang on the wall|make some noise|tap on the wall|knock on the door|let me hear you knock|hit something|stomp your feet|knock three times"),
            (Intent.Lights, 1, 2, "turn off the light|turn on the light|turn off the lights|turn on the lights|flicker the lights|turn the lights off|turn the lights on|turn that light off|turn that light on|blink the lights|mess with the lights|switch off the lights|switch on the lights|touch the light switch|flip the switch|shut off the lights|make the lights flicker"),
            (Intent.Door, 1, 2, "open the door|close the door|open a door|shut the door|move the door|slam the door|slam a door|close a door|shut a door|touch the door|open that door|close that door|open this door|move a door|push the door"),
            (Intent.Write, 0, 2, "write in the book|write something|write for me|write your name|write in the journal|write us a message|write me a message|write something down|sign the book|sign your name|draw something|draw in the book|leave us a note|use the book|put something in the book|write it down"),
            (Intent.ShowYourself, 6, 2, "show yourself|show me your face|come out|let me see you|appear|let us see you|show yourself to us|come out where we can see you|i want to see you|materialize|show me what you look like|step into the light|come out of hiding|reveal yourself|are you too scared to show yourself|show me|stand in front of me"),
            (Intent.GiveSign, 2, 2, "give me a sign|give us a sign|do something|touch something|throw something|move something|show us a sign|let us know you are here|prove you are here|prove it|drop something|break something|touch me|touch one of us|do something for us|can you move that|interact with something|use your energy|make something happen|make your presence known|give me a signal"),
            (Intent.Leave, 7, 2, "leave this house|get out of here|go away|leave this place|get out|leave us alone|you need to leave|get out of this house|go back to where you came from|you do not belong here|be gone|you are not welcome here|cross over|go into the light|leave now"),
            (Intent.Taunt, 12, 0, "i am not scared of you|you are not real|coward|come get me|fight me|you are weak|shut up|i hate you|is that all you got|you do not scare me|i am not afraid of you|you are pathetic|you are stupid|you suck|you are nothing|do your worst|come and get me|come at me|try me|bring it on|hit me|kill me|you are fake|you are a joke|what are you waiting for|you big baby|ghost you are ugly|you can not hurt me|this is my house now|nobody likes you|we are not afraid of you"),
            (Intent.Kind, -6, 0, "i want to help you|i am sorry|rest in peace|we are friendly|i will not hurt you|it is okay|you are safe|we come in peace|we are here to help|i am your friend|we mean no harm|we will not hurt you|you can rest now|i forgive you|we forgive you|it was not your fault|we miss you|sorry for bothering you|thank you|we respect you|do not be scared|do not be afraid|you can trust us|we are not here to hurt you|god bless you"),
            (Intent.Scared, 2, 0, "i am scared|oh my god|what was that|did you hear that|run|hide|i am afraid|i am terrified|i am freaking out|this is creepy|that was scary|oh no|nope|holy crap|i do not like this|we need to go|did you see that|something touched me|i am getting out of here|it is coming|get in the closet|please do not hurt me|help me|oh lord"),
            (Intent.AreYouHere, 1, 1, "is anyone here|is anybody here|are you here|is there anybody in this room|are you with me|can you hear me|can you speak|talk to me|speak to me|is anyone there|is anybody there|is someone here|is somebody here|is there anyone here|is there a ghost here|is there a spirit here|is there a spirit with us|are you there|can you hear us|can you talk|talk to us|speak to us|say something|answer me|are you with us|are you listening|if you are here say something|is there someone with us|can you say hello|give me an answer|you there"),
            (Intent.Play, 3, 0, "do you want to play|play with me|play with us|let us play|play a game|want to play a game|hide and seek|want to play hide and seek|ready or not|can you play|do you like games|count to ten"),
            (Intent.Hello, 0, 0, "hello|hello ghost|good evening|hey ghost|hi there|hello there|hi ghost|howdy|good night|hello spirit|hey there|hello is anyone home|hi|goodbye|good bye"),
        };
        static readonly string[][] Dress = { new[] { "" }, new[] { "", "hey ", "ghost ", "spirit ", "hey ghost " }, new[] { "", "can you ", "please ", "ghost " } };

        static readonly List<string> phrases = new List<string>();
        static readonly Dictionary<string, (Intent i, float anger)> exact = new Dictionary<string, (Intent, float)>();
        static readonly Dictionary<Intent, float> angers = new Dictionary<Intent, float>();

        static Speech()
        {
            var all = new List<(string, Intent, float, int)>();
            foreach (var (i, anger, ask, says) in Table) { angers[i] = anger; foreach (var p in says.Split('|')) all.Add((p, i, anger, ask)); }
            // The recognizer hears the phrase as written; the ear looks it up in its cleaned form.
            var listed = new HashSet<string>();
            void Add(string p, Intent i, float anger) { if (listed.Add(p)) phrases.Add(p); var k = Clean(p); if (!exact.ContainsKey(k)) exact[k] = (i, anger); }
            foreach (var (p, i, anger, _) in all) Add(p, i, anger);
            foreach (var (p, i, anger, ask) in all) foreach (var pre in Dress[ask])
            {
                if (pre.Length == 0 || pre == "can you " && (p.StartsWith("can ") || p.StartsWith("you ") || p.StartsWith("are ") || p.StartsWith("i ") || p.StartsWith("let "))) continue;
                Add(pre + p, i, anger);
            }
        }

        public static IEnumerable<string> Phrases => phrases.Concat(GhostIdentity.AllFirst.Select(s => s.ToLowerInvariant()))
            .Concat(GhostIdentity.AllFirst.SelectMany(f => GhostIdentity.AllLast.Select(l => (f + " " + l).ToLowerInvariant()))).Distinct();

        public static string Clean(string s)
        {
            var b = new StringBuilder(); foreach (char c in (s ?? "").ToLowerInvariant().Replace('\u2019', '\'')) b.Append(char.IsLetter(c) || c == '\'' ? c : ' ');
            var t = " " + string.Join(" ", b.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) + " ";
            foreach (var (a, z) in new[] { (" i'm ", " i am "), (" im ", " i am "), (" what's ", " what is "), (" whats ", " what is "), (" you're ", " you are "), (" youre ", " you are "), (" it's ", " it is "), (" won't ", " will not "), (" ain't ", " am not "), (" aint ", " am not "), (" isn't ", " is not "), (" y'all ", " you "), (" yall ", " you "), (" ya ", " you "), (" who's ", " who is "), (" where's ", " where is "), (" dont ", " do not "), (" don't ", " do not "), (" can't ", " can not "), (" cant ", " can not "), (" we're ", " we are "), (" wanna ", " want to "), (" gonna ", " going to "), (" passed away ", " died "), (" pass away ", " die "), (" anyone's ", " anyone is "), (" ok ", " okay "), (" u ", " you ") }) while (t.Contains(a)) t = t.Replace(a, z);
            return t.Trim();
        }

        static readonly string[] Lead = { "hey", "yo", "okay", "um", "uh", "er", "so", "well", "ghost", "spirit", "please", "alright", "now" };
        static readonly string[] Tail = { "ghost", "spirit", "please", "bro", "dude", "man", "sir", "maam" };
        /// <summary>Drops the throat-clearing before and after what was actually asked.</summary>
        static string Bare(string s)
        {
            var w = s.Split(' ').ToList();
            while (w.Count > 1 && Lead.Contains(w[0])) w.RemoveAt(0);
            while (w.Count > 1 && Tail.Contains(w[w.Count - 1]) && !(w[w.Count - 1] == "man" && w[w.Count - 2] == "a")) w.RemoveAt(w.Count - 1);
            return string.Join(" ", w);
        }

        /// <summary>Wordings that aren't on the list. The order matters: the more exact meanings come first.</summary>
        static Intent Rule(string s)
        {
            var pad = " " + s + " "; var words = new HashSet<string>(s.Split(' '));
            bool W(string list) { foreach (var x in list.Split(' ')) if (words.Contains(x)) return true; return false; }
            bool P(string list) { foreach (var x in list.Split('|')) if (pad.Contains(" " + x + " ")) return true; return false; }
            bool you = W("you your yourself"), ask = W("what who why how where which when are is do did can will were was have would should could am");
            if (P("hide and seek|want to play|play with|let us play|lets play|play a game")) return Intent.Play;
            if (W("not never no") && W("scared afraid frightened")) return P("do not be|not be scared|not be afraid") ? Intent.Kind : Intent.Taunt;
            if (P("do not scare|can not scare|can not hurt me|not real")) return Intent.Taunt;
            if (W("not never") && W("hurt harm")) return Intent.Kind;
            if ((P("how long|what year|how many years") || W("when")) && (you && W("die died dead gone here been") || P("been dead"))) return Intent.HowLongDead;
            if (W("how why") && you && W("die died dead death killed") || W("what who") && (W("killed") || P("happened to you|happened here|done to you|did this to you"))) return Intent.HowDied;
            if (P("how old|your age|what age") || P("are you") && W("child kid old young adult grown baby teenager elderly")) return Intent.HowOld;
            if (you && W("kill hurt attack harm murder") && (P("are you|will you|you going|going to|you want to") || W("us we"))) return Intent.HurtUs;
            if (P("are we|am i") && W("safe danger")) return Intent.HurtUs;
            if (W("where") && (you || W("ghost hiding")) && !P("you from") || W("which what") && W("room") && ask || P("are you") && W("close near nearby behind next beside upstairs downstairs far")) return Intent.WhereAreYou;
            if (W("name") && (you || P("say the|tell")) || W("who") && ask && W("you there this") || P("are you") && W("man woman boy girl male female lady guy")) return Intent.WhoAreYou;
            if (W("write writing scribble draw") || W("sign") && W("book journal") || W("book journal") && W("use mark put")) return Intent.Write;
            if (W("sign signal proof prove presence")) return Intent.GiveSign;
            if (P("show yourself|show me|show us|come out|let me see|let us see|want to see you|see your face|reveal yourself|step out") || W("appear materialize manifest")) return Intent.ShowYourself;
            if (P("do something|make something happen|let us know") || W("touch throw move drop break push") && W("something anything me us one that this") && !W("door doors light lights")) return Intent.GiveSign;
            if (W("light lights lamp lamps") && W("turn switch flick flicker blink mess shut touch flip")) return Intent.Lights;
            if (W("door doors") && W("open close shut slam move touch push")) return Intent.Door;
            if (W("knock knocking bang tap thump stomp") || W("make") && W("noise sound")) return Intent.Knock;
            if (you && (P("this your|your house|your home|your room|you live|you used to live|you own"))) return Intent.ThisYourHouse;
            if (P("are you") && W("dead alive ghost spirit real demon human") || you && W("dead") && P("you are|are you")) return Intent.AreYouDead;
            if (you && (W("alone lonely") || P("how many of|more than one|by yourself")) || W("others") && ask) return Intent.Alone;
            if (W("what why") && you && W("want need here still doing haunting angry mad upset") || P("do you want|do you need|do you like") || P("are you") && W("angry mad upset friendly evil good bad sad happy nice hostile")) return Intent.WhatDoYouWant;
            if (P("go away|get out|leave us|leave this|you need to leave|leave now|go back|do not belong|not welcome|cross over|into the light")) return Intent.Leave;
            if (W("sorry forgive peace friend friends friendly pray bless trust respect") || P("help you|you are safe|it is okay|no harm|love you")) return Intent.Kind;
            if (W("fake coward weak stupid pathetic loser ugly useless idiot") || P("hate you|you suck|come get|come and get|fight me|fight us|hit me|try me|bring it|shut up|you are nothing|do your worst|all you got|kill me|come at me")) return Intent.Taunt;
            if (W("scared afraid terrified freaking creepy scary nope") || P("oh my god|what was that|did you hear|did you see|it is coming|help me|oh no|touched me")) return Intent.Scared;
            if (W("anyone anybody someone somebody") && W("here there with home listening") || P("are you here|are you there|you there|can you hear|can you talk|can you speak|talk to me|talk to us|speak to me|speak to us|say something|answer me|answer us|is there a ghost|is there a spirit|are you with|are you listening")) return Intent.AreYouHere;
            if (W("hello howdy") || P("good evening|good night")) return Intent.Hello;
            return Intent.None;
        }

        public static Heard Understand(string said, GhostIdentity who = null)
        {
            string s = Clean(said); if (s.Length == 0) return default;
            var best = default(Heard); string bare = Bare(s);
            if (exact.TryGetValue(s, out var e) || exact.TryGetValue(bare, out e)) best = new Heard { Intent = e.i, Anger = e.anger };
            else
            {
                var i = Rule(bare);
                if (i == Intent.None)
                {   // a listed phrase buried in a longer sentence; very short ones are too easy to hit by accident
                    string pad = " " + s + " "; int top = 0;
                    foreach (var kv in exact) if (kv.Key.Length > top && kv.Key.Length >= 8 && pad.Contains(" " + kv.Key + " ")) { top = kv.Key.Length; i = kv.Value.i; }
                }
                if (i != Intent.None) best = new Heard { Intent = i, Anger = angers[i] };
            }
            if (best.Intent == Intent.Knock) foreach (var w in s.Split(' ')) if (w == "once") best.Count = 1; else if (w == "twice" || w == "two") best.Count = 2; else if (w == "thrice" || w == "three") best.Count = 3;
            bool named = who != null && (" " + s + " ").Contains(" " + who.First.ToLowerInvariant() + " ");
            if (named) { if (best.Intent == Intent.None) best.Intent = Intent.Name; best.Anger += 8; best.Named = true; }
            return best;
        }

        /// <summary>The word the ghost says back over the radio. Each maps to a voice clip of the same name.</summary>
        public static string Reply(Intent i, GhostIdentity who, float distance, bool sameRoom, bool lies, Random r)
        {
            string Pick(params string[] o) => o[r.Next(o.Length)];
            // "laugh", "breath", "sob" and "growl" are noises rather than words.
            switch (i)
            {
                case Intent.WhereAreYou:
                    if (lies) return Pick("far", "close", "upstairs", "under_the_floor");
                    return distance < 1.6f ? "behind_you" : distance < 4 ? Pick("close", "close", "closer", "breath") : sameRoom ? Pick("here", "here", "inside", "find_me") : Pick("far", "far", "find_me");
                case Intent.HowOld: int a = lies ? 7 : who.Age; return a < 13 ? "child" : a < 30 ? "young" : a < 60 ? "grown" : "old";
                case Intent.HowDied: return lies ? Pick("fire", "water", "murder") : who.Death;
                case Intent.HowLongDead: return who.YearsDead < 20 ? "ten_years" : who.YearsDead < 70 ? "fifty_years" : "hundred_years";
                case Intent.WhoAreYou: return lies ? "no_one" : who.Woman ? "woman" : "man";
                case Intent.WhatDoYouWant: return Pick("you", "leave", "death", "blood", "stay", "let_me_out", "get_out", "remember_me", who.Age < 13 ? "play" : "your_turn");
                case Intent.HurtUs: return Pick("yes", "soon", "run", "blood", "not_yet", "your_turn", "counting", "laugh");
                case Intent.ThisYourHouse: return Pick("mine", "yes", "always", "get_out", "under_the_floor");
                case Intent.AreYouDead: return Pick("yes", "cold", "death", "so_cold", "it_hurts", "why", "sob");
                case Intent.Alone: return lies ? "no_one" : Pick("no", "always", "so_alone", "counting");
                case Intent.AreYouHere: return Pick("yes", "here", "always", "see_you", "inside", "breath");
                case Intent.Hello: return Pick("hello", "yes", "see_you", "shh", "breath");
                case Intent.Leave: return Pick("no", "mine", "never", "get_out", "why", "growl");
                case Intent.Taunt: return Pick("die", "run", "soon", "your_turn", "closer", "laugh", "growl");
                case Intent.Kind: return Pick("liar", "cold", "help_me", "let_me_out", "remember_me", "so_cold", "it_hurts", "sob");
                case Intent.Scared: return Pick("good", "run", "shh", "see_you", "laugh");
                case Intent.ShowYourself: return Pick("soon", "look", "dont_look", "closer", "find_me", "laugh");
                case Intent.Name: return Pick("what", "yes", "do_not", "why", "remember_me");
                case Intent.Play: return who.Age < 13 ? Pick("play", "yes", "counting", "find_me", "laugh") : Pick("no", "soon", "not_yet", "your_turn");
                default: return null;
            }
        }
    }
}
