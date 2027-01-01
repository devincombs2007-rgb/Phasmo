using System;
using System.Collections.Generic;
using System.Globalization;
using Phasmo.Core;

static class DailyTests
{
    public static void Run(Action<bool, string> ok)
    {
        var farm = Daily.For(0);
        ok(farm.Day == 0 && farm.Map.Id == MapBook.Farm && farm.NightSeed == 1020716020 &&
            farm.Twists == DailyTwist.FasterGhost && farm.GhostSpeedBonusPercent == 20 && farm.BonusPay == 75 &&
            farm.Briefing == "There were boot tracks on the ceiling above the kitchen table.",
            "day zero matches the cross-runtime contract vector");
        var ward = Daily.For(-1);
        ok(ward.Map.Id == MapBook.EastWard && ward.NightSeed == 2083502521 &&
            ward.Twists == (DailyTwist.FasterGhost | DailyTwist.MissingSpare) &&
            ward.WithheldGear == Gear.Motion && ward.BonusPay == 100,
            "a signed day matches the cross-runtime contract vector");
        ok(Daily.For(int.MinValue).NightSeed == 304882622 && Daily.For(int.MaxValue).NightSeed == 219964202,
            "day generation wraps safely at the signed extremes");

        var stock = GearBook.Loadout();
        var maps = new HashSet<int>();
        var twists = new HashSet<DailyTwist>();
        var seeds = new HashSet<int>();
        var briefings = new HashSet<string>(StringComparer.Ordinal);
        bool valid = true, spares = true;
        for (int day = -366; day <= 366; day++)
        {
            var job = Daily.For(day);
            maps.Add(job.Map.Id);
            twists.Add(job.Twists);
            seeds.Add(job.NightSeed);
            briefings.Add(job.Briefing);
            valid &= job.Day == day && ReferenceEquals(job.Map, MapBook.At(job.Map.Id)) &&
                job.NightSeed > 0 && job.BonusPay >= 60 && job.BonusPay <= 100 &&
                job.Briefing.Length > 0 && job.Briefing.Length <= 80;
            var slot = job.WithheldSlot(stock);
            spares &= (job.Twists & DailyTwist.MissingSpare) == 0
                ? slot == -1 && !job.WithheldGear.HasValue
                : slot > 0 && slot < stock.Length && stock[slot] == job.WithheldGear &&
                    Array.IndexOf(stock, stock[slot]) < slot && Array.LastIndexOf(stock, stock[slot]) == slot;
        }
        ok(valid && maps.Count == MapBook.All.Count && seeds.Count > 725 && briefings.Count >= 6,
            "days draw jobs from the map catalogue with short original briefings");
        ok(twists.Count == 6 && !twists.Contains(DailyTwist.None) && !twists.Contains((DailyTwist)7),
            "each of the three single twists and three pairs occurs");
        ok(spares && ward.WithheldSlot(null) == -1 &&
            ward.WithheldSlot(new[] { Gear.Motion }) == -1,
            "withholding a tool preserves an original and keeps stock IDs stable");

        var streak = new DailyStreak();
        ok(streak.Count == 0 && streak.Save() == "1", "fresh streak has no completions");
        ok(streak.Record(110) && !streak.Record(110) && !streak.Record(109) && streak.Count == 1,
            "repeat and backward completions do not qualify for payout");
        ok(streak.Record(111) && streak.Record(112) && streak.Count == 3 && streak.LastDay == 112,
            "consecutive completed days extend the streak");
        ok(streak.ActiveOn(112) == 3 && streak.ActiveOn(113) == 3 && streak.ActiveOn(114) == 0,
            "display keeps an active streak through today's attempt and expires it after a missed day");
        ok(streak.Record(114) && streak.Count == 1, "a gap starts a new streak");
        var edge = new DailyStreak();
        ok(edge.Record(int.MinValue) && edge.Record(int.MinValue + 1) && edge.Count == 2 &&
            edge.Record(int.MaxValue) && edge.Count == 1 && !edge.Record(int.MinValue),
            "streak arithmetic is safe at the signed extremes");

        string save = streak.Save();
        var copy = DailyStreak.Load(save);
        ok(copy.Save() == save && copy.Record(115) && copy.Count == 2 && streak.Count == 1,
            "a loaded streak resumes independently");
        bool corrupt = true;
        foreach (string bad in new[] { null, "", "2", "2|114|1", "1||1", "1|114|", "1|114|0",
            "1|114|-1", "1|+114|1", "1|-2147483648|2", "1|2147483648|1", "1|114|1\0",
            "1|114|1|1", new string('9', 5000) })
            corrupt &= DailyStreak.Load(bad).Count == 0;
        ok(corrupt, "missing, damaged, unsupported and excessive saves fall back safely");

        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            var cultureJob = Daily.For(-1);
            ok(cultureJob.Map.Id == ward.Map.Id && cultureJob.NightSeed == ward.NightSeed &&
                cultureJob.Twists == ward.Twists && cultureJob.Briefing == ward.Briefing &&
                DailyStreak.Load(save).Save() == save, "daily jobs and streak saves ignore local culture");
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }
}
