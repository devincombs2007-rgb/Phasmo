using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class JobSetupTests
{
    static House house; static NavGrid nav;
    public static void Run(Action<bool, string> ok)
    {
        ok(CaptionText.For("amb_thunder2", false, out bool spoken) == "Thunder" && !spoken && CaptionText.For("amb_rain", false, out _) == null, "thunder is captioned, the rain loop is not");
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        house = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); nav = new NavGrid(house);
        Night(ok); Signs(ok); Keepsakes(ok); Gear(ok); Curses(ok);
    }

    static void Night(Action<bool, string> ok)
    {
        ok(Enumerable.Range(1, 200).All(s => JobSetup.Forecast(s) == JobSetup.Sky(s).Kind), "the forecast on the board is the night you get");
        ok(Enumerable.Range(1, 200).Select(JobSetup.Forecast).Distinct().Count() == 7, "every kind of night comes up");
        ok(Enumerable.Range(1, 400).Count(s => JobSetup.Forecast(s) == WeatherKind.RedSky) is > 20 and < 90, "a red sky is a rare night");
        ok(Enum.GetValues(typeof(WeatherKind)).Cast<WeatherKind>().All(k => JobSetup.Name(k).Length > 0), "every night has a name");
        ok(house.rooms.Where(r => !r.below).All(r => JobSetup.Roofed(r.CX, r.CZ)) && JobSetup.Roofed(7, -2) && JobSetup.Roofed(7, 13) && JobSetup.Roofed(-15.5f, 3.5f) && !JobSetup.Roofed(7, -8) && !JobSetup.Roofed(11.2f, -7.6f) && !JobSetup.Roofed(7.2f, 19.7f), "rain stays off the floors, porch and cellar lean-to, not the yard over the cellar");
        ok(JobSetup.Index(JobSetup.Terms(3)) == 3 && JobSetup.Terms(-4) == Difficulty.Presets[0] && JobSetup.Terms(99) == Difficulty.Presets[3], "difficulty slots are clamped");
    }

    static void Signs(Action<bool, string> ok)
    {
        foreach (var g in GhostBook.All)
        {
            var two = JobSetup.Withheld(g, 2, 77);
            ok(two.Length == 2 && two.Distinct().Count() == 2 && two.All(g.Clues.Contains) && two.SequenceEqual(JobSetup.Withheld(g, 2, 77)), g.Name + " keeps the same two signs on every machine");
        }
        for (int d = 0; d < Difficulty.Presets.Count; d++)
        {
            var terms = Difficulty.Presets[d]; var b = new GhostBrain(house, nav, terms.ToRules(), 4); b.Agree(terms, 4);
            ok(b.Shown.Clues.Length == 3 - terms.HiddenEvidence && b.Type.Clues.Length == 3 && b.WarnSeconds == terms.GraceSeconds && Math.Abs(b.SpeedScale - terms.GhostSpeedPercent / 100f) < .001f, terms.Name + " reaches the ghost");
        }
        var cold = new GhostBrain(house, nav, Rules.All[1], 9, GhostBook.All[0]) { OutdoorC = -8 };
        var other = house.rooms.First(r => r != cold.Lair);
        ok(cold.Temperature(new P(40, 40), true) == -8 && cold.Temperature(new P(other.CX, other.CZ), false) >= 1, "a freeze chills the yard but never fakes a freezing room");

        // The Winter Widow carries the cold with her, and it only goes below zero when that clue is hers to give.
        var widow = GhostBook.All.First(g => g.Name == "Winter Widow");
        var w = new GhostBrain(house, nav, Rules.All[1], 9, widow); var hers = house.rooms.First(r => r != w.Lair); w.Pos = new P(hers.CX, hers.CZ);
        var there = new P(hers.CX, hers.CZ); var far = house.rooms.First(r => r != hers && r != w.Lair); var away = new P(far.CX, far.CZ);
        ok(w.Temperature(there, true) < 0, "the room the widow stands in freezes");
        float early = w.Temperature(away, true); w.Clock = 600; float late = w.Temperature(away, true);
        ok(late < early && late >= 1, "her house loses its heat as the night goes on, without faking a freezing room");

        var calm = new GhostBrain(house, nav, Rules.All[1], 9, GhostBook.All[0]); var red = new GhostBrain(house, nav, Rules.All[1], 9, GhostBook.All[0]) { RedSky = true };
        ok(red.HuntThreshold == calm.HuntThreshold + 10, "under a red sky they hunt sooner");
    }

    static void Keepsakes(Action<bool, string> ok)
    {
        ok(Enumerable.Range(1, 100).All(s => { var a = JobSetup.Keepsakes(s); var b = JobSetup.Keepsakes(s); return a.Length == JobSetup.KeepsakesPerJob && a[0].Item != a[1].Item && a.Zip(b, (x, y) => x.Item == y.Item && x.X == y.X && x.Yaw == y.Yaw).All(q => q); }), "same seed, same two keepsakes in the same places");
        ok(Enumerable.Range(1, 100).SelectMany(JobSetup.Keepsakes).Select(k => k.Item).Distinct().Count() == 5, "all five turn up");
        ok(JobSetup.Spots.All(s => house.RoomAt(s.X, s.Z) != null && s.Y > .3f && s.Y < 1.2f && nav.Path(new P(7, 1), new P(s.X, s.Z)).Count > 0), "every spot is in a room you can walk to");
    }

    static void Gear(Action<bool, string> ok)
    {
        var plain = JobSetup.ReadKit(null);
        ok(plain.Length == JobSetup.Tools && plain.All(t => t == 1) && JobSetup.ReadKit("9999999999").All(t => t == 1) && JobSetup.ReadKit("22").All(t => t == 1), "junk reads as starting gear");
        var one = JobSetup.ReadKit("3111111111"); var two = JobSetup.ReadKit("1211111111"); var best = JobSetup.Best(new[] { one, two, null });
        ok(JobSetup.PackKit(best) == "3211111111" && JobSetup.PackKit(one) == "3111111111", "the van carries the best anyone owns");
        ok(JobSetup.Reach(plain, CareerTool.Emf) == 3.2f && JobSetup.Reach(best, CareerTool.Emf) == 5 && JobSetup.Reach(plain, CareerTool.Ward) == 3.2f && JobSetup.Reach(plain, CareerTool.Smoke) == 6, "starting gear behaves as it always has");
        ok(JobSetup.Kit(new Career()).All(t => t == 1) && JobSetup.Kit(null).All(t => t == 1), "a new career has starting gear");
        var rich = new GhostBrain(house, nav, Rules.All[1], 3, GhostBook.All[0]); rich.Equip(JobSetup.ReadKit("3333333333"));
        var poor = new GhostBrain(house, nav, Rules.All[1], 3, GhostBook.All[0]);
        foreach (var b in new[] { rich, poor }) { var s = new Senses { PowerOn = false }; s.Souls.Add(new Soul { Id = 0, At = new P(b.Pos.x, b.Pos.z), Inside = true, Sanity = 100 }); s.Candles.Add(new P(b.Pos.x + 3.5f, b.Pos.z)); b.Tick(20, s); b.Events.Clear(); if (b == rich) ok(s.Souls[0].Sanity > 98.5f, "a better candle calms from further off"); else ok(s.Souls[0].Sanity < 98.5f, "the plain one doesn't reach that far"); }
    }

    static CurseEvent Roll(CurseEffect want, Soul user)
    {
        for (int seed = 0; seed < 4000; seed++)
            foreach (CursedItem item in Enum.GetValues(typeof(CursedItem)))
            {
                var e = new Cursed(new Random(seed)).Use(item, new Soul { Id = user.Id, At = user.At, Inside = true, Sanity = want == CurseEffect.StartHunt ? 1 : 100 });
                if (e.Effect == want) return e;
            }
        throw new Exception("never rolled " + want);
    }

    static (GhostBrain b, Soul me, Senses s) Job(string kind = "Haint")
    {
        var b = new GhostBrain(house, nav, Rules.All[1], 11, GhostBook.All.First(g => g.Name == kind));
        var me = new Soul { Id = 1, At = new P(7, 2), Inside = true, Sanity = 100 }; var s = new Senses(); s.Souls.Add(me); return (b, me, s);
    }
    static void Spin(GhostBrain b, Senses s, float seconds, List<Happening> saw = null) { for (float t = 0; t < seconds; t += .1f) { b.Tick(.1f, s); saw?.AddRange(b.Events); b.Events.Clear(); } }

    static void Curses(Action<bool, string> ok)
    {
        var (b, me, s) = Job(); var spike = new P(3, 8);
        b.Obey(Roll(CurseEffect.CallToSpot, me), spike, s); Spin(b, s, 22);
        ok(P.Dist(b.Pos, nav.Nearest(spike)) < .6f && b.Mood != Mood.Hunting, "the spike calls it over and holds it");

        (b, me, s) = Job(); b.Obey(Roll(CurseEffect.FollowUser, me), default, s); me.At = new P(3, 2); Spin(b, s, 19);
        ok(P.Dist(b.Pos, me.At) < 2.5f, "a twisted plumb sends it after you");

        (b, me, s) = Job(); b.Obey(Roll(CurseEffect.HoldSanity, me), default, s); Spin(b, s, 60);
        ok(me.Sanity == 100 && b.DrainFactor == 0, "the bobbin holds your nerves"); Spin(b, s, 70); ok(b.DrainFactor == 1, "and then lets go");
        (b, me, s) = Job(); b.Obey(Roll(CurseEffect.DoubleDrain, me), default, s); ok(b.DrainFactor == 2, "or unwinds them twice as fast");

        (b, me, s) = Job(); var call = Roll(CurseEffect.StartHunt, me); var saw = new List<Happening>(); b.Obey(call, default, s); ok(b.Mood == Mood.Warning && !b.Calm, "short nerve means a hunt, after a warning");
        Spin(b, s, 2, saw); ok(saw.Any(e => e.Act == Act.StartHunt) || b.Events.Any(e => e.Act == Act.StartHunt), "and then it comes");

        (b, me, s) = Job("Listener"); b.Obey(Roll(CurseEffect.HushCrew, me), default, s);
        ok(b.Hushed && b.Hear("where are you", 1, s) == null, "the gourd stops its ears"); Spin(b, s, 46); ok(!b.Hushed, "for a while");

        // carried breath: silent in a closet is no longer safe
        int caught = 0, safe = 0;
        for (int seed = 0; seed < 12; seed++)
            foreach (bool carried in new[] { true, false })
            {
                var g = new GhostBrain(house, nav, Rules.All[1], seed, GhostBook.All[0]); var spot = GhostBrain.HideSpots(house)[seed % 3];
                var hid = new Soul { Id = 1, At = spot.At, Inside = true, Hidden = true, Sanity = 100 }; var q = new Senses(); q.Souls.Add(hid);
                g.Obey(Roll(CurseEffect.StartHunt, hid), default, q); if (carried) g.Obey(Roll(CurseEffect.CarryBreath, hid), default, q);
                Spin(g, q, 30); if (!hid.Alive) { if (carried) caught++; else safe++; }
            }
        ok(caught >= 9 && safe == 0, "carried breath leads it to the closet: " + caught + " caught, " + safe + " without");
    }
}
