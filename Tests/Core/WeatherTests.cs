using System;
using Phasmo.Core;

static class WeatherTests
{
    static Weather Start(WeatherKind kind) => new Weather(new Random(119), kind);

    static bool SameSky(Weather a, Weather b) =>
        a.Kind == b.Kind && a.Rain == b.Rain && a.Wind == b.Wind && a.Fog == b.Fog &&
        a.OutdoorC == b.OutdoorC && a.VoiceMask == b.VoiceMask;

    static bool Unit(float x) => x >= 0 && x <= 1;

    public static void Run(Action<bool, string> ok)
    {
        var clear = Start(WeatherKind.Clear);
        var fog = Start(WeatherKind.Fog);
        var rain = Start(WeatherKind.Rain);
        var storm = Start(WeatherKind.Thunderstorm);
        var frost = Start(WeatherKind.HardFreeze);
        var wind = Start(WeatherKind.Wind);
        ok(clear.Rain == 0 && clear.Fog == 0 && fog.Fog > .8f && fog.Wind < clear.Wind, "still fog");
        ok(frost.OutdoorC < 0 && frost.Rain == 0 && wind.Wind > storm.Wind, "dry freeze and high winds");
        ok(storm.Rain > rain.Rain && rain.Rain > 0 && storm.VoiceMask > rain.VoiceMask &&
            rain.VoiceMask > clear.VoiceMask && wind.VoiceMask > clear.VoiceMask, "wind and rain cover voices");

        clear.Tick(1);
        rain.Tick(1);
        storm.Tick(1);
        ok(clear.PowerCutChance == 0 && rain.PowerCutChance > 0 && storm.PowerCutChance > rain.PowerCutChance,
            "storms put more strain on power than rain");

        var fine = Start(WeatherKind.Thunderstorm);
        var coarse = Start(WeatherKind.Thunderstorm);
        bool repeatable = true, bounded = true, slow = true, cues = true, risk = true;
        int seen = 0, flashes = 0, lastFlash = -100;
        for (int second = 1; second <= 7200; second++)
        {
            float oldRain = coarse.Rain, oldWind = coarse.Wind, oldFog = coarse.Fog, oldTemp = coarse.OutdoorC;
            coarse.Tick(1);
            seen |= 1 << (int)coarse.Kind;
            if (second <= 75) slow &= coarse.Kind == WeatherKind.Thunderstorm && coarse.Rain == 1;
            slow &= Math.Abs(coarse.Rain - oldRain) < .02f && Math.Abs(coarse.Wind - oldWind) < .02f &&
                Math.Abs(coarse.Fog - oldFog) < .02f && Math.Abs(coarse.OutdoorC - oldTemp) < .21f;

            double uninterrupted = 1;
            float delay = 0;
            for (int frame = 0; frame < 8; frame++)
            {
                fine.Tick(.125f);
                uninterrupted *= 1.0 - fine.PowerCutChance;
                if (fine.Flash)
                {
                    flashes++;
                    cues &= fine.Kind == WeatherKind.Thunderstorm &&
                        fine.ThunderDelay >= .5f && fine.ThunderDelay <= 6 && second - lastFlash >= 8;
                    lastFlash = second;
                    delay = fine.ThunderDelay;
                }
                else cues &= fine.ThunderDelay == 0;
                bounded &= Unit(fine.Rain) && Unit(fine.Fog) && Unit(fine.Wind) && Unit(fine.VoiceMask) &&
                    Unit(fine.PowerCutChance) && fine.OutdoorC >= -8 && fine.OutdoorC <= 9 &&
                    (fine.OutdoorC >= 0 || fine.Rain == 0);
            }
            repeatable &= SameSky(fine, coarse) && coarse.Flash == (delay > 0) && coarse.ThunderDelay == delay;
            risk &= Math.Abs(1 - uninterrupted - coarse.PowerCutChance) < 1e-8;
        }
        ok(seen == 63 && slow, "all six fronts arrive gradually over a long seeded night");
        ok(bounded, "all weather signals stay in range");
        ok(flashes > 0 && cues, "separated lightning pulses with a single thunder delay each");
        ok(repeatable && risk, "frame size preserves conditions, lightning and cumulative outage probability");

        var replay = Start(WeatherKind.Thunderstorm);
        replay.Tick(3600);
        replay.Tick(3600);
        ok(SameSky(replay, fine), "catch-up steps preserve the forecast");
        var invalid = Start((WeatherKind)(-1));
        foreach (float dt in new[] { 0, -1, float.NaN, float.NegativeInfinity, float.PositiveInfinity })
            invalid.Tick(dt);
        ok(SameSky(invalid, Start(WeatherKind.Clear)) && !invalid.Flash && invalid.PowerCutChance == 0,
            "unknown weather starts clear and invalid time has no effect");
        invalid.Tick(float.MaxValue);
        clear = Start(WeatherKind.Clear);
        clear.Tick(3600);
        ok(SameSky(invalid, clear), "pathological frame times have bounded work");

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20000; i++) storm.Tick(.125f);
        ok(before == GC.GetAllocatedBytesForCurrentThread(), "no frame allocations across fronts and flashes");
    }
}
