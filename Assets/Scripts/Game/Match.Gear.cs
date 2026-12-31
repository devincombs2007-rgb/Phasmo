using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>The newer gear: nerve pills, the lighter, photographs, and the sensors you leave behind.</summary>
    public partial class Match
    {
        public PhotoBook Album = new PhotoBook(); public VanStation Station; readonly Dictionary<int, float> motionCool = new Dictionary<int, float>(); float shotAt = -9; readonly List<Fx> shots = new List<Fx>();
        public bool HasFlame(int holder) => Items.Any(i => i.Kind == Gear.Lighter && i.Holder == holder);

        /// <summary>Host: someone used a piece of the newer gear. True when there is nothing more to do.</summary>
        bool UseGear(Item it, Mate m, Fx f)
        {
            if (GearBook.IsKeepsake(it.Kind)) { UseCurio(it, m, f); return true; }
            if (Smothered && !it.On && it.Holder == m.Id && Flame(it.Kind)) { Emit(new Fx { K = Msg.Toast, A = m.Id, S = "It won't catch." }); return true; }
            if (GearBook.NeedsFlame(it.Kind) && !(it.Kind == Gear.Candle && it.On) && !(it.Kind == Gear.Smoke && it.Spent) && !HasFlame(m.Id)) { Emit(new Fx { K = Msg.Toast, A = m.Id, S = "You need the lighter in your pockets." }); return true; }
            switch (it.Kind)
            {
                case Gear.Photo: return true;   // pictures come in as their own message
                case Gear.Pills:
                    if (it.Spent || it.Holder != m.Id) return true; it.Spent = true; it.Holder = -1; it.Pos = new Vector3(0, -50, 0); SendItem(it);
                    var soul = senses.Souls.FirstOrDefault(q => q.Id == m.Id); if (soul != null) soul.Sanity = m.Sanity = Mathf.Min(100, soul.Sanity + GearBook.PillsGive);
                    Emit(new Fx { K = Msg.Gadget, A = 2, B = m.Id }); return true;
                case Gear.Motion: case Gear.Listener: case Gear.Tripod:
                    if (it.Holder == m.Id) { it.Holder = -1; it.On = true; it.Pos = new Vector3(f.X, f.Y, f.Z); it.Yaw = f.W; SendItem(it); } return true;
                default: return false;
            }
        }

        /// <summary>Host, every frame: what the gear left lying around notices.</summary>
        void GearTick(float dt)
        {
            var w = World.I; var ghost = Brain.Pos; bool hunting = Brain.Mood == Mood.Hunting || Brain.Mood == Mood.Warning;
            foreach (var it in Items)
            {
                if (it.Kind == Gear.Motion && it.On && it.Holder < 0)
                {
                    motionCool.TryGetValue(it.Id, out float cool); motionCool[it.Id] = cool -= dt; var at = new P(it.Pos.x, it.Pos.z);
                    if (cool <= 0 && Brain.Moving > .05f && Sensors.InBeam(at, it.Yaw, ghost) && w.Nav.Sees(at, ghost, w.DoorClosed)) { motionCool[it.Id] = 3.5f; Goals?.Did("motion", 0); Emit(new Fx { K = Msg.Gadget, A = 1, B = it.Id }); }
                }
                // Salt also takes footprints while it wanders, not only during a hunt.
                else if (it.Kind == Gear.Salt && it.Spent && !it.On && !hunting && Brain.Moving > .05f && P.Dist(ghost, new P(it.Pos.x, it.Pos.z)) < Reach(CareerTool.Salt) - .08f) React(new Happening { Act = Act.SaltStep, At = new P(it.Pos.x, it.Pos.z), Clue = Brain.Has(Evidence.Handprints), Target = -1, Voice = -1 });
                // A cold breath now and then puts the lighter out.
                else if (it.Kind == Gear.Lighter && it.On && it.Holder >= 0 && Mates.TryGetValue(it.Holder, out var h) && P.Dist(ghost, new P(h.Pos.x, h.Pos.z)) < 1.6f && Random.value < dt * .3f) { it.On = false; SendItem(it); }
            }
        }
        /// <summary>Host: a pile of salt was walked through.</summary>
        void Trodden(Vector3 at) { var pile = Items.Where(i => i.Kind == Gear.Salt && i.Spent && !i.On && i.Holder < 0).OrderBy(i => (new Vector2(i.Pos.x - at.x, i.Pos.z - at.z)).sqrMagnitude).FirstOrDefault(); if (pile != null && Vector2.Distance(new Vector2(pile.Pos.x, pile.Pos.z), new Vector2(at.x, at.z)) < Reach(CareerTool.Salt) + .2f) { pile.On = true; SendItem(pile); } }

        static string Num(float v) => v.ToString("R", CultureInfo.InvariantCulture);
        static float Num(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0;

        /// <summary>I pressed the shutter. Only the taker knows what was on their screen.</summary>
        public void Snap(Subject what, int stars, Vector3 lens, float yaw, float pitch, bool caught) => Do(new Fx { K = Msg.Shot, A = (int)what, B = stars, X = lens.x, Y = lens.y, Z = lens.z, W = yaw, S = Num(pitch) + "|" + (caught ? 1 : 0) });

        void HandleShot(Fx f, Mate m, int from)
        {
            if (Album.Left <= 0 || Clock - shotAt < .4f || !Items.Any(i => i.Kind == Gear.Photo && i.Holder == from) || f.S == null) return; shotAt = Clock;
            var q = f.S.Split('|'); if (q.Length != 2) return; if (f.A == (int)Subject.Ghost && f.B > 0) Goals?.Did("photo", from); if (f.B > 0 && f.A != (int)Subject.Nothing) Note(RecapKind.Photo, from, f.A);
            f.S = q[0] + "|" + q[1] + "|" + from; shots.Add(f); Emit(f); Noticed(Deed.Flash, m.Pos.x, m.Pos.z);   // it does not care to have its picture taken
        }
        /// <summary>The prints taken before this player arrived. Developed quietly, and never with the ghost added.</summary>
        void CatchUpGear(int to)
        {
            foreach (var shot in shots) { var f = shot; var q = f.S.Split('|'); f.S = q[0] + "|0|" + q[2] + "|old"; Net.Send(Pack(f), true, to); }
        }

        void ApplyShot(Fx f)
        {
            var q = f.S.Split('|'); if (q.Length < 3 || !int.TryParse(q[2], out int from) || !Album.Add((Subject)f.A, f.B, from, out var shot)) return; bool old = q.Length > 3;
            if (Station) Station.Develop(shot, new Vector3(f.X, f.Y, f.Z), Quaternion.Euler(Num(q[0]), f.W, 0), q[1] == "1", !old && from == MeId, old);
        }

        void ApplyGadget(Fx f)
        {
            switch (f.A)
            {
                case 0:   // the spirit radios near whoever spoke heard the question
                    if (!Mates.TryGetValue(f.B, out var who)) break; var at = f.B == MeId && Player.I ? Player.I.transform.position : who.Pos;
                    foreach (var i in Items) if (i.Kind == Gear.Radio && i.On && i.View && (i.Holder == f.B || i.Holder < 0 && Vector3.Distance(i.Pos, at) < 3)) i.View.Listen(); break;
                case 1: if (f.B >= 0 && f.B < Items.Count) { Items[f.B].View.Trip(); if (Station) Station.Motion(Items[f.B].Pos); } break;
                case 2: if (Mates.TryGetValue(f.B, out var m)) { Art.Play("salt", (f.B == MeId && Player.I ? Player.I.Head : m.Pos + Vector3.up * 1.5f), .3f, 4, 1.9f); if (f.B == MeId) Toast("Your hands stop shaking."); } break;
            }
        }
    }
}
