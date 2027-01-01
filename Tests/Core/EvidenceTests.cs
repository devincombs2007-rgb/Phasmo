using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

/// <summary>Every ghost can be named with nothing but the gear: one investigator walks the house, reads what the tools would
/// show from where they stand, and must end up with exactly that ghost's clues.</summary>
static class EvidenceTests
{
    public static void Run(Action<bool, string> ok)
    {
        // the reader itself
        ok(Gauges.Emf(5, 1.6f, 3.2f) == 5 && Gauges.Emf(5, 0, 3.2f) == 5 && Gauges.Emf(5, 3.3f, 3.2f) == 0 && Gauges.Emf(0, 0, 3.2f) == 0, "a surge reads in full where it happened and not at all out of range");
        { int last = 5; bool falls = true; for (float d = 0; d <= 3.2f; d += .1f) { int v = Gauges.Emf(5, d, 3.2f); falls &= v <= last && v >= 1; last = v; } ok(falls && last == 1, "the reading only falls with distance"); }

        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var house = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(house);

        Wards(ok, house, nav);

        misplaced = flips = 0;
        // Standard terms, then the hardest ones, which may hold a clue back.
        foreach (var terms in new[] { -1, Difficulty.Presets.Count - 1 })
            foreach (var type in GhostBook.All)
            {
                string wrong = null; float slowest = 0;
                for (int seed = 1; seed <= 6 && wrong == null; seed++)
                {
                    var b = new GhostBrain(house, nav, Rules.All[1], seed, type); if (terms >= 0) b.Agree(Difficulty.Presets[terms], seed);
                    var want = new HashSet<Evidence>(type.Clues.Where(b.Has)); float t = Investigate(b, house, nav, seed, want, out var got); slowest = Math.Max(slowest, t);
                    if (!got.SetEquals(want)) wrong = $"seed {seed} read {string.Join(",", got)} wanted {string.Join(",", want)}";
                    else if (!GhostBook.Possible(got, new Evidence[0]).Contains(type) || terms < 0 && GhostBook.Possible(got, new Evidence[0]).Count != 1) wrong = $"seed {seed} does not come down to it";
                }
                ok(wrong == null, $"{type.Name} is identifiable with the gear ({(terms < 0 ? "standard" : "hardest terms")}): {wrong}");
                if (terms < 0) ok(slowest < 600, $"{type.Name} gives everything up inside ten minutes ({(slowest > 9000 ? "never" : slowest.ToString("0") + "s")})");
            }
        ok(flips > 0 && misplaced == 0, $"a flipped light surges at its own switch ({misplaced} of {flips} did not)");
    }

    static void Wards(Action<bool, string> ok, House house, NavGrid nav)
    {
        // The Borrower's trap is a hunt like any other: a ward beside its bait stops it.
        foreach (bool ward in new[] { false, true })
        {
            int traps = 0, hunts = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var b = new GhostBrain(house, nav, Rules.All[1], seed, GhostBook.All.First(g => g.Name == "Borrower"));
                var me = new Soul { Id = 0, At = new P(7, 2), Inside = true }; var s = new Senses { Voices = new List<int> { 0 }, Closed = d => false, Lit = r => false }; s.Souls.Add(me);
                bool sprung = false; P bait = me.At; bool called = false;
                for (float t = 0; t < 400 && !sprung; t += .2f)
                {
                    me.Sanity = 100; b.Tick(.2f, s);
                    foreach (var e in b.Events) { if (e.Act == Act.Lure && e.Word != "trap") { bait = e.At; called = true; } if (e.Act == Act.Lure && e.Word == "trap") sprung = true; if (e.Act == Act.WarnHunt && sprung) hunts++; }
                    b.Events.Clear();
                    if (called) { me.At = bait; if (ward) { s.Wards.Clear(); s.Wards.Add(bait); } }
                }
                if (sprung) traps++;
            }
            ok(traps > 0 && hunts == (ward ? 0 : traps), $"{(ward ? "a ward stops" : "without a ward there is")} the Borrower's trap ({hunts} hunts from {traps} traps)");
        }
    }

    /// <summary>Returns when the last expected clue was read, and everything the tools ever showed.</summary>
    static int flips, misplaced;
    static float Investigate(GhostBrain b, House house, NavGrid nav, int seed, HashSet<Evidence> want, out HashSet<Evidence> got)
    {
        const float Dt = .2f, Speed = 2;
        var found = got = new HashSet<Evidence>(); float done = float.MaxValue;
        var home = nav.Nearest(new P(b.Lair.CX, b.Lair.CZ));
        var me = new Soul { Id = 0, At = home, Inside = true, Radio = true, Gear = true };
        var s = new Senses { BookNear = true, Book = home, Voices = new List<int> { 0 }, Closed = d => false, Lit = r => false }; s.Souls.Add(me);
        var path = new List<P>(); int next = 0; P goal = home; float goalAge = 99, ask = 0; int asked = 0; float shown = 15, repath = 0;
        var prints = new List<(P at, float until)>();
        for (float t = 0; t < 900; t += Dt)
        {
            me.Sanity = 100; me.Alive = true; me.Hidden = b.Mood == Mood.Hunting || b.Mood == Mood.Warning;   // this is about reading the house, not surviving it
            // Some homes give it few doors to touch. Five minutes with no print and a player lays salt in the cold room.
            if (t > 300 && s.Salt.Count == 0 && want.Contains(Evidence.Handprints) && !found.Contains(Evidence.Handprints)) s.Salt.Add(home);
            if ((ask -= Dt) <= 0) { ask = 7; b.Hear(asked++ % 3 == 2 ? "write something in the book" : "where are you", 0, s); }
            b.Tick(Dt, s); goalAge += Dt;
            foreach (var e in b.Events)
            {
                if (e.Act == Act.Speak) found.Add(Evidence.SpiritVoice);
                if (e.Act == Act.Writing) found.Add(Evidence.GraveScript);
                if (e.Act == Act.Handprint || e.Act == Act.SaltStep && e.Clue) prints.Add((e.At, t + 60));
                if (e.Act == Act.LightFlip) { flips++; if (!house.lights.Any(l => l.room == e.Word && l.sx == e.At.x && l.sz == e.At.z)) misplaced++; }
                // Go and look at whatever just happened, as a player would.
                if (e.Act == Act.Handprint || e.Act == Act.DoorMove || e.Act == Act.LightFlip || e.Act == Act.LightOut || e.Act == Act.Throw || e.Act == Act.Writing || e.Act == Act.TapOn || e.Act == Act.Speak) { goal = e.At; goalAge = 0; repath = 0; }
            }
            b.Events.Clear();
            // Nothing new for a while: back to the cold room, or on to where the ghost has gone.
            if (goalAge > 14) { goal = Math.Floor(t / 45) % 3 == 2 ? b.Pos : home; }
            if ((repath -= Dt) <= 0) { repath = 1.5f; path = nav.Path(me.At, nav.Nearest(goal)); next = 0; }
            for (float left = Speed * Dt; next < path.Count && left > 0;) { float d = P.Dist(me.At, path[next]); if (d <= left) { me.At = path[next++]; left -= d; } else { me.At = new P(me.At.x + (path[next].x - me.At.x) * left / d, me.At.z + (path[next].z - me.At.z) * left / d); left = 0; } }
            // The reader is held out in front, not stood on the spot.
            if (b.Emf(new P(me.At.x + .4f, me.At.z + .2f)) == 5) found.Add(Evidence.Surge);
            shown += (b.Temperature(me.At, true) - shown) * Math.Min(1, Dt * .5f); if (shown < 0) found.Add(Evidence.KillingCold);
            foreach (var p in prints) if (t < p.until && P.Dist(me.At, p.at) < 2.6f) found.Add(Evidence.Handprints);
            // Orbs are drawn by each player's own machine from this same question, in the lair, in night vision.
            if (b.Has(Evidence.DriftingLights) && house.RoomAt(me.At.x, me.At.z) == b.Lair) found.Add(Evidence.DriftingLights);
            if (done == float.MaxValue && want.IsSubsetOf(found)) done = t;
        }
        return done;
    }
}
