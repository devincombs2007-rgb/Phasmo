using System;
using Phasmo.Core;

static class CareerTests
{
    public static void Run(Action<bool, string> ok)
    {
        var player = new Career();
        string fresh = player.Save();
        ok(player.Level == 1 && player.Cash == 0 && player.Xp == 0 && fresh.StartsWith("1|"),
            "new career and version");
        foreach (CareerAward award in Enum.GetValues(typeof(CareerAward)))
            ok(!player.Has(award), "starts without " + award);

        var goals = new Objectives(new Random(1), null, 2);
        goals.Unpack("1aBc"); // Film and survive completed. Salt still open.
        var result = player.Finish(true, false, goals.List, 2, 2);
        ok(result == (240 + 45 + 50 + 24, 200 + 50 + 16) && player.Level == 2 &&
            player.Has(CareerAward.FirstMatch), "ghost, completed side jobs, photos and level up");
        ok(!player.Buy(CareerTool.Radio, 2) && player.Cash == 359, "level lock even with enough cash");
        var loss = player.Finish(false, true, null, 0, 4);
        ok(loss == (12, 10), "wrong guess and death lose pay and XP");
        ok(player.Contracts == 2 && player.Correct == 1 && player.Deaths == 1 &&
            player.Photos == 2 && player.SideJobs == 2 && player.Earned == 371 &&
            player.Cash == 371 && player.Xp == 276, "lifetime totals");
        var paid = player.Finish(true, true, goals.List, 2, 2, albumCash: 17, boardCash: 80);
        ok(paid == (120 + 45 + 50 + 17 + 80, 133), "death, album replacing flat fee and board bonus");

        var poor = new Career();
        for (int i = 0; i < 13; i++) poor.Finish(false, false, null, 0);
        ok(poor.Level == 2 && poor.Buy(CareerTool.Emf, 2) && poor.Buy(CareerTool.Thermometer, 2),
            "level unlocks the first pair of upgrades");
        ok(poor.Cash == 35 && poor.Earned == 325 && !poor.Buy(CareerTool.Emf, 2),
            "purchases charge once and do not change lifetime pay");
        for (int i = 0; i < 12; i++) poor.Finish(false, false, null, 0);
        ok(poor.Buy(CareerTool.Radio, 2) && !poor.CanBuy(CareerTool.Uv, 2) &&
            !poor.Buy(CareerTool.Uv, 2) && poor.Cash == 175, "short by five dollars, no partial purchase");
        ok(Career.Load(poor.Save()).Cash == poor.Cash, "partial shop survives reload");

        var tools = (CareerTool[])Enum.GetValues(typeof(CareerTool));
        var crew = new Career();
        ok(tools.Length == 10, "one entry per gear type");
        foreach (var tool in tools)
        {
            var a = Career.Offer(tool, 1);
            var b = Career.Offer(tool, 2);
            var c = Career.Offer(tool, 3);
            ok(crew.Owned(tool) == 1 && !string.IsNullOrEmpty(a.Stat) && a.Stat == b.Stat && b.Stat == c.Stat &&
                a.Price == 0 && a.Level == 1 && a.Value > 0 && a.Value < b.Value && b.Value < c.Value &&
                b.Price > 0 && b.Price < c.Price && b.Level > 1 && b.Level < c.Level, tool + " three upgrades");
        }
        goals.Unpack("1abc");
        for (int i = 0; i < 40; i++) crew.Finish(true, false, goals.List, 4, 4);
        string before = crew.Save();
        ok(!crew.Buy(CareerTool.Book, 3) && !crew.Buy((CareerTool)(-1), 2) &&
            !crew.Buy((CareerTool)tools.Length, 2) && !crew.Buy(CareerTool.Book, 4) &&
            !crew.Buy(CareerTool.Book, 1) && before == crew.Save(), "invalid purchases and skipped tiers rejected");
        long balance = crew.Earned;
        foreach (var tool in tools)
        for (int tier = 2; tier <= 3; tier++)
        {
            balance -= Career.Offer(tool, tier).Price;
            ok(crew.CanBuy(tool, tier) && crew.Buy(tool, tier) && crew.Owned(tool) == tier &&
                !crew.Buy(tool, tier) && crew.Cash == balance, tool + " tier " + tier);
        }
        var saved = crew.Save();
        var copy = Career.Load(saved);
        ok(copy.Save() == saved && copy.Cash == balance && copy.Level == crew.Level,
            "spent balance and records round-trip");
        foreach (CareerAward award in Enum.GetValues(typeof(CareerAward)))
            ok(copy.Has(award), "keeps " + award);
        ok(copy.Finish(true, false, null, 1) == (132, 108) && crew.Save() == saved, "loaded career independent");

        var extremes = new Career();
        ok(extremes.Finish(true, false, null, -2, float.NaN, -1, -1) == (120, 100) &&
            extremes.Finish(true, false, null, 0, float.PositiveInfinity) == (120, 100),
            "ignore negative bonuses and nonfinite pay");
        extremes.Finish(true, false, goals.List, int.MaxValue, float.MaxValue, int.MaxValue, int.MaxValue);
        ok(extremes.Photos == int.MaxValue && Career.Load(extremes.Save()).Save() == extremes.Save(),
            "largest inputs load without overflow");

        bool intact = true;
        for (int i = 0; i < saved.Length; i++)
        {
            var chars = saved.ToCharArray();
            chars[i] = chars[i] == '1' ? '2' : '1';
            intact &= Career.Load(new string(chars)).Save() == fresh;
            intact &= Career.Load(saved.Substring(0, i)).Save() == fresh;
        }
        ok(intact, "every truncation and single character edit loads fresh");
        foreach (var bad in new[] { null, "", "2" + saved.Substring(1), saved + "\0", new string('|', 10000),
            "1|-1|0|0|0|0|0|0|1111111111|00000000", "1|999999999999999999999|0|0|0|0|0|0|1111111111|00000000" })
            ok(Career.Load(bad).Save() == fresh, "malformed save falls back to a new career");
    }
}
