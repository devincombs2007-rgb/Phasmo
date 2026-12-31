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
    public sealed class Hideout : MonoBehaviour
    {
        public static Hideout I; public static bool Open => I != null;
        /// <summary>Well clear of the farm, and further than the camera can see.</summary>
        public static readonly Vector3 Origin = new Vector3(0, 0, 400);
        public enum Spot { None, Board, Gear, Trophies, Ball, Darts }

        public Match M; public TrophyBook Book;
        /// <summary>Set every frame by the menus: whether the sticks belong to the body.</summary>
        public bool Free;
        public Spot Looking; public float Meter, Distance, Pop = -9; public bool Charging, Aiming; public string PopText = ""; public Color PopColour;
        public IReadOnlyList<Posting> Postings = Array.Empty<Posting>(); int postedFor = int.MinValue;
        HideoutRoom room; HideoutCourt court; BallerRig mine; readonly Dictionary<int, (MateView view, BallerRig rig)> friends = new Dictionary<int, (MateView, BallerRig)>();
        int aimBall = -1, dartSum, dartCount, myStreak; float held, moved, textTime; readonly HoopSim hoop = new HoopSim(); bool triggerWas, offDribble; string dartsShown = "";
        AudioSource[] voices; int voice; readonly Dictionary<CourtCue, AudioClip> sounds = new Dictionary<CourtCue, AudioClip>(); AudioClip swish;

        public static Hideout Create(Match match)
        {
            var h = I = new GameObject("Hideout play").AddComponent<Hideout>(); h.M = match;
            h.room = new HideoutRoom(Origin, App.I.Type, App.I.Hand); h.court = match.Court = new HideoutCourt { Authority = match.Hosting }; match.BoardHeard = false;
            h.Book = TrophyBook.Load(PlayerPrefs.GetString("trophies", "")); h.Sounds();
            Player.I.Place(Origin + S.V(HideoutLayout.Spawn(match.MeId)), 0);
            var p = Art.MakePuppet("hunter"); p.enabled = false; h.mine = p.gameObject.AddComponent<BallerRig>(); h.mine.Setup(p, true); h.mine.HideHead(); p.gameObject.SetActive(false);
            return h;
        }

        public void Close()
        {
            if (I == this) I = null; enabled = false; SaveBook();
            foreach (var f in friends.Values) if (f.view) Destroy(f.view.gameObject); friends.Clear();
            if (mine) Destroy(mine.gameObject); if (room.Root) Destroy(room.Root.gameObject);
            if (M) M.HideoutLeave(); Destroy(gameObject);
        }
        public void SaveBook() { PlayerPrefs.SetString("trophies", Book.Save()); }

        H3 Local(Vector3 world) { var p = world - Origin; return new H3(p.x, p.y, p.z); }
        public HideoutCourt Court => court;
        public Ball InHand => court.HeldBy(M.MeId);

        void Update()
        {
            if (M == null || M.Running || M.Me == null) return;
            float dt = Mathf.Min(Time.deltaTime, .1f); var me = M.Me; var player = Player.I;
            if (World.I) World.I.Hush = Mathf.Min(World.I.Hush, .2f);      // the night outside stays outside
            court.Authority = M.Hosting;
            if (M.Hosting) court.Keep(M.Mates.Keys, id => M.Mates.TryGetValue(id, out var m) ? Local(m.Pos) : default);
            court.Tick(dt); foreach (var e in court.Events.ToArray()) { Happened(e); M.HideoutTell(e); } court.Events.Clear();

            var ball = InHand;
            var eye = Local(player.Head); var f = player.Cam.transform.forward; var look = new H3(f.x, f.y, f.z);
            var feet = Local(player.transform.position);
            Distance = (HideoutLayout.Rim - new H3(feet.X, 0, feet.Z)).Flat;
            Watch(eye, look, feet, ball);
            bool trigger = Free && Trigger(), press = trigger && !triggerWas; triggerWas = Trigger();
            if (Free && Pad.Interact && Looking == Spot.Ball) { M.HideoutDo(HideoutWire.Do.Pick, aimBall); Art.Play("pickup", player.Head, .25f, 4); }
            if (ball != null) Shoot(dt, trigger, press, feet); else { Charging = false; Meter = 0; }
            if (ball == null) Throw(dt, trigger, press, eye, look); else { Aiming = false; }
            room.Reticle.gameObject.SetActive(Aiming);

            moved = player.Pace > .9f ? .45f : moved - dt;
            ball = InHand;
            // My own body: only there while I've a ball, so I see my hands and the shot.
            int code = ball == null ? BallerRig.Empty : Charging ? offDribble ? BallerRig.PullUp : BallerRig.Winding : BallerRig.Holding;
            bool show = code != BallerRig.Empty || mine.Shooting;
            if (mine.gameObject.activeSelf != show) mine.gameObject.SetActive(show);
            if (show)
            {
                var turn = Quaternion.Euler(0, player.Yaw, 0); mine.transform.position = player.transform.position - turn * Vector3.forward * .1f; mine.transform.rotation = turn;
                mine.Drive(code, player.Pace, dt);
                if (!mine.Active && code == BallerRig.Empty) mine.gameObject.SetActive(false);
            }
            // the camera dips and hops with the shot
            float lift = mine.gameObject.activeSelf && (Charging || mine.Shooting) ? (mine.HeadHeight - 1.62f) * .7f : 0;
            player.Stroll(dt, Free, Origin + S.V(HideoutLayout.Spawn(M.MeId)), 0, Mathf.Clamp(lift, -.25f, .25f), Charging);

            me.Pos = player.transform.position; me.Yaw = player.Yaw; me.Pitch = player.LookPitch; me.Crouch = player.Crouching; me.Run = player.Pace > 2.6f; me.Torch = false; me.Hidden = false; me.Noise = 0; me.Alive = true;
            me.Held = Charging ? code : BallerRig.Empty;
            Friends(dt); M.HideoutSend(Time.unscaledDeltaTime); Balls(dt); Room(dt);
        }

        static bool Trigger()
        {
            var g = Gamepad.current; var m = Mouse.current; var k = Keyboard.current;
            return g != null && g.rightTrigger.isPressed || m != null && m.leftButton.isPressed || k != null && k[Key.F].isPressed;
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
            else if (Facing(HideoutLayout.JobBoard, 3.2f, 38)) Looking = Spot.Board;
            else if (Facing(HideoutLayout.GearShelf, 3f, 45)) Looking = Spot.Gear;
            else if (Facing(HideoutLayout.TrophyWall, 3.4f, 50)) Looking = Spot.Trophies;
        }

        // ---------- the hoop ----------
        void Shoot(float dt, bool trigger, bool press, H3 feet)
        {
            if (Free && Pad.Drop) { Charging = false; M.HideoutDo(HideoutWire.Do.Drop); return; }
            if (!Charging) { if (press) { Charging = true; held = 0; offDribble = moved > 0; } return; }
            if (!Free) { Charging = false; return; }
            held += dt; Meter = Shooting.Meter(held);
            if (trigger && held < Shooting.ForceAt) return;
            Charging = false;
            if (held < .2f) { Meter = 0; return; }                                           // a pump fake
            float yaw = Player.I.Yaw; var from = Shooting.Release(feet, yaw);
            var verdict = Shooting.Verdict(Meter, Distance);
            Say(verdict == "Green" ? "GREEN" : verdict.ToUpperInvariant(), verdict == "Green" ? Ui.Green : Ui.Bone);
            M.HideoutDo(HideoutWire.Do.Shoot, 0, from, Shooting.Velocity(from, yaw, Meter));
            Pad.Rumble(.1f, .25f, .08f);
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
            foreach (var id in friends.Keys.Where(k => !M.Mates.ContainsKey(k) || !Inside(M.Mates[k])).ToList()) { if (friends[id].view) Destroy(friends[id].view.gameObject); friends.Remove(id); }
            foreach (var m in M.Mates.Values)
            {
                if (m.Id == M.MeId || !Inside(m)) continue; m.Torch = false; m.Alive = true; m.Hidden = false;
                if (!friends.TryGetValue(m.Id, out var f) || !f.view)
                {
                    var view = MateView.Create(m); var rig = view.gameObject.AddComponent<BallerRig>(); rig.Setup(view.GetComponent<Puppet>(), false);
                    friends[m.Id] = f = (view, rig);
                }
                var ball = court.HeldBy(m.Id); float pace = Vector3.Distance(f.view.transform.position, m.Pos) > .08f ? m.Run ? 3 : 1.6f : 0;
                f.rig.Drive(ball == null ? BallerRig.Empty : m.Held == BallerRig.Winding || m.Held == BallerRig.PullUp ? m.Held : BallerRig.Holding, pace, dt);
            }
        }
        bool Inside(Mate m) { var p = Local(m.Pos); return Math.Abs(p.X) < 8.5f && Math.Abs(p.Z) < 6.5f && Math.Abs(p.Y) < 3; }

        // ---------- the balls ----------
        void Balls(float dt)
        {
            foreach (var b in court.Ball)
            {
                var view = room.Balls[b.Id];
                if (b.State == BallState.Held)
                {
                    if (b.Holder == M.MeId) view.position = mine.BallAt;
                    else if (friends.TryGetValue(b.Holder, out var f) && f.view) view.position = f.rig.BallAt;
                    else view.localPosition = S.V(b.Pos);
                    continue;
                }
                view.localPosition = S.V(b.Pos);
                var v = new Vector3(b.Vel.X, 0, b.Vel.Z); if (v.magnitude > .05f) view.rotation = Quaternion.AngleAxis(v.magnitude / HideoutCourt.Radius * 57.3f * dt, Vector3.Cross(Vector3.up, v)) * view.rotation;
            }
        }

        // ---------- the room itself ----------
        void Room(float dt)
        {
            // the net is pushed about by the balls themselves
            hoop.Tick(dt, court.Ball); room.DrawNet(hoop);
            var darts = string.Join(";", court.Darts.Select(d => d.Player + "," + d.X + "," + d.Y));
            if (darts != dartsShown) { dartsShown = darts; foreach (Transform old in room.DartRoot) Destroy(old.gameObject); foreach (var d in court.Darts) room.Dart(d); }
            if ((textTime -= dt) > 0) return; textTime = .25f; Writing();
        }

        public string NameOf(int id) => M.Mates.TryGetValue(id, out var m) ? m.Name : "?";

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
                room.Sheets[i].text = p == null ? "" : Wrap(p.Client, 22) + "\n\n" + Wrap(p.Place, 22) + "\n\n" + Wrap("\"" + p.Call + "\"", 22) + "\n\n" + Wrap("$" + p.BonusPay + " extra: " + p.BonusText, 22) + "\n" + Wrap(JobSetup.Terms(p.Difficulty).Name + ", " + JobSetup.Name(JobSetup.Forecast(p.NightSeed)).ToLowerInvariant(), 22);
            }
            room.Picked.gameObject.SetActive(posted); room.Picked.localPosition = new Vector3((Mathf.Clamp(M.Posting, 0, 2) - 1) * .98f, 0, 0);

            var mates = M.Mates.Values.OrderBy(m => m.Id).ToList();
            room.Crew.text = string.Join("\n", mates.Select(m => m.Name + "   " + (m.Id == 0 ? "driving" : M.Crew.Ready(m.Id) || m.Id == M.MeId && App.I.ImReady ? "ready" : "...")));
            room.Hoops.text = "HOOPS\n" + string.Join("\n", mates.Select(m => { var l = court.Of(m.Id); return m.Name + "  " + l.Makes + "/" + l.Tries + (l.Streak > 1 ? "  x" + l.Streak : ""); }));
            room.DartScores.text = "DARTS\n" + string.Join("\n", mates.Where(m => court.Of(m.Id).DartCount > 0 || court.Of(m.Id).BestRound > 0).Select(m => { var l = court.Of(m.Id); return m.Name + "  " + l.DartSum + "   best " + l.BestRound; }));

            for (int i = 0; i < room.Plaques.Length; i++) { var g = GhostBook.All[i].Name; int n = Book.Named(g); room.Plaques[i].text = n == 0 ? g + "\n- - -" : g + "\nnamed " + n; room.Plaques[i].color = n == 0 ? new Color(.45f, .43f, .4f) : new Color(.95f, .82f, .45f); }
            for (int i = 0; i < room.Frames.Length; i++) { var p = i < Book.Photos.Count ? Book.Photos[i] : null; room.Frames[i].text = p == null ? "no picture yet" : p.Title + "\n" + new string('*', p.Stars) + "\nby " + p.By + "  $" + p.Pay; }
            var marks = Book.Milestones(); for (int i = 0; i < room.Cups.Length && i < marks.Count; i++) room.Cups[i].sharedMaterial = HideoutRoom.CupLit(marks[i].Done);
            room.Records.text = "RECORDS\njobs " + Book.Jobs + "\ncalled right " + Book.Right + "\nbest haul $" + Book.BestHaul + "\nshots " + Book.Makes + "/" + Book.Tries + "\nstreak " + Book.BestStreak + "\nlongest " + Book.Longest.ToString("0.0") + " m\ndarts " + Book.BestRound;
            room.Bank.text = App.I.Standing;
        }

        // ---------- sounds, made up on the spot so nothing has to be shipped ----------
        void Sounds()
        {
            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++) { var g = S.Empty(transform, "court sound"); var a = voices[i] = g.AddComponent<AudioSource>(); a.spatialBlend = 1; a.minDistance = 2.5f; a.maxDistance = 30; a.rolloffMode = AudioRolloffMode.Logarithmic; a.dopplerLevel = 0; a.playOnAwake = false; }
            var rng = new System.Random(7); float Noise() => (float)rng.NextDouble() * 2 - 1;
            AudioClip Make(string name, float seconds, Func<float, float> wave)
            {
                const int rate = 24000; var data = new float[(int)(seconds * rate)]; for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave((float)i / rate), -1, 1);
                var c = AudioClip.Create(name, data.Length, 1, rate, false); c.SetData(data, 0); return c;
            }
            float Tone(float t, float hz, float decay) => Mathf.Sin(t * hz * 2 * Mathf.PI) * Mathf.Exp(-t * decay);
            sounds[CourtCue.Bounce] = Make("bounce", .3f, t => Tone(t, 92, 18) * .9f + Tone(t, 190, 34) * .35f + Noise() * Mathf.Exp(-t * 180) * .3f);
            sounds[CourtCue.Rim] = Make("rim", .9f, t => (Tone(t, 527, 7) + Tone(t, 843, 9) * .7f + Tone(t, 1336, 12) * .45f) * .34f);
            sounds[CourtCue.Board] = Make("board", .35f, t => Tone(t, 168, 16) * .6f + Tone(t, 320, 26) * .35f + Noise() * Mathf.Exp(-t * 90) * .2f);
            sounds[CourtCue.Make] = Make("drop", .5f, t => Noise() * Mathf.Sin(Mathf.Clamp01(t / .4f) * Mathf.PI) * .25f + Tone(t, 527, 10) * .2f);
            swish = Resources.Load<AudioClip>("Audio/swish");            // a real recording, if one is there
            if (!swish) { var made = HoopSim.Swish(24000); swish = AudioClip.Create("swish", made.Length, 1, 24000, false); swish.SetData(made, 0); }
            sounds[CourtCue.Dart] = Make("dart", .15f, t => Noise() * Mathf.Exp(-t * 90) * .5f + Tone(t, 240, 40) * .5f);
            sounds[CourtCue.Miss] = sounds[CourtCue.Bounce];
        }
        void Sound(AudioClip clip, Vector3 at, float loud)
        {
            var a = voices[voice = (voice + 1) % voices.Length]; a.transform.position = at; a.pitch = Random.Range(.95f, 1.05f); a.volume = Mathf.Clamp01(loud) * Prefs.S.Effects; a.clip = clip; a.Play();
        }
    }
}
