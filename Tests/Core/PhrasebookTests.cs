using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;

static class PhrasebookTests
{
    public static void Run(Action<bool, string> ok)
    {
        var known = new HashSet<string>(Speech.Phrases.Select(Speech.Clean));
        var seen = new HashSet<string>();
        var covered = new HashSet<Intent>();
        var ghost = new GhostIdentity(new Random(7));
        foreach (var (phrase, intent) in Phrasebook.Lines)
        {
            string key = Speech.Clean(phrase);
            ok(key.Length > 0 && intent != Intent.None, $"'{phrase}' has words and a meaning");
            ok(!known.Contains(key), $"'{phrase}' is absent from the recognizer");
            ok(seen.Add(key), $"'{phrase}' is unique across all intents after cleaning");
            if (intent == Intent.Name)
            {
                string last = key.Split(' ').Last();
                ok(GhostIdentity.AllLast.Contains(last, StringComparer.OrdinalIgnoreCase), $"'{phrase}' calls a known surname");
                ghost.Last = last;
            }
            ok(Speech.Understand(phrase).Intent == Intent.None && Speech.Understand(phrase, ghost).Intent == Intent.None,
                $"Speech misses '{phrase}' even with a ghost identity");
            covered.Add(intent);
        }

        foreach (Intent intent in Enum.GetValues(typeof(Intent)))
            if (intent != Intent.None) ok(covered.Contains(intent), $"new phrasing for {intent}");

        string[] chatter =
        {
            "grab the camera", "I'm in the kitchen", "Y'all grab the thermometer",
            "the book's on the floor", "can you get the lights", "leave the door open",
            "I left the flashlight in the truck", "anyone got a spare battery",
            "meet me by the van", "check upstairs", "I'm right behind you", "radio check"
        };
        foreach (string line in chatter.Concat(Chatter.Lines.Select(l => l.text)))
        {
            string padded = " " + Speech.Clean(line) + " ";
            ok(!seen.Any(key => padded.Contains(" " + key + " ")), $"no phrase hidden in '{line}'");
        }
    }
}
