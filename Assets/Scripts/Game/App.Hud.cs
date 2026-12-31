using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>Everything on screen during a job: the HUD, the journal, the question list and the pause menu.</summary>
    public partial class App
    {
        bool journal, ask, paused; int jPick, jTab, notePick, askPick, noteFrame, guess = -1; readonly int[] marks = new int[6]; string note;
        readonly HashSet<int> notesRead = new HashSet<int>(); readonly bool[] goalSeen = new bool[3]; Tutorial tutorial; TutorialFacts facts; Vector3 lastAt; float lastYaw;
        static readonly string[] Questions = { "Is anyone here?", "Where are you?", "How old are you?", "How did you die?", "What is your name?", "What do you want?", "Give us a sign", "Knock on the wall", "Turn off the lights", "Write in the book", "Show yourself", "I am not scared of you", "I want to help you", "Say its name" };
        static readonly string[] JournalTabs = { "The case", "The job", "Notes" }, NoteNames = { "Diary page", "Letter", "Newspaper cutting", "Child's note" };

        void ResetJob(Vector3 at, float yaw)
        {
            guess = -1; Array.Clear(marks, 0, marks.Length); Array.Clear(goalSeen, 0, goalSeen.Length); notesRead.Clear(); jPick = jTab = notePick = askPick = 0;
            VoiceChat.I.LastHeard = ""; facts = default; lastAt = at; lastYaw = yaw; tutorial = PlayerPrefs.GetInt("tutorial", 0) == 0 ? new Tutorial() : null;
        }
        void TutorialSeen() { tutorial = null; PlayerPrefs.SetInt("tutorial", 1); PlayerPrefs.Save(); }

        /// <summary>Watches the job: ticks off tutorial steps and announces finished side jobs.</summary>
        void Track(float dt)
        {
            var me = match ? match.Me : null; var p = Player.I; if (me == null || !match.Running) return;
            if (match.Goals != null) for (int i = 0; i < match.Goals.List.Count && i < goalSeen.Length; i++)
                if (match.Goals.List[i].Done && !goalSeen[i]) { goalSeen[i] = true; Toast("Side job done: " + match.Goals.List[i].Text); Blip("scribble", .3f); }
            if (tutorial == null || !me.Alive || card != null || panel != Panel.None || paused) return;
            var at = p.transform.position; float moved = Vector3.Distance(at, lastAt); if (moved < 1 && p.Hiding < 0) facts.Walked += moved; lastAt = at;
            if (!Busy) facts.Turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, p.Yaw)); lastYaw = p.Yaw;
            facts.Holding |= p.Held >= 0; facts.Used |= p.Held >= 0 && !Busy && Pad.Use; facts.Torch |= !Busy && Pad.Torch; facts.Inside |= me.Inside; facts.Journal |= journal;
            facts.Marked |= guess >= 0 || marks.Any(x => x != 0); facts.Asked |= ask || VoiceChat.I.LastHeard.Length > 0; facts.Hunting = match.Hunting;
            tutorial.Update(facts, Time.deltaTime); if (tutorial.Done) TutorialSeen();
        }

        // ---------- input ----------
        void Pause() { if (page != Page.Play || paused) return; paused = true; pick = 0; pageT = 0; journal = ask = false; note = null; }
        void Resume() { paused = false; freed = Time.frameCount; }
        void PauseRows()
        {
            Add("Resume", Resume); Add("Settings", () => Open(Panel.Settings)); VoiceRow(); Add("How to play", () => Open(Panel.HowTo));
            if (tutorial != null) Add("Turn off tutorial tips", () => { TutorialSeen(); pick = 0; });
            Add("Leave the job", () => Confirm(match != null && match.Hosting && match.Mates.Count > 1 ? "Leave? This ends the job for your whole crew, unpaid." : "Leave the job? You won't be paid.", "Leave", ToMenu));
        }
        void InPlay(Nav nav)
        {
            var me = match ? match.Me : null; if (me == null) return;
            if (nav.Start) { if (paused) Resume(); else Pause(); return; }
            if (paused) { if (nav.Back) Resume(); else Steer(nav, ref pick); return; }
            if (note != null) { if (Time.frameCount != noteFrame && (Pad.Interact || Pad.Back) || match.Hunting) { note = null; freed = Time.frameCount; } return; }
            if (Pad.Journal) { journal = !journal; ask = false; if (!journal) freed = Time.frameCount; Art.Play("page", Vector3.zero, .7f, 4, 1, true); }
            if (journal) { JournalInput(nav); return; }
            if (!me.Alive) { ask = false; return; }
            if (Pad.Ask) { ask = !ask; if (!ask) freed = Time.frameCount; Tick(); }
            if (!ask) return;
            if (nav.Up) { askPick = (askPick + Questions.Length - 1) % Questions.Length; Tick(); }
            if (nav.Down) { askPick = (askPick + 1) % Questions.Length; Tick(); }
            if (nav.Back) { ask = false; freed = Time.frameCount; }
            else if (nav.Ok) { VoiceChat.I.Said(askPick == Questions.Length - 1 ? match.Who.Full : Questions[askPick]); ask = false; freed = Time.frameCount; }
        }
        void JournalInput(Nav nav)
        {
            if (nav.Back) { journal = false; freed = Time.frameCount; return; }
            if (nav.Prev || nav.Next) { jTab = (jTab + (nav.Next ? 1 : JournalTabs.Length - 1)) % JournalTabs.Length; Art.Play("page", Vector3.zero, .5f, 4, 1, true); return; }
            if (jTab == 2)
            {
                if (nav.Up) { notePick = (notePick + NoteNames.Length - 1) % NoteNames.Length; Tick(); }
                if (nav.Down) { notePick = (notePick + 1) % NoteNames.Length; Tick(); }
                return;
            }
            if (jTab != 0) return;
            int n = 6 + GhostBook.All.Length; if (nav.Up) { jPick = (jPick + n - 1) % n; Tick(); } if (nav.Down) { jPick = (jPick + 1) % n; Tick(); }
            if (nav.Left && jPick >= 6) { jPick = Mathf.Min(5, jPick - 6); Tick(); } else if (nav.Right && jPick < 6) { jPick += 6; Tick(); }
            if (!nav.Ok) return;
            Art.Play("scribble", Vector3.zero, .25f, 4, 1.8f, true);
            if (jPick < 6) marks[jPick] = (marks[jPick] + 1) % 3; else { guess = guess == jPick - 6 ? -1 : jPick - 6; match.Do(new Fx { K = Msg.Guess, A = guess }); }
        }

        // ---------- the HUD ----------
        void DrawPlay()
        {
            var me = match ? match.Me : null; if (me == null) return; var p = Player.I; var v = VoiceChat.I;
            if (!me.Alive) { float a = dieT < (match.Terms.DeathCam ? DeathScene.Length : .15f) ? 0 : dieT < 3.2f ? 1 : Mathf.Clamp01(1 - (dieT - 3.2f) / 2.5f); /* its face first, then the dark */ if (a > 0) Ui.Box(-400, -200, 2720, 1480, new Color(.03f, 0, 0, a)); if (dieT > DeathScene.Length + .2f && dieT < 5.4f) Ui.Centre("You're one of them now.", 540, 60, new Color(.72f, .09f, .06f, a)); if (dieT > 5) Ui.Centre("Only the dead can hear you.", 1030, 28, Ui.Dim); }
            if (NightVision && !VanStation.Viewing) NightFrame();
            bool clear = !Busy && !VanStation.Viewing;
            if (clear && me.Alive) Aim(p, v);
            if (v.Sending || Pad.Walkie || v.Level > .03f)
            {
                Ui.Text(v.MicMuted ? "Mic (crew can't hear)" : Pad.Walkie ? "Walkie on" : "Mic", 120, 944, 300, 26, Pad.Walkie ? Ui.Bone : Ui.Dim);
                Ui.Bar(120, 988, 240, 8, v.Level * 2, v.Level > .22f ? Ui.Red : Ui.Bone); Ui.Box(225, 983, 2, 18, Ui.Dim);
            }
            if (!v.MicOk && match.Clock < 25) Ui.Text(v.Problem, 120, 1012, 700, 24, Ui.Red);
            if (clear && me.Alive) Inventory(p);
            if (clear && me.Alive && p.Stamina01 < .99f) Ui.Bar(810, 1018, 300, 6, p.Stamina01, p.Stamina01 < .25f ? Ui.Red : Ui.Dim);
            float ty = 160; foreach (var m in match.Mates.Values) if (m != me && v.Talking(m.Id)) { Ui.Dot(108, ty + 20, 22, Ui.Green); Ui.Text(m.Name + (m.Walkie ? "  (walkie)" : ""), 130, ty, 500, 30, Ui.Bone, Hand); ty += 46; }
            if (ask) AskList(v);
            if (note != null) Paper();
            if (journal) DrawJournal();
            if (tutorial != null && !paused && note == null && me.Alive && card == null) Lesson();
            if (!paused && !journal) Subtitles();
            if (paused) DrawPause();
        }
        void NightFrame()
        {
            Ui.Text("REC", 150, 90, 200, 36, Mathf.Repeat(Time.time, 1) < .5f ? Ui.Red : Ui.Dim); Ui.Text(TimeSpan.FromSeconds(match.Clock).ToString(@"hh\:mm\:ss"), 1540, 90, 300, 36, Ui.Bone);
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? 110 : 1810, y = i < 2 ? 70 : 1010, dx = i % 2 == 0 ? 1 : -1, dy = i < 2 ? 1 : -1; Ui.Box(dx > 0 ? x : x - 70, dy > 0 ? y : y - 3, 70, 3, Ui.Dim); Ui.Box(dx > 0 ? x : x - 3, dy > 0 ? y : y - 70, 3, 70, Ui.Dim); }
        }
        void Aim(Player p, VoiceChat v)
        {
            Ui.Dot(960, 540, p.Aim ? 11 : 6, new Color(1, 1, 1, p.Aim ? .95f : .34f));
            if (p.Aim)
            {
                var what = Prompt(p); float w = Ui.Width(what, 32) + 50, x = 960 - w / 2;
                Ui.Box(x - 16, 596, w + 32, 52, new Color(0, 0, 0, .55f)); Ui.Glyph("A", x, 622); Ui.Text(what, x + 50, 623, w, 32, Ui.Bone, null, TextAnchor.MiddleLeft); CandleHint(p);
            }
            if (p.Hiding >= 0) { bool loud = v.Level > GhostBrain.Whisper; Ui.Centre(loud ? "It can hear you." : "Stay quiet.", 870, 34, loud ? Ui.Red : Ui.Dim); if (!p.Aim) { Ui.Glyph("A", 890, 922); Ui.Text("Get out", 938, 923, 300, 26, Ui.Dim, null, TextAnchor.MiddleLeft); } }
        }
        string Prompt(Player p)
        {
            switch (p.Aim.Kind)
            {
                case Use.Door: return World.I.Doors[p.Aim.Index].Open > .5f ? "Close door" : "Open door"; case Use.Light: return "Light switch"; case Use.Fuse: return World.I.Power ? "Turn the power off" : "Turn the power on";
                case Use.Hide: return "Hide"; case Use.Leave: return "Drive away"; case Use.Note: return "Read"; case Use.Gadget: return ((Gadget)p.Aim).Label();
                default: var i = p.AimItem; return i == null ? "Take" : i.Spent && GearBook.StaysWhenSpent(i.Kind) ? GearBook.Name(i.Kind) + " (used)" : "Take " + GearBook.Name(i.Kind).ToLowerInvariant();
            }
        }
        /// <summary>The three things you can carry, with the one in your hand picked out.</summary>
        void Inventory(Player p)
        {
            var mine = Pockets(); if (mine.Count == 0) return;
            for (int s = 0; s < 3; s++)
            {
                float x = 1140 + s * 226, y = 946; var it = s < mine.Count ? mine[s] : null; bool on = it != null && it.Id == p.Held;
                Ui.Box(x, y, 216, 70, new Color(0, 0, 0, on ? .72f : .4f)); if (on) Ui.Box(x, y + 66, 216, 4, Ui.Red);
                if (it == null) continue;
                Ui.Text(GearBook.Name(it.Kind), x + 12, y + 8, 200, 23, on ? Ui.Bone : Ui.Dim);
                Ui.Text(State(it, match), x + 12, y + 38, 200, 20, it.On && !it.Spent ? Ui.Green : Ui.Dim);
            }
            Item held = null; for (int k = 0; k < mine.Count; k++) if (mine[k].Id == p.Held) held = mine[k]; if (held == null) return; Reading(held);
            float hx = 1140; void Tip(string key, string what) { hx += Ui.Glyph(key, hx, 918, .75f) + 10; Ui.Text(what, hx, 919, 200, 22, Ui.Dim, null, TextAnchor.MiddleLeft); hx += Ui.Width(what, 22) + 28; }
            Tip("RT", GearBook.Verb(held.Kind)); Tip("Y", "drop"); if (mine.Count > 1) Tip("RB", "next");
        }
        static string State(Item it, Match m)
        {
            if (it.Spent) return "used up";
            if (it.On) return it.Kind == Gear.Candle || it.Kind == Gear.Lighter ? "lit" : "on";
            if (GearBook.IsKeepsake(it.Kind)) return "costs " + Cursed.Rule((CursedItem)(it.Kind - Gear.Plumb)).Cost + " nerve";
            switch (it.Kind)
            {
                case Gear.Photo: return m.Album.Left + " shots left";
                case Gear.Candle: case Gear.Lighter: return "unlit";
                case Gear.Book: case Gear.Salt: case Gear.Smoke: case Gear.Ward: case Gear.Pills: case Gear.Motion: case Gear.Listener: case Gear.Tripod: return "ready";
                default: return "off";
            }
        }
        void AskList(VoiceChat v)
        {
            Ui.Box(100, 170, 660, 118 + Questions.Length * 46, new Color(0, 0, 0, .86f));
            Ui.Text(v.Listening ? "Ask out loud, or pick one" : "Pick a question", 140, 188, 600, 26, Ui.Red);
            for (int i = 0; i < Questions.Length; i++) Ui.Text(i == Questions.Length - 1 ? "Say \"" + match.Who.Full + "\"" : Questions[i], 160, 236 + i * 46, 580, 30, i == askPick ? Ui.Bone : Ui.Dim);
            Ui.Box(128, 240 + askPick * 46, 5, 30, Ui.Red);
            Ui.Hints(140, 250 + Questions.Length * 46 + 14, ("A", "Ask"), ("X", "Close"));
        }
        void Paper()
        {
            Ui.Black(.6f); float h = Mathf.Max(460, Ui.Height(note, 660, 40, Hand) + 160), top = 540 - h / 2;
            Ui.Box(560, top, 800, h, Ui.Paper); Ui.Text(note, 630, top + 60, 660, 40, Ui.Ink, Hand, TextAnchor.UpperLeft, false);
            Ui.Glyph("A", 630, top + h - 46); Ui.Text("put it down", 680, top + h - 45, 300, 24, Ui.Pencil, null, TextAnchor.MiddleLeft, false);
        }
        void Lesson()
        {
            var text = tutorial.Text; if (text == null) return; bool done = tutorial.Ticked;
            float w = Mathf.Min(1200, Ui.Width(text, 28) + 56), h = Ui.Height(text, w - 40, 28) + 28, y = journal ? 1004 : 70;
            if (journal) h = Mathf.Min(h, 74);
            Ui.Box(960 - w / 2, y, w, h, new Color(0, 0, 0, .74f)); Ui.Box(960 - w / 2, y, 5, h, done ? Ui.Green : Ui.Red);
            Ui.Text(text, 960 - w / 2 + 24, y + 14, w - 40, 28, done ? Ui.Green : Ui.Bone);
        }
        void Subtitles()
        {
            var lines = Captions.Log.Lines; float y = 800;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i]; var s = l.Voice ? l.Text : "[" + l.Text + "]"; if (l.Side.Length > 0) s += "  (" + l.Side + ")";
                float a = Mathf.Clamp01(l.Left * 2), w = Mathf.Min(1100, Ui.Width(s, 30) + 40);
                Ui.Box(960 - w / 2, y - 23, w, 46, new Color(0, 0, 0, .68f * a)); Ui.Centre(s, y, 30, new Color(Ui.Bone.r, Ui.Bone.g, Ui.Bone.b, l.Voice ? a : a * .8f)); y -= 52;
            }
        }
        void DrawPause()
        {
            Fill(); Ui.Black(.78f); bool solo = match.Net == null;
            Ui.Text(solo ? "Paused" : "Menu", 130, 150, 700, 80, Ui.Bone); Ui.Box(130, 254, 560, 3, Ui.Red);
            Ui.Text(solo ? "The house is holding still." : "The game doesn't stop while this is open.", 130, 282, 800, 30, solo ? Ui.Dim : Ui.Red);
            DrawRows(130, 380, 76, 44, Mathf.Clamp(pick, 0, Mathf.Max(0, rows.Count - 1)));
            Ui.Text("Crew", 1100, 180, 500, 30, Ui.Dim); float y = 230;
            foreach (var m in match.Mates.Values.OrderBy(m => m.Id)) { Ui.Text(m.Name, 1100, y, 460, 40, VoiceChat.I.Talking(m.Id) ? Ui.Green : Ui.Bone, Hand); Ui.Text(m.Alive ? "alive" : "dead", 1580, y + 8, 200, 26, m.Alive ? Ui.Dim : Ui.Red); y += 62; }
            Ui.Hints(130, 1030, ("A", "Select"), ("B", "Resume"));
        }

        // ---------- the journal ----------
        void DrawJournal()
        {
            Ui.Black(.6f);
            float x = 960 - 330; Ui.Glyph("LB", x - 60, 56);
            for (int i = 0; i < JournalTabs.Length; i++) { Ui.Text(JournalTabs[i], x + i * 230, 57, 200, 30, i == jTab ? Ui.Bone : Ui.Dim, null, TextAnchor.MiddleCenter); if (i == jTab) Ui.Box(x + i * 230 + 30, 80, 140, 4, Ui.Red); }
            Ui.Glyph("RB", x + 700, 56);
            Ui.Box(250, 100, 1420, 896, Ui.Paper); Ui.Box(955, 100, 10, 896, Ui.Fold); Ui.Box(250, 100, 1420, 8, Ui.Fold);
            if (jTab == 0) CasePage(); else if (jTab == 1) JobPage(); else NotesPage();
        }
        void Ink(string s, float x, float y, float w, int size, Color c, Font f = null, TextAnchor a = TextAnchor.UpperLeft) => Ui.Text(s, x, y, w, size, c, f, a, false);
        static readonly Color Shade = new Color(.13f, .10f, .08f, .13f), Struck = new Color(.13f, .10f, .08f, .3f);
        void CasePage()
        {
            Ink(match.Who.Full, 310, 128, 620, 46, Ui.Ink, Hand); Ink("The one they say is still here.", 310, 192, 620, 24, Ui.Pencil);
            var found = Enumerable.Range(0, 6).Where(i => marks[i] == 1).Select(i => (Evidence)i).ToList(); var no = Enumerable.Range(0, 6).Where(i => marks[i] == 2).Select(i => (Evidence)i).ToList(); var can = GhostBook.Possible(found, no);
            for (int i = 0; i < 6; i++)
            {
                float y = 244 + i * 106; bool on = jPick == i; if (on) Ui.Box(296, y - 8, 620, 98, Shade);
                Ui.Frame(312, y + 6, 62, 46, 3, Ui.Ink); if (marks[i] != 0) Ink(marks[i] == 1 ? "yes" : "no", 312, y + 29, 62, 32, marks[i] == 1 ? Ui.Red : Ui.Pencil, Hand, TextAnchor.MiddleCenter);
                Ink(GhostBook.EvidenceNames[i], 398, y, 520, 32, marks[i] == 2 ? Ui.Pencil : Ui.Ink); Ink(GhostBook.EvidenceHow[i], 398, y + 42, 510, 21, Ui.Pencil);
            }
            Ui.Glyph("A", 312, 942); Ink("found, ruled out, blank", 362, 943, 500, 24, Ui.Pencil, null, TextAnchor.MiddleLeft);
            Ink("What is it?", 1010, 128, 400, 34, Ui.Ink); Ink(can.Count == 0 ? "Nothing fits. Check your marks." : can.Count + " still fit", 1300, 138, 330, 22, can.Count == 0 ? Ui.Red : Ui.Pencil, null, TextAnchor.UpperRight);
            for (int i = 0; i < GhostBook.All.Length; i++)
            {
                var g = GhostBook.All[i]; float y = 184 + i * 41; bool on = jPick == i + 6, ok = can.Contains(g); if (on) Ui.Box(1000, y - 3, 640, 39, Shade);
                Ink(g.Name, 1056, y, 400, 29, ok ? Ui.Ink : Struck); if (guess == i) Ui.Frame(1006, y + 2, 40, 30, 4, Ui.Red); if (!ok) Ui.Box(1054, y + 17, Ui.Width(g.Name, 29) + 4, 2, Ui.Pencil);
            }
            if (jPick < 6) { Ui.Glyph("A", 1010, 942); Ink(guess < 0 ? "on a name circles your answer" : "Your answer: " + GhostBook.All[guess].Name, 1060, 943, 560, 24, Ui.Pencil, null, TextAnchor.MiddleLeft); return; }
            var sel = GhostBook.All[Mathf.Clamp(jPick - 6, 0, GhostBook.All.Length - 1)];
            float at = Ui.Para(string.Join(",  ", sel.Clues.Select(c => GhostBook.EvidenceNames[(int)c])), 1010, 646, 610, 23, Ui.Red, null, false) + 10;
            at = Ui.Para(sel.Lore, 1010, at, 610, 22, Ui.Ink, null, false) + 10; at = Ui.Para(sel.Strength, 1010, at, 610, 22, Ui.Ink, null, false) + 6; Ui.Para(sel.Weakness, 1010, at, 610, 22, Ui.Ink, null, false);
        }
        void JobPage()
        {
            Ink("The call", 310, 128, 500, 34, Ui.Ink);
            float y = Ui.Para(match.Case.Briefing, 310, 184, 600, 25, Ui.Ink, null, false) + 30;
            Ink("On the machine", 310, y, 500, 24, Ui.Red); y = Ui.Para(match.Case.Phone, 310, y + 38, 600, 30, Ui.Ink, Hand, false) + 30;
            if (match.Dispatch.Length > 0 && y < 860) { Ink("From the office", 310, y, 500, 24, Ui.Red); Ui.Para(match.Dispatch, 310, y + 38, 600, 24, Ui.Ink, null, false); }
            Ink("Side jobs", 1010, 128, 500, 34, Ui.Ink); y = 188;
            if (match.Goals != null) foreach (var q in match.Goals.List)
            {
                Ui.Frame(1012, y + 2, 28, 28, 3, Ui.Ink); if (q.Done) Ui.Box(1019, y + 9, 14, 14, Ui.Red);
                Ink("$" + q.Reward, 1520, y, 110, 24, Ui.Pencil, null, TextAnchor.UpperRight);
                y = Mathf.Max(y + 44, Ui.Para(q.Text, 1056, y, 450, 24, q.Done ? Ui.Red : Ui.Ink, null, false) + 14);
            }
            Ink("Nerves", 1010, 500, 500, 34, Ui.Ink); y = 560;
            foreach (var m in match.Mates.Values.OrderBy(m => m.Id))
            {
                Ink(m.Name, 1010, y, 300, 34, Ui.Ink, Hand);
                if (!m.Alive) Ink("gone", 1330, y + 6, 200, 26, Ui.Red);
                else { Ui.Box(1330, y + 16, 210, 12, Shade); Ui.Box(1330, y + 16, 2.1f * Mathf.Clamp(m.Sanity, 0, 100), 12, m.Sanity < 40 ? Ui.Red : Ui.Ink); Ink(Mathf.RoundToInt(m.Sanity) + "%", 1550, y + 6, 90, 24, Ui.Pencil); }
                y += 62;
            }
            int held = match.Terms.HiddenEvidence; if (held > 0) Ink(held == 1 ? "It's keeping one sign to itself." : "It's keeping two signs to itself.", 1010, 890, 620, 26, Ui.Red);
            Ink(match.Terms.Name + ", " + JobSetup.Name(match.Sky).ToLowerInvariant() + ", " + TimeSpan.FromSeconds(match.Clock).ToString(@"mm\:ss") + " on site", 1010, 940, 620, 24, Ui.Pencil);
        }
        void NotesPage()
        {
            Ink("Found in the house", 310, 128, 600, 34, Ui.Ink);
            for (int i = 0; i < NoteNames.Length; i++)
            {
                float y = 200 + i * 76; if (notePick == i) Ui.Box(296, y - 10, 620, 62, Shade);
                Ink(notesRead.Contains(i) ? NoteNames[i] : "not found yet", 312, y, 580, 30, notesRead.Contains(i) ? Ui.Ink : Struck);
            }
            if (!notesRead.Contains(notePick) || notePick >= match.Case.Notes.Count) return;
            float end = Ui.Para(match.Case.Notes[notePick], 1010, 180, 600, 38, Ui.Ink, Hand, false) + 40; var scrawled = match.Margins[notePick % match.Margins.Length];
            if (!string.IsNullOrEmpty(scrawled) && end < 840) { Ink("Pencilled in the margin", 1010, end, 600, 22, Ui.Red); Ui.Para(scrawled, 1010, end + 34, 600, 28, Ui.Pencil, Hand, false); }
        }
    }
}
