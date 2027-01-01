using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>What a contract pays extra for.</summary>
    public enum BonusRule { None, EveryoneOut, EverySideJob, NameIt }

    /// <summary>One sheet of paper on the job board.</summary>
    public sealed class Posting
    {
        public string Client = "", Place = "", Call = "", BonusText = "";
        /// <summary>Decides the ghost and the night. Zero means pick one at random.</summary>
        public int NightSeed;
        /// <summary>Which map the job is on, see <see cref="MapBook"/>.</summary>
        public int Map;
        public int Difficulty = 1, BonusPay;
        public BonusRule Bonus;
        /// <summary>What each step of difficulty is worth in bonus pay.</summary>
        public int PerStep;

        /// <summary>The extra on offer at the difficulty the job is really run at. The host may pick another than the sheet's own.</summary>
        public int PayAt(int difficulty) => Math.Max(0, BonusPay + (difficulty - Difficulty) * PerStep);
        public int Earned(bool right, bool everyoneOut, bool everySideJob, int difficulty) =>
            Bonus == BonusRule.EveryoneOut && everyoneOut || Bonus == BonusRule.EverySideJob && everySideJob || Bonus == BonusRule.NameIt && right ? PayAt(difficulty) : 0;
    }

    /// <summary>
    /// Where the board's sheets come from. A fuller contracts module plugs in here: hand <see cref="JobSources.Current"/>
    /// something that returns postings. The same seed must give the same sheets on every machine.
    /// </summary>
    public interface IPostingSource { IReadOnlyList<Posting> For(int boardSeed); }

    public static class JobSources { public static IPostingSource Current = new HousePostings(); }

    /// <summary>A plain stand-in: three calls about the one farmhouse.</summary>
    public sealed class HousePostings : IPostingSource
    {
        static readonly string[] Clients = { "Jo, at the realty office", "The county clerk", "Mrs. Tackett, next farm over", "A man who wouldn't say", "The rural mail carrier", "The bank in town", "Lou's sister, Jean", "The volunteer fire chief" };
        static readonly string[] Places = { "The farmhouse up Sinking Creek", "The house past the feed store", "The old Whitlock place", "The farmhouse at the end of the gravel" };
        static readonly string[] Calls =
        {
            "Lights on again and the power's been paid by nobody. Go see.",
            "My dog sits at the fence and watches the upstairs window. All night.",
            "Somebody rang me from that house. There is no phone in that house.",
            "I left my good ladder in there. I will not be going back for it.",
            "Buyer wants an answer by morning. Tell me it's mice.",
            "Heard my own name hollered out the kitchen door. I never gave it.",
            "Smoke from the chimney in July. Fire was stone cold when we looked.",
            "The mail I put in that box comes back opened.",
        };

        public IReadOnlyList<Posting> For(int boardSeed)
        {
            var rng = new Random(boardSeed); var list = new List<Posting>();
            var clients = Shuffle(rng, Clients.Length); var calls = Shuffle(rng, Calls.Length); var places = Shuffle(rng, Places.Length);
            for (int i = 0; i < 3; i++)
            {
                var bonus = (BonusRule)(1 + (i + (int)((uint)boardSeed % 3)) % 3);
                list.Add(new Posting
                {
                    Client = Clients[clients[i]], Place = Places[places[i]], Call = Calls[calls[i]], NightSeed = rng.Next(1, int.MaxValue), Difficulty = i, PerStep = 10,
                    Bonus = bonus, BonusPay = (bonus == BonusRule.EverySideJob ? 50 : bonus == BonusRule.EveryoneOut ? 35 : 25) + i * 10,
                    BonusText = bonus == BonusRule.EverySideJob ? "Finish every side job" : bonus == BonusRule.EveryoneOut ? "Bring everyone home alive" : "Name the right thing"
                });
            }
            return list;
        }
        static int[] Shuffle(Random rng, int n)
        {
            var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
            return a;
        }
    }
}
