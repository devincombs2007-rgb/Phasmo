using System;
using System.Globalization;

namespace Phasmo.Core
{
    /// <summary>Changes the host applies when starting the special contract.</summary>
    [Flags]
    public enum DailyTwist { None = 0, PowerOut = 1, FasterGhost = 2, MissingSpare = 4 }

    /// <summary>A special contract generated from the agreed calendar day number.</summary>
    public sealed class Daily
    {
        static readonly string[] farmCalls =
        {
            "The dog won't cross the drive. Something keeps opening the gate.",
            "There were boot tracks on the ceiling above the kitchen table.",
            "A voice under the cellar stairs asked me to turn its chair around."
        };
        static readonly string[] wardCalls =
        {
            "The bed wheels squeal in the hall every night at visiting time.",
            "The light outside the linen room spells a name when it flickers.",
            "Someone slid a discharge slip under a door we bricked up years ago."
        };
        static readonly Gear[] spares = { Gear.Candle, Gear.Salt, Gear.Smoke, Gear.Motion, Gear.Listener, Gear.Tripod };

        public int Day { get; }
        public MapInfo Map { get; }
        public int NightSeed { get; }
        public DailyTwist Twists { get; }
        public int GhostSpeedBonusPercent => (Twists & DailyTwist.FasterGhost) != 0 ? 20 : 0;
        public Gear? WithheldGear { get; }
        public int BonusPay { get; }
        public string Briefing { get; }

        Daily(int day, MapInfo map, int nightSeed, DailyTwist twists, Gear? withheldGear, string briefing)
        {
            Day = day;
            Map = map;
            NightSeed = nightSeed;
            Twists = twists;
            WithheldGear = withheldGear;
            BonusPay = 40 + ((twists & DailyTwist.PowerOut) != 0 ? 20 : 0)
                + ((twists & DailyTwist.FasterGhost) != 0 ? 35 : 0)
                + (withheldGear.HasValue ? 25 : 0);
            Briefing = briefing;
        }

        public static Daily For(int day)
        {
            uint state = unchecked((uint)day);
            var map = MapBook.At((int)(Next(ref state) % (uint)MapBook.All.Count));
            int night = 1 + (int)(Next(ref state) % (int.MaxValue - 1u));

            int first = (int)(Next(ref state) % 3);
            var twists = (DailyTwist)(1 << first);
            if (Next(ref state) % 2 == 0)
            {
                int second = (first + 1 + (int)(Next(ref state) % 2)) % 3;
                twists |= (DailyTwist)(1 << second);
            }

            Gear? gear = (twists & DailyTwist.MissingSpare) != 0
                ? spares[(int)(Next(ref state) % (uint)spares.Length)] : (Gear?)null;
            string[] calls = map.Id == MapBook.Farm ? farmCalls : wardCalls;
            string briefing = map.Id == MapBook.Farm || map.Id == MapBook.EastWard
                ? calls[(int)(Next(ref state) % (uint)calls.Length)]
                : "Dispatch still has someone breathing on the closed line. Go take a look.";
            return new Daily(day, map, night, twists, gear, briefing);
        }

        /// <summary>Index to disable in the van. Keep item IDs and at least one copy intact.</summary>
        public int WithheldSlot(Gear[] stock)
        {
            if (!WithheldGear.HasValue || stock == null) return -1;
            int last = Array.LastIndexOf(stock, WithheldGear.Value);
            return last > Array.IndexOf(stock, WithheldGear.Value) ? last : -1;
        }

        // Explicit unsigned arithmetic gives every runtime the same sequence.
        static uint Next(ref uint state)
        {
            unchecked
            {
                state += 0x9E3779B9u;
                uint x = state;
                x = (x ^ (x >> 16)) * 0x85EBCA6Bu;
                x = (x ^ (x >> 13)) * 0xC2B2AE35u;
                return x ^ (x >> 16);
            }
        }
    }

    /// <summary>Keeps one completion per day and counts consecutive completed days.</summary>
    public sealed class DailyStreak
    {
        public int LastDay { get; private set; }
        public int Count { get; private set; }

        // Returning true lets results grant the special payout once for that day.
        public bool Record(int day)
        {
            if (Count > 0 && day <= LastDay) return false;
            Count = Count > 0 && (long)day - LastDay == 1
                ? (int)Math.Min(int.MaxValue, Count + 1L) : 1;
            LastDay = day;
            return true;
        }

        public int ActiveOn(int day)
        {
            long gap = (long)day - LastDay;
            return gap == 0 || gap == 1 ? Count : 0;
        }

        public string Save() => Count == 0 ? "1" : FormattableString.Invariant($"1|{LastDay}|{Count}");

        public static DailyStreak Load(string saved)
        {
            if (saved == null || saved.Length > 24) return new DailyStreak();
            var fields = saved.Split('|');
            if (fields.Length != 3 || fields[0] != "1" ||
                !int.TryParse(fields[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int day) ||
                !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int count) ||
                count <= 0 || count > (long)day - int.MinValue + 1)
                return new DailyStreak();

            var streak = new DailyStreak { LastDay = day, Count = count };
            return streak.Save() == saved ? streak : new DailyStreak();
        }
    }
}
