using System;
using System.Collections.Generic;
using Phasmo.Core;

static class CaseFileTests
{
    static string[] Parts(CaseFile c) =>
        new[] { c.Briefing, c.Phone, c.Diary, c.Letter, c.Newspaper, c.ChildNote };

    public static void Run(Action<bool, string> ok)
    {
        var person = new GhostIdentity(new Random(12));
        var versions = new HashSet<string>[6];
        for (int i = 0; i < 6; i++) versions[i] = new HashSet<string>();
        bool same = true, shortEnough = true, notes = true, anonymous = true;
        for (int seed = 0; seed < 150; seed++)
        {
            var c = new CaseFile(person, GhostBook.All[0], new Random(seed));
            var parts = Parts(c);
            for (int i = 0; i < 6; i++) versions[i].Add(parts[i]);
            notes &= c.Notes.Count == 4 && new HashSet<string>(c.Notes).Count == 4;
            shortEnough &= c.Briefing.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 60;
            foreach (var ghost in GhostBook.All)
            {
                var other = Parts(new CaseFile(person, ghost, new Random(seed)));
                for (int i = 0; i < 6; i++)
                {
                    same &= parts[i] == other[i];
                    anonymous &= other[i].IndexOf(ghost.Name, StringComparison.OrdinalIgnoreCase) < 0;
                }
            }
        }
        ok(Array.TrueForAll(versions, v => v.Count >= 5), "at least five variants per piece for one identity");
        ok(shortEnough && notes, "under 60 words with four distinct notes");
        ok(same && anonymous, "same seed, no type name or type-dependent story");
        bool facts = true;
        foreach (string cause in new[] { "fire", "water", "sickness", "murder", "hunger" })
        foreach (int age in new[] { 7, 19, 34, 61, 80 })
        foreach (int years in new[] { 10, 50, 100 })
        {
            person.Age = age;
            person.YearsDead = years;
            person.Death = cause;
            var c = new CaseFile(person, GhostBook.All[1], new Random(years + age));
            foreach (string s in new[] { c.Briefing, c.Newspaper })
                facts &= s.Contains(person.Full) && s.Contains("age " + age + ",") &&
                    s.Contains(years + " years ago") && s.Contains(cause);
        }
        ok(facts, "all 75 age, time and death combinations agree");
    }
}
