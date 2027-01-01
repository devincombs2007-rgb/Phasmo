using System;
using System.IO;
using System.Text.Json;
using Phasmo.Core;

static class GlimpseTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        var panes = LookingGlass.In(h); ok(panes.Count == 2, "the dresser and the bathroom sink have mirrors: " + panes.Count);
        foreach (var m in panes)
        {
            var stand = new P(m.X + m.Nx * 1.2f, m.Z + m.Nz * 1.2f); ok(nav.Walkable(stand) && h.RoomAt(stand.x, stand.z) == h.RoomAt(m.X + m.Nx * .2f, m.Z + m.Nz * .2f), $"somebody can stand in front of the mirror at {m.X:0.0},{m.Z:0.0}");
            // somebody over your shoulder shows, whole, inside the frame, smaller than life
            var behind = new P(m.X + m.Nx * 2.5f + m.Nz * .25f, m.Z + m.Nz * 2.5f - m.Nx * .25f);
            bool shows = LookingGlass.Reflect(m, stand, 1.62f, behind, out var at, out float feet, out float scale);
            ok(shows && scale > .1f && scale < .5f && feet >= m.Bottom && feet + 1.8f * scale <= m.Top && Math.Abs((at.x - m.X) * m.Nz - (at.z - m.Z) * m.Nx) <= m.Half, $"shows over your shoulder (x{scale:0.00}, {feet:0.00}..{feet + 1.8f * scale:0.00})");
            ok(LookingGlass.Out(m, at) > 0 && LookingGlass.Out(m, at) < .05f, "drawn just in front of the glass");
            // not from behind the mirror, not somebody behind the wall, not somebody far off to the side
            ok(!LookingGlass.Reflect(m, new P(m.X - m.Nx, m.Z - m.Nz), 1.62f, behind, out _, out _, out _), "nothing from behind it");
            ok(!LookingGlass.Reflect(m, stand, 1.62f, new P(m.X - m.Nx, m.Z - m.Nz), out _, out _, out _), "nothing that is behind the wall");
            ok(!LookingGlass.Reflect(m, stand, 1.62f, new P(behind.x + m.Nz * 4, behind.z - m.Nx * 4), out _, out _, out _), "nothing far off to the side");
        }
        // the mirror: one chance to a look, a moment in, and never often
        {
            var g = new Glimpse(1); int times = 0; float soonest = 999, last = -999, first = -1;
            for (float t = 0; t < 1800; t += .1f) { bool looking = (int)(t / 3) % 2 == 0; if (g.Mirror(.1f, 40, looking, true)) { times++; soonest = Math.Min(soonest, t - last); last = t; if (first < 0) first = t % 6; } }
            ok(times >= 6 && times <= 18 && soonest >= 99 && first >= Glimpse.LookFor - .11f, $"mirror sightings are rare ({times} in half an hour, {soonest:0}s apart, {first:0.0}s into a look)");
            g = new Glimpse(2); int stared = 0; for (float t = 0; t < 600; t += .1f) if (g.Mirror(.1f, 5, true, true)) stared++;
            ok(stared <= 1, "staring at it gets you one at most: " + stared);
            g = new Glimpse(3); bool calm = false; for (float t = 0; t < 600; t += .1f) calm |= g.Mirror(.1f, 95, (int)t % 3 != 0, true) || g.Mirror(.1f, 20, t % 2 < 1, false);
            ok(!calm, "nothing while your nerves are good, or while something else is going on");
            g = new Glimpse(4); g.Owe(12); bool owed = false; for (float t = 0; t < 1; t += .1f) owed |= g.Mirror(.1f, 100, true, true); ok(owed, "owed a sighting, the next look gets it");
            g = new Glimpse(4); g.Owe(2); for (float t = 0; t < 3; t += .1f) g.Mirror(.1f, 100, false, true); owed = false; for (float t = 0; t < 1; t += .1f) owed |= g.Mirror(.1f, 100, true, true); ok(!owed, "the debt runs out");
        }
        // the edge of the eye: never with good nerves, more often with bad ones
        {
            int Count(float sanity, bool allowed) { var g = new Glimpse(7); int n = 0; for (float t = 0; t < 1800; t += .1f) if (g.Edge(.1f, sanity, allowed)) n++; return n; }
            int good = Count(90, true), uneasy = Count(70, true), bad = Count(15, true), held = Count(15, false);
            ok(good == 0 && held == 0 && uneasy >= 8 && bad > uneasy && bad <= 45, $"side sightings in half an hour: {good} calm, {uneasy} uneasy, {bad} frayed, {held} when not allowed");
            var side = Glimpse.SideEdge(70); ok(side > 48 && side < 56, "the side of a 70 degree picture is about 51 degrees out: " + side);
        }
        // the silence: background and music go, nothing that keeps you alive does
        {
            var mix = new SoundRules(); mix.Still(5); for (int i = 0; i < 20; i++) mix.Tick(.05f, false, false, 10);
            ok(mix.Gain(Cue.Ambience) < .02f && mix.Gain(Cue.Music) < .02f && !mix.Allow(Cue.PrivateScare), "the house goes quiet");
            ok(mix.Gain(Cue.Voice) == 1 && mix.Gain(Cue.Evidence) == 1 && mix.Gain(Cue.HuntWarning) == 1 && mix.Gain(Cue.GhostSteps) == 1 && mix.Gain(Cue.House) > .99f && mix.Gain(Cue.GhostNear) > .99f, "clues, voices, warnings and the house itself are still heard");
            mix.Break(); for (int i = 0; i < 40; i++) mix.Tick(.05f, false, false, 10); ok(mix.Gain(Cue.Ambience) > .9f && mix.Allow(Cue.PrivateScare), "and comes back when it's broken");
            mix.Still(999); mix.Still(float.NaN); for (float t = 0; t < 14; t += .1f) mix.Tick(.1f, false, false, 10); ok(mix.Gain(Cue.Ambience) > .9f, "a silence can't get stuck");
        }
        ok(Sensors.Loudness(Act.Overhead, 1, true) > 0 && Sensors.Loudness(Act.Still, 1, true) == 0, "the listening post hears steps overhead, not a silence");
    }
}
