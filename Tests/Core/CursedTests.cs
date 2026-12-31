using System;
using System.Collections.Generic;
using Phasmo.Core;

static class CursedTests
{
    sealed class FixedRoll : Random
    {
        public int Roll, Calls;

        public override int Next(int maxValue)
        {
            Calls++;
            if (maxValue != 100) throw new ArgumentException("Expected a percentile roll");
            return Roll;
        }
    }

    static Soul Player(float sanity) =>
        new Soul { Id = 3, Inside = true, At = new P(2, 7), Sanity = sanity };

    public static void Run(Action<bool, string> ok)
    {
        var items = (CursedItem[])Enum.GetValues(typeof(CursedItem));
        var names = new HashSet<string>();
        var effects = new HashSet<CurseEffect> { CurseEffect.None, CurseEffect.StartHunt };
        foreach (var item in items)
        {
            var rule = Cursed.Rule(item);
            ok(!string.IsNullOrWhiteSpace(rule.Name) && names.Add(rule.Name) &&
                effects.Add(rule.Gift.Effect) && effects.Add(rule.Twist.Effect), item + " distinct effects");
            ok(rule.Cost > 0 && rule.Cost <= 100 && rule.Gift.Percent > 0 &&
                rule.Twist.Percent > 0 && rule.HuntPercent > 0, item + " carries real risk");

            // Exercise every percentile at exactly the price. A second player cannot use it again.
            int gifts = 0, twists = 0, hunts = 0;
            bool valid = true;
            for (int roll = 0; roll < 100; roll++)
            {
                var rng = new FixedRoll { Roll = roll };
                var host = new Cursed(rng);
                var player = Player(rule.Cost);
                var e = host.Use(item, player);
                valid &= e.Item == item && e.User == 3 && e.At.x == 2 && e.At.z == 7 &&
                    e.SanityCost == rule.Cost && e.Seconds > 0 && player.Sanity == rule.Cost;
                if (e.Effect == rule.Gift.Effect && e.Seconds == rule.Gift.Seconds) gifts++;
                if (e.Effect == rule.Twist.Effect && e.Seconds == rule.Twist.Seconds) twists++;
                if (e.Effect == CurseEffect.StartHunt && e.Seconds == 1.5f) hunts++;
                var other = Player(100);
                other.Id = 0;
                var retry = host.Use(item, other);
                valid &= !host.Available(item) && retry.Effect == CurseEffect.None &&
                    retry.SanityCost == 0 && rng.Calls == 1;
            }
            ok(valid && gifts == rule.Gift.Percent && twists == rule.Twist.Percent &&
                hunts == rule.HuntPercent, item + " costs, durations, exact odds and single use");

            foreach (float left in new[] { 0, rule.Cost - .25f })
            {
                var rng = new FixedRoll();
                var host = new Cursed(rng);
                var e = host.Use(item, Player(left));
                ok(e.Effect == CurseEffect.StartHunt && e.SanityCost == left && rng.Calls == 0 &&
                    !host.Available(item), item + " short payment consumes the item and forces a hunt");
            }
        }
        ok(items.Length == 5, "five keepsakes");

        var dice = new FixedRoll();
        var game = new Cursed(dice);
        var plumb = CursedItem.SinkholePlumb;
        var dead = Player(75);
        dead.Alive = false;
        var outside = Player(75);
        outside.Inside = false;
        foreach (var p in new[] { null, dead, outside, Player(-1), Player(101), Player(float.NaN) })
            ok(game.Use(plumb, p).Effect == CurseEffect.None, "invalid user cannot use a keepsake");
        foreach (var bad in new[] { (CursedItem)(-1), (CursedItem)items.Length })
            ok(!game.Available(bad) && game.Use(bad, Player(100)).Effect == CurseEffect.None,
                "invalid item ignored");
        ok(dice.Calls == 0 && game.Available(plumb), "rejections leave both item and RNG intact");

        var a = new Cursed(new Random(37));
        var b = new Cursed(new Random(37));
        foreach (var item in items)
        {
            var first = a.Use(item, Player(100));
            var second = b.Use(item, Player(100));
            ok(first.Effect != CurseEffect.None && first.Equals(second), item + " seeded contract replay");
        }
    }
}
