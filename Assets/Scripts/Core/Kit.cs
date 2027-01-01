using System;

namespace Phasmo.Core
{
    // New gear goes on the end: the number is what travels over the network.
    public enum Gear { Emf, Thermometer, Radio, Uv, Camcorder, Book, Candle, Salt, Smoke, Ward, Photo, Lighter, Pills, Motion, Listener, Tripod, /* keepsakes, in CursedItem order: */ Plumb, Sifter, Spike, Bobbin, Gourd, /* found in the house, against what comes up through the floor: */ Cross, Flask }

    /// <summary>What every piece of gear is called and how it is handled.</summary>
    public static class GearBook
    {
        static readonly string[] Names = { "EMF reader", "Thermometer", "Spirit radio", "UV light", "Camcorder", "Ghost book", "Candle", "Salt", "Smoke bundle", "Ward", "Instant camera", "Lighter", "Nerve pills", "Motion sensor", "Listening post", "Watch camera", "Sinkhole plumb", "Ash sifter", "Supper spike", "Grave bobbin", "Hush gourd", "Iron cross", "Holy water" };
        static readonly string[] Verbs = { "switch", "switch", "switch", "switch", "switch", "open on the floor", "light", "pour", "burn", "set down", "take a picture", "strike", "swallow", "set down", "set down", "stand it up", "let it hang", "shake it out", "drive it in", "unwind it", "breathe into it", "raise or lower", "throw" };
        public static string Name(Gear g) => Names[(int)g];
        public static string Verb(Gear g) => Verbs[(int)g];
        /// <summary>Using it puts it down where you aim, switched on.</summary>
        public static bool Placed(Gear g) => g == Gear.Book || g == Gear.Ward || g == Gear.Motion || g == Gear.Listener || g == Gear.Tripod || g == Gear.Spike;
        public static bool NeedsFloor(Gear g) => Placed(g) || g == Gear.Salt;
        public static bool NeedsFlame(Gear g) => g == Gear.Candle || g == Gear.Smoke;
        /// <summary>Picking it back up switches it off, so it never stays "open" in a pocket.</summary>
        public static bool OffWhenTaken(Gear g) => Placed(g) || g == Gear.Cross || g == Gear.Candle || g == Gear.Lighter;
        /// <summary>Once used up it stays where it is.</summary>
        public static bool StaysWhenSpent(Gear g) => IsKeepsake(g) || g == Gear.Flask || g == Gear.Book || g == Gear.Salt || g == Gear.Smoke || g == Gear.Ward || g == Gear.Pills;
        /// <summary>Found in the house, not carried in the van.</summary>
        public static bool IsKeepsake(Gear g) => g >= Gear.Plumb && g <= Gear.Gourd;
        /// <summary>The iron cross and the holy water.</summary>
        public static bool IsHoly(Gear g) => g == Gear.Cross || g == Gear.Flask;
        public const float PillsGive = 35;

        /// <summary>
        /// What the van is stocked with. Item numbers go over the network, so the list never depends on the head
        /// count: someone who joins halfway must build exactly the same one.
        /// </summary>
        public static Gear[] Loadout()
        {
            return new[] {
                Gear.Emf, Gear.Thermometer, Gear.Radio, Gear.Uv, Gear.Camcorder, Gear.Book, Gear.Photo,
                Gear.Lighter, Gear.Lighter, Gear.Candle, Gear.Candle, Gear.Candle,
                Gear.Salt, Gear.Salt, Gear.Smoke, Gear.Smoke, Gear.Ward, Gear.Ward,
                Gear.Motion, Gear.Motion, Gear.Listener, Gear.Listener, Gear.Tripod, Gear.Tripod,
                Gear.Pills, Gear.Pills, Gear.Pills, Gear.Pills };
        }
    }
}
