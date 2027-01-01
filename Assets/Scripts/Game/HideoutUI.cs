using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Phasmo
{
    /// <summary>
    /// The screens over the hideout. It stands in for the lobby page: you walk about, and the old lobby list is the crew
    /// menu behind the Menu button. A job's results are also entered in the books here.
    /// </summary>
    public partial class App
    {
        enum Den { Walk, Board, Gear, Trophies, Crew, Games }
        Den den; int gearPick, gamePick; Career career; int contractBonus; bool booked;
        public bool ImReady => ready;
        public string Standing => "$" + money + "      level " + (career ?? (career = Career.Load(PlayerPrefs.GetString("career", "")))).Level;
        bool HideoutOpen => Hideout.Open;

        /// <summary>Opens and closes the room to match where the game is, and books the last job.</summary>
        void HideoutKeep()
        {
            if (page == Page.Results) BookJob(); else booked = false;
            bool want = page == Page.Lobby && match != null && !match.Running && World.I != null && Player.I != null;
            var h = Hideout.I;
            if (h != null && (!want || h.M != match))
            {
                h.Close(); h = null; den = Den.Walk;
                if (page != Page.Play) TitleView();
                else Cursor.lockState = CursorLockMode.Locked;
            }
            if (want && h == null) OpenHideout();
            h = Hideout.I; if (h == null) return;
            if (match.Hosting && h.Postings.Count > 0) { var sheet = h.Postings[Mathf.Clamp(match.Posting, 0, h.Postings.Count - 1)]; match.NextSeed = sheet.NightSeed; match.NextMap = sheet.Map; }
            h.Free = den == Den.Walk && card == null && confirm == null && keys == null && panel == Panel.None && freed != Time.frameCount;
            Cursor.lockState = den == Den.Crew || keys != null || panel != Panel.None ? CursorLockMode.None : CursorLockMode.Locked;
            drone.volume = Mathf.Min(drone.volume, .1f * Prefs.S.Ambience);
        }
        void OpenHideout()
        {
            var h = Hideout.Create(match); den = Den.Walk; contractBonus = 0; career = null;
            if (match.Hosting)
            {
                int seed = PlayerPrefs.GetInt("board_seed", 0);
                if (seed == 0) { seed = UnityEngine.Random.Range(1, int.MaxValue); PlayerPrefs.SetInt("board_seed", seed); }
                match.BoardSeed = seed; match.Posting = Mathf.Clamp(diff, 0, 2);
            }
        }

        /// <summary>True when the sticks and buttons were for the hideout, not the crew menu.</summary>
        bool HideoutInput(Nav nav, float dt)
        {
            var h = Hideout.I; if (h == null) return false;
            void To(Den d) { if (d == Den.Walk) BackSound(); else Click(); den = d; pick = 0; pageT = 0; freed = Time.frameCount; LetGo(); }
            switch (den)
            {
                case Den.Crew:
                    if (nav.Back || nav.Start) { To(Den.Walk); return true; }
                    return false;
                case Den.Walk:
                    if (nav.Start) To(Den.Crew);
                    else if (Pad.Up) { gamePick = 0; To(Den.Games); }
                    else if ((nav.Ok || Pad.Interact) && h.InHand == null) { if (h.Looking == Hideout.Spot.Games) { gamePick = 0; To(Den.Games); } else if (h.Looking == Hideout.Spot.Board) To(Den.Board); else if (h.Looking == Hideout.Spot.Gear) To(Den.Gear); else if (h.Looking == Hideout.Spot.Trophies) To(Den.Trophies); }
                    return true;
                case Den.Board:
                    if (nav.Back || nav.Start) { To(Den.Walk); return true; }
                    if (match.Hosting)
                    {
                        if ((nav.Left || nav.Right) && h.Postings.Count > 0) { match.Posting = (match.Posting + (nav.Left ? 2 : 1)) % 3; diff = h.Postings[match.Posting].Difficulty; Tick(); }
                        if (nav.Up || nav.Down) { int n = Phasmo.Core.Difficulty.Presets.Count; diff = (diff + (nav.Down ? 1 : n - 1)) % n; Tick(); }
                        if (nav.Ok) { To(Den.Walk); TryStart(); }
                    }
                    else if (nav.Ok) { ready = !ready; Click(); }
                    return true;
                case Den.Games:
                    if (nav.Back || nav.Start) To(Den.Walk);
                    else if (nav.Up || nav.Down) { gamePick = (gamePick + (nav.Down ? 1 : Games.Length - 1)) % Games.Length; Tick(); }
                    else if (nav.Ok)
                    {
                        var mode = Games[gamePick].mode;
                        if (mode == HoopMode.Free) { h.StopGame(); To(Den.Walk); }
                        else if (!h.Game.Running && (mode != HoopMode.Horse || match.Mates.Count > 1)) { h.StartGame(mode); To(Den.Walk); }
                    }
                    return true;
                case Den.Gear:
                    if (nav.Back || nav.Start) To(Den.Walk); else ShopInput(nav);
                    return true;
                default:
                    if (nav.Back || nav.Start || nav.Ok) To(Den.Walk);
                    return true;
            }
        }

        // ---------- after a job ----------
        void BookJob()
        {
            if (booked || match == null || match.Me == null) return; booked = true;
            bool right = guess == resultType, allOut = !match.Casualty && match.Mates.Values.All(m => m.Alive), side = match.Goals != null && match.Goals.List.All(g => g.Done);
            contractBonus = match.Contract?.Earned(right, allOut, side, match.Difficulty) ?? 0;
            var shots = match.Album.Shots.Where(s => s.What != Subject.Nothing).ToList();
            Settle(right, shots.Count);
            var book = TrophyBook.Load(PlayerPrefs.GetString("trophies", ""));
            book.Job(GhostBook.All[resultType].Name, right, died, earned);
            foreach (var s in shots) book.AddPhoto(PhotoBook.Title(s.What), s.Stars, s.Pay, match.Mates.TryGetValue(s.Player, out var by) ? by.Name : "the crew");
            PlayerPrefs.SetString("trophies", book.Save());
            PlayerPrefs.SetInt("board_seed", UnityEngine.Random.Range(1, int.MaxValue)); PlayerPrefs.Save();
        }

        // ---------- drawing ----------
        /// <summary>True when the hideout drew the screen; false leaves it to the lobby list.</summary>
        bool DrawHideout()
        {
            var h = Hideout.I; if (h == null || match == null) return false;
            switch (den)
            {
                case Den.Crew: return false;
                case Den.Board: DrawBoard(h); return true;
                case Den.Gear: DrawShop(); return true;
                case Den.Games: DrawGames(h); return true;
                case Den.Trophies: DrawTrophies(h.Book); return true;
                default: DrawWalk(h); return true;
            }
        }

        void DrawWalk(Hideout h)
        {
            var v = VoiceChat.I; var mates = match.Mates.Values.OrderBy(m => m.Id).ToList();
            float y = 60;
            foreach (var m in mates)
            {
                bool me = m.Id == match.MeId, talk = v.Talking(m.Id) || me && v.Sending, on = m.Id != 0 && (me ? ready : match.Crew.Ready(m.Id));
                if (talk) Ui.Speaking(100, y + 18, Ui.Green); else Ui.Dot(112, y + 18, 26, Ui.Fold);
                Ui.Text(m.Name, 138, y, 400, 30, talk ? Ui.Green : Ui.Bone, Hand);
                Ui.Text(m.Id == 0 ? "host" : on ? "ready" : "", 138 + Ui.Width(m.Name, 30, Hand) + 18, y + 4, 200, 24, on ? Ui.Green : Ui.Dim);
                y += 44;
            }
            // Not while a game's scoreboard is up: it sits where these lines run.
            if (net != null && net.Hosting && h.Game.Mode == HoopMode.Free)
            {
                var ip = NetLink.LocalAddress(); bool on = Online(ip);
                Ui.Text(on ? "Same home network: Join a game, or type " + ip : "Not on a network, so nobody can join", 1024, 60, 800, 26, on ? Ui.Dim : Ui.Red, null, TextAnchor.UpperRight);
                if (on) Ui.Text("From elsewhere: forward UDP " + NetLink.Port + ", give your public address", 1024, 92, 800, 26, Ui.Dim, null, TextAnchor.UpperRight);
                if (mates.Count < NetLink.MaxPlayers) Ui.Text((NetLink.MaxPlayers - mates.Count) + " open seats", 1324, 124, 500, 26, Ui.Dim, null, TextAnchor.UpperRight);
            }

            var ball = h.InHand;
            Ui.Dot(960, 540, 8, Ui.Dim);
            var prompt = ball != null ? null : h.Looking == Hideout.Spot.Ball ? ("A", "Pick up the ball") : h.Looking == Hideout.Spot.Board ? ("A", "Job board") : h.Looking == Hideout.Spot.Gear ? ("A", "Gear shelf")
                : h.Looking == Hideout.Spot.Trophies ? ("A", "Trophies") : h.Looking == Hideout.Spot.Darts ? ("X", "Hold to aim, let go to throw") : h.Looking == Hideout.Spot.Games ? ("A", "Games") : ((string, string)?)null;
            if (prompt.HasValue) { var (key, what) = prompt.Value; float w = Ui.Width(what, 30) + 70, x = 960 - w / 2; float g = Ui.Glyph(key, x, 650); Ui.Text(what, x + g + 14, 651, 700, 30, Ui.Bone, null, TextAnchor.MiddleLeft); }

            // the meter, and for a moment after you let go, where you let it go
            float after = Time.time - h.LetAt;
            if (h.Charging || after < .9f)
            {
                const float mx = 1330, my = 370, mh = 330; float window = h.Charging ? Shooting.Window(h.Distance) : h.LetWindow, fill = h.Charging ? h.Meter : h.LetMeter, a = h.Charging ? 1 : Mathf.Clamp01((.9f - after) * 3);
                Ui.Box(mx - 3, my - 3, 24, mh + 6, new Color(0, 0, 0, .55f * a)); Ui.Box(mx, my + mh * (1 - fill), 18, mh * fill, new Color(Ui.Bone.r, Ui.Bone.g, Ui.Bone.b, a));
                Ui.Box(mx, my + mh * (1 - Shooting.Sweet - window / 2), 18, mh * window, new Color(Ui.Green.r, Ui.Green.g, Ui.Green.b, .6f * a));
                Ui.Frame(mx - 6, my + mh * (1 - Shooting.Sweet - window / 2) - 2, 30, mh * window + 4, 2, new Color(Ui.Green.r, Ui.Green.g, Ui.Green.b, a)); // the window has an edge, not just a colour
                Ui.Box(mx - 8, my + mh * (1 - fill) - 1, 34, 3, new Color(1, 1, 1, a));
                Ui.Text(h.Distance.ToString("0.0") + " m" + (h.Distance >= HideoutLayout.ThreeRadius ? "  three" : ""), mx - 90, my + mh + 14, 200, 24, Ui.Dim, null, TextAnchor.UpperCenter);
            }
            var game = h.Game;
            if (game.Mode != HoopMode.Free)
            {
                Ui.Box(640, 56, 640, 96 + 38 * game.Seats.Count, new Color(0, 0, 0, .55f));
                Ui.Text(Hideout.GameName(game.Mode), 640, 66, 640, 26, Ui.Dim, null, TextAnchor.UpperCenter);
                Ui.Text(h.ClockText(), 640, 98, 640, 36, Ui.Bone, null, TextAnchor.UpperCenter);
                float sy = 146;
                foreach (var s in game.Seats) { bool mine = s.Player == match.MeId, turn = game.Running && game.Turn == s.Player; Ui.Text(h.NameOf(s.Player), 670, sy, 340, 28, mine || turn ? Ui.Green : Ui.Bone, Hand); Ui.Text(h.Standing(s), 970, sy + 2, 280, 26, Ui.Bone, null, TextAnchor.UpperRight); sy += 38; }
            }
            float call = Time.time - h.CallAt;
            if (call < 1.6f) Ui.Centre(h.Call, 250, 60, new Color(Ui.Bone.r, Ui.Bone.g, Ui.Bone.b, Mathf.Clamp01((1.6f - call) * 2)));
            float since = Time.time - h.Pop;
            if (since < 1.8f) { var c = h.PopColour; Ui.Centre(h.PopText, 340 - since * 24, 46, new Color(c.r, c.g, c.b, Mathf.Clamp01((1.8f - since) * 2))); }
            var line = match.Court?.Of(match.MeId);
            if (line != null && (ball != null || line.Tries > 0 && since < 6)) Ui.Text("Made " + line.Makes + " of " + line.Tries + (line.Streak > 1 ? "     streak " + line.Streak : ""), 1324, 940, 500, 30, Ui.Bone, null, TextAnchor.UpperRight);

            HideoutGuide(h);
            if (ball != null) Ui.Hints(130, Ui.HintLine, ("X", "Hold, let go at the top"), ("Y", "Put it down"), ("D-pad up", "Games"), ("Menu", "Crew"));
            else Ui.Hints(130, Ui.HintLine, ("Menu", "Crew and settings"), ("B", "Crouch"), ("D-pad up", "Games"));
        }

        void Sheet(float x, float w, string title)
        {
            Ui.Black(.45f); Ui.Box(x, 90, w, 890, new Color(.03f, .025f, .02f, .92f)); Ui.Text(title, x + 50, 130, w - 100, 60, Ui.Bone); Ui.Box(x + 50, 212, 420, 3, Ui.Red);
        }

        void DrawBoard(Hideout h)
        {
            Sheet(120, 1680, "Job board"); var posts = h.Postings; bool posted = match.Hosting || match.BoardHeard;
            for (int i = 0; posted && i < posts.Count && i < 3; i++)
            {
                var p = posts[i]; float x = 170 + i * 540; bool on = i == Mathf.Clamp(match.Posting, 0, 2);
                Ui.Box(x, 250, 510, 500, on ? Ui.Paper : Ui.Fold); if (on) Ui.Frame(x - 6, 244, 522, 512, 5, Ui.Red);
                Ui.Text(MapBook.At(p.Map).Name.ToUpperInvariant(), x + 26, 262, 460, 30, Ui.Ink, null, TextAnchor.UpperLeft, false);
                float y = Ui.Para(p.Client, x + 26, 304, 460, 30, Ui.Ink, Hand, false) + 8;
                y = Ui.Para(p.Place, x + 26, y, 460, 24, Ui.Pencil, null, false) + 20;
                Ui.Para("\"" + p.Call + "\"", x + 26, y, 460, 32, Ui.Ink, Hand, false);
                Ui.Text("$" + (on ? p.PayAt(match.Crew.Difficulty) : p.BonusPay) + " extra: " + p.BonusText, x + 26, 640, 460, 24, Ui.Ink, null, TextAnchor.UpperLeft, false);
                Ui.Text(JobSetup.Terms(p.Difficulty).Name + "      " + JobSetup.Name(JobSetup.Forecast(p.NightSeed)), x + 26, 706, 460, 24, Ui.Pencil, null, TextAnchor.UpperLeft, false);
            }
            if (!posted) Ui.Centre("Waiting for the host's board...", 480, 30, Ui.Dim);
            int d = match.Hosting ? diff : match.Crew.Difficulty;
            Ui.Text("Going in on " + JobSetup.Terms(d).Name, 170, 790, 800, 34, Ui.Bone); Ui.Text(Describe(d), 170, 840, 900, 26, Ui.Dim);
            var mates = match.Mates.Values.OrderBy(m => m.Id).Where(m => m.Id != 0).ToList();
            float ry = 790; foreach (var m in mates) { bool on = m.Id == match.MeId ? ready : match.Crew.Ready(m.Id); Ui.Text(m.Name, 1150, ry, 420, 30, Ui.Bone, Hand); Ui.Text(on ? "ready" : "not ready", 1580, ry + 3, 200, 26, on ? Ui.Green : Ui.Dim); ry += 46; }
            if (match.Hosting) Ui.Hints(130, Ui.HintLine, ("A", "Start the job"), ("D-pad", "Contract and difficulty"), ("B", "Back"));
            else Ui.Hints(130, Ui.HintLine, ("A", ready ? "Not ready" : "I'm ready"), ("B", "Back"));
        }

        static readonly (HoopMode mode, string what)[] Games =
        {
            (HoopMode.Shootout, "A minute on the clock. Twos, threes, a point extra for a swish or a hot hand, double from the gold ring."),
            (HoopMode.World, "Make it from each ring in turn, baseline to baseline and then from deep. First one home wins."),
            (HoopMode.Horse, "Make a shot and the next shooter has to match it from the same spot, or takes a letter. Two or more."),
            (HoopMode.Free, "Put the game away and just shoot."),
        };
        void DrawGames(Hideout h)
        {
            Sheet(360, 1200, "Games");
            for (int i = 0; i < Games.Length; i++)
            {
                var (mode, what) = Games[i]; float y = 270 + i * 150; bool on = i == gamePick;
                bool can = mode == HoopMode.Free ? h.Game.Mode != HoopMode.Free : !h.Game.Running && (mode != HoopMode.Horse || match.Mates.Count > 1);
                if (on) Ui.Box(396, y - 14, 1130, 138, Ui.Faint);
                Ui.Text(mode == HoopMode.Free ? "End the game" : Hideout.GameName(mode), 420, y, 700, 38, can ? Ui.Bone : Ui.Dim);
                Ui.Para(what, 420, y + 54, 1060, 24, Ui.Dim);
            }
            Ui.Text("Best shootout " + h.BestShootout + (h.BestWorld > 0 ? "      Best round the world " + h.BestWorld + " shots" : ""), 420, 900, 1000, 28, Ui.Bone);
            if (h.Game.Running) Ui.Text("A game is on. End it before starting another.", 420, 860, 1000, 24, Ui.Dim);
            Ui.Hints(130, Ui.HintLine, ("A", "Choose"), ("B", "Back"));
        }

        void DrawTrophies(TrophyBook book)
        {
            Sheet(120, 1680, "Trophies"); var marks = book.Milestones();
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i]; float y = 260 + i * 82;
                Ui.Text(m.Name, 170, y, 420, 32, m.Done ? Ui.Green : Ui.Bone); Ui.Text(m.How, 170, y + 38, 520, 22, Ui.Dim);
                Ui.Bar(560, y + 14, 180, 10, m.Need > 0 ? (float)m.Have / m.Need : 0, m.Done ? Ui.Green : Ui.Bone); Ui.Text(m.Have + "/" + m.Need, 756, y + 4, 90, 24, Ui.Dim);
            }
            Ui.Text("Named", 900, 250, 300, 30, Ui.Dim);
            for (int i = 0; i < GhostBook.All.Length; i++) { var g = GhostBook.All[i].Name; int n = book.Named(g); Ui.Text(g, 900, 300 + i * 48, 260, 28, n > 0 ? Ui.Bone : Ui.Faint); Ui.Text(n > 0 ? n.ToString() : "-", 1170, 300 + i * 48, 80, 28, n > 0 ? Ui.Green : Ui.Faint); }
            Ui.Text("Best pictures", 1320, 250, 400, 30, Ui.Dim);
            for (int i = 0; i < book.Photos.Count; i++) { var p = book.Photos[i]; Ui.Text(p.Title + "  " + new string('*', p.Stars), 1320, 300 + i * 62, 440, 28, Ui.Bone); Ui.Text("by " + p.By + ", $" + p.Pay, 1320, 332 + i * 62, 440, 22, Ui.Dim); }
            if (book.Photos.Count == 0) Ui.Text("Nothing on the wall yet. Take the photo camera in.", 1320, 300, 420, 26, Ui.Dim);
            Ui.Text("Shots " + book.Makes + " of " + book.Tries + "\nBest streak " + book.BestStreak + "\nLongest " + book.Longest.ToString("0.0") + " m\nBest three darts " + book.BestRound + "\nBest haul $" + book.BestHaul, 1320, 680, 440, 28, Ui.Bone);
            Ui.Hints(130, Ui.HintLine, ("B", "Back"));
        }
    }
}
