using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>The first drive in: the crew talk each other through the job while the camera shows it to them. Every
    /// line is recorded by all four, so any crew of one to four can play it. Tools/voice/script.py reads the table.</summary>
    public static class Briefing
    {
        static readonly (string id, string older, string leather, string young, string hoodie)[] Script =
        {
            ("br_where", "This is it. Family cleared out a month ago.", "Here we are. Family bailed a month ago. Smart.", "So, this is it. The family left a month ago.", "That's the house. They left a month ago."),
            ("br_why", "Anybody say why?", "Anybody going to say why?", "Why'd they leave, though?", "Did they say why?"),
            ("br_knock", "Something kept knocking. From inside the walls.", "Something knocking. Inside the walls.", "Knocking. Inside the walls. Every night.", "Knocking. From inside the walls."),
            ("br_job", "We find out what it is. Three signs, then we're gone.", "The job's simple. Three signs, name it, leave.", "We just need three signs to name it. Then we leave. Right?", "We need three signs. Then we know what it is."),
            ("br_gear", "Gear's on the shelves. Take what you can carry.", "Grab your gear off the shelves. Don't be shy.", "All the stuff's on the shelves. I call the flashlight.", "The gear's in the back. Don't all take the same thing."),
            ("br_journal", "Every sign goes in the journal. That crosses off what it isn't.", "Mark what you find in the journal. It rules the rest out.", "Journal. Mark the signs, and it crosses off the wrong ones.", "Put it in the journal. Signs go in, wrong answers go out."),
            ("br_talk", "It can hear you. Ask it things. The radio answers best in the dark.", "Talk to it. The radio works best with the lights off.", "Apparently you can ask it stuff. On the radio. In the dark.", "It can hear us. The spirit radio answers in the dark."),
            ("br_hunt", "When it hunts, get in a closet. Light off. Not one word.", "If it starts hunting, hide. Kill your light. Shut your mouth.", "And if it hunts, closet. Lights off. No screaming. I'll try.", "If it hunts, hide, turn your light off, and stay silent."),
            ("br_what", "And if it finds us anyway?", "And if it finds us anyway?", "What if it sees me get in?", "What if it sees me hide?"),
            ("br_watch", "Don't let it watch you go in.", "So don't let it watch you.", "Then don't let it watch you, I guess.", "Don't let it watch you go in."),
            ("br_stick", "Dark wears on you. Keep a light on when you can.", "Stay in the light. Your head goes funny in the dark.", "Stay by the lights. The dark messes with your head.", "Don't sit in the dark. It gets inside your head."),
            ("br_leave", "When we know, circle it. Nobody drives off till everyone's in.", "Circle your answer, get in the truck, hit the keypad. Together.", "Then we circle it, get everybody in the truck, and get out.", "Circle it. Then everyone in the truck before the keypad."),
            ("br_go", "All right. Let's go to work.", "Okay. Let's go meet them.", "Cool. Cool, cool, cool. Let's go.", "Okay. Stay close to me."),
        };

        public static readonly string[] Ids = Script.Select(s => s.id).ToArray();
        static readonly Dictionary<string, string[]> words = Script.ToDictionary(s => s.id, s => new[] { s.older, s.leather, s.young, s.hoodie });
        public static string Text(int look, string id) => words.TryGetValue(id, out var w) ? w[Cast.Clamp(look)] : null;

        /// <summary>The shots, and what is said over each. A true flag means the line is an answer or a question back,
        /// which needs a second person.</summary>
        public static readonly (string id, bool crew)[][] Shots =
        {
            new[] { ("br_where", false), ("br_why", true), ("br_knock", true), ("br_job", false) },   // the lane
            new[] { ("br_talk", false) },                                                               // the house
            new[] { ("br_gear", false), ("br_journal", false) },                                        // the shelves
            new[] { ("br_hunt", false), ("br_what", true), ("br_watch", true) },                        // in a closet
            new[] { ("br_stick", false), ("br_leave", false) },                                         // the front door
            new[] { ("br_go", false) },                                                                 // up the ramp
        };

        /// <summary>Who says what for this many people: one entry per line, by shot. The speaker is an index into the
        /// crew; each new line goes to the next of them, and with one alone the questions are left out.</summary>
        public static List<(int shot, string id, int speaker)> Casting(int crew, int first)
        {
            var list = new List<(int, string, int)>(); int n = 0;
            for (int s = 0; s < Shots.Length; s++)
                foreach (var (id, second) in Shots[s])
                {
                    if (second && crew < 2) continue;
                    list.Add((s, id, crew < 1 ? 0 : (first + n++) % crew));
                }
            return list;
        }
    }
}
