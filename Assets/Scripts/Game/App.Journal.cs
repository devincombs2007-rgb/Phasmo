using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The journal's first page: the clues you've found on the left, what it could be on the right.</summary>
    public partial class App
    {
        const int Clues = 6;

        void CaseInput(Nav nav)
        {
            int to = CaseGrid.Move(jPick, nav.Left ? -1 : nav.Right ? 1 : 0, nav.Up ? -1 : nav.Down ? 1 : 0, Clues, GhostBook.All.Length);
            if (to != jPick) { jPick = to; Tick(); }
            if (!nav.Ok) return;
            Art.Play("scribble", Vector3.zero, .25f, 4, 1.8f, true);
            if (jPick < Clues) marks[jPick] = (marks[jPick] + 1) % 3; else { guess = guess == jPick - Clues ? -1 : jPick - Clues; match.Do(new Fx { K = Msg.Guess, A = guess }); }
        }

        void CasePage()
        {
            Ink(match.Who.Full, 310, 120, 620, 46, Ui.Ink, Hand); Ink("The one they say is still here.", 310, 182, 620, 26, Ui.Pencil);
            var found = Enumerable.Range(0, Clues).Where(i => marks[i] == 1).Select(i => (Evidence)i).ToList(); var no = Enumerable.Range(0, Clues).Where(i => marks[i] == 2).Select(i => (Evidence)i).ToList(); var can = GhostBook.Possible(found, no);
            for (int i = 0; i < Clues; i++)
            {
                float y = 228 + i * 112; if (jPick == i) { Ui.Box(296, y - 6, 640, 108, Shade); Ui.Box(284, y - 6, 6, 108, Ui.Red); }
                Ui.Frame(312, y + 8, 62, 46, 3, Ui.Ink); if (marks[i] != 0) Ink(marks[i] == 1 ? "yes" : "no", 312, y + 31, 62, 32, marks[i] == 1 ? Ui.Red : Ui.Pencil, Hand, TextAnchor.MiddleCenter);
                Ink(GhostBook.EvidenceNames[i], 398, y, 530, 32, marks[i] == 2 ? Ui.Pencil : Ui.Ink); Ink(GhostBook.EvidenceHow[i], 398, y + 38, 535, 26, Ui.Pencil);
            }
            Ui.Glyph("A", 312, 932); Ink("found, ruled out, blank", 364, 933, 500, 26, Ui.Pencil, null, TextAnchor.MiddleLeft);

            Ink("What is it?", 1010, 120, 400, 34, Ui.Ink); Ink(can.Count == 0 ? "Nothing fits." : can.Count + " still fit", 1330, 126, 300, 26, can.Count == 0 ? Ui.Red : Ui.Pencil, null, TextAnchor.UpperRight);
            int down = CaseGrid.Rows(GhostBook.All.Length); float line = Mathf.Min(44, 272f / down);   /* the names stay above the rule however many there are */
            for (int i = 0; i < GhostBook.All.Length; i++)
            {
                var g = GhostBook.All[i]; float x = 1000 + i / down * 330, y = 180 + i % down * line; bool ok = can.Contains(g);
                if (jPick == i + Clues) { Ui.Box(x, y - 2, 312, line - 2, Shade); Ui.Box(x - 10, y - 2, 6, line - 2, Ui.Red); }
                Ink(g.Name, x + 52, y, 270, 28, ok ? Ui.Ink : Struck); if (guess == i) Ui.Frame(x + 6, y + 2, 38, line - 8, 4, Ui.Red); if (!ok) Ui.Box(x + 50, y + 17, Ui.Width(g.Name, 28) + 4, 2, Ui.Pencil);
            }
            Ui.Box(1010, 456, 620, 2, Ui.Pencil);
            int show = jPick >= Clues ? jPick - Clues : guess;
            if (show >= 0 && show < GhostBook.All.Length)
            {
                var g = GhostBook.All[show];
                float at = Ui.Para(g.Kind + ":  " + string.Join(",  ", g.Clues.Select(c => GhostBook.EvidenceNames[(int)c])), 1010, 472, 620, 26, Ui.Red, null, false) + 12;
                at = Ui.Para(g.Lore, 1010, at, 620, 26, Ui.Ink, null, false) + 12; at = Ui.Para(g.Strength, 1010, at, 620, 26, Ui.Ink, null, false) + 8; Ui.Para(g.Weakness, 1010, at, 620, 26, Ui.Ink, null, false);
            }
            else Ui.Para("Mark the clues you find. Names that can no longer be it are struck through. Press A on a name to circle your answer.", 1010, 480, 620, 28, Ui.Pencil, null, false);
            Ink(guess < 0 ? "No answer circled yet." : "Your answer: " + GhostBook.All[guess].Name, 1010, 920, 620, 26, guess < 0 ? Ui.Pencil : Ui.Red);
        }

        /// <summary>What the diaries say about the circle in the cellar: how it gets called, and how it is sent back.</summary>
        void DeepPage()
        {
            Ink("Under the floor", 310, 120, 620, 46, Ui.Ink, Hand); Ink("Written in the margins, in more than one hand.", 310, 182, 620, 26, Ui.Pencil);
            float y = 236; void Left(string s, Color c) { y = Ui.Para(s, 310, y, 610, 28, c, null, false) + 18; }
            Left("The circle in the cellar was drawn to hold something down. It is called " + Rite.Name + ".", Ui.Ink);
            Left("Stand three lit candles on the chalk, stay beside them and say its name (or pick it from the questions), and it will answer.", Ui.Ink);
            Left("The spirit board opens the same door. Every question pulls it wider, and walking away without saying goodbye pulls it wider still.", Ui.Ink);
            Left("It warns you first: the air by the circle runs hot, the flames stand up tall, and something screams a long way down.", Ui.Red);
            Left("While the floor is still whole, holy water on the chalk will stop it.", Ui.Ink);

            Ink("Once it is out", 1010, 120, 600, 34, Ui.Ink); y = 180; void Right(string s, Color c) { y = Ui.Para(s, 1010, y, 610, 28, c, null, false) + 18; }
            Right("An iron cross and a flask of holy water are somewhere in this house. Find both.", Ui.Ink);
            Right("It is slower than you running. A shut door costs it a moment. Hidden and silent, you may be passed over.", Ui.Ink);
            Right("Throw the water in its face. While it reels, raise the cross at it and it cannot move.", Ui.Ink);
            Right("Hold it near its circle while someone crouches in the break in the chalk, until the circle closes.", Ui.Ink);
            Right("The iron grows hot. Lower it before it burns your hand, or pass it on.", Ui.Pencil);
            Right("If nobody sends it back, it goes when it has fed, or when it tires.", Ui.Pencil);
        }
    }
}
