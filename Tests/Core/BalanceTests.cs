using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class BalanceTests
{
    const int Nights = 20, Seconds = 720, Crew = 2, Hz = 8;

    // Many players repeat the same walks. Share their paths, never the ghost's state.
    sealed class Layout
    {
        public readonly House House;
        public readonly NavGrid Nav;
        public readonly HideSpot[] Spots;
        readonly Dictionary<(P, P), List<P>> routes = new();

        public Layout(string file)
        {
            House = JsonSerializer.Deserialize<House>(File.ReadAllText(file), new JsonSerializerOptions { IncludeFields = true });
            Nav = new NavGrid(House);
            Spots = GhostBrain.HideSpots(House);
        }

        public List<P> Route(P start, P goal)
        {
            if (routes.TryGetValue((start, goal), out var path)) return path;
            path = Nav.Path(start, goal);
            if (path.Count == 0) throw new InvalidOperationException($"No path from ({start.x}, {start.z}) to ({goal.x}, {goal.z})");
            routes.Add((start, goal), path);
            return path;
        }
    }

    public static void Run(Action<bool, string> ok)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "Assets"))) root = root.Parent;
        if (root == null) throw new DirectoryNotFoundException("Missing Assets");
        var maps = MapBook.All.Select(m => new Layout(Path.Combine(root.FullName, "Assets/Resources", m.Layout + ".json"))).ToArray();

        Console.WriteLine($"Balance: {Nights} nights each, up to {Seconds}s or a wipe. First hunt averages only nights with a start.");
        Console.WriteLine("Lethal = at least one death. Rare <=10%, frequent >=90% of all nights.");
        foreach (var terms in Difficulty.Presets)
        foreach (var ghost in GhostBook.All)
        {
            var label = $"{terms.Name} / {ghost.Name}";
            int hunts = 0, hunted = 0, deaths = 0, lethal = 0;
            double first = 0;
            // Match the same seeds, maps and hiding places across every pairing.
            var seeds = new Random(15);
            for (int night = 0; night < Nights; night++)
            {
                int seed = seeds.Next();
                var map = maps[night % maps.Length];
                int offset = night / maps.Length % map.Spots.Length;
                var brain = new GhostBrain(map.House, map.Nav, terms.ToRules(), seed, ghost);
                brain.Agree(terms, seed);
                var shown = brain.Shown.Clues;
                var matches = GhostBook.Possible(shown, Array.Empty<Evidence>());
                ok(shown.Distinct().Count() == ghost.Clues.Length - terms.HiddenEvidence &&
                    matches.Contains(ghost) && (terms.HiddenEvidence > 0 || matches.Count == 1),
                    $"{label} seed {seed} fits visible clues and is unique with all evidence");

                var result = Play(brain, terms, map, seed, offset);
                ok(result.hunts == 0 || result.first >= terms.SetupSeconds, $"{label} seed {seed} respects setup");
                ok(result.deaths == result.dead && result.deaths <= result.hunts, $"{label} seed {seed} kills agree with the crew");
                if (result.hunts > 0) { hunted++; first += result.first; }
                if (result.deaths > 0) lethal++;
                hunts += result.hunts;
                deaths += result.deaths;
            }
            // A quiet sample can be legitimate. Test eligibility separately before failing.
            ok(hunts > 0 || CanHunt(ghost, terms, maps[0]), label + " never hunted, even at zero sanity");
            string mean = hunted == 0 ? "-" : FormattableString.Invariant($"{first / hunted:F1}s");
            string flag = lethal * 10 <= Nights ? "rare" : lethal * 10 >= Nights * 9 ? "frequent" : "";
            string rate = FormattableString.Invariant($"{(double)hunts / Nights:F2}");
            Console.WriteLine($"  {label,-30} first {mean,6} ({hunted}/{Nights}), hunts {hunts} ({rate}/night), " +
                $"deaths {deaths}/{Nights * Crew}, lethal nights {lethal}/{Nights} {flag}");
        }
    }

    static bool CanHunt(GhostType ghost, Difficulty terms, Layout map)
    {
        var brain = new GhostBrain(map.House, map.Nav, terms.ToRules(), 42, ghost);
        brain.Agree(terms, 42);
        var senses = new Senses { PowerOn = terms.FuseStartsOn };
        senses.Souls.Add(new Soul { Inside = true, At = brain.Pos, Sanity = 0 });
        for (int i = 0; i < (terms.SetupSeconds + 600) * Hz; i++)
        {
            brain.Tick(1f / Hz, senses);
            if (brain.Events.Exists(e => e.Act == Act.StartHunt)) return true;
            brain.Events.Clear();
        }
        return false;
    }

    // Doors open, lights off. Walk between rooms, then head for separate hiding places
    // at the warning. Use the same place again if another hunt starts.
    static (int hunts, int deaths, int dead, float first) Play(GhostBrain brain, Difficulty terms, Layout map, int seed, int offset)
    {
        var rng = new Random(seed ^ 0x42A3);
        var senses = new Senses { PowerOn = terms.FuseStartsOn };
        var house = map.House;
        var spots = map.Spots;
        var entry = house.FrontDoor;
        var paths = new List<P>[Crew];
        var step = new int[Crew];
        for (int i = 0; i < Crew; i++)
        {
            senses.Souls.Add(new Soul { Id = i, At = new P(entry.x, entry.z + .6f), Inside = true, Sanity = brain.Rules.StartSanity });
            senses.Voices.Add(i);
        }

        int hunts = 0, deaths = 0;
        float first = 0;
        bool wasCalm = true;
        for (int tick = 0; tick < Seconds * Hz && deaths < Crew; tick++)
        {
            for (int i = 0; i < Crew; i++)
            {
                var me = senses.Souls[i];
                if (!me.Alive) continue;
                var spot = spots[(offset + i) % spots.Length];
                if (wasCalm != brain.Calm || brain.Calm && tick % (24 * Hz) == 0)
                {
                    if (me.Hidden) { me.At = spot.Front; me.Hidden = false; }
                    var goal = spot.Front;
                    if (brain.Calm)
                    {
                        var room = house.rooms[rng.Next(house.rooms.Length)];
                        goal = new P(room.CX, room.CZ);
                    }
                    paths[i] = map.Route(me.At, goal);
                    step[i] = 1;
                }
                if (step[i] < paths[i].Count) me.At = paths[i][step[i]++];
                else if (!brain.Calm) { me.Hidden = true; me.At = spot.At; }
            }
            wasCalm = brain.Calm;
            brain.Tick(1f / Hz, senses);
            foreach (var e in brain.Events)
            {
                if (e.Act == Act.StartHunt)
                {
                    if (hunts == 0) first = brain.Clock;
                    hunts++;
                }
                if (e.Act == Act.Kill) deaths++;
                if (e.Act == Act.PowerCut) senses.PowerOn = false;
            }
            brain.Events.Clear();
        }
        return (hunts, deaths, senses.Souls.Count(q => !q.Alive), first);
    }
}
