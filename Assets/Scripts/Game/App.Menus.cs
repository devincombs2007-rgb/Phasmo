using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Phasmo
{
    /// <summary>Title, lobby, settings, help, results and the small windows over them. Everything works from the controller.</summary>
    public partial class App
    {
        sealed class Row { public string Label, Value, Help, Key; public float Bar = -1; public Action Go; public Action<int> Side; }
        readonly List<Row> rows = new List<Row>();
        int sub, tab, howPage, scroll; bool changed; KeyGrid keys; string keysTitle; Action<string> typed;
        int resultType, basePay, lostPay, sidePay, earned; bool died; float jobTime;
        static readonly string[] HowTitles = { "The job", "Controls", "Clues", "Staying alive", "Your voice", "The night" };
        static readonly string[] Tips =
        {
            "Switch off whatever you're holding before you hide. It can hear it.",
            "Lit rooms are easier on your nerves than dark ones.",
            "A lit candle nearby slows the drain on your nerves.",
            "The spirit radio answers more readily in the dark.",
            "It can only hear your mic if you make noise. Silence is free.",
            "Salt on the floor tells you where it has walked.",
            "A ghost book only works lying open on the floor.",
            "Nobody drives away until everyone alive is at the van.",
            "The front door will not open while it hunts. Know where the closets are.",
        };

        Row Add(string label, Action go = null, string help = null) { var r = new Row { Label = label, Go = go, Help = help }; rows.Add(r); return r; }
        void Choose(string label, string value, Action<int> side, string help = null) => rows.Add(new Row { Label = label, Value = value, Side = side, Go = () => side(1), Help = help });
        void Slider(string label, float value, float min, float max, float step, Action<float> set, string text, string help = null) =>
            rows.Add(new Row { Label = label, Value = text, Help = help, Bar = (value - min) / (max - min), Side = d => { set(Settings.Step(value, d, step, min, max)); Changed(); } });
        void Toggle(string label, bool on, Action<bool> set, string help = null, string yes = "On", string no = "Off") => Choose(label, on ? yes : no, d => { set(!on); Changed(); }, help);
        void Changed() { changed = true; Prefs.Apply(); }
        static string Percent(float v) => Mathf.RoundToInt(v * 100) + "%";

        /// <summary>Lists the choices on whatever screen is showing now.</summary>
        void Fill()
        {
            rows.Clear();
            if (panel == Panel.Settings) { SettingsRows(); return; }
            if (panel != Panel.None) return;
            if (page == Page.Play) { PauseRows(); return; }
            var s = Prefs.S;
            switch (page)
            {
                case Page.Title:
                    Add("Play alone", () => OpenLobby(null), "Just you and the house."); Add("Host a game", Host, "Up to three friends on your network can join you."); Add("Join a game", Browse, "Find a friend's game on your network.");
                    Add("How to play", () => Open(Panel.HowTo), "What the job is, and what the buttons do."); Add("Settings", () => Open(Panel.Settings), "Controls, sound, picture, subtitles and accessibility."); Add("Credits", () => Open(Panel.Credits)); break;
                case Page.Welcome:
                    BrightnessRow(); SubtitleRow(); MicRow(); Slider("Look speed", s.LookX, Settings.LookMin, Settings.LookMax, .1f, v => { s.LookX = v; s.LookY = v; }, s.LookX.ToString("0.0"));
                    Toggle("Invert up and down", s.InvertY, v => s.InvertY = v); Toggle("Controller vibration", s.Vibration, v => s.Vibration = v); ColourRow();
                    Add("Continue", () => { Prefs.Save(); PlayerPrefs.SetInt("welcomed", 1); PlayerPrefs.Save(); changed = false; Show(Page.Title); }, "You can change all of this later under Settings."); break;
                case Page.Join:
                    if (joining != null) { Add("Cancel", CancelJoin); break; }
                    if (net != null) foreach (var g in net.Games.ToArray()) { var at = g.At; Add(g.Host + "'s game   " + g.Players + "/4", () => Connect(at)).Key = at.ToString(); }
                    var last = PlayerPrefs.GetString("address", ""); if (last.Length > 0) Add("Rejoin " + last, () => Connect(NetLink.Address(last)));
                    Add("Type in the host's address", TypeAddress, "The host's lobby screen shows it."); Add("Back", ToMenu); break;
                case Page.Lobby:
                    if (match == null) break;
                    if (match.Hosting)
                    {
                        var others = match.Mates.Count - 1; var start = Add("Start the job", TryStart);
                        if (others > 0) start.Value = (others - match.Crew.Waiting(match.Mates.Keys).Count) + " of " + others + " ready";
                        int n = Phasmo.Core.Difficulty.Presets.Count; Choose("Difficulty", JobSetup.Terms(diff).Name, d => diff = (diff + d + n) % n, Describe(diff));
                    }
                    else Toggle("I'm ready", ready, v => ready = v, "The host starts the job.", "Yes", "Not yet");
                    CharacterRow(); VoiceRow(); Add("Settings", () => Open(Panel.Settings)); Add(net == null ? "Back" : "Leave", AskLeave); break;
                case Page.Results:
                    if (match != null && match.Hosting) Add("Back to the hideout", Again);
                    if (StoryReady) Add("Story of the night", OpenStory);
                    Add("Main menu", () => { if (net != null && match != null && match.Mates.Count > 1) AskLeave(); else ToMenu(); }); break;
            }
        }
        static string Describe(int d)
        {
            var t = JobSetup.Terms(d);
            var harder = t.HiddenEvidence == 0 ? "" : t.GhostSpeedPercent > 100 ? " It's faster, your nerves fray sooner and it keeps " + (t.HiddenEvidence == 1 ? "one sign" : "two signs") + " to itself." : " It keeps a sign to itself.";
            return (t.SetupSeconds > 0 ? "It can't hunt for the first " + t.SetupSeconds + " seconds." : "It can hunt the moment you arrive.") + (t.FuseStartsOn ? " The power is on." : " The power is out.")
                + " " + t.GraceSeconds + (t.GraceSeconds == 1 ? " second" : " seconds") + " of warning." + harder + (t.DeathCam ? "" : " No last look if you die.") + " Pays x" + t.RewardMultiplier.ToString("0.##") + ".";
        }
        void AskLeave()
        {
            if (net == null) { ToMenu(); return; }
            Confirm(match != null && match.Hosting && match.Mates.Count > 1 ? "Leave? This ends the game for your whole crew." : "Leave this game?", "Leave", ToMenu);
        }

        // ---------- moving around ----------
        /// <summary>Up and down pick a row, left and right change it, A presses it.</summary>
        void Steer(Nav nav, ref int at)
        {
            Fill(); if (rows.Count == 0) return; at = Focused(at);
            if (nav.Up) { at = (at + rows.Count - 1) % rows.Count; Tick(); }
            if (nav.Down) { at = (at + 1) % rows.Count; Tick(); }
            var r = rows[at]; Hold(at);
            if (nav.Left && r.Side != null) { r.Side(-1); AdjustSound(); }
            else if (nav.Right && r.Side != null) { r.Side(1); AdjustSound(); }
            else if (nav.Ok && pageT > .25f && r.Go != null) { Click(); r.Go(); }
        }
        void Front(Nav nav, float dt)
        {
            if (page == Page.Join)
            {
                if ((findT -= dt) <= 0 && net != null && joining == null) { findT = 1; net.Search(); }
                if (nav.Back) { BackSound(); if (joining != null) CancelJoin(); else ToMenu(); return; }
            }
            if (page == Page.Lobby && nav.Back) { AskLeave(); return; }
            if (page == Page.Results && StoryInput(nav)) return;
            if (page == Page.Results && pageT < 1.2f) return;   // don't let a press meant for the van skip the answer
            Steer(nav, ref pick);
        }

        void Open(Panel p) { panel = p; sub = tab = howPage = scroll = 0; changed = false; pageT = 0; }
        void ClosePanel()
        {
            if (panel == Panel.Settings) { VoiceChat.I.Monitor = false; if (changed) Prefs.Save(); changed = false; }
            panel = Panel.None; pageT = 0; freed = Time.frameCount;
        }
        void PanelInput(Nav nav)
        {
            if (nav.Back || nav.Start && page == Page.Play) { BackSound(); ClosePanel(); return; }
            if (panel == Panel.Settings)
            {
                if (nav.Prev || nav.Next) { tab = (tab + (nav.Next ? 1 : Tabs.Length - 1)) % Tabs.Length; sub = 0; LetGo(); VoiceChat.I.Monitor = false; TurnSound(); return; }
                if (nav.Y) { ResetTab(); return; }
                Steer(nav, ref sub);
            }
            else if (panel == Panel.HowTo) { int d = nav.Prev || nav.Left ? -1 : nav.Next || nav.Right || nav.Ok && pageT > .25f ? 1 : 0; if (d != 0) { howPage = (howPage + d + HowTitles.Length) % HowTitles.Length; TurnSound(); } }
            else
            {
                int move = nav.Up ? -2 : nav.Down ? 2 : nav.Prev ? -16 : nav.Next ? 16 : 0, to = Mathf.Clamp(scroll + move, 0, Mathf.Max(0, Credits.Length - 14));
                if (to != scroll) { scroll = to; Tick(); }
            }
        }

        // ---------- your name ----------
        void Rename(string t)
        {
            t = t.Trim(); if (t.Length == 0) return; playerName = t; PlayerPrefs.SetString("name", t); PlayerPrefs.Save();
        }

        // ---------- the on-screen keyboard and yes or no ----------
        void OpenKeys(string title, KeyGrid grid, Action<string> done) { keys = grid; keysTitle = title; typed = done; }
        void TypeAddress()
        {
            var start = PlayerPrefs.GetString("address", "");
            if (start.Length == 0) { var mine = NetLink.LocalAddress(); int dot = mine.LastIndexOf('.'); if (dot > 0) start = mine.Substring(0, dot + 1); }   // friends share all but the last number
            OpenKeys("Host's address", KeyGrid.Address(start), t => { var at = NetLink.Address(t); if (at == null || t.Count(c => c == '.') != 3) Toast("An address is four numbers with dots between them."); else Connect(at); });
        }
        void CloseKeys() { keys = null; typed = null; freed = Time.frameCount; pageT = 0; }
        void KeysInput(Nav nav)
        {
            if (nav.Left) keys.Move(-1, 0); if (nav.Right) keys.Move(1, 0); if (nav.Up) keys.Move(0, -1); if (nav.Down) keys.Move(0, 1);
            if (nav.Left || nav.Right || nav.Up || nav.Down) Tick();
            if (nav.Back) { BackSound(); CloseKeys(); return; }
            bool done = nav.Start;
            if (nav.X) { keys.Back(); Tick(); }
            if (nav.Y && keys.Max <= 16) { keys.Type(" "); Tick(); }
            if (nav.Prev) keys.Upper = !keys.Upper;
            if (nav.Ok) { Click(); done = keys.Press(); }
            if (done) { var use = typed; var text = keys.Text; CloseKeys(); use?.Invoke(text); }
        }
        void Confirm(string question, string yes, Action go) => confirm = new Choice { Question = question, Yes = yes, Do = go };
        void ConfirmInput(Nav nav)
        {
            if (nav.Left || nav.Right || nav.Up || nav.Down) { confirm.Pick ^= 1; Tick(); }
            if (nav.Back) { BackSound(); confirm = null; freed = Time.frameCount; return; }
            if (!nav.Ok) return; var c = confirm; confirm = null; freed = Time.frameCount; Click(); if (c.Pick == 0) c.Do();
        }

        // ---------- drawing ----------
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; GUI.depth = -10;   // above the name tags
            float k = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), nudge = Arrive(); GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * k) / 2 + nudge * k, (Screen.height - 1080 * k) / 2), Quaternion.identity, new Vector3(k, k, 1));
            if (page == Page.Boot) { Ui.Fade = 1; Ui.Black(1); Ui.Centre("PHANTOMIA", 500, 110, Ui.Bone); Ui.Centre("Opening the house...", 640, 30, Ui.Dim); return; }
            if (calibrating) DrawCalibrate(); else if (panel == Panel.Settings) DrawSettings(); else if (panel == Panel.HowTo) DrawHowTo(); else if (panel == Panel.Credits) DrawCredits(); else if (Cutscene.Showing && !paused) DrawCutscene(); else if (page == Page.Play) DrawPlay(); else if (page != Page.Lobby || !DrawHideout()) DrawFront();
            if (keys != null) DrawKeys();
            if (confirm != null) DrawConfirm();
            if (card != null) DrawCard(); else Reveal();
            Ui.Fade = 1; if (card == null && !Cutscene.Showing && toastT > 0 && toast.Length > 0) DrawToast();
        }
        void DrawToast()
        {
            float a = Mathf.Clamp01(toastT), y = page == Page.Play ? 222 : 88, w = Mathf.Min(1400, Ui.Width(toast, 30) + 60), h = Ui.Height(toast, w - 40, 30) + 16;
            Ui.Box(960 - w / 2, y - h / 2, w, h, new Color(0, 0, 0, .74f * a)); Ui.Text(toast, 960 - w / 2 + 20, y - h / 2 + 8, w - 40, 30, new Color(Ui.Bone.r, Ui.Bone.g, Ui.Bone.b, a), null, TextAnchor.UpperCenter);
        }

        void DrawRows(float x, float y, float step, int size, int at, float valueAt = 520)
        {
            Highlight(x, y, step, size, at, valueAt + 340);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i]; bool on = i == at; float ry = y + i * step; var c = on ? Ui.Bone : Ui.Dim;
                Ui.Text(r.Label, x, ry, r.Value == null ? 900 : valueAt, size, c);
                if (r.Value == null) continue;
                float vx = x + valueAt; Ui.Text(r.Value, vx + 36, ry, 420, size - 6, c);
                if (on && r.Side != null) { Ui.Text("<", vx, ry, 40, size - 4, Ui.Red); Ui.Text(">", vx + 48 + Ui.Width(r.Value, size - 6), ry, 40, size - 4, Ui.Red); }
                if (r.Bar >= 0) Ui.Bar(vx + 36, ry + size + 6, 260, 5, r.Bar, on ? Ui.Red : Ui.Dim);
            }
        }
        string Help(int at) => at >= 0 && at < rows.Count ? rows[at].Help : null;
        /// <summary>Steady, with the odd stutter, like a bulb on a bad circuit.</summary>
        void Logo(float y) { bool dip = Mathf.PerlinNoise(Time.time * .7f, 5) > .68f && Mathf.PerlinNoise(Time.time * 17, 1) < .42f; Ui.Text("PHANTOMIA", 124, y, 1400, 140, dip ? Ui.Faint : Ui.Bone); Ui.Box(130, y + 188, 720, 3, Ui.Red); }
        void Meter(float x, float y, float w)
        {
            var v = VoiceChat.I;
            bool off = !Prefs.S.MicOn, muted = off || v.MicMuted;
            Ui.Text(off ? "Your mic is off in Settings." : v.MicMuted ? "Your crew can't hear you. Change it under Voice chat." : v.MicOk ? v.Listening ? "Mic on. It understands what you say." : "Mic on. It can't make out words, so ask with X." : v.Problem, x, y, 860, 26, v.MicOk && !muted ? Ui.Dim : Ui.Red);
            Ui.Bar(x, y + 50, w, 14, v.Level * 2, v.Level > .22f ? Ui.Red : v.Level > .02f ? Ui.Green : Ui.Dim); Ui.Box(x + w * .44f, y + 44, 3, 26, Ui.Bone);
        }

        void DrawFront()
        {
            Fill(); int at = Focused(pick);
            if (page == Page.Title)
            {
                Ui.Shade(1500, .9f); Logo(132); DrawRows(130, 410, 70, 42, at); Ui.Text(Help(at) ?? "", 130, 852, 900, 28, Ui.Dim);
                Ui.Text("Wear a headset. It can hear you.", 130, 918, 700, 28, Ui.Bone);
                Ui.Text(playerName + "\n$" + money, 1320, 936, 480, 28, Ui.Dim, null, TextAnchor.UpperRight);
                Ui.Hints(130, Ui.HintLine, ("A", "Select"));
            }
            else if (page == Page.Welcome)
            {
                Ui.Shade(1700, .92f); Ui.Text("Before you go in", 130, 80, 900, 70, Ui.Bone); Ui.Box(130, 170, 560, 3, Ui.Red);
                Ui.Text("This game listens. Wear a headset: your crew hears you, and so does what lives in the house.", 130, 196, 860, 30, Ui.Dim);
                DrawRows(130, 312, 66, 36, at); Meter(130, 858, 420); Ui.Text(Help(at) ?? "", 1090, 312, 560, 28, Ui.Dim);
                Ui.Hints(130, Ui.HintLine, ("A", "Select"));
            }
            else if (page == Page.Join)
            {
                Ui.Shade(1500, .9f); Logo(100);
                var dots = new string('.', 1 + (int)(Time.time * 2) % 3);
                Ui.Text(joining != null ? "Connecting" + dots : net != null && net.Games.Count > 0 ? "Games on your network" : "Looking for games on your network" + dots, 130, 340, 900, 32, Ui.Dim);
                DrawRows(130, 410, 66, 38, at); Ui.Text(JoinHint() ?? Help(at) ?? "", 130, 880, 900, 28, Ui.Dim);
                Ui.Hints(130, Ui.HintLine, ("A", "Select"), ("B", "Back"));
            }
            else if (page == Page.Lobby) DrawLobby(at);
            else if (page == Page.Results) DrawResults(at);
        }

        void DrawLobby(int at)
        {
            Ui.Black(.68f); if (match == null) return; var v = VoiceChat.I;
            Ui.Text(net == null ? "Your job" : "Lobby", 130, 130, 700, 80, Ui.Bone); Ui.Box(130, 234, 560, 3, Ui.Red);
            Ui.Text(JobSetup.Terms(match.Crew.Difficulty).Name, 130, 260, 700, 40, Ui.Bone); Ui.Text(Describe(match.Crew.Difficulty), 130, 316, 740, 26, Ui.Dim);
            DrawRows(130, 480, 72, 40, at, 370); Ui.Text(match.Hosting ? "" : Help(at) ?? "", 130, 800, 640, 26, Ui.Dim);
            Ui.Text("Crew", 920, 140, 500, 30, Ui.Dim);
            var mates = match.Mates.Values.OrderBy(m => m.Id).ToList();
            for (int i = 0; i < (net == null ? 1 : NetLink.MaxPlayers); i++)
            {
                float y = 190 + i * 96; Ui.Box(920, y, 880, 82, new Color(0, 0, 0, .55f));
                if (i >= mates.Count) { Ui.Text("Open seat", 950, y + 42, 500, 30, Ui.Faint, null, TextAnchor.MiddleLeft); continue; }
                var m = mates[i]; bool me = m.Id == match.MeId, talk = v.Talking(m.Id) || me && v.Sending;
                Ui.Box(920, y, 6, 82, talk ? Ui.Green : Ui.Fold); if (talk) Ui.Speaking(884, y + 41, Ui.Green);
                Ui.Text(m.Name, 950, y + 42, 430, 40, talk ? Ui.Green : Ui.Bone, Hand, TextAnchor.MiddleLeft);
                Ui.Text(me ? m.Id == 0 ? "you, host" : "you" : m.Id == 0 ? "host" : "", 1390, y + 42, 140, 24, Ui.Dim, null, TextAnchor.MiddleLeft);
                bool heard = match.Crew.Heard(m.Id) || me, mic = me ? v.MicOk : match.Crew.Mic(m.Id), isReady = me && !match.Hosting ? ready : match.Crew.Ready(m.Id);
                if (net == null) continue;
                Ui.Text(!heard ? "" : mic ? "mic on" : "no mic", 1540, y + 42, 110, 24, mic ? Ui.Dim : Ui.Red, null, TextAnchor.MiddleLeft);
                if (m.Id != 0) Ui.Text(!heard ? "joining" : isReady ? "Ready" : "Not ready", 1660, y + 42, 140, 26, isReady ? Ui.Green : Ui.Dim, null, TextAnchor.MiddleLeft);
            }
            if (net != null && net.Hosting) Ui.Text(Invite(), 920, 588, 880, 26, Ui.Dim);
            Ui.Text("One kind of ghost records your crew during a job and plays your voices back to you. The clips stay in memory and are wiped when the job ends. Nothing is saved.", 920, 712, 860, 28, Ui.Bone);
            Meter(920, 850, 420);
            Ui.Hints(130, Ui.HintLine, ("A", "Select"), ("B", HideoutOpen ? "Walk around" : net == null ? "Back" : "Leave"));
        }

        static bool Online(string ip) => ip.IndexOf('.') > 0 && !ip.StartsWith("127.");
        /// <summary>Said plainly on the host's screen: what a friend needs in order to get in.</summary>
        static string Invite()
        {
            var ip = NetLink.LocalAddress(); if (!Online(ip)) return "This console isn't on a network, so nobody can join. Check its network settings.";
            return "Friends on your home network choose Join a game, or type " + ip + ". That address won't work from anywhere else: for that, forward UDP port " + NetLink.Port + " on your router and give them your public address.";
        }

        void DrawResults(int at)
        {
            if (storyOpen) { DrawStory(); return; }
            Ui.Black(.9f); var t = GhostBook.All[resultType]; bool right = guess == resultType;
            Ui.Text(right ? "You got it right." : guess < 0 ? "You never circled an answer." : "You circled " + GhostBook.All[guess].Name + ". Wrong call.", 130, 80, 760, 34, right ? Ui.Green : Ui.Dim);
            Ui.Text("It was a " + t.Name, 130, 135, 760, 66, right ? Ui.Bone : Ui.Red); Ui.Box(130, 232, 560, 3, Ui.Red);
            if (match == null) return;
            float y = Ui.Para(match.Truth + " haunted this house.", 130, 262, 720, 30, Ui.Bone) + 18;
            y = Ui.Para(t.Lore, 130, y, 720, 28, Ui.Dim) + 26;
            y = Ui.Para("It left: " + string.Join(", ", t.Clues.Select(c => GhostBook.EvidenceNames[(int)c])) + ".", 130, y, 720, 28, Ui.Bone) + 18;
            // Somebody's obituary comes first: the ghost's habits give up their room to it (they are in the journal anyway).
            bool lost = match.Mates.Values.Any(m => !m.Alive); float tail = lost ? Ui.Height(match.Obituary, 720, 24) : 0;
            if (!lost || y + Ui.Height(t.Strength, 720, 26) + Ui.Height(t.Weakness, 720, 26) + 30 + tail <= 794) { y = Ui.Para(t.Strength, 130, y, 720, 26, Ui.Dim) + 8; y = Ui.Para(t.Weakness, 130, y, 720, 26, Ui.Dim) + 22; }
            if (lost) Ui.Para(match.Obituary, 130, Mathf.Min(y, 794 - tail), 720, 24, Ui.Red);

            Ui.Text("Crew", 980, 80, 500, 30, Ui.Dim); float r = 126;
            foreach (var m in match.Mates.Values.OrderBy(m => m.Id))
            {
                Ui.Text(m.Name, 980, r, 320, 40, Ui.Bone, Hand); Ui.Text(m.Alive ? "made it out" : "died", 1330, r + 8, 220, 26, m.Alive ? Ui.Dim : Ui.Red);
                var g = m.Id == match.MeId ? guess : m.Guess; var said = g >= 0 && g < GhostBook.All.Length ? GhostBook.All[g].Name : "no answer"; Ui.Text(said, 1590, r + 8, 234, 26, g == resultType ? Ui.Green : Ui.Dim);
                if (g == resultType) Ui.Box(1590, r + 42, Ui.Width(said, 26), 3, Ui.Green); r += 62;
            }
            r = 400; Ui.Text("Side jobs", 980, r, 500, 30, Ui.Dim); r += 46;
            if (match.Goals != null) foreach (var q in match.Goals.List)
            {
                Ui.Text(q.Text, 980, r, 660, 24, q.Done ? Ui.Bone : Ui.Dim); Ui.Text(q.Done ? "$" + q.Reward : "missed", 1650, r, 150, 26, q.Done ? Ui.Green : Ui.Dim, null, TextAnchor.UpperRight); r += 54;
            }
            r = 624;
            // With photographs to show, the money column moves in and the best prints sit beside it.
            int photos = match.Album.Total; var van = match.Station; bool prints = van && van.Pictures > 0; float end = prints ? 1380 : 1800;
            void Line(string what, string amount, Color c, int size = 28) { Ui.Text(what, 980, r, 600, size, c); Ui.Text(amount, end - 300, r, 300, size, c, null, TextAnchor.UpperRight); r += size + 12; }
            Line(right ? "Right answer" : "Call-out fee", "$" + basePay, Ui.Bone);
            if (died) Line("You died, half the fee", "-$" + lostPay, Ui.Red);
            Line("Side jobs", "$" + (sidePay - photos - match.ErrandPay), Ui.Bone); if (match.ErrandPay > 0) Line("What you did for it", "$" + match.ErrandPay, Ui.Bone); if (photos > 0) Line("Photographs", "$" + photos, Ui.Bone); if (contractBonus > 0) Line("Contract bonus", "$" + contractBonus, Ui.Bone); Ui.Box(980, r, end - 980, 2, Ui.Faint); r += 12;
            Line("Paid", "$" + earned, Ui.Bone, 36); Line("In the bank", "$" + money, Ui.Dim, 26);
            Line("Time, " + match.Terms.Name, TimeSpan.FromSeconds(jobTime).ToString(@"mm\:ss"), Ui.Dim, 26);
            if (prints) van.Prints(1420, 640);
            if (xpGained > 0) Ui.Text("Level " + Books.Level + "      +" + xpGained + " experience" + (levelUp ? "      level up, more on the gear shelf" : ""), 130, 802, 740, 28, levelUp ? Ui.Green : Ui.Dim);
            if (pageT < 1.2f) return;
            DrawRows(130, 862, 58, 36, at); if (!match.Hosting) Ui.Text("Waiting for the host to head back.", 130, 990, 700, 26, Ui.Dim);
            Ui.Hints(980, Ui.HintLine, ("A", "Select"));
        }

        static readonly string[,] Buttons =
        {
            { "Left stick", "Move. Press it in to run" }, { "Right stick", "Look around" }, { "A", "Take, open, hide, drive away" }, { "B", "Crouch" },
            { "RT", "Use what you're holding" }, { "Y", "Drop it" }, { "RB", "Next item" }, { "LB", "Flashlight" },
            { "LT", "Walkie-talkie (hold)" }, { "X", "Pick a question to ask" }, { "View", "Journal" }, { "Menu", "Pause" },
        };
        void DrawHowTo()
        {
            Ui.Black(.93f); Ui.Text(HowTitles[howPage], 260, 110, 1100, 64, Ui.Bone); Ui.Box(260, 200, 560, 3, Ui.Red);
            Ui.Text((howPage + 1) + " / " + HowTitles.Length, 1360, 140, 300, 30, Ui.Dim, null, TextAnchor.UpperRight);
            float y = 250;
            void Say(string s) => y = Ui.Para(s, 260, y, 1400, 32, Ui.Bone) + 26;
            switch (howPage)
            {
                case 0:
                    Say("Something is haunting an empty building in eastern Kentucky. Work out what kind of thing it is, then get everyone back to the van.");
                    Say("Take gear off the shelves in the van, find the room it likes, and gather clues. Circle your answer in the journal before you leave.");
                    Say("A right answer pays more, and more again on harder jobs. Each job also has three side jobs listed in your journal."); break;
                case 1:
                    for (int i = 0; i < Buttons.GetLength(0); i++) { float bx = i < 6 ? 260 : 960, by = 270 + i % 6 * 92; Ui.Glyph(Buttons[i, 0], bx, by + 18); Ui.Text(Buttons[i, 1], bx + 190, by, 500, 28, Ui.Bone); }
                    break;
                case 2:
                    Say("Every kind of ghost leaves exactly three of these six clues. Mark what you find, and what you're sure is missing.");
                    for (int i = 0; i < GhostBook.EvidenceNames.Length; i++) { Ui.Text(GhostBook.EvidenceNames[i], 260, y, 460, 32, Ui.Red); Ui.Text(GhostBook.EvidenceHow[i], 740, y, 920, 30, Ui.Bone); y += 70; }
                    break;
                case 3:
                    Say("Your nerves drain in the dark. Lit rooms and candles slow it, and pills from the van win some back. Candles and smoke need a lighter. When the crew's nerves run low, it can hunt.");
                    Say("The lights stutter first. Get into a closet, or crouch behind big furniture with your flashlight off.");
                    Say("Stay silent and switch off what you're holding. It can hear both.");
                    Say("A ward on the floor near it can stop a hunt from starting. Smoke from a bundle blinds it mid-hunt. The front door stays shut until it's over."); break;
                case 5:
                    Say("The host picks how hard the job is. Harder ones pay more, warn you less, leave the power off and hold signs back.");
                    Say("Weather changes through the night. Rain and wind drown your voice outside, storms can take the power, and a hard freeze makes outdoors colder than any haunted room.");
                    Say("Two old keepsakes are somewhere in the house. Each can be used once. It costs nerve and might help, might turn on you, or might start a hunt. Try one without enough nerve and it always does.");
                    Say("Your pay goes into your own career. Buy better tools at the gear shelf in the hideout. The van carries the best one anybody on the crew owns."); break;
                default:
                    Say("Talk normally. People near you hear you. Hold LT to reach the others over the walkie-talkie.");
                    Say("The ghost hears you too. Ask it questions out loud, or press X and choose one. Its name is in your journal.");
                    Say("For answers on the spirit radio, have it switched on close by, stand near the ghost and keep the light off.");
                    Say("One kind of ghost records your crew during a job and plays your voices back. The clips stay in memory, are wiped when the job ends, and are never saved."); break;
            }
            Ui.Hints(260, Ui.HintLine, ("LB", "Previous"), ("RB", "Next"), ("B", "Back"));
        }

        string[] credits;
        string[] Credits
        {
            get
            {
                if (credits != null) return credits;
                var all = new List<string>(); foreach (var file in new[] { "LICENSES", "Audio/SOURCES" }) { var t = Resources.Load<TextAsset>(file); if (t) { all.AddRange(t.text.Replace("\r", "").Split('\n').Select(l => l.Trim('=', ' '))); all.Add(""); } }
                return credits = all.ToArray();
            }
        }
        void DrawCredits()
        {
            Ui.Black(.94f); Ui.Text("Credits", 260, 70, 900, 60, Ui.Bone); Ui.Box(260, 154, 560, 3, Ui.Red);
            float y = 186; for (int i = scroll; i < Credits.Length && y < 920; i++) y = Credits[i].Length == 0 ? y + 24 : Ui.Para(Credits[i], 260, y, 1500, 26, Ui.Bone) + 8;
            Ui.Hints(260, Ui.HintLine, ("B", "Back")); Ui.Text("Up and down to scroll, LB and RB to skip", 1060, 980, 700, 26, Ui.Dim, null, TextAnchor.UpperRight);
        }

        void DrawKeys()
        {
            Ui.Black(.97f); Ui.Centre(keysTitle, 130, 40, Ui.Dim);
            Ui.Box(510, 190, 900, 92, new Color(1, 1, 1, .07f)); Ui.Box(510, 280, 900, 3, Ui.Red);
            Ui.Centre(keys.Text + (Mathf.Repeat(Time.unscaledTime, 1) < .5f ? "_" : " "), 236, 48, Ui.Bone);
            for (int r = 0; r < keys.Rows.Length; r++)
            {
                var row = keys.Rows[r]; bool words = row[0].Length > 1 || row[row.Length - 1].Length > 1; float w = words ? 900f / row.Length - 8 : 82, step = w + 8, x0 = 960 - row.Length * step / 2 + 4, y = 330 + r * 96;
                for (int c = 0; c < row.Length; c++)
                {
                    bool on = keys.Row == r && keys.Col == c; float x = x0 + c * step;
                    Ui.Box(x, y, w, 82, on ? Ui.Red : new Color(1, 1, 1, .08f));
                    Ui.Text(keys.Label(row[c]), x, y + 42, w, words ? 28 : 36, Ui.Bone, null, TextAnchor.MiddleCenter, false);
                }
            }
            if (keys.Max <= 16) Ui.Hints(420, Ui.HintLine, ("A", "Type"), ("X", "Delete"), ("Y", "Space"), ("LB", "Shift"), ("Menu", "Done"), ("B", "Cancel"));
            else Ui.Hints(510, Ui.HintLine, ("A", "Type"), ("X", "Delete"), ("Menu", "Connect"), ("B", "Cancel"));
        }
        void DrawConfirm()
        {
            Ui.Black(.88f); Ui.Box(460, 350, 1000, 380, new Color(.06f, .05f, .05f, .98f)); Ui.Frame(460, 350, 1000, 380, 3, Ui.Red);
            Ui.Text(confirm.Question, 520, 400, 880, 36, Ui.Bone, null, TextAnchor.UpperCenter);
            for (int i = 0; i < 2; i++)
            {
                float x = 560 + i * 420; bool on = confirm.Pick == i; Ui.Box(x, 570, 380, 84, on ? Ui.Red : new Color(1, 1, 1, .08f));
                Ui.Text(i == 0 ? confirm.Yes : "Cancel", x, 613, 380, 36, Ui.Bone, null, TextAnchor.MiddleCenter, false);
            }
            Ui.Hints(560, 690, ("A", "Choose"), ("B", "Back"));
        }
        void DrawCard()
        {
            var c = card; Ui.Black(1); Ui.Text(c.Title, 260, 150, 1400, 64, Ui.Bone); Ui.Box(260, 244, 560, 3, Ui.Red);
            float y = Ui.Para(c.Body, 260, 290, 1300, 34, Ui.Bone) + 40;
            if (c.Voice != null) { Ui.Text("On your answering machine", 260, y, 900, 26, Ui.Red); Ui.Para(c.Voice, 260, y + 44, 1100, 38, Ui.Dim, Hand); }
            if (c.Tip != null) Ui.Text(c.Tip, 260, 900, 1200, 28, Ui.Dim);
            if (c.Wait && c.Age > c.Min) { float w = Ui.Glyph("A", 1420, 988); Ui.Text("Go in", 1420 + w + 14, 989, 300, 30, Ui.Bone, null, TextAnchor.MiddleLeft); }
            else Ui.Text("Loading" + new string('.', 1 + (int)(Time.unscaledTime * 2) % 3), 1420, 972, 400, 28, Ui.Dim);
        }
    }
}
