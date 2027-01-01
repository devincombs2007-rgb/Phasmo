using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>Where a keepsake waits in the house: which one, and where it is set down.</summary>
    public struct Keepsake { public CursedItem Item; public float X, Y, Z, Yaw; }

    /// <summary>
    /// Everything about one job that every machine can work out from the job's seed and the host's choices: the night's
    /// weather, which signs are held back, which keepsakes are in the house, and the gear the van carries.
    /// </summary>
    public static class JobSetup
    {
        public const int KeepsakesPerJob = 2, Tools = 10;

        // ---------- the night ----------
        static int NightSeed(int seed) => unchecked(seed * 31 + 0x3EA7);
        /// <summary>A fresh copy of the job's weather. The host runs it; everyone starts from the same sky.</summary>
        public static Weather Sky(int seed) => new Weather(new Random(NightSeed(seed)));
        public static WeatherKind Forecast(int seed) => Sky(seed).Kind;
        public static string Name(WeatherKind kind) => kind switch
        {
            WeatherKind.Fog => "Fog", WeatherKind.Rain => "Rain", WeatherKind.Thunderstorm => "Thunderstorm",
            WeatherKind.HardFreeze => "Snow, hard freeze", WeatherKind.Wind => "High wind", WeatherKind.RedSky => "Red sky", _ => "Clear"
        };

        /// <summary>Ground covered by a roof: the house, its porch and the barn. No rain falls here.</summary>
        public static bool Roofed(float x, float z) =>
            x > -.6f && x < 14.6f && z > -1 && z < 12 || x > 6 && x < 8 && z >= 12 && z < 15.5f || x > 3 && x < 11 && z > -2.95f && z <= -1 || x > -20 && x < -11 && z > -3 && z < 10;

        /// <summary>The same for a map that says where its own roofs are.</summary>
        public static bool Roofed(House h, float x, float z) => h.roofs == null || h.roofs.Length == 0 ? Roofed(x, z) : h.Roof(x, z);

        // ---------- the difficulty ----------
        public static Difficulty Terms(int index) => Difficulty.Presets[Math.Clamp(index, 0, Difficulty.Presets.Count - 1)];
        public static int Index(Difficulty d)
        {
            for (int i = 0; i < Difficulty.Presets.Count; i++) if (Difficulty.Presets[i] == d) return i;
            return 1;
        }
        /// <summary>The signs this ghost keeps to itself tonight.</summary>
        public static Evidence[] Withheld(GhostType ghost, int count, int seed)
        {
            var clues = (Evidence[])ghost.Clues.Clone(); var rng = new Random(unchecked(seed * 17 + 0x51DE));
            for (int i = clues.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); (clues[i], clues[j]) = (clues[j], clues[i]); }
            return clues.Take(Math.Clamp(count, 0, clues.Length)).ToArray();
        }

        // ---------- the keepsakes ----------
        // Flat places at hand height, clear of the four notes.
        static readonly (float x, float y, float z)[] spots =
        {
            (3.3f, .775f, 8.3f), (2.65f, .455f, 2.55f), (9.05f, .95f, .35f), (13.65f, .625f, .45f),
            (.4f, .925f, 7.3f), (6.25f, .805f, 5.35f), (9.05f, .46f, 10.6f), (.4f, .91f, 1.4f)
        };
        public static IReadOnlyList<Keepsake> Spots => spots.Select(s => new Keepsake { X = s.x, Y = s.y, Z = s.z }).ToList();
        public static Keepsake[] Keepsakes(int seed) => Keepsakes(seed, null);
        /// <summary>The same two, set down on this map's own shelves when it lists any.</summary>
        public static Keepsake[] Keepsakes(int seed, House map)
        {
            var spots = map?.keeps != null && map.keeps.Length > 0 ? map.keeps.Select(k => (x: k.x, y: k.y, z: k.z)).ToArray() : JobSetup.spots;
            var rng = new Random(unchecked(seed * 13 + 0xC0FE));
            var items = Enumerable.Range(0, Enum.GetValues(typeof(CursedItem)).Length).OrderBy(_ => rng.Next()).ToList();
            var places = Enumerable.Range(0, spots.Length).OrderBy(_ => rng.Next()).ToList();
            var all = new Keepsake[KeepsakesPerJob];
            for (int i = 0; i < all.Length; i++)
            {
                var s = spots[places[i]];
                all[i] = new Keepsake { Item = (CursedItem)items[i], X = s.x, Y = s.y, Z = s.z, Yaw = rng.Next(360) };
            }
            return all;
        }

        // ---------- what waits against the demon ----------
        /// <summary>The iron cross and the holy water sit on two more of the keepsake shelves (X,Y,Z), never a taken one.</summary>
        public static (Keepsake cross, Keepsake water) Wards(int seed, House map)
        {
            var all = map?.keeps != null && map.keeps.Length > 0 ? map.keeps.Select(k => (x: k.x, y: k.y, z: k.z)).ToArray() : spots;
            var taken = Keepsakes(seed, map); var rng = new Random(unchecked(seed * 19 + 0x1407));
            var free = all.Where(s => !taken.Any(t => t.X == s.x && t.Z == s.z)).OrderBy(_ => rng.Next()).ToArray();
            Keepsake At(int i) { var s = free[i % free.Length]; return new Keepsake { X = s.x, Y = s.y, Z = s.z }; }
            return (At(0), At(1));
        }
        /// <summary>The spirit board lies on the floor of a room picked by the job.</summary>
        public static P BoardSpot(int seed, House map, NavGrid nav)
        {
            var rng = new Random(unchecked(seed * 23 + 0xB0A2)); var rooms = map.rooms.Where(r => !r.passage && r.name != "Hallway" && !map.Passage(r)).ToArray();
            for (int tries = 0; tries < 200; tries++)
            {
                var r = rooms[rng.Next(rooms.Length)]; var p = new P(r.x0 + .6f + (float)rng.NextDouble() * Math.Max(0, r.x1 - r.x0 - 1.2f), r.z0 + .6f + (float)rng.NextDouble() * Math.Max(0, r.z1 - r.z0 - 1.2f));
                bool clear = true; for (float dx = -.35f; dx <= .35f; dx += .35f) for (float dz = -.35f; dz <= .35f; dz += .35f) clear &= nav.Walkable(new P(p.x + dx, p.z + dz));
                if (clear && P.Dist(p, new P(map.ritualX, map.ritualZ)) > 2.6f) return p;
            }
            return nav.Nearest(new P(rooms[0].CX, rooms[0].CZ));
        }

        // ---------- the van's gear ----------
        public static int[] Kit(Career career)
        {
            var tiers = new int[Tools];
            for (int i = 0; i < Tools; i++) tiers[i] = career?.Owned((CareerTool)i) ?? 1;
            return tiers;
        }
        public static string PackKit(int[] tiers) => new string(Enumerable.Range(0, Tools).Select(i => (char)('0' + Tier(tiers, i))).ToArray());
        /// <summary>Reads what another machine sent. Anything odd counts as the starting gear.</summary>
        public static int[] ReadKit(string packed)
        {
            var tiers = new int[Tools];
            for (int i = 0; i < Tools; i++) tiers[i] = packed != null && packed.Length == Tools && packed[i] >= '1' && packed[i] <= '3' ? packed[i] - '0' : 1;
            return tiers;
        }
        /// <summary>The van carries the best of each tool anyone on the crew owns.</summary>
        public static int[] Best(IEnumerable<int[]> kits)
        {
            var best = ReadKit(null);
            foreach (var kit in kits) for (int i = 0; i < Tools; i++) best[i] = Math.Max(best[i], Tier(kit, i));
            return best;
        }
        static int Tier(int[] tiers, int i) => tiers != null && i < tiers.Length ? Math.Clamp(tiers[i], 1, 3) : 1;
        /// <summary>What a tool's tier is worth, in the unit Career lists for it.</summary>
        public static float Reach(int[] tiers, CareerTool tool) => Career.Offer(tool, Tier(tiers, (int)tool)).Value;
    }
}
