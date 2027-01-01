using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>
    /// The job board: three contracts made from one seed, so every machine pins up the same sheets. There is one softer
    /// job, one ordinary one and one hard one, and each pays extra for something.
    /// </summary>
    public sealed class ContractBoard : IPostingSource
    {
        static readonly string[] Clients =
        {
            "Jo, at the realty office", "The county clerk", "Mrs. Tackett, next farm over", "A man who wouldn't say",
            "The rural mail carrier", "A loan officer at the bank", "Lou's sister, Jean", "The volunteer fire chief",
            "The propane driver", "A deputy, off duty", "The preacher's widow", "An auctioneer from London"
        };
        // Every job is the one farmhouse. People just don't agree on how to get there.
        static readonly string[] Places =
        {
            "1140 Sinking Creek Road", "Route 2, past the feed store", "The old Whitlock place, Box 37",
            "End of Gravel Lane, mile 6", "88 Copper Fork Spur", "Tackett Ridge, second gate", "4 Burnt Mill Hollow"
        };
        // Short enough to read off a sheet of paper from across a barn.
        static readonly string[] Briefings =
        {
            "Lights on again and nobody's paying for the power. Go see.",
            "My dog sits at the fence and watches the upstairs window all night.",
            "Somebody rang me from that house. There's no phone in that house.",
            "I left my good ladder in there. I will not be going back for it.",
            "Buyer wants an answer by morning. Tell me it's mice.",
            "Heard my own name hollered out the kitchen door. I never gave it.",
            "Smoke from the chimney in July. The stove was stone cold.",
            "The mail I put in that box comes back opened.",
            "My boy waves at someone in that window. I want to know who.",
            "Gauge on the tank says somebody's been cooking. Nobody lives there.",
            "Appraiser came out white and drove off without his hat.",
            "The church bell rope is in that hall closet. It wasn't yesterday.",
            "Three nights running, a porch light, and the bulb's been out a year.",
            "We sold the furniture. The buyers say it went home.",
        };

        public IReadOnlyList<Posting> For(int boardSeed)
        {
            var rng = new Random(boardSeed);
            var clients = Shuffle(rng, Clients.Length); var places = Shuffle(rng, Places.Length); var calls = Shuffle(rng, Briefings.Length);
            var bonuses = Shuffle(rng, 3); var list = new List<Posting>(3);
            for (int i = 0; i < 3; i++)
            {
                int hard = i + rng.Next(2);                       // 0-1, 1-2, 2-3
                var bonus = (BonusRule)(1 + bonuses[i]);
                list.Add(new Posting
                {
                    Client = Clients[clients[i]], Place = Places[places[i]], Call = Briefings[calls[i]],
                    NightSeed = rng.Next(1, int.MaxValue), Difficulty = hard, Bonus = bonus, PerStep = 15,
                    BonusPay = (bonus == BonusRule.EverySideJob ? 50 : bonus == BonusRule.EveryoneOut ? 35 : 25) + hard * 15,
                    BonusText = bonus == BonusRule.EverySideJob ? "Finish every side job" : bonus == BonusRule.EveryoneOut ? "Bring everyone home alive" : "Name the right thing"
                });
            }
            // Where each one is. The softest sheet stays the farmhouse; of the other two at least one is somewhere else.
            int sure = 1 + rng.Next(2), elsewhere = MapBook.All.Count - 1; var said = Shuffle(rng, MapBook.At(MapBook.EastWard).Calls.Length); var where = Shuffle(rng, MapBook.At(MapBook.EastWard).Places.Length);
            for (int i = 1; i < 3 && elsewhere > 0; i++)
            {
                if (i != sure && rng.Next(2) == 0) continue;
                var map = MapBook.At(1 + rng.Next(elsewhere)); var p = list[i];
                p.Map = map.Id; p.Place = map.Places[where[i % where.Length] % map.Places.Length]; p.Call = map.Calls[said[i % said.Length]];
            }
            return list;
        }
        static int[] Shuffle(Random rng, int n)
        {
            var a = Enumerable.Range(0, n).ToArray();
            for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
            return a;
        }
    }
}
