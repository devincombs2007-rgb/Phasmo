using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>The terms of the contract, the crew's tool upgrades and the farm keepsakes, as the ghost feels them.</summary>
    public partial class GhostBrain
    {
        /// <summary>Warning before a hunt, and how fast it moves through one.</summary>
        public float WarnSeconds = 4, SpeedScale = 1;
        /// <summary>The cold outside tonight. The host and every client set it from the weather.</summary>
        public float OutdoorC = 3;
        /// <summary>A red sky: they are up and about more, hunt sooner, and it wears on you faster.</summary>
        public bool RedSky;
        float Stir => RedSky ? 1.5f : 1;
        readonly HashSet<Evidence> withheld = new HashSet<Evidence>();
        int[] kit;
        float Reach(CareerTool tool) => JobSetup.Reach(kit, tool);

        public void Agree(Difficulty terms, int seed)
        {
            WarnSeconds = terms.GraceSeconds; SpeedScale = terms.GhostSpeedPercent / 100f;
            withheld.Clear(); foreach (var e in JobSetup.Withheld(Type, terms.HiddenEvidence, seed)) withheld.Add(e);
        }
        public void Equip(int[] tiers) => kit = tiers;
        /// <summary>The ghost as this job will show it: only the signs it isn't holding back.</summary>
        public GhostType Shown => new GhostType { Name = Type.Name, Clues = Type.Clues.Where(Has).ToArray() };
        /// <summary>Rooms run colder on a freezing night, but never below zero by the weather alone. In a hard freeze
        /// everywhere hovers just above it, so a real freezing room is much harder to pick out.</summary>
        float Warmth(bool power) => OutdoorC <= -4 ? (power ? 6 : 1.5f) : Math.Max(2, (power ? 17 : 9) + Math.Min(0, OutdoorC - 8) * .3f);

        // ---------- keepsakes ----------
        float drainHeld, drainDoubled, hushed, carried, summoned, following, refollow;
        int followed = -1, marked = -1; P summonAt;
        public bool Hushed => hushed > 0;
        /// <summary>A keepsake can't be used while a hunt is on or coming.</summary>
        public bool Calm => Mood != Mood.Warning && Mood != Mood.Hunting;
        public float DrainFactor => drainHeld > 0 ? 0 : drainDoubled > 0 ? 2 : 1;
        bool Carried(Soul q) => carried > 0 && hushed <= 0 && q.Id == marked;

        /// <summary>Host: carry out what a keepsake rolled. The sanity cost is the caller's to take.</summary>
        public void Obey(CurseEvent e, P spike, Senses s)
        {
            switch (e.Effect)
            {
                case CurseEffect.FollowUser: followed = e.User; following = e.Seconds; summoned = refollow = 0; break;
                case CurseEffect.CallToSpot: Summon(spike, e.Seconds); break;
                case CurseEffect.SendHome: Summon(new P(Lair.CX, Lair.CZ), e.Seconds); break;
                case CurseEffect.HoldSanity: drainHeld = e.Seconds; drainDoubled = 0; break;
                case CurseEffect.DoubleDrain: drainDoubled = e.Seconds; drainHeld = 0; break;
                case CurseEffect.HushCrew: hushed = e.Seconds; break;
                case CurseEffect.CarryBreath: marked = e.User; carried = e.Seconds; break;
                case CurseEffect.StartHunt:
                    if (!Calm) break;
                    StepDown(); summoned = following = 0; Warn(e.Seconds, s); break;
            }
        }
        void StepDown()
        {
            if (Mood != Mood.Showing) return;
            Emit(Act.Vanish, Pos, Apparition, false, shownTo); Pos = backTo; path.Clear(); step = 0; Mood = Mood.Haunting; Apparition = null;
        }
        void Summon(P to, float seconds)
        {
            StepDown(); summonAt = Nav.Nearest(to); summoned = seconds; following = 0; humAt = -1; lureLife = 0; Go(summonAt);
        }
        void CurseTick(float dt)
        {
            drainHeld -= dt; drainDoubled -= dt; hushed -= dt; carried -= dt; summoned -= dt; following -= dt;
        }
        /// <summary>Called while it haunts. True when a keepsake has it standing where it was put.</summary>
        bool Bidden(float dt, Senses s)
        {
            if (summoned > 0)
            {
                if (step >= path.Count && P.Dist(Pos, summonAt) > .4f) Go(summonAt);
                Follow(dt, 1.4f); SaltWhileCalm(s); return true;
            }
            if (following > 0)
            {
                var q = s.Living.FirstOrDefault(v => v.Id == followed); if (q == null || !q.Inside) return false;
                nextWander = Math.Max(nextWander, 1);
                if ((refollow -= dt) <= 0) { refollow = .5f; Go(q.At); }
                if (P.Dist(Pos, q.At) > 1.2f) Follow(dt, .6f);
            }
            return false;
        }
        /// <summary>In a hunt, it walks straight to whoever's breath it is carrying, closet or not.</summary>
        void CarryToHiding(Soul prey)
        {
            if (prey == null || !Carried(prey)) return;
            int spot = SpotOf(prey);
            if (spot < 0 || Stalking == Stalk.Checking || Stalking == Stalk.Ripping || Stalking == Stalk.Forcing) return;
            watched = spot; Check(spot);
        }
    }
}
