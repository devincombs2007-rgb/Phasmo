using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    // Sent over the network by number: only ever add to the end.
    public enum BoardAsk { Other, AreYouHere, Name, HowDied, HowOld, HowLong, Where, Want, Hurt, Demon, Show, House, Alone, Dead, Goodbye }

    /// <summary>What the planchette spells, and how much that question pulled the door open.</summary>
    public struct BoardAnswer { public BoardAsk Ask; public string Word; public float Opened; public bool Refused, Closed; }

    /// <summary>
    /// The spirit board. It answers truthfully about the house's ghost, and every question opens something a little
    /// further. Say goodbye before the last finger leaves the planchette. At the very top, what comes through is not
    /// the ghost.
    /// </summary>
    public class Ouija
    {
        public const float Full = 100, Unsaid = 40, Refuses = 75, Reach = 1.5f;
        public static readonly float[] Warnings = { 30, 60, 85 };
        public static readonly string[] Questions = { "Is anyone there?", "What is your name?", "Where are you?", "How did you die?", "How old are you?", "What do you want?", "Is this your house?", "Are you a demon?", "Show yourself", "Goodbye" };
        /// <summary>Things only the board listens for, added to what the speech recognizer can hear.</summary>
        public static readonly string[] Spoken = { "goodbye", "good bye", "ashmaw", "is there a demon", "who is below", "what is below", "are you from hell" };

        /// <summary>How far the door stands open, 0 to 100.</summary>
        public float Open; public int Asked; bool refused;
        public readonly List<int> Sitters = new List<int>();
        readonly Random rng;
        public Ouija(int seed) => rng = new Random(seed ^ 0x0BB0);

        public static int Stage(float open) => open >= Full ? 4 : open >= Warnings[2] ? 3 : open >= Warnings[1] ? 2 : open >= Warnings[0] ? 1 : 0;

        public bool Sit(int id) { if (Sitters.Contains(id) || Sitters.Count >= 4) return false; Sitters.Add(id); return true; }
        /// <summary>A finger leaves. True when it was the last one and nobody had said goodbye.</summary>
        public bool Lift(int id)
        {
            if (!Sitters.Remove(id) || Sitters.Count > 0 || Asked == 0) return false;
            Asked = 0; Open = Math.Min(Full, Open + Unsaid); return true;
        }

        public static BoardAsk Read(string said, GhostIdentity who = null)
        {
            var s = " " + Speech.Clean(said) + " ";
            if (s.Contains(" goodbye ") || s.Contains(" good bye ") || s.Contains(" bye ")) return BoardAsk.Goodbye;
            if (s.Contains(" demon ") || s.Contains(" devil ") || s.Contains(" hell ") || s.Contains(" ashmaw ") || s.Contains(" below ")) return BoardAsk.Demon;
            switch (Speech.Understand(said, who).Intent)
            {
                case Intent.AreYouHere: case Intent.Hello: return BoardAsk.AreYouHere;
                case Intent.WhoAreYou: case Intent.Name: return BoardAsk.Name;
                case Intent.HowDied: return BoardAsk.HowDied;
                case Intent.HowOld: return BoardAsk.HowOld;
                case Intent.HowLongDead: return BoardAsk.HowLong;
                case Intent.WhereAreYou: return BoardAsk.Where;
                case Intent.WhatDoYouWant: return BoardAsk.Want;
                case Intent.HurtUs: case Intent.Taunt: return BoardAsk.Hurt;
                case Intent.ShowYourself: case Intent.GiveSign: return BoardAsk.Show;
                case Intent.ThisYourHouse: return BoardAsk.House;
                case Intent.Alone: return BoardAsk.Alone;
                case Intent.AreYouDead: return BoardAsk.Dead;
                default: return BoardAsk.Other;
            }
        }

        static float Pull(BoardAsk a) => a switch { BoardAsk.Demon => 35, BoardAsk.Name => 22, BoardAsk.Show => 25, BoardAsk.Hurt => 22, BoardAsk.Where => 18, _ => 10 };

        /// <summary>The host asks the board. room: where the ghost really is. Null when there is nothing under the fingers.</summary>
        public BoardAnswer? Ask(string said, int by, GhostIdentity who, string room)
        {
            if (!Sitters.Contains(by)) return null;
            var ask = Read(said, who);
            if (ask == BoardAsk.Goodbye) return Goodbye();
            Asked++; float add = Pull(ask) + rng.Next(-2, 5); float before = Open; Open = Math.Min(Full, Open + add);
            return new BoardAnswer { Ask = ask, Opened = Open - before, Word = Spell(ask, who, room, before) };
        }

        BoardAnswer Goodbye()
        {
            // Wide open, it will not be dismissed the first time.
            if (Open >= Refuses && !refused) { refused = true; return new BoardAnswer { Ask = BoardAsk.Goodbye, Word = "NO", Refused = true }; }
            refused = false; Asked = 0; Open *= .5f; return new BoardAnswer { Ask = BoardAsk.Goodbye, Word = "GOODBYE", Closed = true };
        }

        string Pick(params string[] o) => o[rng.Next(o.Length)];
        string Spell(BoardAsk ask, GhostIdentity who, string room, float open)
        {
            if (open >= Warnings[1] && rng.Next(100) < (open >= Warnings[2] ? 75 : 40)) return Pick("BELOW", "SOON", "LET ME IN", "ASHMAW", "HUNGRY", "DOOR");
            switch (ask)
            {
                case BoardAsk.AreYouHere: return "YES";
                case BoardAsk.Name: return who.First.ToUpperInvariant();
                case BoardAsk.HowDied: return who.Death.ToUpperInvariant();
                case BoardAsk.HowOld: return who.Age.ToString();
                case BoardAsk.HowLong: return who.YearsDead.ToString();
                case BoardAsk.Where: return string.IsNullOrEmpty(room) ? "HERE" : Letters(room);
                case BoardAsk.Want: return Pick("LEAVE", "REST", "YOU", "BLOOD");
                case BoardAsk.Hurt: return Pick("YES", "SOON", "RUN");
                case BoardAsk.Demon: return open >= Warnings[0] ? Pick("BELOW", "ASHMAW") : Pick("NOT ME", "DO NOT");
                case BoardAsk.Show: return Pick("LOOK", "SOON", "BEHIND");
                case BoardAsk.House: return Pick("MINE", "YES");
                case BoardAsk.Alone: return Pick("NO", "NEVER");
                case BoardAsk.Dead: return "YES";
                default: return Pick("NO", "YES", "COLD");
            }
        }
        /// <summary>Only what the board has on it.</summary>
        public static string Letters(string s) => new string(s.ToUpperInvariant().Where(c => c >= 'A' && c <= 'Z' || c == ' ' || c >= '0' && c <= '9').ToArray());

        /// <summary>
        /// Where a mark is on the board, -1..1 across and -1..1 up: the letters in two arcs, numbers under them, YES and NO
        /// in the top corners, GOODBYE at the bottom. The board's texture and its planchette both use this.
        /// </summary>
        public static (float x, float y) Mark(string mark)
        {
            if (mark == "YES") return (-.62f, .68f);
            if (mark == "NO") return (.62f, .68f);
            if (mark == "GOODBYE") return (0, -.78f);
            if (mark.Length != 1) return (0, 0);
            char c = mark[0];
            if (c >= 'A' && c <= 'Z')
            {
                int i = c - 'A', row = i / 13, col = i % 13; float u = (col - 6) / 6f;
                return (u * .82f, (row == 0 ? .36f : .02f) - u * u * .24f);
            }
            if (c >= '0' && c <= '9') { int n = c == '0' ? 9 : c - '1'; return ((n - 4.5f) / 4.5f * .62f, -.48f); }
            return (0, -.15f);
        }
        /// <summary>The stops the planchette makes to spell an answer.</summary>
        public static List<string> Stops(string word)
        {
            if (word == "YES" || word == "NO" || word == "GOODBYE") return new List<string> { word };
            return word.Where(c => c != ' ').Select(c => c.ToString()).ToList();
        }
    }
}
