using System.Linq;

namespace Phasmo.Core
{
    /// <summary>The voices on the spirit radio: a man, a woman, a child, an old man, an old woman, and the thing that
    /// answers when it has lost its temper. Tools/voice/script.py records the words below in each.</summary>
    public static class GhostVoices
    {
        public static readonly string[] All = { "m", "f", "c", "e", "g", "d" };

        /// <summary>Words the man and woman already had.</summary>
        public static readonly (string id, string text)[] First =
        {
            ("always", "Always."), ("behind_you", "Behind you."), ("blood", "Blood."), ("child", "Child."), ("close", "Close."), ("cold", "Cold."), ("death", "Death."), ("die", "Die."),
            ("do_not", "Do not."), ("far", "Far."), ("fifty_years", "Fifty years."), ("fire", "Fire."), ("good", "Good."), ("grown", "Grown."), ("hello", "Hello."), ("help_me", "Help me."),
            ("here", "Here."), ("hundred_years", "Hundred years."), ("hunger", "Hunger."), ("leave", "Leave."), ("liar", "Liar."), ("look", "Look."), ("man", "A man."), ("mine", "Mine."),
            ("murder", "Murder."), ("never", "Never."), ("no", "No."), ("no_one", "No one."), ("old", "Old."), ("run", "Run."), ("sickness", "Sickness."), ("soon", "Soon."),
            ("stay", "Stay."), ("ten_years", "Ten years."), ("upstairs", "Upstairs."), ("water", "Water."), ("what", "What?"), ("woman", "A woman."), ("yes", "Yes."), ("you", "You."), ("young", "Young."),
        };

        /// <summary>More it has to say, in all six voices.</summary>
        public static readonly (string id, string text)[] More =
        {
            ("find_me", "Come find me."), ("see_you", "I see you."), ("let_me_out", "Let me out."), ("get_out", "Get out."), ("so_cold", "So cold."), ("it_hurts", "It hurts."),
            ("shh", "Shush."), ("not_yet", "Not yet."), ("closer", "Come closer."), ("your_turn", "Your turn."), ("remember_me", "Remember me."), ("under_the_floor", "Under the floor."),
            ("dont_look", "Don't look."), ("so_alone", "So alone."), ("play", "Play with me."), ("counting", "I'm counting."), ("why", "Why?"), ("inside", "I'm inside."),
        };

        /// <summary>Noises that aren't words. Every voice laughs and breathes; each has one of the other two.</summary>
        public static readonly string[] Sounds = { "laugh", "breath", "sob", "growl" };
        public static bool IsSound(string word) => Sounds.Contains(word);
        static string Third(string voice) => voice == "c" || voice == "f" || voice == "g" ? "sob" : "growl";
        public static string[] SoundsOf(string voice) => new[] { "laugh", "breath", Third(voice) };
        /// <summary>The word as this voice can say it: one that growls doesn't sob, and the other way round.</summary>
        public static string Fit(string voice, string word) => IsSound(word) && !SoundsOf(voice).Contains(word) ? Third(voice) : word;
        /// <summary>The laugh heard in the room itself, without a radio in the way.</summary>
        public static string Giggle(string voice) => "ghost_" + voice + "_laugh";

        /// <summary>The voice this ghost speaks in, from who it was.</summary>
        public static string Of(GhostIdentity who) => who.Age < 13 ? "c" : who.Age >= 60 ? who.Woman ? "g" : "e" : who.Woman ? "f" : "m";

        /// <summary>A ghost that has lost its temper drops the voice it had in life.</summary>
        public const float Furious = 60;
        /// <summary>What is sent: the word, with the voice in front when it isn't the ghost's own.</summary>
        public static string Angry(string word) => "d:" + word;
        public static (string voice, string word) Read(string sent, string own)
        {
            if (sent == null) return (own, null);
            int at = sent.IndexOf(':'); return at < 0 ? (own, sent) : (sent.Substring(0, at), sent.Substring(at + 1));
        }
        public static string Clip(string voice, string word) => "say_" + voice + "_" + word;
    }
}
