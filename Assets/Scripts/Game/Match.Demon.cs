using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// Ashmaw on the job: how it is called (the circle in the cellar, or the spirit board left open too far), what the
    /// players do against it, and how everyone is told. The host decides all of it; Infernal and SpiritBoard show it.
    /// </summary>
    public partial class Match
    {
        /// <summary>The off switch: false and no job has a circle that answers, a board, a cross or a flask.</summary>
        public static bool DemonReady = true;

        public bool HasDemon { get; private set; }
        public RitePhase Calling { get; private set; } public RiteCause CalledBy { get; private set; } public RiteEnd CalledEnd { get; private set; } public float CallT { get; private set; }
        /// <summary>Where it is and what it is doing, the same on every console.</summary>
        public DemonSight Below;
        public float BoardOpen { get; private set; } public P BoardAt { get; private set; } int sitters;
        public bool Sitting(int id) => (sitters & 1 << id) != 0;
        public Infernal Hell { get; private set; } public SpiritBoard Board { get; private set; }

        /// <summary>The signs are showing.</summary>
        public bool Warned => Calling == RitePhase.Stirring || Calling == RitePhase.Boiling;
        /// <summary>The floor is open or it is loose: as bad as a hunt.</summary>
        public bool Dreadful => Calling >= RitePhase.Rupture && Calling < RitePhase.Closed;
        /// <summary>A hunt, or worse.</summary>
        public bool Hunted => Hunting || Dreadful;
        public bool Rising => Calling != RitePhase.Quiet && Calling != RitePhase.Closed;
        public float Openness => Rite.Openness(Calling, CallT);
        /// <summary>Degrees the circle adds here: the first thing a thermometer notices.</summary>
        public float HeatAt(Vector3 p)
        {
            float heat = Rite.Heat(Calling, CallT); if (heat <= 0 || !HasDemon) return 0; var h = World.I.House;
            float d = Vector3.Distance(p, World.I.OnFloor(h.ritualX, h.ritualZ, 1)); return Rite.Degrees(heat, World.I.Underground(p) ? d : d + 6);
        }
        public int FlaskLeft(int item) => flasks.TryGetValue(item, out var n) ? n : Summoning.Splashes;

        DemonNight night; Ouija ouija;
        readonly Dictionary<int, int> flasks = new Dictionary<int, int>(); readonly Dictionary<int, float> splashAt = new Dictionary<int, float>();
        readonly HashSet<int> warding = new HashSet<int>(), kneeling = new HashSet<int>(), hotWarned = new HashSet<int>(); float boardBusy, shutFor;

        /// <summary>Where the host's rules have got to, for the checks. Null on a joiner.</summary>
        public DemonNight Night => night;

        void DemonBegin(int seed)
        {
            DemonEnd(); night = null; ouija = null; Calling = RitePhase.Quiet; CalledEnd = RiteEnd.None; CallT = 0; Below = default; Below.Holder = Below.Chasing = -1; BoardOpen = 0; sitters = 0; boardBusy = shutFor = 0;
            flasks.Clear(); splashAt.Clear(); hotWarned.Clear();
            var w = World.I; HasDemon = DemonReady && Summoning.HasCircle(w.House); if (!HasDemon) return;
            var (cross, water) = JobSetup.Wards(seed, w.House);
            foreach (var (kind, k) in new[] { (Gear.Cross, cross), (Gear.Flask, water) })
            {
                var it = new Item { Id = Items.Count, Kind = kind, Pos = new Vector3(k.X, k.Y, k.Z), Yaw = 70 }; it.View = ItemView.Create(it); Items.Add(it);
            }
            BoardAt = JobSetup.BoardSpot(seed, w.House, w.Nav);
            if (Hosting) { night = new DemonNight(w.House, seed, Difficulty == 0 ? .9f : Difficulty >= 2 ? 1.05f : 1); ouija = new Ouija(seed); }
            Board = SpiritBoard.Create(this, w.OnFloor(BoardAt.x, BoardAt.z), seed % 360);
            Hell = Infernal.Create(this);
        }
        void DemonEnd() { if (Hell) Destroy(Hell.gameObject); if (Board) Destroy(Board.gameObject); Hell = null; Board = null; }

        static P Flat(Vector3 v) => new P(v.x, v.z);
        bool Downstairs(Mate m) => World.I.Underground(m.Pos);
        /// <summary>Nothing is ever left hanging over the open hole.</summary>
        Vector3 OffTheHole(Vector3 p)
        {
            if (!HasDemon || Openness <= 0 || !World.I.Underground(p)) return p;
            var r = Summoning.Rim(World.I.House, Flat(p)); return new Vector3(r.x, p.y, r.z);
        }

        // ---------- the host decides ----------
        void DemonTick(float dt)
        {
            if (night == null) return; var w = World.I; var h = w.House;
            BoardTick();
            warding.Clear(); kneeling.Clear();
            foreach (var m in Mates.Values)
            {
                if (!m.Alive) continue; var held = m.Held >= 0 && m.Held < Items.Count ? Items[m.Held] : null;
                if (held != null && held.Holder == m.Id && held.Kind == Gear.Cross && held.On && !m.Hidden) warding.Add(m.Id);
                else if (Summoning.Kneels(h, Flat(m.Pos), Downstairs(m), m.Crouch)) kneeling.Add(m.Id);
            }
            var was = night.Rite.Phase; var wasState = night.Brain?.State ?? DemonState.Gone;
            night.Tick(dt, senses, warding, kneeling);
            if (night.Rite.Phase != was) Moved(was);
            var b = night.Brain;
            if (b != null)
            {
                foreach (var e in b.Events.ToArray()) DemonDid(e); b.Events.Clear();
                foreach (var id in warding) if (b.IronHeat(id) > .65f) { if (hotWarned.Add(id)) Emit(new Fx { K = Msg.Toast, A = id, S = "The iron is getting hot." }); } else if (b.IronHeat(id) < .3f) hotWarned.Remove(id);
            }
            // The door is held shut while it comes up, and for a while after.
            if (night.Rite.Phase == RitePhase.Rupture || night.Rite.Phase == RitePhase.Crawling) shutFor = Rite.DoorShutFor; else shutFor -= dt;
            // Being near it is bad for you.
            if (Dreadful) foreach (var s in senses.Souls) if (s.Alive && s.Inside && Mates.TryGetValue(s.Id, out var m)) { float d = P.Dist(s.At, b != null ? b.Pos : Summoning.Circle(h)); if (d < 9) s.Sanity = Mathf.Max(0, s.Sanity - dt * (d < 4 ? 1.8f : .8f)); }
            var gap = Rite.Gap(h);
            Below = new DemonSight
            {
                Phase = night.Rite.Phase, T = night.Rite.T, X = b?.Pos.x ?? gap.x, Z = b?.Pos.z ?? gap.z, Yaw = b?.Yaw ?? 180, Moving = b?.Moving ?? 0, Closed = b?.Closed ?? 0,
                State = b?.State ?? DemonState.Gone, Holder = b?.Holder ?? -1, Chasing = b?.Chasing ?? -1
            };
            CallT = night.Rite.T;
        }
        bool DoorHeld => night != null && (night.Rite.Phase == RitePhase.Rupture || night.Rite.Phase == RitePhase.Crawling || night.Rite.Abroad && shutFor > 0);

        /// <summary>Host: the rite has moved on.</summary>
        void Moved(RitePhase was)
        {
            var r = night.Rite; var w = World.I;
            Emit(new Fx { K = Msg.Rite, A = (int)r.Phase, B = (int)r.Cause, W = (float)r.End, X = r.T });
            if (r.Phase == RitePhase.Rupture)
            {
                int front = w.Doors.FindIndex(v => v.Def.b == "Outside"); if (front >= 0) Emit(new Fx { K = Msg.DoorSet, A = front, X = 0, B = 2 });
                // The floor goes: candles standing on it are snuffed and thrown to the rim.
                foreach (var i in Items.Where(i => i.Holder < 0 && w.Underground(i.Pos) && P.Dist(Flat(i.Pos), Summoning.Circle(w.House)) < Rite.CircleRadius + .3f).ToList())
                {
                    var at = Summoning.Rim(w.House, Flat(i.Pos)); i.Pos = new Vector3(at.x, i.Pos.y, at.z); if (i.Kind == Gear.Candle) i.On = false; SendItem(i);
                }
            }
        }
        void DemonDid(DemonEvent e)
        {
            if (e.Act == DemonAct.Kill && Mates.TryGetValue(e.Target, out var m)) { Spill(m); Emit(new Fx { K = Msg.Dead, A = m.Id }); }
            if (e.Act == DemonAct.CrossBurns)
                foreach (var i in Items.Where(i => i.Kind == Gear.Cross && i.Holder == e.Target && i.On).ToList()) { i.On = false; SendItem(i); }
            if (e.Act == DemonAct.Smash)
            {
                int d = World.I.Doors.FindIndex(v => v.Def.name == e.Word); if (d >= 0) Emit(new Fx { K = Msg.DoorSet, A = d, X = 1, B = 1 });
            }
            Emit(new Fx { K = Msg.Demon, A = (int)e.Act, B = e.Target, X = e.At.x, Z = e.At.z, S = e.Word });
        }

        /// <summary>Host: something was said. Calling it by name beside a lit circle, or asking the board.</summary>
        void DemonHeard(string said, Mate m)
        {
            if (night == null) return; var w = World.I; var h = w.House;
            if (ouija.Sitters.Contains(m.Id)) AskBoard(said, m);
            if (night.Rite.Phase != RitePhase.Quiet || !Summoning.Calls(said) || !Summoning.CanCall(h, Flat(m.Pos), Downstairs(m))) return;
            int lit = Items.Count(i => i.Kind == Gear.Candle && Summoning.CandleCounts(h, Flat(i.Pos), w.Underground(i.Pos), i.On, i.Holder < 0));
            if (lit < Summoning.Candles) { Emit(new Fx { K = Msg.Toast, A = m.Id, S = "Nothing answers. The circle isn't lit." }); return; }
            var was = night.Rite.Phase; if (night.Rite.Begin(RiteCause.Ritual)) Moved(was);
        }

        // ---------- the spirit board ----------
        Vector3 BoardSpot3 => World.I.OnFloor(BoardAt.x, BoardAt.z);
        void BoardSit(int from, bool on)
        {
            if (ouija == null || !Mates.TryGetValue(from, out var m)) return;
            if (on) { if (m.Alive && Near(m, Ouija.Reach + .5f) && ouija.Sit(from)) SendBoard(""); }
            else if (ouija.Sitters.Contains(from)) { bool unsaid = ouija.Lift(from); if (unsaid) Emit(new Fx { K = Msg.Toast, A = -1, S = "Nobody said goodbye." }); SendBoard(unsaid ? "~" : ""); }
        }
        bool Near(Mate m, float reach) => P.Dist(Flat(m.Pos), BoardAt) < reach && Mathf.Abs(m.Pos.y - BoardSpot3.y) < 1.4f;
        void BoardTick()
        {
            foreach (var id in ouija.Sitters.ToArray()) if (!Mates.TryGetValue(id, out var m) || !m.Alive || !Near(m, Ouija.Reach + .8f)) { if (!Mates.ContainsKey(id)) { ouija.Lift(id); SendBoard(""); } else BoardSit(id, false); }
            if (ouija.Open >= Ouija.Full && night.Rite.Phase == RitePhase.Quiet) { var was = night.Rite.Phase; if (night.Rite.Begin(RiteCause.Board)) Moved(was); }
        }
        void AskBoard(string said, Mate m)
        {
            if (Clock < boardBusy) return;
            var room = World.I.House.RoomAt(Brain.Pos.x, Brain.Pos.z)?.name;
            var answer = ouija.Ask(said, m.Id, Who, room); if (answer == null) return; var a = answer.Value;
            if (night.Rite.Phase != RitePhase.Quiet && night.Rite.Phase != RitePhase.Closed && !a.Closed) a.Word = "ASHMAW";
            boardBusy = Clock + 1 + SpiritBoard.Seconds(a.Word);
            foreach (var s in senses.Souls) if (ouija.Sitters.Contains(s.Id)) s.Sanity = Mathf.Max(0, s.Sanity - 2);
            SendBoard(a.Word);
        }
        Fx BoardFx(string word) { int mask = 0; foreach (var id in ouija.Sitters) mask |= 1 << id; return new Fx { K = Msg.Board, A = mask, X = ouija.Open, S = word }; }
        void SendBoard(string word) => Emit(BoardFx(word));

        // ---------- what the players hold ----------
        /// <summary>Host: the cross or the flask was used. True when the item was one of them.</summary>
        bool UseHoly(Item it, Mate m)
        {
            if (!GearBook.IsHoly(it.Kind)) return false; if (it.Holder != m.Id) return true;
            if (it.Kind == Gear.Cross) { it.On = !it.On; SendItem(it); return true; }
            if (it.Spent || splashAt.TryGetValue(m.Id, out var t) && Clock < t) return true; splashAt[m.Id] = Clock + Summoning.SplashEvery;
            int left = FlaskLeft(it.Id) - 1; int hit = 0; var soul = senses.Souls.FirstOrDefault(q => q.Id == m.Id);
            if (night != null)
            {
                var h = World.I.House;
                if (night.Rite.Warning && Downstairs(m) && P.Dist(Flat(m.Pos), Summoning.Circle(h)) < Summoning.QuenchReach) { var was = night.Rite.Phase; night.Rite.Quench(); ouija.Open *= .25f; hit = 2; Moved(was); SendBoard(""); }
                else if (night.Rite.Abroad && night.Brain != null && soul != null && night.Brain.Splash(soul, senses)) hit = 1;
            }
            if (PossessSplash(m) && hit == 0) hit = 1;
            if (left <= 0) { it.Spent = true; SendItem(it); }
            Emit(new Fx { K = Msg.Sprinkle, A = it.Id, B = hit | left << 4, W = m.Yaw, X = m.Pos.x, Y = m.Pos.y + 1.35f, Z = m.Pos.z });
            return true;
        }

        // ---------- everyone shows it ----------
        void DemonApply(Fx f)
        {
            switch (f.K)
            {
                case Msg.Rite:
                    {
                        var was = Calling; Calling = (RitePhase)f.A; CalledBy = (RiteCause)f.B; CalledEnd = (RiteEnd)(int)f.W; CallT = f.X;
                        if (!Hosting) { Below.Phase = Calling; Below.T = CallT; }
                        bool late = f.Y > 0; if (Hell) Hell.Entered(was, late);
                        if (late) break;
                        if (Calling == RitePhase.Quiet && CalledEnd == RiteEnd.Quenched) Toast("The water boils off the chalk. Whatever it was has stopped.");
                        if (Calling == RitePhase.Closed) Toast(CalledEnd == RiteEnd.Banished ? "The circle closes over it." : "It has gone back down.");
                        break;
                    }
                case Msg.Demon: if (Hell) Hell.Did((DemonAct)f.A, f.B, new P(f.X, f.Z), f.S); break;
                case Msg.Board:
                    {
                        int before = f.Y > 0 ? Ouija.Stage(f.X) : Ouija.Stage(BoardOpen); sitters = f.A; BoardOpen = f.X; if (Board) Board.Told(f.S, before);
                        break;
                    }
                case Msg.Sprinkle: { flasks[f.A] = f.B >> 4; if (f.Y > -100 && Hell) Hell.Splash(new Vector3(f.X, f.Y, f.Z), f.W, f.B & 15); break; }
            }
        }
        /// <summary>A joiner hears where it is.</summary>
        void DemonSeen(byte[] d)
        {
            if (Hosting || !Running || !DemonSight.Read(d, out var s) || s.Phase != Calling) return;
            Below = s; CallT = s.T;
        }
        /// <summary>Every console keeps the clock between what it is told.</summary>
        void DemonClock(float dt) { if (!Hosting && Calling != RitePhase.Quiet) CallT += dt; }

        void DemonCatchUp(int to)
        {
            if (night == null) return; void Tell(Fx f) => Net.Send(Pack(f), true, to);
            var r = night.Rite; if (r.Phase != RitePhase.Quiet) Tell(new Fx { K = Msg.Rite, A = (int)r.Phase, B = (int)r.Cause, W = (float)r.End, X = r.T, Y = 1 });
            foreach (var f in flasks) Tell(new Fx { K = Msg.Sprinkle, A = f.Key, B = f.Value << 4, Y = -1000 });
            var seen = BoardFx(""); seen.Y = 1; Tell(seen);   // without the noises it made getting there
        }
    }
}
