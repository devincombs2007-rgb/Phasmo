using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    public enum Evidence { Surge, KillingCold, SpiritVoice, GraveScript, Handprints, DriftingLights }

    /// <summary>What sort of thing it is, as the journal files it.</summary>
    public enum GhostKind { Ghost, Poltergeist, Demon }

    public class GhostType
    {
        public string Name, Lore, Strength, Weakness; public Evidence[] Clues;
        public float HuntAt = 50, Speed = 1.55f, SightSpeed = 1.95f, Hear = 7, Activity = 1, Drain = 1;
        /// <summary>Seconds to beat open a closed door, how readily it opens hiding places, how often it stops to listen.</summary>
        public float DoorTime = 1.6f, Search = .35f, Listens = 1;
        public GhostKind Kind;
        /// <summary>
        /// The model of what it really is. Only the ending may show it: while the case is open every ghost wears a body
        /// that says nothing about its type, or there would be nothing to work out.
        /// </summary>
        public string Body => "true_" + Name.ToLowerInvariant().Replace(' ', '_');
    }

    public static class GhostBook
    {
        public static readonly string[] EvidenceNames = { "Magnetic Surge", "Killing Cold", "Spirit Voice", "Grave Script", "Handprints", "Drifting Lights" };
        public static readonly string[] EvidenceHow = { "EMF reader hits 5", "Thermometer drops below freezing; watch your breath", "Answers the spirit radio, best in the dark", "Writes in the open book", "Glowing prints under the UV light", "Lights floating on the camcorder's night vision" };
        static GhostType T(string n, Evidence a, Evidence b, Evidence c, string lore, string s, string w) => new GhostType { Name = n, Clues = new[] { a, b, c }, Lore = lore, Strength = s, Weakness = w };
        public static readonly GhostType[] All = Make();
        static GhostType[] Make()
        {
            const Evidence S = Evidence.Surge, K = Evidence.KillingCold, V = Evidence.SpiritVoice, G = Evidence.GraveScript, H = Evidence.Handprints, L = Evidence.DriftingLights;
            var l = new List<GhostType> {
                T("Haint", S, V, G, "The common dead. Folks painted porch ceilings blue to keep these out.", "Knocks three times, like a neighbour. No other tricks.", "Salt stops it cold and ends a hunt sooner."),
                T("Wailer", V, K, H, "You hear her down the holler before somebody dies.", "Hear her cry and your sanity drains twice as fast. She shrieks as she hunts.", "All that noise tells you exactly where she is."),
                T("Coal Man", K, G, L, "He went down in the mine and never came up. He likes it dark.", "Puts lights out and goes for the fuse box. Fast in the dark. His chain clinks as he hunts.", "Slow while the power is on. He never turns a light on."),
                T("Drowned", K, H, L, "It leaves wet floors in dry rooms.", "Very fast where it has run the water.", "Wet footprints follow it everywhere."),
                T("Mourner", S, K, G, "It only wants to be left alone with its grief. It weeps even as it hunts.", "Say its name and every door slams. It can then hunt any time.", "Leave it be and it hardly ever hunts."),
                T("Crooked Man", S, H, L, "Too tall for the doorways. It walks bent.", "Terribly fast once it sees you. Claws the walls up high.", "Slow when it can't, and doorways hold it up. Shut them."),
                T("Listener", V, G, L, "It learned your voice before you came inside.", "Hears your mic anywhere. When its steps stop, it is listening.", "It is nearly blind. Stay silent and it will pass you."),
                T("Hollow Child", V, H, L, "It thinks this is hide and seek.", "Hunts early and remembers where you hid. Never hide twice.", "It hums before every hunt."),
                T("Burned", S, K, V, "It still smells like the fire that took it.", "Every candle it blows out brings a hunt closer. Scorches walls. Crackles as it hunts.", "It won't start a hunt near a lit candle."),
                T("Visitor", S, V, H, "It was never a person.", "Switches rooms, lies, and is suddenly elsewhere mid-hunt.", "It can't stand questions, so it shows itself more."),
                T("Echo", V, G, H, "If you hear your friend call you from a dark room, look behind you first. They may be standing there.", "Calls you in your friends' own voices, even while it hunts.", "It can only repeat. Never answer a voice you can't see."),
                T("Winter Widow", V, K, L, "She sat up for him the night of the big snow with the door wide open, and never got warm again.", "The cold walks with her. Whatever room she is in freezes, and the whole house loses its heat as the night goes on.", "Keep the power on. The warmth makes her slow."),
                T("Hurler", S, G, H, "Something threw the plates at supper and went right on throwing.", "Throws in fits, three at a time. Loose gear goes flying.", "A fit wears it out. It can't start a hunt for a while after."),
                T("Magpie", S, G, L, "It keeps what shines. Nobody has found where.", "Carries off what you set down and leaves it in some other room.", "It won't take what you're holding, or anything switched on."),
                T("Landlady", K, G, H, "She ran a boarding house and would not have a chair out of place. Or in it.", "Rearranges a room while nobody is looking. Chairs, beds and dressers turn round.", "She never moves a thing while you are there to see it."),
                T("Night Hag", S, K, L, "The old ones said never lie still in the dark, or she will sit on your chest.", "Your nerves go three times as fast when you stand still in the dark.", "Keep moving, or keep a light on, and she has little hold on you.") };
            GhostType N(string n) => l.First(g => g.Name == n);
            N("Wailer").Drain = 2; N("Wailer").Activity = 1.25f;
            N("Coal Man").Speed = 1.35f; N("Coal Man").SightSpeed = 1.75f;
            N("Mourner").HuntAt = 30; N("Mourner").Activity = .75f;
            N("Crooked Man").Speed = .8f; N("Crooked Man").SightSpeed = 2.75f;
            N("Listener").Hear = 40; N("Listener").HuntAt = 55;
            N("Hollow Child").HuntAt = 65; N("Hollow Child").Speed = 1.6f; N("Visitor").Activity = 1.3f;
            N("Coal Man").DoorTime = 2.2f; N("Coal Man").Search = .55f; N("Mourner").DoorTime = 2; N("Crooked Man").DoorTime = 2.9f; N("Listener").Listens = 2.6f; N("Listener").Search = .25f;
            N("Hollow Child").Search = .85f; N("Hollow Child").DoorTime = 1.4f; N("Visitor").DoorTime = .7f; N("Drowned").DoorTime = 1.8f; N("Winter Widow").Speed = 1.5f;
            N("Hurler").Activity = 1.35f; N("Magpie").Activity = 1.15f; N("Landlady").Speed = 1.4f; N("Landlady").HuntAt = 45; N("Night Hag").HuntAt = 60;
            foreach (var n in new[] { "Crooked Man", "Listener", "Visitor", "Night Hag" }) N(n).Kind = GhostKind.Demon;
            foreach (var n in new[] { "Hurler", "Magpie", "Landlady" }) N(n).Kind = GhostKind.Poltergeist;
            return l.ToArray();
        }
        /// <summary>Which ghosts are still possible given what was found and ruled out.</summary>
        public static List<GhostType> Possible(IEnumerable<Evidence> found, IEnumerable<Evidence> ruledOut) =>
            All.Where(g => found.All(e => g.Clues.Contains(e)) && !ruledOut.Any(e => g.Clues.Contains(e))).ToList();
    }

    public class GhostIdentity
    {
        public string First, Last, Death; public int Age, YearsDead; public bool Woman;
        public string Full => First + " " + Last;
        static readonly string[] W = { "Mary", "Ada", "Ruth", "Clara", "Edith", "Nora" }, M = { "Silas", "Amos", "Walter", "Jesse", "Caleb", "Virgil" }, L = { "Hollis", "Combes", "Tackett", "Mercer", "Boone", "Whitlock" }, D = { "fire", "water", "sickness", "murder", "hunger" };
        public static IEnumerable<string> AllFirst => W.Concat(M); public static IEnumerable<string> AllLast => L;
        public GhostIdentity(Random r) { Woman = r.Next(2) == 0; var f = Woman ? W : M; First = f[r.Next(f.Length)]; Last = L[r.Next(L.Length)]; Age = new[] { 7, 19, 34, 61, 80 }[r.Next(5)]; YearsDead = new[] { 10, 50, 100 }[r.Next(3)]; Death = D[r.Next(D.Length)]; }
    }
}
