using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    public enum Evidence { Surge, KillingCold, SpiritVoice, GraveScript, Handprints, DriftingLights }

    public class GhostType
    {
        public string Name, Lore, Strength, Weakness; public Evidence[] Clues;
        public float HuntAt = 50, Speed = 1.55f, SightSpeed = 1.95f, Hear = 7, Activity = 1, Drain = 1;
    }

    public static class GhostBook
    {
        public static readonly string[] EvidenceNames = { "Magnetic Surge", "Killing Cold", "Spirit Voice", "Grave Script", "Handprints", "Drifting Lights" };
        public static readonly string[] EvidenceHow = { "EMF reader hits 5", "Thermometer drops below freezing", "Answers you through the spirit radio", "Writes in the open book", "Glowing prints under the UV light", "Lights floating on the camcorder's night vision" };
        static GhostType T(string n, Evidence a, Evidence b, Evidence c, string lore, string s, string w) => new GhostType { Name = n, Clues = new[] { a, b, c }, Lore = lore, Strength = s, Weakness = w };
        public static readonly GhostType[] All = Make();
        static GhostType[] Make()
        {
            const Evidence S = Evidence.Surge, K = Evidence.KillingCold, V = Evidence.SpiritVoice, G = Evidence.GraveScript, H = Evidence.Handprints, L = Evidence.DriftingLights;
            var l = new List<GhostType> {
                T("Haint", S, V, G, "The common dead. Folks painted porch ceilings blue to keep these out.", "No special tricks, so it is hard to pick out.", "Salt stops it cold and ends a hunt sooner."),
                T("Wailer", V, K, H, "You hear her down the holler before somebody dies.", "Her cry drains your sanity twice as fast.", "She gives herself away. She cries far more than the others."),
                T("Coal Man", K, G, L, "He went down in the mine and never came up. He likes it dark.", "Fast when the power is off, and he goes for the fuse box.", "Slow and careful while the power is on."),
                T("Drowned", K, H, L, "It leaves wet floors in dry rooms.", "Very fast near running water.", "It keeps turning on taps, which points right to it."),
                T("Mourner", S, K, G, "It only wants to be left alone with its grief.", "Say its name and it can hunt at any time.", "Leave it be and it hardly ever hunts."),
                T("Crooked Man", S, H, L, "Too tall for the doorways. It walks bent.", "Terribly fast once it can see you.", "Painfully slow when it can't."),
                T("Listener", V, G, L, "It learned your voice before you came inside.", "Hears your mic from anywhere in the house while it hunts.", "It is nearly blind. Stay silent and it will pass you."),
                T("Hollow Child", V, H, L, "It thinks this is hide and seek.", "Hunts early, and it checks hiding places.", "It hums before every hunt."),
                T("Burned", S, K, V, "It still smells like the fire that took it.", "Every candle it blows out brings a hunt closer.", "It won't hunt near a lit candle."),
                T("Visitor", S, V, H, "It was never a person.", "It switches rooms and can lie to you.", "It can't stand being asked questions, so it shows itself more."),
                T("Borrower", V, G, H, "If you hear your friend call you from a dark room, look behind you first. They may be standing there.", "Steals your team's real voices and uses them to lure whoever is alone.", "It can only repeat. Ask it a question only your friend could answer.") };
            GhostType N(string n) => l.First(g => g.Name == n);
            N("Wailer").Drain = 2; N("Wailer").Activity = 1.25f;
            N("Coal Man").Speed = 1.35f; N("Coal Man").SightSpeed = 1.75f;
            N("Mourner").HuntAt = 30; N("Mourner").Activity = .75f;
            N("Crooked Man").Speed = .8f; N("Crooked Man").SightSpeed = 2.75f;
            N("Listener").Hear = 40; N("Listener").HuntAt = 55;
            N("Hollow Child").HuntAt = 65; N("Hollow Child").Speed = 1.6f; N("Visitor").Activity = 1.3f;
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
