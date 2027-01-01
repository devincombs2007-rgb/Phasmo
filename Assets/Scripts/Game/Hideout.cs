using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
using S = Phasmo.Kit;
namespace Phasmo
{
    /// <summary>
    /// The place the crew waits in before a job and comes back to after one. It builds the room, walks you around it,
    /// runs the hoop and the dartboard and shows your friends. The menus laid over it are in HideoutUI.cs.
    /// </summary>
    public sealed partial class Hideout : MonoBehaviour
    {
        public static Hideout I; public static bool Open => I != null;
        /// <summary>Well clear of the farm, and further than the camera can see.</summary>
        public static readonly Vector3 Origin = new Vector3(0, 0, 400);
        public enum Spot { None, Board, Gear, Trophies, Ball, Darts, Games }

        public Match M; public TrophyBook Book;
        /// <summary>Set every frame by the menus: whether the sticks belong to the body.</summary>
        public bool Free;
        public Spot Looking; public float Meter, Distance, Pop = -9; public bool Charging, Aiming; public string PopText = ""; public Color PopColour;
        public IReadOnlyList<Posting> Postings = Array.Empty<Posting>(); int postedFor = int.MinValue;
        HideoutRoom room; HideoutCourt court; BallerRig mine; readonly Dictionary<int, Friend> friends = new Dictionary<int, Friend>();
        class Friend { public MateView View; public BallerRig Rig; public Vector3 Last; public float Pace; }
        /// <summary>The button is up and the arms are on their way to the top; the ball goes when they get there.</summary>
        bool releasing; float releaseT, catchWait;
        /// <summary>Where the meter stood when you last let go, to show for a moment.</summary>
        public float LetMeter, LetWindow, LetAt = -9;
        /// <summary>News from the game, shown across the top.</summary>
        public string Call = ""; public float CallAt = -9;
        readonly int[] ballIn = new int[HideoutCourt.Balls]; readonly Vector3[] drift = new Vector3[HideoutCourt.Balls]; readonly float[] ease = new float[HideoutCourt.Balls];
        int wasCount, wasSpot, wasLetters, wasTurn = -1, wasRound = -1; bool wasRunning;
        int aimBall = -1, dartSum, dartCount, myStreak; float held, moved, textTime; int dartsSeen = DartMix(null); readonly HoopSim hoop = new HoopSim(); bool triggerWas, offDribble;
        AudioSource[] voices; int voice; readonly Dictionary<CourtCue, AudioClip> sounds = new Dictionary<CourtCue, AudioClip>(); AudioClip swish; AudioClip[] bounces, boards;

        public static Hideout Create(Match match)
        {
            var h = I = new GameObject("Hideout play").AddComponent<Hideout>(); h.M = match;
            h.room = new HideoutRoom(Origin, App.I.Type, App.I.Hand); h.court = match.Court = new HideoutCourt { Authority = match.Hosting }; match.BoardHeard = false;
            h.Book = TrophyBook.Load(PlayerPrefs.GetString("trophies", "")); h.Sounds();
            Player.I.Place(Origin + S.V(HideoutLayout.Spawn(match.MeId)), 0);
            h.Arms();
            return h;
        }

        int armsLook;
        /// <summary>My own arms, as whoever I'm playing.</summary>
        void Arms()
        {
            if (mine) Destroy(mine.gameObject);
            armsLook = Cast.Clamp(Prefs.S.Character);
            var p = Art.MakePuppet(Cast.Models[armsLook]); p.enabled = false; mine = p.gameObject.AddComponent<BallerRig>(); mine.Setup(p, true); mine.ArmsOnly(); p.gameObject.SetActive(false);
        }

        public void Close()
        {
            if (I == this) I = null; enabled = false; SaveBook();
            foreach (var f in friends.Values) if (f.View) Destroy(f.View.gameObject); friends.Clear();
            if (mine) Destroy(mine.gameObject); room.Free(); if (room.Root) Destroy(room.Root.gameObject);
            if (M) M.HideoutLeave(); Destroy(gameObject);
        }
        public void SaveBook() { PlayerPrefs.SetString("trophies", Book.Save()); }

        Func<int, H3> whereIs; readonly List<int> goneFriends = new List<int>();
        H3 Local(Vector3 world) { var p = world - Origin; return new H3(p.x, p.y, p.z); }
        public HideoutCourt Court => court;
        public Ball InHand => court.HeldBy(M.MeId);

        void Update()
        {
            if (M == null || M.Running || M.Me == null) return;
            float dt = Mathf.Min(Time.deltaTime, .1f); var me = M.Me; var player = Player.I;
            if (World.I) World.I.Hush = Mathf.Min(World.I.Hush, .2f);      // the night outside stays outside
            court.Authority = M.Hosting;
            if (M.Hosting) court.Keep(M.Mates.Keys, whereIs ??= id => M.Mates.TryGetValue(id, out var m) ? Local(m.Pos) : default);
            court.Tick(dt); if (court.Events.Count > 0) { foreach (var e in court.Events.ToArray()) { Happened(e); M.HideoutTell(e); } court.Events.Clear(); }

            var ball = InHand;
            var eye = Local(player.Head); var f = player.Cam.transform.forward; var look = new H3(f.x, f.y, f.z);
            var feet = Local(player.transform.position);
            Distance = (HideoutLayout.Rim - new H3(feet.X, 0, feet.Z)).Flat;
            Watch(eye, look, feet, ball);
            bool trigger = Free && Trigger(), press = trigger && !triggerWas; triggerWas = Trigger();
            if (Free && Pad.Interact && Looking == Spot.Ball) { M.HideoutDo(HideoutWire.Do.Pick, aimBall); Art.Play("pickup", player.Head, .25f, 4); }
            if (ball != null) Shoot(dt, trigger, press, feet); else { Charging = releasing = false; Meter = 0; }
            if (ball == null) Throw(dt, trigger, press, eye, look); else { Aiming = false; }
            room.Reticle.gameObject.SetActive(Aiming);
            Catch(dt, feet);

            moved = player.Pace > .9f ? .45f : moved - dt;
            ball = InHand;
            // My own arms: only there while I've a ball, or while the last shot is still being followed through.
            int code = ball == null ? BallerRig.Empty : Charging ? offDribble ? BallerRig.PullUp : BallerRig.Winding : BallerRig.Holding;
            if (armsLook != Cast.Clamp(Prefs.S.Character)) Arms();
            bool show = code != BallerRig.Empty || mine.Shooting;
            if (mine.gameObject.activeSelf != show) mine.gameObject.SetActive(show);
            if (show)
            {
                mine.Drive(code, player.Pace, dt);
                if (!mine.Active && code == BallerRig.Empty) mine.gameObject.SetActive(false);
                else if (mine.Bounced) Sound(sounds[CourtCue.Bounce], mine.BallAt, .3f);
            }
            if (!mine.gameObject.activeSelf) { armsView = 1; armsGone = .8f; armsAside = 0; dribbleView = 0; }      // next time they come up from below
            player.Stroll(dt, Free, Origin + S.V(HideoutLayout.Spawn(M.MeId)), 0, EyeLift(dt), Charging, ball != null);
            if (mine.gameObject.activeSelf) PlaceArms(dt);

            me.Pos = player.transform.position; me.Yaw = player.Yaw; me.Pitch = player.LookPitch; me.Crouch = player.Crouching; me.Run = player.Pace > 2.6f; me.Torch = false; me.Hidden = false; me.Noise = 0; me.Alive = true;
            me.Held = Charging ? code : BallerRig.Empty;
            Friends(dt); M.HideoutSend(Time.unscaledDeltaTime); Balls(dt); Room(dt); GameNews();
        }

        /// <summary>Held to shoot: X, or the right trigger.</summary>
        static bool Trigger()
        {
            var g = Gamepad.current; var m = Mouse.current; var k = Keyboard.current;
            return g != null && (g.buttonWest.isPressed || g.rightTrigger.isPressed) || m != null && m.leftButton.isPressed || k != null && k[Key.F].isPressed;
        }

        // ---------- what you're looking at ----------
        void Watch(H3 eye, H3 look, H3 feet, Ball ball)
        {
            Looking = Spot.None; aimBall = -1;
            bool Facing(H3 at, float reach, float cone)
            {
                var d = at - eye; if (d.Flat > reach) return false;
                return H3.Dot(d, look) / Math.Max(.01f, d.Length) > Math.Cos(cone * Math.PI / 180);
            }
            if (ball != null) return;
            var near = court.Nearest(eye, look); if (near != null) { Looking = Spot.Ball; aimBall = near.Id; return; }
            if (feet.Z > HideoutLayout.DartLine - .9f && feet.Z < HideoutLayout.DartLine + .15f && Math.Abs(feet.X - HideoutLayout.Dart.X) < 1 && Facing(HideoutLayout.Dart, 3.4f, 30)) Looking = Spot.Darts;
            else if (Facing(HideoutLayout.Scoreboard, 4.2f, 24)) Looking = Spot.Games;
            else if (Facing(HideoutLayout.JobBoard, 3.2f, 38)) Looking = Spot.Board;
            else if (Facing(HideoutLayout.GearShelf, 3f, 45)) Looking = Spot.Gear;
            else if (Facing(HideoutLayout.TrophyWall, 3.4f, 50)) Looking = Spot.Trophies;
        }

        // ---------- the hoop ----------
        void Shoot(float dt, bool trigger, bool press, H3 feet)
        {
            if (releasing) { releaseT -= dt; if (mine.Ready || releaseT <= 0) Loose(feet); return; }
            if (Free && Pad.Drop) { Charging = false; M.HideoutDo(HideoutWire.Do.Drop); return; }
            if (!Charging)
            {
                if (!press) return;
                var no = court.Game.Refuses(M.MeId, feet); if (no != null) { Say(no, Ui.Bone); return; }
                Charging = true; held = 0; offDribble = moved > 0; return;
            }
            if (!Free) { Charging = false; return; }
            held += dt; Meter = Shooting.Meter(held);
            if (trigger && held < Shooting.ForceAt) return;
            if (held < .2f) { Charging = false; Meter = 0; return; }                          // a pump fake
            var verdict = Shooting.Verdict(Meter, Distance);
            Say(verdict == "Green" ? "GREEN" : verdict.ToUpperInvariant(), verdict == "Green" ? Ui.Green : Ui.Bone);
            LetMeter = Meter; LetWindow = Shooting.Window(Distance); LetAt = Time.time;
            releasing = true; releaseT = .15f; mine.LetGo();
            Pad.Rumble(.1f, .25f, .08f);
        }
        void Loose(H3 feet)
        {
            Charging = releasing = false;
            float yaw = Player.I.Yaw; var from = Shooting.Release(feet, yaw);
            M.HideoutDo(HideoutWire.Do.Shoot, 0, from, Shooting.Velocity(from, yaw, LetMeter));
        }

        /// <summary>A rebound that comes to you is caught; a ball at rest you pick up yourself.</summary>
        void Catch(float dt, H3 feet)
        {
            if ((catchWait -= dt) > 0 || !Free || Aiming || Charging || InHand != null) return;
            foreach (var b in court.Ball)
            {
                if (b.State != BallState.Loose || !b.Live || b.Age < .55f || b.Pos.Y > 1.9f || b.Vel.Length < .4f) continue;
                if (new H3(b.Pos.X - feet.X, 0, b.Pos.Z - feet.Z).Flat > .75f) continue;
                catchWait = .8f; M.HideoutDo(HideoutWire.Do.Pick, b.Id); Art.Play("pickup", Player.I.Head, .25f, 4); return;
            }
        }

        // ---------- the games ----------
        public HoopGame Game => court.Game;
        public int BestShootout => PlayerPrefs.GetInt("hoops_shootout", 0);
        public int BestWorld => PlayerPrefs.GetInt("hoops_world", 0);
        public void StartGame(HoopMode mode) => M.HideoutDo(HideoutWire.Do.Start, (int)mode);
        public void StopGame() => M.HideoutDo(HideoutWire.Do.Stop);
        public static string GameName(HoopMode mode) => mode == HoopMode.World ? "Around the world" : mode == HoopMode.Shootout ? "Shootout" : mode == HoopMode.Horse ? "HORSE" : "Free shooting";

        void Announce(string what) { Call = what; CallAt = Time.time; }
        /// <summary>The countdown, your letters and rings, and who won.</summary>
        void GameNews()
        {
            var g = court.Game; var s = g.Of(M.MeId);
            if (g.Round != wasRound) { wasRound = g.Round; wasSpot = wasLetters = wasCount = 0; wasTurn = -1; }
            if (g.Running && g.Wait > 0) { int count = (int)Math.Ceiling(g.Wait); if (count != wasCount) { wasCount = count; Announce(count.ToString()); Art.Play("beep1", Player.I.Head, .3f, 6); } }
            else if (wasCount > 0) { wasCount = 0; if (g.Running) { Announce("GO"); Art.Play("beep3", Player.I.Head, .35f, 6); } }
            if (s != null)
            {
                if (s.Letters > wasLetters) Announce(HoopGame.Word.Substring(0, Mathf.Min(s.Letters, HoopGame.Word.Length)));
                if (g.Running && g.Mode == HoopMode.World && s.Spot > wasSpot) Announce("NEXT RING");
                wasLetters = s.Letters; wasSpot = s.Spot;
            }
            if (g.Running && g.Mode == HoopMode.Horse && g.Wait <= 0 && g.Turn != wasTurn) { wasTurn = g.Turn; if (g.Turn == M.MeId) Announce("YOUR SHOT"); }
            if (wasRunning && !g.Running && g.Mode != HoopMode.Free)
            {
                Art.Play("gong", Origin + S.V(HideoutLayout.Scoreboard), .5f, 20);
                Announce(g.Winner == M.MeId && g.Seats.Count > 1 ? "YOU WIN" : g.Winner >= 0 && g.Seats.Count > 1 ? NameOf(g.Winner).ToUpperInvariant() + " WINS" : "TIME");
                if (s != null && g.Mode == HoopMode.Shootout && s.Score > BestShootout) { PlayerPrefs.SetInt("hoops_shootout", s.Score); Announce("NEW BEST  " + s.Score); }
                if (s != null && g.Mode == HoopMode.World && s.Done && (BestWorld == 0 || s.Shots < BestWorld)) { PlayerPrefs.SetInt("hoops_world", s.Shots); Announce("NEW BEST  " + s.Shots + " SHOTS"); }
            }
            wasRunning = g.Running;
        }

        // ---------- darts ----------
        void Throw(float dt, bool trigger, bool press, H3 eye, H3 look)
        {
            if (!Aiming) { if (press && Looking == Spot.Darts) { Aiming = true; held = 0; } if (!Aiming) return; }
            if (!Free || look.Z < .2f) { Aiming = false; return; }
            held += dt; var on = eye + look * ((HideoutLayout.Dart.Z - eye.Z) / look.Z); var sway = Darts.Sway(Time.time, held);
            float x = Mathf.Clamp(on.X - HideoutLayout.Dart.X + sway.x, -.6f, .6f), y = Mathf.Clamp(on.Y - HideoutLayout.Dart.Y + sway.y, -.6f, .6f);
            room.Reticle.localPosition = S.V(HideoutLayout.Dart) + new Vector3(x, y, -.05f);
            if (trigger) return;
            Aiming = false; var from = eye + look * .3f; from.Y -= .1f;
            M.HideoutDo(HideoutWire.Do.Throw, 0, from, Darts.Velocity(from, x, y)); Art.Play("switch", Player.I.Head, .2f, 4, 1.8f);
        }

        // ---------- what happened ----------
        public void News(CourtEvent e) => Happened(e);
        void Say(string what, Color colour) { PopText = what; PopColour = colour; Pop = Time.time; }
        void Happened(CourtEvent e)
        {
            var at = Origin + S.V(e.At); bool me = e.Player == M.MeId;
            switch (e.Cue)
            {
                case CourtCue.Make:
                    Sound(e.Clean ? swish : sounds[CourtCue.Make], Origin + S.V(HideoutLayout.Rim), 1);
                    if (!me) break; myStreak++; Book.Shot(true, myStreak, e.Strength); SaveBook();
                    Say((e.Clean ? "SWISH  +" : "IT'S GOOD  +") + e.Points + (myStreak > 1 ? "   x" + myStreak : ""), Ui.Green); Pad.Rumble(.2f, .5f, .18f); break;
                case CourtCue.Miss: if (me) { myStreak = 0; Book.Shot(false, 0, 0); } break;
                case CourtCue.Dart:
                    Sound(sounds[CourtCue.Dart], at, .8f); if (!me) break;
                    dartSum += e.Points; Say(e.Points == 0 ? "off the board" : e.Points.ToString(), e.Points >= 40 ? Ui.Green : Ui.Bone);
                    if (++dartCount == 3) { Book.Round(dartSum); SaveBook(); Say(e.Points + "      round of " + dartSum, Ui.Green); dartSum = dartCount = 0; }
                    break;
                case CourtCue.Rim: hoop.Strike(e.Strength); goto default;
                default: Sound(sounds[e.Cue], at, Mathf.Clamp01(e.Strength / 6)); break;
            }
        }

        // ---------- your friends ----------
        void Friends(float dt)
        {
            goneFriends.Clear(); foreach (var k in friends.Keys) if (!M.Mates.TryGetValue(k, out var there) || !Inside(there)) goneFriends.Add(k);
            foreach (var id in goneFriends) { if (friends[id].View) Destroy(friends[id].View.gameObject); friends.Remove(id); }
            foreach (var m in M.Mates.Values)
            {
                if (m.Id == M.MeId || !Inside(m)) continue; m.Torch = false; m.Alive = true; m.Hidden = false;
                if (!friends.TryGetValue(m.Id, out var f) || !f.View || f.View.Look != m.Look)
                {
                    if (f != null && f.View) { f.View.gameObject.SetActive(false); Destroy(f.View.gameObject); }
                    var view = MateView.Create(m); var rig = view.gameObject.AddComponent<BallerRig>(); rig.Setup(view.GetComponent<Puppet>(), false);
                    friends[m.Id] = f = new Friend { View = view, Rig = rig, Last = view.transform.position };
                }
                var at = f.View.transform.position; var step = at - f.Last; f.Last = at;
                f.Pace = Mathf.Lerp(f.Pace, new Vector2(step.x, step.z).magnitude / Mathf.Max(dt, .001f), Mathf.Clamp01(dt * 6));
                var ball = court.HeldBy(m.Id);
                f.Rig.Drive(ball == null ? BallerRig.Empty : m.Held == BallerRig.Winding || m.Held == BallerRig.PullUp ? m.Held : BallerRig.Holding, f.Pace, dt);
                if (f.Rig.Bounced) Sound(sounds[CourtCue.Bounce], f.Rig.BallAt, .35f);
            }
        }
        bool Inside(Mate m) { var p = Local(m.Pos); return Math.Abs(p.X) < 8.5f && Math.Abs(p.Z) < 6.5f && Math.Abs(p.Y) < 3; }

        // ---------- the balls ----------
        void Balls(float dt)
        {
            foreach (var b in court.Ball)
            {
                var view = room.Balls[b.Id]; var to = Origin + S.V(b.Pos); int now = 0;
                if (b.State == BallState.Held)
                {
                    now = 1 + b.Holder;
                    if (b.Holder == M.MeId) { if (mine.gameObject.activeSelf) to = mine.BallAt; }
                    else if (friends.TryGetValue(b.Holder, out var f) && f.View) to = f.Rig.BallAt;
                }
                // picked up, let go or handed back: slide from where it was seen to where it is, never jump
                if (now != ballIn[b.Id]) { var gap = view.position - to; drift[b.Id] = gap.magnitude < 2.5f ? gap : Vector3.zero; ease[b.Id] = 1; ballIn[b.Id] = now; }
                ease[b.Id] = Mathf.MoveTowards(ease[b.Id], 0, dt / .2f);
                view.position = to + drift[b.Id] * (ease[b.Id] * ease[b.Id]);
                if (b.State == BallState.Held) continue;
                var v = new Vector3(b.Vel.X, 0, b.Vel.Z); if (v.magnitude < .05f) continue;
                var axis = Vector3.Cross(Vector3.up, v);
                // it rolls along the floor; a shot in the air turns backwards off the fingers
                if (b.Pos.Y < HideoutCourt.Radius + .03f) view.rotation = Quaternion.AngleAxis(v.magnitude / HideoutCourt.Radius * 57.3f * dt, axis) * view.rotation;
                else if (b.Live) view.rotation = Quaternion.AngleAxis(-720 * dt, axis) * view.rotation;
            }
        }

        // ---------- the room itself ----------
        void Room(float dt)
        {
            // the net is pushed about by the balls themselves
            hoop.Tick(dt, court.Ball); room.DrawNet(hoop);
            // the ring on the floor: where to shoot from
            bool mark = court.Game.Target(M.MeId, out var spot) || court.Game.Running && court.Game.Mode == HoopMode.Horse && court.Game.Matching;
            if (mark && !court.Game.Target(M.MeId, out spot)) spot = court.Game.Mark;
            room.Mark(mark, S.V(spot), court.Game.Mode, Time.time);
            var darts = DartMix(court.Darts);   // a number, not a string: this is looked at every frame
            if (darts != dartsSeen) { dartsSeen = darts; foreach (Transform old in room.DartRoot) Destroy(old.gameObject); foreach (var d in court.Darts) room.Dart(d); }
            if ((textTime -= dt) > 0) return; textTime = .25f; Writing();
        }

        static int DartMix(List<Stuck> darts) { int h = 17; if (darts != null) foreach (var d in darts) h = unchecked(((h * 31 + d.Player) * 31 + d.X.GetHashCode()) * 31 + d.Y.GetHashCode()); return h; }

        public string NameOf(int id) => M.Mates.TryGetValue(id, out var m) ? m.Name : "?";

        /// <summary>A player's line in the game that's on: what the scoreboard and the screen both say.</summary>
        public string Standing(Seat s)
        {
            var g = court.Game;
            if (g.Mode == HoopMode.Shootout) return s.Score + " pts";
            if (g.Mode == HoopMode.World) return (s.Done ? "home" : "ring " + (s.Spot + 1) + "/" + HoopGame.Spots) + "   " + s.Shots + " shots";
            return s.Letters == 0 ? "-" : HoopGame.Word.Substring(0, Mathf.Min(s.Letters, HoopGame.Word.Length));
        }
        public string ClockText()
        {
            var g = court.Game; if (!g.Running) return g.Winner >= 0 && g.Seats.Count > 1 ? NameOf(g.Winner) + " won" : "Final";
            if (g.Wait > 0) return "Get ready";
            if (g.Mode == HoopMode.Horse) return (g.Turn == M.MeId ? "Your shot" : NameOf(g.Turn) + "'s shot") + "  " + (int)Math.Ceiling(g.TurnLeft);
            int left = (int)Math.Ceiling(g.Left); return left / 60 + ":" + (left % 60).ToString("00");
        }
        void Scoreboard(List<Mate> mates)
        {
            var g = court.Game;
            if (g.Mode == HoopMode.Free)
            {
                room.HoopsTitle.text = "HOOPS";
                room.Hoops.text = string.Join("\n", mates.Select(m => { var l = court.Of(m.Id); return m.Name + "  " + l.Makes + "/" + l.Tries + (l.Streak > 1 ? "  x" + l.Streak : ""); }))
                    + "\n\nbest shootout  " + BestShootout + (BestWorld > 0 ? "\nbest round the world  " + BestWorld + " shots" : "");
                return;
            }
            room.HoopsTitle.text = GameName(g.Mode).ToUpperInvariant();
            room.Hoops.text = ClockText() + "\n\n" + string.Join("\n", g.Seats.OrderByDescending(s => g.Mode == HoopMode.Horse ? -s.Letters : g.Mode == HoopMode.World ? s.Spot * 100 + (s.Done ? 1000 : 0) - s.Shots : s.Score).Select(s => NameOf(s.Player) + "   " + Standing(s)));
        }

        static string Wrap(string text, int width)
        {
            var lines = new List<string>(); var line = "";
            foreach (var word in text.Split(' ')) { if (line.Length > 0 && line.Length + word.Length + 1 > width) { lines.Add(line); line = word; } else line = line.Length == 0 ? word : line + " " + word; }
            lines.Add(line); return string.Join("\n", lines);
        }

        void Writing()
        {
            if (M.BoardSeed != postedFor) { postedFor = M.BoardSeed; Postings = JobSources.Current.For(M.BoardSeed); }
            bool posted = M.Hosting || M.BoardHeard;
            for (int i = 0; i < room.Sheets.Length; i++)
            {
                var p = posted && i < Postings.Count ? Postings[i] : null;
                room.Sheets[i].text = p == null ? "" : MapBook.At(p.Map).Name.ToUpperInvariant() + "\n\n" + Wrap(p.Client, 22) + "\n\n" + Wrap(p.Place, 22) + "\n\n" + Wrap("\"" + p.Call + "\"", 22) + "\n\n" + Wrap("$" + (i == Mathf.Clamp(M.Posting, 0, 2) ? p.PayAt(M.Crew.Difficulty) : p.BonusPay) + " extra: " + p.BonusText, 22) + "\n" + Wrap(JobSetup.Terms(p.Difficulty).Name + ", " + JobSetup.Name(JobSetup.Forecast(p.NightSeed)).ToLowerInvariant(), 22);
            }
            room.Picked.gameObject.SetActive(posted); room.Picked.localPosition = new Vector3((Mathf.Clamp(M.Posting, 0, 2) - 1) * .98f, 0, 0);

            var mates = M.Mates.Values.OrderBy(m => m.Id).ToList();
            room.Crew.text = string.Join("\n", mates.Select(m => m.Name + "   " + (m.Id == 0 ? "driving" : M.Crew.Ready(m.Id) || m.Id == M.MeId && App.I.ImReady ? "ready" : "...")));
            Scoreboard(mates);
            room.DartScores.text = "DARTS\n" + string.Join("\n", mates.Where(m => court.Of(m.Id).DartCount > 0 || court.Of(m.Id).BestRound > 0).Select(m => { var l = court.Of(m.Id); return m.Name + "  " + l.DartSum + "   best " + l.BestRound; }));

            for (int i = 0; i < room.Plaques.Length; i++) { var g = GhostBook.All[i].Name; int n = Book.Named(g); room.Plaques[i].text = n == 0 ? g + "\n- - -" : g + "\nnamed " + n; room.Plaques[i].color = n == 0 ? new Color(.45f, .43f, .4f) : new Color(.95f, .82f, .45f); }
            for (int i = 0; i < room.Frames.Length; i++) { var p = i < Book.Photos.Count ? Book.Photos[i] : null; room.Frames[i].text = p == null ? "no picture yet" : p.Title + "\n" + new string('*', p.Stars) + "\nby " + p.By + "  $" + p.Pay; }
            var marks = Book.Milestones(); for (int i = 0; i < room.Cups.Length && i < marks.Count; i++) room.Cups[i].sharedMaterial = HideoutRoom.CupLit(marks[i].Done);
            room.Records.text = "RECORDS\njobs " + Book.Jobs + "\ncalled right " + Book.Right + "\nbest haul $" + Book.BestHaul + "\nshots " + Book.Makes + "/" + Book.Tries + "\nstreak " + Book.BestStreak + "\nlongest " + Book.Longest.ToString("0.0") + " m\ndarts " + Book.BestRound;
            room.Bank.text = App.I.Standing;
        }

        // ---------- sounds: real recordings (Tools/court_sounds.py); only the dart and a spare swish are made up ----------
        static AudioClip madeSwish, madeDart;
        void Sounds()
        {
            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++) { var g = S.Empty(transform, "court sound"); var a = voices[i] = g.AddComponent<AudioSource>(); a.spatialBlend = 1; a.minDistance = 2.5f; a.maxDistance = 30; a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = 0; a.playOnAwake = false; }
            AudioClip Real(string name) => Resources.Load<AudioClip>("Audio/court_" + name);
            bounces = new[] { Real("bounce0"), Real("bounce1"), Real("bounce2") }; boards = new[] { Real("board0"), Real("board1") };
            sounds[CourtCue.Bounce] = sounds[CourtCue.Miss] = bounces[0]; sounds[CourtCue.Board] = boards[0];
            sounds[CourtCue.Rim] = Real("rim"); sounds[CourtCue.Make] = Real("drop");
            swish = Resources.Load<AudioClip>("Audio/swish");            // a real recording, if one is there
            if (!swish && !(swish = madeSwish)) { var made = HoopSim.Swish(24000); swish = madeSwish = AudioClip.Create("swish", made.Length, 1, 24000, false); swish.SetData(made, 0); }
            if (madeDart) { sounds[CourtCue.Dart] = madeDart; return; }
            var rng = new System.Random(7); const int rate = 24000; var tap = new float[rate * 15 / 100];
            for (int i = 0; i < tap.Length; i++) { float t = (float)i / rate; tap[i] = Mathf.Clamp(((float)rng.NextDouble() - .5f) * Mathf.Exp(-t * 90) + Mathf.Sin(t * 240 * 2 * Mathf.PI) * Mathf.Exp(-t * 40) * .5f, -1, 1); }
            var dart = madeDart = AudioClip.Create("dart", tap.Length, 1, rate, false); dart.SetData(tap, 0); sounds[CourtCue.Dart] = dart;
        }
        void Sound(AudioClip clip, Vector3 at, float loud)
        {
            // more than one take of the sounds that come again and again
            var takes = clip == bounces[0] ? bounces : clip == boards[0] ? boards : null; if (takes != null) clip = takes[Random.Range(0, takes.Length)];
            var a = voices[voice = (voice + 1) % voices.Length]; a.transform.position = at; a.pitch = Random.Range(.95f, 1.05f); a.volume = Mathf.Clamp01(loud) * Prefs.S.Effects; a.clip = clip; a.Play();
        }
    }
}
