using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>A place a job can be. Its layout is a file in Resources, written by a script in Tools.</summary>
    public sealed class MapInfo
    {
        public readonly int Id; public readonly string Name, Layout;
        /// <summary>What a job sheet says for where it is, and what the caller wrote.</summary>
        public readonly string[] Places, Calls;
        public MapInfo(int id, string name, string layout, string[] places, string[] calls) { Id = id; Name = name; Layout = layout; Places = places; Calls = calls; }
    }

    /// <summary>Every map, numbered as the network and the job board number them: only ever add to the end.</summary>
    public static class MapBook
    {
        public const int Farm = 0, EastWard = 1;
        public static readonly IReadOnlyList<MapInfo> All = new[]
        {
            new MapInfo(Farm, "The Farmhouse", "house", new string[0], new string[0]),
            new MapInfo(EastWard, "The East Ward", "Maps/ward",
                new[]
                {
                    "County Infirmary, East Ward", "Infirmary past the water tower",
                    "East Ward, end of Poor Farm Road", "The county home, side entrance"
                },
                // Short enough to read off a sheet of paper from across a barn.
                new[]
                {
                    "We padlocked the seclusion rooms. Something inside is still asking.",
                    "The call light for bed four comes on. There is no bulb in it.",
                    "I nursed there twenty years. Last night it rang my house for me.",
                    "Salvage crew left their tools and won't say why.",
                    "Somebody is running water in the baths. The county shut it off.",
                    "We moved every chart to town. One was back on the desk."
                })
        };
        public static MapInfo At(int i) => i >= 0 && i < All.Count ? All[i] : All[0];
    }
}
