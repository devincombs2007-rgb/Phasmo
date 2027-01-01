using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    // Only ever add to the end.
    public enum Moment { Enter, EnterWard, Cellar, Power, Seen, Hunt, After, Uneasy, Breaking, Lost, Idle, PowerBack, Door, Noise, Light, Cold, Emf, Answer, Writing, Print, Alone }

    /// <summary>What the investigators say out loud, and when.
    /// Tools/voice/script.py reads the tables below and records every line, so the words live in one place.</summary>
    public sealed class Chatter
    {
        /// <summary>Lines all four say in the same words.</summary>
        static readonly (string id, string text)[] Shared =
        {
            // in play
            ("enter1", "Okay. I'm in."), ("enter2", "Alright. Let's find it."),
            ("ward1", "This place smells wrong."), ("ward2", "Why'd it have to be a hospital?"),
            ("cellar1", "What the hell were they doing down here?"),
            ("power1", "There goes the power."), ("power2", "Breaker's out."),
            ("seen1", "What the hell was that?"), ("seen2", "I saw it. I saw it."),
            ("hunt1", "It's coming. Hide."), ("hunt2", "Oh no. Hide, now."),
            ("after1", "Is it gone?"), ("after2", "Okay. Okay. Keep moving."),
            ("uneasy1", "I don't like this."),
            ("breaking1", "I can't stay in here much longer."),
            ("lost1", "No. We lost somebody."),
            ("idle1", "Keep it together."), ("idle2", "Too quiet in here."), ("idle3", "Just a house. Just a house."),
            // cutscenes
            ("arrive1", "Okay. We're here."), ("arrive2", "Let's get this over with."),
            ("death", "No! Get off me!"),
            ("leave", "Don't look back."),
            ("left", "Wait! Don't leave me here!"),
            ("radio", "Hey. Are you there? Pick up."),
        };

        /// <summary>The same moment in each person's own words: older man, woman in leather, young man, woman in a hoodie.</summary>
        static readonly (string id, string older, string leather, string young, string hoodie)[] Own =
        {
            ("enter3", "All right. Eyes open.", "Okay, creep show. Show me what you've got.", "Nope. Okay. I'm doing it.", "It's colder in here than outside."),
            ("enter4", "Somebody still lives here. Sort of.", "Nice place. If you're dead.", "Hello? Kidding. Don't answer.", "Smells like it's been shut up for years."),
            ("cellar2", "Cellar. Watch the stairs.", "Of course there's a basement.", "I hate this. I hate basements.", "Somebody drew on this floor."),
            ("power3", "Lights are gone. Find the box.", "Great. Who touched the lights?", "Dude. Dude, the lights.", "That wasn't a blown fuse."),
            ("powerback1", "There we go. Better.", "And there was light.", "Oh, thank God.", "Okay. Power's back."),
            ("seen3", "There's somebody standing there.", "Somebody's in here with us.", "Tell me you saw that.", "It was looking right at me."),
            ("seen4", "Don't stare at it. Move.", "Oh, you ugly thing.", "No. No, no, no.", "It didn't walk. It was just closer."),
            ("hunt3", "Get down. Now.", "Closet. Go. Go!", "Run, run, run!", "Lights off. Don't breathe."),
            ("after3", "Count heads. Who's left?", "I'm fine. I'm totally fine.", "I thought that was it.", "My hands won't stop."),
            ("after4", "It'll be back. Work fast.", "Next time, I bite back.", "Can we leave? We should leave.", "It stopped right outside. Why?"),
            ("uneasy2", "Something's off. Stay sharp.", "This house is starting to bug me.", "I keep hearing my name.", "I feel like I'm being counted."),
            ("breaking2", "I need a minute. Just a minute.", "It's in my head. I swear.", "I can't. I can't do this.", "Don't let me go off by myself."),
            ("lost2", "Damn it. They were right here.", "No. Get up. Get up.", "Oh God. Oh God, no.", "We have to remember where."),
            ("idle4", "Houses talk. Mostly it's nothing.", "If a mirror moves, I'm out.", "You ever get that itch on your neck?", "The clock in here's wrong."),
            ("idle5", "Stay close. Stay boring.", "Say something. Anybody.", "I should've took the delivery job.", "There's no dust on that chair."),
            ("idle6", "I've been in worse. Not many.", "Twenty bucks says it's the kid.", "Okay, that picture is watching me.", "Somebody set the table. For five."),
            ("idle7", "Write down what you see.", "Dead people have terrible taste.", "Do ghosts get bored? I'd get bored.", "Listen. No crickets."),
            ("idle8", "Don't touch what you don't need.", "My grandma would hate this place.", "Please be a raccoon.", "I can hear the pipes. There's no water."),
            ("idle9", "Easy does it.", "Come on. Do something already.", "I'm humming. Why am I humming?", "Every door's open a crack."),
            ("door1", "That door moved.", "Excuse me. Rude.", "Did the door just do that?", "I closed that. I know I did."),
            ("door2", "That wasn't the wind.", "Okay, who slammed that?", "Yo! The door!", "It wants us to hear it."),
            ("door3", "Somebody's working the doors.", "A door, by itself. Cool.", "Nope. Not going through that.", "It went that way."),
            ("noise1", "Hold still. Hear that?", "That's knocking.", "What was that? What was that?", "Footsteps. Not ours."),
            ("noise2", "Something's walking.", "If that's you, knock it off.", "Tell me that was one of you.", "Listen. It's inside the wall."),
            ("noise3", "That came from in here.", "Right behind me. Great.", "I heard whispering. Did you?", "It said something. I think."),
            ("light1", "That bulb didn't burn out.", "Oh, you want it dark?", "The light. It just went off.", "The switch moved. I watched it."),
            ("light2", "It likes the dark. Don't give it that.", "Turn that back on.", "Why is it always the lights?", "It's taking them one by one."),
            ("cold1", "I can see my breath.", "It's freezing in here.", "Why's it so cold? It's so cold.", "Temperature's dropping. Right here."),
            ("cold2", "Cold spot. Mark it.", "Okay, that is not a draft.", "I can't feel my fingers.", "This is its room."),
            ("emf1", "Meter's jumping.", "This thing's going nuts.", "It's at five! It's at five!", "Five. That goes in the journal."),
            ("emf2", "Something just touched this spot.", "Somebody was just here.", "This thing is screaming at me.", "Strongest right by my hand."),
            ("answer1", "It answered. You heard that.", "Did the radio just talk back?", "Turn it off. Turn it off.", "That was a voice. Not static."),
            ("answer2", "That's no broadcast.", "Chatty, aren't we?", "It knows we're asking.", "Write it down. It talks."),
            ("write1", "It's writing in the book.", "It wrote something. Oh, gross.", "Dude, the pencil moved.", "The book. Look at the book."),
            ("write2", "That's not our handwriting.", "Penmanship's awful.", "I am not reading that.", "It pressed so hard it tore."),
            ("print1", "Handprint. Fresh one.", "Somebody's been pawing the door.", "That hand is way too big.", "Prints. Too many fingers."),
            ("alone1", "Where'd you all get to?", "Hello? Not funny, you guys.", "Guys? Guys?", "I'm by myself. I don't like that."),
            ("alone2", "I don't like being split up.", "Okay. Just me. Fine.", "Please answer me. Anybody.", "Find the others. Now."),
            // cutscenes
            ("death2", "Let go! Let go of me!", "Get it off! Get it off!", "Help! Somebody help!", "No, no, please!"),
            ("left2", "Hey! Hey, wait!", "You better not leave me!", "Don't go! Please don't go!", "Come back. Come back for me."),
            ("home1", "Everybody in. Good work.", "All in one piece. Somehow.", "We made it. We actually made it.", "That's all of us. Count again."),
            ("home2", "Drive. Don't stop for anything.", "I need a drink and a lock.", "I'm never doing that again.", "It was watching us leave."),
            ("mourn1", "We'll have to tell their people.", "We don't talk about it. Not yet.", "We left them. We just left them.", "I keep looking at the empty seat."),
            ("radio2", "Talk to me. Somebody talk to me.", "Guys, come on. Answer.", "Hello? It's me. Pick up.", "The truck's still here. Where are you?"),
            ("arrive3", "Keys stay with me.", "So this is the place, huh.", "The porch light's on. Who left it on?", "Something moved in that window."),
            ("arrive4", "Quick and careful. In and out.", "Let's be rude and wake it up.", "I've got a real bad feeling.", "It looks like it's waiting."),
        };

        /// <summary>Every line a character can say by itself. The text is the older man's; ask Text for someone else's.</summary>
        public static readonly (string id, string text)[] Lines = Shared.Concat(Own.Select(o => (o.id, o.older))).ToArray();
        static readonly Dictionary<string, string[]> words = Shared.Select(s => (s.id, says: new[] { s.text, s.text, s.text, s.text }))
            .Concat(Own.Select(o => (o.id, says: new[] { o.older, o.leather, o.young, o.hoodie }))).ToDictionary(w => w.id, w => w.says);

        public static string Text(string id) => Text(0, id);
        /// <summary>What this character says in the recording of that name: a line of their own, the briefing, or a turn in a conversation.</summary>
        public static string Text(int look, string id) => id != null && words.TryGetValue(id, out var w) ? w[Cast.Clamp(look)] : Briefing.Text(look, id) ?? Banter.Text(id);

        static readonly Dictionary<Moment, (string prefix, float again)> moments = new Dictionary<Moment, (string, float)>
        {
            { Moment.Enter, ("enter", Once) }, { Moment.EnterWard, ("ward", Once) }, { Moment.Cellar, ("cellar", Once) }, { Moment.Power, ("power", 60) }, { Moment.Seen, ("seen", 45) },
            { Moment.Hunt, ("hunt", 30) }, { Moment.After, ("after", 30) }, { Moment.Uneasy, ("uneasy", Once) }, { Moment.Breaking, ("breaking", Once) }, { Moment.Lost, ("lost", 10) }, { Moment.Idle, ("idle", 70) },
            { Moment.PowerBack, ("powerback", 90) }, { Moment.Door, ("door", 80) }, { Moment.Noise, ("noise", 80) }, { Moment.Light, ("light", 90) }, { Moment.Cold, ("cold", 200) },
            { Moment.Emf, ("emf", 150) }, { Moment.Answer, ("answer", 75) }, { Moment.Writing, ("write", 120) }, { Moment.Print, ("print", 150) }, { Moment.Alone, ("alone", 150) },
        };
        const float Once = float.MaxValue;
        /// <summary>The least quiet between two remarks, except for the ones that can't wait.</summary>
        public const float Gap = 10;
        /// <summary>The ids that belong to a moment: its word followed by a number.</summary>
        public static string[] For(Moment m)
        {
            var p = moments[m].prefix; return Lines.Where(l => l.id.Length > p.Length && l.id.StartsWith(p, StringComparison.Ordinal) && l.id.Substring(p.Length).All(char.IsDigit)).Select(l => l.id).ToArray();
        }

        readonly Dictionary<Moment, float> said = new Dictionary<Moment, float>(); readonly Dictionary<Moment, int> turn = new Dictionary<Moment, int>(); float last = float.MinValue;
        readonly Random rng; readonly List<string> heard;

        /// <summary>With no dice it goes through each moment's lines in order. With them it picks whichever has gone
        /// unheard the longest; hand the same list to the next job and it won't start by repeating itself.</summary>
        public Chatter(Random dice = null, List<string> history = null) { rng = dice; heard = history ?? new List<string>(); }

        /// <summary>Whether this moment may speak yet, without using it up.</summary>
        public bool Ready(Moment m, float now) => !(said.TryGetValue(m, out var when) && now - when < moments[m].again) && (m == Moment.Hunt || m == Moment.Lost || now - last >= Gap);

        /// <summary>The line to say for this moment, or null to keep quiet.</summary>
        public string Pick(Moment m, float now)
        {
            if (!Ready(m, now)) return null;
            var options = For(m); if (options.Length == 0) return null;
            turn.TryGetValue(m, out int n); turn[m] = n + 1; said[m] = now; last = now;
            string pick;
            if (rng == null) pick = options[n % options.Length];
            else
            {
                // heard is oldest first, so a line that isn't in it ranks before any that is.
                var fresh = options.Where(o => !heard.Contains(o)).ToArray();
                if (fresh.Length > 0) pick = fresh[rng.Next(fresh.Length)];
                else { var oldest = options.OrderBy(o => heard.IndexOf(o)).Take(Math.Max(1, options.Length / 3)).ToArray(); pick = oldest[rng.Next(oldest.Length)]; }
            }
            heard.Remove(pick); heard.Add(pick); return pick;
        }
    }
}
