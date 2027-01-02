using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Phasmo.Core;
using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Phasmo
{
    public enum Msg : byte { Take, Drop, Use, Door, Light, Fuse, Say, Hide, Leave, Guess, /* host only: */ Names, Start, Item, DoorSet, LightSet, Power, Ghost, Dead, Results, Toast, Did, Goals, /* client: */ Ready, Shot, Gadget, /* later additions, host only: */ Sky, Bolt, Curse, Recap, Kit, Contract, /* a spoken line: asked by a player, told by the host */ Bark, /* host only: the crew start (or drop) a conversation */ Banter, /* Ashmaw and the spirit board; Sit is the only one of these a client sends: */ Rite, Demon, Board, Sit, Sprinkle, /* the dead stirring (a client asks, the host tells) */ Stir, /* a ghost wearing one of the crew */ Possess }
    public struct Fx { public Msg K; public int A, B; public float X, Y, Z, W; public string S; }

    public class Item { public int Id, Holder = -1; public Gear Kind; public bool On, Spent; public Vector3 Pos; public float Yaw; public ItemView View; }
    public class Mate { public int Id; public string Name; public Vector3 Pos; public float Yaw, Pitch, Noise, Sanity = 100, Seen; public bool Crouch, Run, Torch = true, Hidden, Talking, Walkie; public bool Alive = true; public int Held = -1, Guess = -1, Look; public MateView View; public bool Inside => World.I != null && World.I.Here(Pos) != null; }

    /// <summary>One job. The host runs the ghost and decides what happens; everyone else sends what they do and shows what comes back.</summary>
    public partial class Match : MonoBehaviour
    {
        public static Match I; public NetLink Net; public readonly Dictionary<int, Mate> Mates = new Dictionary<int, Mate>(); public readonly List<Item> Items = new List<Item>(); public bool Running, Over; public GhostBrain Brain; public int Difficulty, MeId; public GhostView Ghost; public string Truth; public bool Hunting; public readonly VoiceMemory Stolen = new VoiceMemory(); public GhostIdentity Who; public float Clock, OverAt; public Objectives Goals; public CaseFile Case; string goalsSent; public int GoalPay => (Goals == null ? 0 : Goals.List.Where(g => g.Done).Sum(g => g.Reward)) + Album.Total; readonly HashSet<string> did = new HashSet<string>(); ushort echoSeq;
        public bool Hosting => Net == null || Net.Hosting; public Mate Me => Mates.TryGetValue(MeId, out var m) ? m : null; readonly Senses senses = new Senses(); float sendT, allDead, printT; byte[][] echo; int echoAt; float echoT; Vector3 echoPos; public readonly Dictionary<int, float> Prints = new Dictionary<int, float>(); public event Action<Happening> OnGhost; public Action<string> Toast = _ => { };

        public static Match Create(NetLink net, string name) { if (I) I.Detach(); var m = I = new GameObject("Match").AddComponent<Match>(); m.Net = net; m.MeId = net == null ? 0 : net.Me; if (m.Hosting) m.Mates[0] = new Mate { Id = 0, Name = name }; if (net != null) { net.Got += m.Got; net.Joined += m.Joined; net.Left += m.LeftGame; net.Error += m.NetError; } return m; }
        void OnDestroy() { Unhook(); Stolen.Wipe(); foreach (var i in Items) if (i.View) Destroy(i.View.gameObject); foreach (var m in Mates.Values) if (m.View) Destroy(m.View.gameObject); if (Ghost) Destroy(Ghost.gameObject); if (Station) Destroy(Station.gameObject); if (skies) Destroy(skies.gameObject); CurioEnd(); DemonEnd(); if (I == this) I = null; }
        void SendNames() => Emit(new Fx { K = Msg.Names, S = string.Join("\n", Mates.Values.Select(m => m.Id + "\t" + m.Name)) });

        public void SendNamesNow() { Emit(new Fx { K = Msg.Toast, A = -2 }); SendNames(); }
        // ---------- messages ----------
        static byte[] Pack(byte type, Action<BinaryWriter> f) { using (var s = new MemoryStream()) using (var w = new BinaryWriter(s)) { w.Write(type); f(w); w.Flush(); return s.ToArray(); } }
        static byte[] Pack(Fx f) => Pack(1, w => { w.Write((byte)f.K); w.Write(f.A); w.Write(f.B); w.Write(f.X); w.Write(f.Y); w.Write(f.Z); w.Write(f.W); w.Write(f.S ?? ""); });
        void Got(int from, byte[] d)
        {
            var r = new BinaryReader(new MemoryStream(d)); switch (r.ReadByte())
            {
                case 1: var f = new Fx { K = (Msg)r.ReadByte(), A = r.ReadInt32(), B = r.ReadInt32(), X = r.ReadSingle(), Y = r.ReadSingle(), Z = r.ReadSingle(), W = r.ReadSingle(), S = r.ReadString() }; if (Hosting) Handle(f, from); else Apply(f); break;
                case 2: if (!Hosting || !Running || inJob.Contains(from)) ReadMates(r, from); break;   // someone still loading in is standing in the hideout
                case 3: if (!Hosting && Ghost) { Ghost.Net(new Vector3(r.ReadSingle(), 0, r.ReadSingle()), r.ReadSingle(), r.ReadSingle(), (Mood)r.ReadByte()); Ghost.InLair(r.ReadByte()); } break;
                case 4: int who = Hosting ? from : r.ReadByte(); if (Hosting) r.ReadByte(); byte flags = r.ReadByte(); if (Hosting) flags &= 3; ushort seq = r.ReadUInt16(); var pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); var frame = r.ReadBytes(r.ReadUInt16()); Voice(who, flags, seq, pos, frame); break;
                case DemonSight.Type: DemonSeen(d); break;
                default: LobbyGot(from, d); HideoutGot(from, d); break;
            }
        }
        /// <summary>My own character is whatever I last picked; a friend who changes theirs gets a new body.</summary>
        void Dress()
        {
            if (Me != null) Me.Look = Cast.Clamp(Prefs.S.Character);
            if (!Running) return;   // in the hideout, Hideout looks after the bodies
            foreach (var m in Mates.Values) if (m.Id != MeId && m.View && m.View.Look != m.Look) { Destroy(m.View.gameObject); m.View = MateView.Create(m); }
        }
        /// <summary>I did something.</summary>
        public void Do(Fx f) { if (Hosting) Handle(f, MeId); else Net.Send(Pack(f), true); }
        /// <summary>Host: this happened, for everyone.</summary>
        /// <summary>The ghost moves doors on every console at once, each timing it for itself. When the host's is done it
        /// says where the door really ended up, so nobody is left looking at a different door.</summary>
        public void SettleDoor(int door)
        {
            var w = World.I; if (Hosting && Running && w != null && door >= 0 && door < w.Doors.Count) Emit(new Fx { K = Msg.DoorSet, A = door, X = w.Doors[door].Open, W = 1 });
        }
        void Emit(Fx f) { if (Net != null) Net.Send(Pack(f), true); Apply(f); }

        void ReadMates(BinaryReader r, int from)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++)
            {
                int id = r.ReadByte(); var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); float yaw = r.ReadSingle(), pitch = r.ReadSingle(), noise = r.ReadSingle(), san = r.ReadSingle(); byte b = r.ReadByte(); int held = r.ReadSByte(); int look = Cast.Clamp(r.ReadByte()); if (Hosting) id = from; if (!Mates.TryGetValue(id, out var m)) continue; if (id != MeId) m.Look = look; if (!Hosting) m.Sanity = san; if (id == MeId) continue;
                m.Pos = p; m.Yaw = yaw; m.Pitch = pitch; m.Noise = noise; m.Crouch = (b & 1) != 0; m.Run = (b & 2) != 0; m.Torch = (b & 4) != 0; m.Hidden = (b & 8) != 0; m.Held = held; m.Seen = Time.time;
            }
        }
        static void WriteMate(BinaryWriter w, Mate m) { w.Write((byte)m.Id); w.Write(m.Pos.x); w.Write(m.Pos.y); w.Write(m.Pos.z); w.Write(m.Yaw); w.Write(m.Pitch); w.Write(m.Noise); w.Write(m.Sanity); w.Write((byte)((m.Crouch ? 1 : 0) | (m.Run ? 2 : 0) | (m.Torch ? 4 : 0) | (m.Hidden ? 8 : 0))); w.Write((sbyte)m.Held); w.Write((byte)m.Look); }

        // ---------- voice: 1 = walkie, 2 = dead, 4 = stolen by the Echo, 8 = possessed and surfacing (host only) ----------
        public void SendVoice(byte[] frame, bool walkie, ushort seq) { var me = Me; if (me == null) return; byte f = (byte)((walkie ? 1 : 0) | (me.Alive ? 0 : 2)); if (Hosting) Voice(MeId, f, seq, me.Pos, frame); else Net.Send(VoicePacket(MeId, f, seq, me.Pos, frame), false); }
        static byte[] VoicePacket(int id, byte flags, ushort seq, Vector3 p, byte[] frame) => Pack(4, w => { w.Write((byte)id); w.Write(flags); w.Write(seq); w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write((ushort)frame.Length); w.Write(frame); });
        void Voice(int who, byte flags, ushort seq, Vector3 pos, byte[] frame)
        {
            if (frame.Length < 4 || frame.Length > 1200) return;
            if (Hosting)
            {
                // The host says who is dead, not the speaker, and once the job is over everyone can talk to everyone.
                bool dead = Running && !Over && (flags & 4) == 0 && Mates.TryGetValue(who, out var m) && !m.Alive; flags = (byte)(dead ? flags | 2 : flags & ~2); if (!dead && Running && !Over && Surfacing(who)) flags |= 8; if (Net != null) foreach (var o in Mates.Values) if (o.Id != who && o.Id != MeId && (!dead || !o.Alive)) Net.Send(VoicePacket(who, flags, seq, pos, frame), false, o.Id);
                if (Running && !Over && !dead && (flags & 4) == 0 && Brain != null && Brain.Type.Name == "Echo") { var pcm = VoiceCodec.Decode(frame); Stolen.Add(who, frame, VoiceCodec.Loudness(pcm, 0, pcm.Length), Time.unscaledTime); }
            }
            if ((flags & 4) == 0 && who == MeId) return; if ((flags & 2) != 0 && Me != null && Me.Alive) return; VoiceChat.I.Hear(who, seq, frame, (flags & 4) != 0, (flags & 1) != 0, (flags & 2) != 0, pos, (flags & 8) != 0);
        }

        // ---------- the host decides ----------
        static Fx ItemFx(Item i) => new Fx { K = Msg.Item, A = i.Id, B = (i.Holder + 1) | (i.On ? 64 : 0) | (i.Spent ? 128 : 0), X = i.Pos.x, Y = i.Pos.y, Z = i.Pos.z, W = i.Yaw };
        void SendItem(Item i) => Emit(ItemFx(i));
        void Handle(Fx f, int from)
        {
            if (!Mates.TryGetValue(from, out var m)) return; if (f.K == Msg.Ready) { kits[from] = JobSetup.ReadKit(f.S); ClientReady(from); return; } if (f.K == Msg.Guess) { if (!Over) m.Guess = f.A; return; }   /* locked once the job is over: the ending shows what it was */ if (f.K == Msg.Stir) { StirAsk(f, m, from); return; } if (!Running || Over || !m.Alive) return; var w = World.I; if (Puppeted(f, from, w)) return; Item it = (f.K == Msg.Take || f.K == Msg.Drop || f.K == Msg.Use) && f.A >= 0 && f.A < Items.Count ? Items[f.A] : null;
            switch (f.K)
            {
                case Msg.Sit: BoardSit(from, f.A == 1); break;
                case Msg.Possess: PossessAsk(f, from); break;
                case Msg.Bark: if (f.B >= 0 && f.B < Chatter.Lines.Length) Emit(new Fx { K = Msg.Bark, A = from, B = f.B }); break;
                case Msg.Take: if (it != null && it.Holder < 0 && Items.Count(i => i.Holder == from) < 3 && Vector3.Distance(it.Pos, m.Pos) < 4 && !(it.Spent && GearBook.StaysWhenSpent(it.Kind))) { it.Holder = from; if (GearBook.OffWhenTaken(it.Kind)) it.On = false; SendItem(it); } break;
                case Msg.Drop: if (it != null && it.Holder == from) { it.Holder = -1; it.Pos = OffTheHole(new Vector3(f.X, f.Y, f.Z)); it.Yaw = f.W; if (it.Kind == Gear.Cross) it.On = false; SendItem(it); } break;
                case Msg.Use: if (it != null && (it.Holder == from || it.Holder < 0)) UseItem(it, m, f); break;
                case Msg.Door: if (f.A >= 0 && f.A < w.Doors.Count && !w.Doors[f.A].Def.arch) { if ((Hunting || DoorHeld) && w.Doors[f.A].Def.b == "Outside") { Emit(new Fx { K = Msg.Toast, A = from, S = "It won't open." }); break; } if (w.Doors[f.A].Open > .5f) Noticed(Deed.DoorShut, w.Doors[f.A].Def.x, w.Doors[f.A].Def.z, w.Doors[f.A].Def.name); Emit(new Fx { K = Msg.DoorSet, A = f.A, X = w.Doors[f.A].Open > .5f ? 0 : 1 }); } break;
                case Msg.Light: if (f.A >= 0 && f.A < w.Lights.Count && !w.Lights[f.A].On) Noticed(Deed.LightOn, w.Lights[f.A].Def.x, w.Lights[f.A].Def.z); if (f.A >= 0 && f.A < w.Lights.Count) Emit(new Fx { K = Msg.LightSet, A = f.A, B = w.Lights[f.A].On ? 0 : 1 }); break;
                case Msg.Fuse: Emit(new Fx { K = Msg.Power, A = w.Power ? 0 : 1 }); break;
                case Msg.Hide: Note(RecapKind.Hid, from); Emit(new Fx { K = Msg.Hide, A = f.A, B = from }); break;
                case Msg.Say: banter?.Voices(); Sense(); { var h = Speech.Understand(f.S, Brain.Who); if (h.Intent != Intent.None && m.Inside) Goals?.Did("question", from); if (h.Intent != Intent.None) Emit(new Fx { K = Msg.Gadget, A = 0, B = from, S = f.S }); } if (night == null || !night.Rite.Active) Brain.Hear(f.S, from, senses); DemonHeard(f.S, m); break;
                case Msg.Did: Goals?.Did(f.S, from); Chronicle(f.S, from); break;
                case Msg.Shot: HandleShot(f, m, from); break;
                case Msg.Leave: if (DoorHeld) { Emit(new Fx { K = Msg.Toast, A = from, S = "The front door is held fast. Not yet." }); break; } if (Hunting) { Emit(new Fx { K = Msg.Toast, A = from, S = "Not while it's hunting." }); break; } var far = Mates.Values.FirstOrDefault(q => q.Alive && !Aboard(q)); if (far != null) Emit(new Fx { K = Msg.Toast, A = -1, S = "Waiting for " + far.Name + " to get to the van." }); else Finish(); break;
            }
        }
        void UseItem(Item it, Mate m, Fx f)
        {
            if (f.K == Msg.Use) { var at = OffTheHole(new Vector3(f.X, f.Y, f.Z)); f.X = at.x; f.Z = at.z; }
            if (UseHoly(it, m) || UseGear(it, m, f)) return;
            switch (it.Kind)
            {
                case Gear.Smoke: if (it.Spent || it.Holder != m.Id) return; it.Spent = it.On = true; SendItem(it); PossessSmoke(m); if (!World.I.House.Above(m.Pos.x, m.Pos.y, m.Pos.z)) Brain.Repel(new P(m.Pos.x, m.Pos.z)); break;
                case Gear.Salt: if (it.Spent || it.Holder != m.Id) return; it.Spent = true; it.Holder = -1; it.Pos = new Vector3(f.X, f.Y, f.Z); it.Yaw = f.W; SendItem(it); if (!World.I.House.Above(f.X, f.Y, f.Z)) senses.Salt.Add(new P(f.X, f.Z)); break;
                case Gear.Ward: case Gear.Book: if (it.Holder != m.Id) return; it.Holder = -1; it.On = true; it.Pos = new Vector3(f.X, f.Y, f.Z); it.Yaw = f.W; SendItem(it); break;
                default: it.On = !it.On; SendItem(it); break;
            }
        }
        /// <summary>I managed one of the side jobs. Only the first time counts.</summary>
        public void Did(string what) { if (Running && !Over && did.Add(what)) Do(new Fx { K = Msg.Did, S = what }); }
        void Finish() { if (Over) return; if (Goals != null) { Goals.Did("finish", 0); Emit(new Fx { K = Msg.Goals, S = Goals.Pack() }); } SendStory(); Emit(new Fx { K = Msg.Results, A = Array.IndexOf(GhostBook.All, Brain.Type), S = Brain.Who.Full + "\t" + string.Join(",", Mates.Values.Select(m => m.Id + ":" + m.Guess)) }); }

        void Sense()
        {
            var w = World.I; senses.PowerOn = w.Power; Watch(w); senses.Candles.Clear(); senses.Wards.Clear(); senses.BookNear = false; Stolen.Tick(Time.unscaledTime); senses.Voices = Stolen.Known;
            foreach (var i in Items) { var hold = i.Holder >= 0 && Mates.TryGetValue(i.Holder, out var hm) ? hm.Pos : i.Pos; var p = new P(hold.x, hold.z); if (w.House.Above(hold.x, hold.y, hold.z)) continue; /* in the yard, over the cellar */ if (i.Kind == Gear.Candle && i.On && (i.Holder < 0 || Mates.TryGetValue(i.Holder, out var cm) && cm.Held == i.Id)) senses.Candles.Add(p); if (i.Holder >= 0) continue; if (i.Kind == Gear.Ward && i.On) senses.Wards.Add(p); if (i.Kind == Gear.Book && i.On && !i.Spent) { senses.BookNear = true; senses.Book = p; } }
            foreach (var m in Mates.Values)
            {
                var s = SoulOf(m.Id); if (s == null) senses.Souls.Add(s = new Soul { Id = m.Id, Sanity = m.Sanity }); s.At = new P(m.Pos.x, m.Pos.z); s.Inside = m.Inside; s.Hidden = m.Hidden; s.Alive = m.Alive; s.Noise = Mathf.Max(m.Noise, m.Run ? .3f : 0) * (s.Inside ? 1 : 1 - VoiceMask); s.RoomLit = w.Lit(w.Here(m.Pos)); s.Torch = m.Torch; s.Low = m.Crouch; s.Yaw = m.Yaw;
                var held = m.Held >= 0 && m.Held < Items.Count ? Items[m.Held] : null; s.Radio = RadioBy(m); s.Gear = held != null && held.On && held.Kind != Gear.Candle && held.Kind != Gear.Book && held.Kind != Gear.Smoke && held.Kind != Gear.Lighter; m.Sanity = s.Sanity;
            }
            for (int i = senses.Souls.Count - 1; i >= 0; i--) if (!Mates.ContainsKey(senses.Souls[i].Id)) senses.Souls.RemoveAt(i);
        }

        void Update()
        {
            Net?.Poll(); SayReady(); Dress(); if (!Running) return; Clock += Mathf.Min(Time.deltaTime, .1f); var me = Me; if (me == null) return;
            if (Hosting && !Over && Time.deltaTime > 0)
            {
                Sense(); if (night != null && night.Rite.Active) Brain.Cower(Mathf.Min(Time.deltaTime, .1f), senses); else Brain.Tick(Mathf.Min(Time.deltaTime, .1f), senses); DemonTick(Mathf.Min(Time.deltaTime, .1f)); GearTick(Mathf.Min(Time.deltaTime, .1f)); WeatherTick(Mathf.Min(Time.deltaTime, .1f)); RecapTick(Mathf.Min(Time.deltaTime, .1f)); BanterTick(Mathf.Min(Time.deltaTime, .1f)); PossessTick(Mathf.Min(Time.deltaTime, .1f)); foreach (var s in senses.Souls) if (Mates.TryGetValue(s.Id, out var m)) m.Sanity = s.Sanity;
                if (Brain.Events.Count > 0) { foreach (var e in Brain.Events.ToArray()) React(e); Brain.Events.Clear(); } VeilTick(); if (Goals != null) { Goals.Tick(Time.deltaTime, LowestSanity()); var gs = Goals.Pack(); if (gs != goalsSent) { goalsSent = gs; Emit(new Fx { K = Msg.Goals, S = gs }); } } Ghost.Net(new Vector3(Brain.Pos.x, 0, Brain.Pos.z), Brain.Yaw, Brain.Moving, Brain.Mood); PlayEcho();
                if (NobodyLeft()) { allDead += Time.deltaTime; if (allDead > 9) Finish(); } else allDead = 0;
            }
            DemonClock(Mathf.Min(Time.deltaTime, .1f));
            sendT -= Time.deltaTime; if (sendT > 0 || Net == null) return; sendT = .05f;
            if (Hosting && Rising) Net.SendLatest(DemonSight.Channel, Below.Write());
            if (Hosting) { Net.SendLatest(0, Pack(2, w => { w.Write((byte)Mates.Count); foreach (var m in Mates.Values) WriteMate(w, m); })); if (Brain != null) Net.SendLatest(1, Pack(3, w => { w.Write(Brain.Pos.x); w.Write(Brain.Pos.z); w.Write(Brain.Yaw); w.Write(Brain.Moving); w.Write((byte)Brain.Mood); w.Write((byte)Array.IndexOf(World.I.House.rooms, Brain.Lair)); })); }
            else Net.SendLatest(0, Pack(2, w => { w.Write((byte)1); WriteMate(w, me); }));
        }
        /// <summary>Streams a stolen voice clip from where the Echo is waiting.</summary>
        void PlayEcho()
        {
            if (echo == null) return; echoT -= Time.deltaTime; while (echo != null && echoT <= 0) { echoT += .04f; Voice(echoWho, echoFlags, echoSeq++, echoPos, echo[echoAt]); if (++echoAt >= echo.Length) echo = null; }
        }
        void React(Happening e)
        {
            Goals?.See(e); Chronicle(e); if (e.Clue || Brain.SurgeLevel > 0) veil?.Sign(Clock);   // the dead keep out of the way of anything real
            var w = World.I; var at = w.OnFloor(e.At.x, e.At.z);
            switch (e.Act)
            {
                case Act.DoorMove: int d = w.Doors.FindIndex(v => v.Def.name == e.Word); if (d >= 0) Emit(new Fx { K = Msg.DoorSet, A = d, X = Mathf.Clamp01(w.Doors[d].Open > .5f ? UnityEngine.Random.Range(0, .4f) : UnityEngine.Random.Range(.3f, 1f)), B = 1 }); break;
                case Act.LightFlip: var r = RoomOf(e); int l = w.Lights.FindIndex(v => v.Room == r); if (l >= 0) Emit(new Fx { K = Msg.LightSet, A = l, B = w.Lights[l].On ? 0 : 1 }); break;
                case Act.PowerCut: Emit(new Fx { K = Msg.Power, A = 0 }); break;
                case Act.CandleOut: var c = Items.Where(i => i.Kind == Gear.Candle && i.On).OrderBy(i => ((i.Holder >= 0 && Mates.TryGetValue(i.Holder, out var hm) ? hm.Pos : i.Pos) - at).sqrMagnitude).FirstOrDefault(); if (c != null) { c.On = false; SendItem(c); } break;
                case Act.SaltStep: Trodden(at); break;
                case Act.Writing: var b = Items.FirstOrDefault(i => i.Kind == Gear.Book && i.On && i.Holder < 0); if (b != null) { b.Spent = true; SendItem(b); } break;
                case Act.Kill: if (Mates.TryGetValue(e.Target, out var m)) { Spill(m); Emit(new Fx { K = Msg.Dead, A = m.Id }); } break;
                case Act.StartHunt: int fd = w.Doors.FindIndex(v => v.Def.b == "Outside"); Emit(new Fx { K = Msg.DoorSet, A = fd, X = 0, B = 2 }); break;
                case Act.Lure: if (e.Voice >= 0) { echo = Stolen.Steal(e.Voice); echoFlags = (byte)(e.Word == "radio" ? 5 : 4); echoAt = 0; echoT = 1.5f; echoPos = at + Vector3.up * 1.6f; echoWho = VoiceMix.Borrowed + e.Voice; } break;
                case Act.Carry: if (!CarryOff(ref e)) return; at = w.OnFloor(e.At.x, e.At.z); break;
                case Act.Throw: if (e.Word == "gear") e.Word = Toss(e); GhostDoes(e); break;
                case Act.Repelled: if (e.Word == "ward") { var wd = Items.Where(i => i.Kind == Gear.Ward && i.On && i.Holder < 0).OrderBy(i => (i.Pos - at).sqrMagnitude).FirstOrDefault(); if (wd != null) { wd.On = false; wd.Spent = true; SendItem(wd); } } break;
                default: GhostDoes(e); break;
            }
            if (e.Act == Act.SaltStep && e.Clue) saltMarks.Add(e.At);
            if (e.Act != Act.Turn && e.Act != Act.Prowl) BanterStop(at);
            Emit(new Fx { K = Msg.Ghost, A = (int)e.Act, B = e.Target, X = e.At.x, Y = Brain.SurgeLevel, Z = e.At.z, W = e.Clue ? 1 : 0, S = e.Word });
        }

        // ---------- everyone shows it ----------
        void Apply(Fx f)
        {
            // In the lobby (or still on the way into a job) there is no house to change. Catching up brings it all.
            if (!Running && f.K != Msg.Names && f.K != Msg.Start && f.K != Msg.Toast) return;
            var w = World.I; switch (f.K)
            {
                case Msg.Names: { var keep = new HashSet<int>(); foreach (var line in f.S.Split('\n')) { var q = line.Split('\t'); int id = int.Parse(q[0]); keep.Add(id); if (!Mates.TryGetValue(id, out var m)) Mates[id] = m = new Mate { Id = id }; m.Name = q[1]; if (Running && id != MeId && m.Alive && m.View == null) { m.Pos = w.VanSpot; m.View = MateView.Create(m); } } foreach (var id in Mates.Keys.Where(k => !keep.Contains(k)).ToList()) { if (Mates[id].View) Destroy(Mates[id].View.gameObject); Mates.Remove(id); } break; }
                case Msg.Start: if (!Running) { kit = JobSetup.ReadKit(f.S); StartJob(f.A, f.B, (int)f.Y); Clock = f.X; } break;
                case Msg.Goals: if (!Hosting && Goals != null) Goals.Unpack(f.S); break;
                case Msg.Sky: TakeSky((WeatherKind)f.A, f.X, f.Y, f.Z, f.W); break; case Msg.Bolt: if (skies) skies.Strike(f.W); break;
                case Msg.Recap: Story = Recap.FromText(f.S); break; case Msg.Curse: ApplyCurse(f); break;
                case Msg.Kit: TakeKit(f.S); break; case Msg.Contract: TakeContract(f.A, f.B); break; case Msg.Guess: if (!Hosting) App.I.Recall(f.A); break;
                case Msg.Bark: if (f.A != MeId && f.B >= 0 && f.B < Chatter.Lines.Length && Mates.TryGetValue(f.A, out var speaker) && speaker.View) speaker.View.Say(Chatter.Lines[f.B].id); break;
                case Msg.Banter: Converse(f.A, f.B); break;
                case Msg.Shot: ApplyShot(f); break; case Msg.Gadget: ApplyGadget(f); break;
                case Msg.Item: { var i = Items[f.A]; bool was = i.On; int old = i.Holder; i.Holder = (f.B & 63) - 1; i.On = (f.B & 64) != 0; i.Spent = (f.B & 128) != 0; i.Pos = new Vector3(f.X, f.Y, f.Z); i.Yaw = f.W; i.View.Changed(old, was); break; }
                case Msg.DoorSet: { var d = w.Doors[f.A]; if (d.Pivot == null) break; bool shut = f.X < .1f && d.Open > .1f; d.Open = f.X; d.Told++; d.Slam = f.B == 2 || shut && f.B == 1; if (f.W == 0) Art.Play(f.B == 2 || shut && f.B == 1 ? "slam" : shut ? "latch" : "creak", d.Pivot.position + Vector3.up, f.B == 0 ? .5f : .8f, 14, UnityEngine.Random.Range(.85f, 1.1f)); break; }
                case Msg.LightSet: { var l = w.Lights[f.A]; l.On = f.B != 0; if (f.W == 0) Art.Play("switch", l.Switch.position, .7f, 8); break; }
                case Msg.Power: w.Power = f.A != 0; if (f.W == 0) Art.Play("breaker", new Vector3(w.House.fuseX, 1.5f, w.House.fuseZ), 1, 30); break;
                case Msg.Hide: if (f.A >= 0 && f.A < w.Hides.Count) { w.Hides[f.A].Open = 1; Art.Play("creak", w.Hides[f.A].Inside + Vector3.up, .35f, 8, 1.3f); } break;
                case Msg.Ghost: { var e = new Happening { Act = (Act)f.A, Target = f.B, At = new P(f.X, f.Z), Word = f.S, Clue = f.W > 0, Voice = -1 }; if (e.Act == Act.WarnHunt || e.Act == Act.StartHunt) Hunting = true; if (e.Act == Act.EndHunt) { Hunting = false; CallBack(); } if (e.Act == Act.Handprint) Prints[w.Doors.FindIndex(d => d.Def.name == e.Word)] = Time.time + 120; Ghost.React(e, Mathf.RoundToInt(f.Y)); if (f.Y >= 0) OnGhost?.Invoke(e); Moved(e); break; }
                case Msg.Dead: Casualty = true; if (Mates.TryGetValue(f.A, out var v)) { v.Alive = false; if (f.A == MeId) Player.I.Die(); else if (f.W > 0) { if (v.View) Destroy(v.View.gameObject); v.View = null; } else { if (v.View) v.View.Fall(FallsAt(v)); Art.Play("kill", v.Pos + Vector3.up, 1, 30); Toast(v.Name + " stopped answering."); } } break;
                case Msg.Rite: case Msg.Demon: case Msg.Board: case Msg.Sprinkle: DemonApply(f); break;
                case Msg.Stir: StirApply(f); break; case Msg.Possess: PossessApply(f); break;
                case Msg.Results: { Over = true; OverAt = Time.time; Hunting = false; Stolen.Wipe(); var q = f.S.Split('\t'); Truth = q[0]; foreach (var g in q[1].Split(',')) { var a = g.Split(':'); if (Mates.TryGetValue(int.Parse(a[0]), out var m)) m.Guess = int.Parse(a[1]); } App.I.ShowResults(f.A); break; }
                case Msg.Toast: if (f.A == -2) { if (!Hosting) { App.I.FollowToLobby(); } break; } if (f.A < 0 || f.A == MeId) Toast(f.S); break;
            }
        }
        void StartJob(int seed, int diff, int map)
        {
            HideoutLeave(); Converse(-1, 0); banter = null; Difficulty = diff; var w = World.Load(map); MapId = w.Map.Id; var spawn = w.VanSpot; var known = Prepare(w, seed); var rules = known.Rules; Goals = new Objectives(new System.Random(seed ^ 77), Brain?.Shown, Mates.Count); Case = new CaseFile(Who, null, new System.Random(seed ^ 991), MapId); w.Notes(Case); WeatherBegin(seed); LoreBegin(seed);
            Album = new PhotoBook(); motionCool.Clear(); shots.Clear(); shotAt = -9; Station = VanStation.Create(this); var kinds = GearBook.Loadout();
            for (int i = 0; i < kinds.Length; i++) { var p = Station.Stock(i, out float facing); var it = new Item { Id = i, Kind = kinds[i], Pos = p, Yaw = facing }; it.View = ItemView.Create(it); Items.Add(it); }
            CurioBegin(seed); DemonBegin(seed); VeilBegin(seed); PossessBegin(seed); foreach (var m in Mates.Values) { m.Sanity = rules.StartSanity; m.Pos = spawn; if (m.Id != MeId) m.View = MateView.Create(m); } GhostView.Seed = seed; Ghost = GhostView.Create(this); Running = true; Haunting.I.Begin(seed ^ (MeId * 7919)); App.I.StartPlaying(w.Van.TransformPoint(new Vector3(-.45f + .4f * MeId, .58f, -.9f)), w.Van.eulerAngles.y); Toast(Terms.FuseStartsOn ? "Get your gear. The power's on." : "Get your gear. The power's out. The fuse box is in the " + (string.IsNullOrEmpty(w.House.fuseRoom) ? "utility room" : w.House.fuseRoom) + ".");
        }
    }
}
