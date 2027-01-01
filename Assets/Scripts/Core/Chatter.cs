using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    public enum Moment { Enter, EnterWard, Cellar, Power, Seen, Hunt, After, Uneasy, Breaking, Lost, Idle }

    /// <summary>What the investigator says out loud, and when. Only the player playing him hears it.
    /// Tools/voice/make_voice.py reads the table below and records every line, so the words live in one place.</summary>
    public sealed class Chatter
    {
        public static readonly (string id, string text)[] Lines =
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

        public static string Text(string id) => Lines.FirstOrDefault(l => l.id == id).text;

        static readonly Dictionary<Moment, (string prefix, float again)> moments = new Dictionary<Moment, (string, float)>
        {
            { Moment.Enter, ("enter", Once) }, { Moment.EnterWard, ("ward", Once) }, { Moment.Cellar, ("cellar", Once) }, { Moment.Power, ("power", 60) }, { Moment.Seen, ("seen", 45) },
            { Moment.Hunt, ("hunt", 30) }, { Moment.After, ("after", 30) }, { Moment.Uneasy, ("uneasy", Once) }, { Moment.Breaking, ("breaking", Once) }, { Moment.Lost, ("lost", 10) }, { Moment.Idle, ("idle", 150) },
        };
        const float Once = float.MaxValue;
        /// <summary>The least quiet between two remarks, except for the ones that can't wait.</summary>
        public const float Gap = 10;
        readonly Dictionary<Moment, float> said = new Dictionary<Moment, float>(); readonly Dictionary<Moment, int> turn = new Dictionary<Moment, int>(); float last = float.MinValue;

        /// <summary>The line to say for this moment, or null to keep quiet.</summary>
        public string Pick(Moment m, float now)
        {
            var (prefix, again) = moments[m];
            if (said.TryGetValue(m, out var when) && now - when < again) return null;
            if (m != Moment.Hunt && m != Moment.Lost && now - last < Gap) return null;
            var options = Lines.Where(l => l.id.StartsWith(prefix) && char.IsDigit(l.id[l.id.Length - 1])).Select(l => l.id).ToArray();
            turn.TryGetValue(m, out int n); turn[m] = n + 1; said[m] = now; last = now;
            return options[n % options.Length];
        }
    }
}
