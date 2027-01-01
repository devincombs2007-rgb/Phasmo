using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// The farm keepsakes. The host rolls what each one does and takes the price out of your nerves; everyone is told,
    /// shows it, and counts it down.
    /// </summary>
    public partial class Match
    {
        Cursed curios; CurioShow show;
        /// <summary>What the keepsakes are doing right now: who started each, and the job clock when it wears off.</summary>
        readonly Dictionary<CurseEffect, (int user, float until)> curses = new Dictionary<CurseEffect, (int, float)>();
        public bool Cursing(CurseEffect e) => curses.TryGetValue(e, out var c) && Clock < c.until;
        /// <summary>True when the line is pulling this player's hand.</summary>
        public bool Pulled => Cursing(CurseEffect.PointToLair) && curses[CurseEffect.PointToLair].user == MeId;
        public bool Smothered => Cursing(CurseEffect.SmotherLights);

        /// <summary>Two keepsakes are somewhere in the house. They're numbered after the van's gear, the same for everyone.</summary>
        void CurioBegin(int seed)
        {
            curses.Clear(); curios = Hosting ? new Cursed(new System.Random(seed ^ 0x0B0E)) : null;
            foreach (var k in JobSetup.Keepsakes(seed, World.I.House))
            {
                var it = new Item { Id = Items.Count, Kind = Gear.Plumb + (int)k.Item, Pos = new Vector3(k.X, k.Y, k.Z), Yaw = k.Yaw }; it.View = ItemView.Create(it); Items.Add(it);
            }
            show = CurioShow.Create(this);
        }

        /// <summary>Host: someone used a keepsake. It's set down where they aimed, used up.</summary>
        void UseCurio(Item it, Mate m, Fx f)
        {
            if (it.Holder != m.Id || it.Spent) return;
            var soul = senses.Souls.FirstOrDefault(q => q.Id == m.Id); if (soul == null) return;
            string no = !m.Inside ? "It only wakes up inside the house." : !Brain.Calm ? "Not while it's hunting." : null;
            if (no != null) { Emit(new Fx { K = Msg.Toast, A = m.Id, S = no }); return; }
            var item = (CursedItem)(it.Kind - Gear.Plumb); var e = curios.Use(item, soul); if (e.Effect == CurseEffect.None) return;
            soul.Sanity = m.Sanity = Mathf.Max(0, soul.Sanity - e.SanityCost);
            it.Spent = true; it.Holder = -1; it.Pos = new Vector3(f.X, f.Y, f.Z); it.Yaw = f.W; SendItem(it);
            Brain.Obey(e, new P(f.X, f.Z), senses);
            if (e.Effect == CurseEffect.SmotherLights) foreach (var i in Items.Where(i => i.On && i.Holder >= 0 && Flame(i.Kind)).ToList()) { i.On = false; SendItem(i); }
            Note(RecapKind.Keepsake, m.Id, (int)item);
            Emit(new Fx { K = Msg.Curse, A = (int)e.Effect, B = m.Id, W = e.Seconds });
        }
        static bool Flame(Gear g) => g == Gear.Candle || g == Gear.Lighter || g == Gear.Uv;

        void ApplyCurse(Fx f)
        {
            var effect = (CurseEffect)f.A; curses[effect] = (f.B, Clock + f.W);
            if (effect == CurseEffect.HoldSanity) curses.Remove(CurseEffect.DoubleDrain); else if (effect == CurseEffect.DoubleDrain) curses.Remove(CurseEffect.HoldSanity);
            if (f.Y > 0) return;   // caught up on the way in: no need to announce it
            bool mine = f.B == MeId; var who = Mates.TryGetValue(f.B, out var m) ? m.Name : "Someone";
            var said = effect switch
            {
                CurseEffect.PointToLair => mine ? "The line swings on its own. Follow it." : who + "'s plumb line is pulling somewhere.",
                CurseEffect.FollowUser => mine ? "The line wraps your wrist. Something is coming with you." : "Something is following " + who + ".",
                CurseEffect.AshTrail => "Stove ash sifts down wherever it steps.",
                CurseEffect.SmotherLights => "Every light you carry gutters out.",
                CurseEffect.CallToSpot => "Iron rings in the floor. It's coming to the spike.",
                CurseEffect.SendHome => "Something drags itself back where it came from.",
                CurseEffect.HoldSanity => "The bobbin turns slowly. Your nerves hold.",
                CurseEffect.DoubleDrain => "The thread is running out fast. So are your nerves.",
                CurseEffect.HushCrew => "The gourd drinks your voices. It can't hear you.",
                CurseEffect.CarryBreath => mine ? "Your breath goes into the gourd. It can hear you anywhere." : who + "'s breathing is very loud to it.",
                _ => "It cracks in " + (mine ? "your" : who + "'s") + " hand. Something is furious."
            };
            Toast(said); Art.Play(effect == CurseEffect.StartHunt ? "riser" : "hum", Player.I ? Player.I.Head : Vector3.zero, .55f, 6, effect == CurseEffect.StartHunt ? 1.1f : .8f, true);
        }
        void CurioCatchUp(int to)
        {
            foreach (var c in curses) if (c.Value.until > Clock) Net.Send(Pack(new Fx { K = Msg.Curse, A = (int)c.Key, B = c.Value.user, W = c.Value.until - Clock, Y = 1 }), true, to);
        }
        void CurioEnd() { if (show) Destroy(show.gameObject); }
    }
}
