using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The terms of this job: the difficulty, the crew's tool upgrades and what every machine knows about the ghost.</summary>
    public partial class Match
    {
        static Match() { JobSources.Current = new ContractBoard(); }

        /// <summary>The ghost as it was made from the job's seed. The host's is the real one; a client's is a copy.</summary>
        public GhostBrain Known;
        public Phasmo.Core.Difficulty Terms => JobSetup.Terms(Difficulty);
        int[] kit = JobSetup.ReadKit(null); readonly Dictionary<int, int[]> kits = new Dictionary<int, int[]>();
        public int Tier(CareerTool tool) => kit[(int)tool];
        /// <summary>What the van's copy of this tool can do, in the unit the shop lists for it.</summary>
        public float Reach(CareerTool tool) => JobSetup.Reach(kit, tool);

        static int[] MyKit() => JobSetup.Kit(Career.Load(PlayerPrefs.GetString("career", "")));
        /// <summary>Host: the best of each tool anyone who is here owns.</summary>
        string CrewKit() => JobSetup.PackKit(JobSetup.Best(kits.Where(k => k.Key != MeId && Mates.ContainsKey(k.Key)).Select(k => k.Value).Append(MyKit())));

        /// <summary>Host: a player walking in halfway may own better tools than anyone who set out. The van gets those too.</summary>
        void Upgrade(int[] theirs)
        {
            var best = JobSetup.Best(new[] { kit, theirs }); if (!best.SequenceEqual(kit)) Emit(new Fx { K = Msg.Kit, S = JobSetup.PackKit(best) });
        }
        void TakeKit(string packed) { kit = JobSetup.ReadKit(packed); Known?.Equip(kit); }

        /// <summary>The sheet this job was taken from, the same on every machine. Null if it didn't come off the board.</summary>
        public Phasmo.Core.Posting Contract;
        Fx ContractFx() => new Fx { K = Msg.Contract, A = BoardSeed, B = Posting };
        void TakeContract(int board, int pick) { var sheets = JobSources.Current.For(board); Contract = pick >= 0 && pick < sheets.Count ? sheets[pick] : null; }

        GhostBrain Prepare(World w, int seed)
        {
            var rules = Terms.ToRules(); var brain = new GhostBrain(w.House, w.Nav, rules, seed); brain.Agree(Terms, seed); brain.Equip(kit);
            Known = brain; Brain = Hosting ? brain : null; Who = brain.Who; w.Power = Terms.FuseStartsOn;
            return brain;
        }
    }
}
