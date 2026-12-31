using System;
using System.Collections.Generic;
using System.Globalization;

namespace Phasmo.Core
{
    /// <summary>Shop slots in the same order as the truck's Gear enum.</summary>
    public enum CareerTool { Emf, Thermometer, Radio, Uv, Camcorder, Book, Candle, Salt, Smoke, Ward }

    /// <summary>Permanent milestones earned from contract totals and owned gear.</summary>
    public enum CareerAward { FirstMatch, TenSafeReturns, OddJobRegular, FullRoll, StockedTruck }

    /// <summary>One investigator's pay, experience, lifetime records and permanent upgrades.</summary>
    public sealed class Career
    {
        // Tier one matches the starting equipment. The last two columns set tier two's level and price.
        static readonly (string stat, float first, float second, float third, int level, int price)[] tools =
        {
            ("Surge range (m)",         3.2f, 4,    5,    2, 150),
            ("Response rate (1/s)",      .5f, 1,    2,    2, 140),
            ("Answer display (s)",      5,    8,   12,    3, 160),
            ("Print scan range (m)",    2.6f, 3.2f, 4,    3, 180),
            ("Filming range (m)",      13,   16,   20,    4, 220),
            ("Writing range (m)",       3.5f, 4,    5,    4, 200),
            ("Calm radius (m)",         2.5f, 3,    4,    5, 190),
            ("Step radius (m)",          .5f,  .7f, 1,    5, 180),
            ("Hunt blindness (s)",      6,    7,    9,    6, 250),
            ("Protection radius (m)",   3.2f, 3.8f, 4.5f, 7, 300)
        };

        readonly int[] tiers = new int[tools.Length];

        public Career() { Array.Fill(tiers, 1); }

        public long Cash { get; private set; }
        public long Earned { get; private set; }
        public long Xp { get; private set; }
        public long Contracts { get; private set; }
        public long Correct { get; private set; }
        public long Deaths { get; private set; }
        public long SideJobs { get; private set; }
        public long Photos { get; private set; }
        public int Level => 1 + (int)Math.Min(49, Xp / 250);

        /// <summary>Settle once per contract. Photos is a count. Album cash replaces the flat photo fee.
        /// Board bonus and completed objectives are added once, outside the ghost pay multiplier.</summary>
        public (int Cash, int Xp) Finish(bool correct, bool died, IReadOnlyList<Objective> goals,
            int photos, float multiplier = 1, int? albumCash = null, int boardCash = 0)
        {
            if (Contracts >= int.MaxValue) return default;
            float pay = float.IsNaN(multiplier) || float.IsInfinity(multiplier)
                ? 1 : Math.Clamp(multiplier, .1f, 10f);
            int cash = correct ? (int)(120 * pay) : 25;
            int xp = correct ? (int)(100 * pay) : 20;
            if (died) cash /= 2; // Completed side work still pays in full.

            for (int i = 0; goals != null && i < goals.Count && i < 3; i++)
            {
                var job = goals[i];
                if (job == null || !job.Done) continue;
                SideJobs++;
                cash += Math.Clamp(job.Reward, 0, 100);
                xp += 25;
            }
            photos = Math.Max(0, photos);
            int prints = Math.Min(10, photos);
            cash += Math.Clamp(albumCash ?? prints * 12, 0, 10000) + Math.Clamp(boardCash, 0, 10000);
            xp += prints * 8;
            if (died) xp /= 2;

            Contracts++;
            if (correct) Correct++;
            if (died) Deaths++;
            Photos += photos;
            Earned += cash;
            Cash += cash;
            Xp += xp;
            return (cash, xp);
        }

        public static (string Stat, float Value, int Level, int Price) Offer(CareerTool tool, int tier)
        {
            if ((uint)tool >= tools.Length) return default;
            var row = tools[(int)tool];
            return tier switch
            {
                1 => (row.stat, row.first, 1, 0),
                2 => (row.stat, row.second, row.level, row.price),
                3 => (row.stat, row.third, row.level + 8, row.price * 3),
                _ => default
            };
        }

        public int Owned(CareerTool tool) => (uint)tool < tiers.Length ? tiers[(int)tool] : 0;

        public bool CanBuy(CareerTool tool, int tier)
        {
            var offer = Offer(tool, tier);
            return offer.Level > 0 && Level >= offer.Level && tier == Owned(tool) + 1 && Cash >= offer.Price;
        }

        public bool Buy(CareerTool tool, int tier)
        {
            if (!CanBuy(tool, tier)) return false;
            Cash -= Offer(tool, tier).Price;
            tiers[(int)tool] = tier;
            return true;
        }

        public bool Has(CareerAward award)
        {
            switch (award)
            {
                case CareerAward.FirstMatch: return Correct > 0;
                case CareerAward.TenSafeReturns: return Contracts - Deaths >= 10;
                case CareerAward.OddJobRegular: return SideJobs >= 25;
                case CareerAward.FullRoll: return Photos >= 36;
                case CareerAward.StockedTruck:
                    foreach (int tier in tiers) if (tier < 3) return false;
                    return true;
                default: return false;
            }
        }

        // Version 1. Rebuild cash from lifetime earnings and purchases on load.
        public string Save()
        {
            var gear = new char[tiers.Length];
            for (int i = 0; i < tiers.Length; i++) gear[i] = (char)('0' + tiers[i]);
            string body = FormattableString.Invariant($"1|{Contracts}|{Correct}|{Deaths}|{SideJobs}|{Photos}|{Earned}|{Xp}|{new string(gear)}");
            uint check = 2166136261;
            foreach (char c in body) check = unchecked((check ^ c) * 16777619);
            return body + "|" + check.ToString("X8", CultureInfo.InvariantCulture);
        }

        public static Career Load(string saved)
        {
            if (string.IsNullOrEmpty(saved) || saved.Length > 180) return new Career();
            var fields = saved.Split('|');
            if (fields.Length != 10 || fields[0] != "1" || fields[8].Length != tools.Length)
                return new Career();

            bool Read(int field, long max, out long n) =>
                long.TryParse(fields[field], NumberStyles.None, CultureInfo.InvariantCulture, out n) && n <= max;
            if (!Read(1, int.MaxValue, out long jobs) || !Read(2, jobs, out long correct) ||
                !Read(3, jobs, out long deaths) || !Read(4, jobs * 3, out long side) ||
                !Read(5, jobs * int.MaxValue, out long photos) || !Read(6, jobs * 21500, out long earned) ||
                !Read(7, jobs * 1155, out long xp)) return new Career();

            var career = new Career
            {
                Contracts = jobs, Correct = correct, Deaths = deaths, SideJobs = side,
                Photos = photos, Earned = earned, Cash = earned, Xp = xp
            };
            for (int i = 0; i < tools.Length; i++)
            {
                int tier = fields[8][i] - '0';
                if (tier < 1 || tier > 3) return new Career();
                for (int t = 2; t <= tier; t++)
                    if (!career.Buy((CareerTool)i, t)) return new Career();
            }
            // Exact comparison verifies the checksum and rejects noncanonical fields and trailing junk.
            return career.Save() == saved ? career : new Career();
        }
    }
}
