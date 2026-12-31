using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using NetLink = Phasmo.Core.Net;
namespace Phasmo
{
    /// <summary>Starts the game, owns the camera look, and draws every screen.</summary>
    public class App : MonoBehaviour
    {
        enum Page { Title, Mode, Join, Address, Settings, Lobby, Play, Results }
        public static App I; public Camera Cam; public Font Type, Hand; public float Sens = 1; public bool NightVision; Page page = Page.Title; int pick, diff = 1; string toast = "", playerName; float toastT, pulse, dieT = -1, pageT; bool journal, ask, paused; int jPick, askPick, askTop; NetLink net; Match match; int money, resultType; readonly int[] marks = new int[6]; int guess = -1; string address = "192.168.001.001"; int digit;
        Texture2D white, soft; GUIStyle st; float findT; AudioSource drone;
        public bool Busy => note != null || journal || ask || paused || page != Page.Play;
        static readonly string[] Questions = { "Is anyone here?", "Where are you?", "How old are you?", "How did you die?", "What is your name?", "What do you want?", "Give us a sign", "Knock on the wall", "Turn off the lights", "Write in the book", "Show yourself", "I am not scared of you", "I want to help you", "Say its name" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (I == null) DontDestroyOnLoad(new GameObject("PHASMO").AddComponent<App>().gameObject); }
        void Awake()
        {
            I = this; Application.targetFrameRate = 120; QualitySettings.vSyncCount = 0;   // runs free, never past 120
             Application.runInBackground = true; Type = Resources.Load<Font>("Fonts/type"); Hand = Resources.Load<Font>("Fonts/hand"); Sens = PlayerPrefs.GetFloat("sens", 1); money = PlayerPrefs.GetInt("money", 0); playerName = PlayerPrefs.GetString("name", "Player " + UnityEngine.Random.Range(10, 99));
            foreach (var c in FindObjectsByType<Camera>()) Destroy(c.gameObject); var g = new GameObject("Camera") { tag = "MainCamera" }; DontDestroyOnLoad(g); Cam = g.AddComponent<Camera>(); Cam.fieldOfView = 66; Cam.nearClipPlane = .04f; Cam.farClipPlane = 90; g.AddComponent<AudioListener>(); Gfx.Camera(Cam); Gfx.Look();
            white = Texture2D.whiteTexture; soft = new Texture2D(64, 64, TextureFormat.RGBA32, false); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) soft.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31))); soft.Apply(); drone = Art.Loop(gameObject, "house", .5f, true); drone.Play(); VoiceChat.Create(); Haunting.Create(); World.Build(); Player.Create(); Dust.Create(); Show(Page.Title); TitleView();
        }
        void TitleView() { Player.I.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); Cam.transform.SetPositionAndRotation(new Vector3(4.6f, 1.1f, -9.4f), Quaternion.Euler(-3, 12, 0)); World.I.Power = true; World.I.Lights[1].On = true; World.I.Lights[6].On = true; }
        void Show(Page p) { page = p; pick = 0; pageT = 0; }
        public void Toast(string s) { toast = s; toastT = 4.5f; }
        public void StartPlaying(Vector3 at, float yaw) { foreach (var l in World.I.Lights) l.On = false; Player.I.Place(at, yaw); journal = ask = paused = false; note = null; briefT = 16; guess = -1; Array.Clear(marks, 0, 6); dieT = -1; Cursor.lockState = CursorLockMode.Locked; Show(Page.Play); }
        public void Killed() { dieT = 0; journal = ask = false; }
        public void ShowResults(int type)
        {
            resultType = type; journal = ask = false; bool right = guess == type; var me = match.Me; int pay = right ? (int)(120 * Rules.All[match.Difficulty].Pay) : 25; if (me != null && !me.Alive) pay /= 2; pay += match.GoalPay; money += pay; earned = pay; PlayerPrefs.SetInt("money", money); PlayerPrefs.Save(); Show(Page.Results); Art.Play("gong", Vector3.zero, .7f, 9, 1, true);
        }
        int earned; string note; float briefT; public void ReadNote(int i) { note = match.Case.Notes[i]; Art.Play("page", Vector3.zero, .7f, 4, 1, true); }
        public void ToMenu() { StopAllCoroutines(); waiting = false; note = null; VoiceChat.I.Forget(); Mix.Reset(); if (match) { Destroy(match.gameObject); match = null; } net?.Dispose(); net = null; Fresh(); Cursor.lockState = CursorLockMode.None; Show(Page.Title); TitleView(); }
        void Fresh() { NightVision = false; Player.I.transform.SetParent(null); if (World.I) DestroyImmediate(World.I.gameObject); World.Build(); }
        void OnApplicationQuit() => net?.Dispose();

        void Update()
        {
            Mix.Tick(); drone.volume = Mathf.MoveTowards(drone.volume, page == Page.Play ? 0 : .5f, Time.deltaTime); pageT += Time.deltaTime; toastT -= Time.deltaTime; pulse = Mathf.MoveTowards(pulse, 0, Time.deltaTime); if (page != Page.Play) net?.Poll(); if (dieT >= 0) dieT += Time.deltaTime; Look(); if (page == Page.Play) { InPlay(); return; } Menus();
            if (page != Page.Results) Cam.transform.rotation = Quaternion.Euler(-3 + Mathf.Sin(Time.time * .21f) * .5f, 12 + Mathf.Sin(Time.time * .13f) * 1.4f, 0);
        }
        void Look()
        {
            var me = match ? match.Me : null; bool play = page == Page.Play && me != null; bool dead = play && !me.Alive && !DeathScene.Playing; float mad = play && !dead ? 1 - me.Sanity / 100 : .2f, fear = Haunting.I ? Haunting.I.Fear : 0, beat = Haunting.I ? Haunting.I.Pulse : 0; Gfx.Mood(NightVision, dead, mad, fear, beat);
        }

        // ---------- menus ----------
        List<(string t, Action go, Action<int> side)> list = new List<(string, Action, Action<int>)>();
        void Item(string t, Action go, Action<int> side = null) => list.Add((t, go, side));
        void Fill()
        {
            list.Clear(); switch (page)
            {
                case Page.Title: Item("Play alone", () => Lobby(null)); Item("Host a game", () => { try { Lobby(NetLink.Host(playerName)); } catch (Exception e) { Toast("Couldn't host: " + e.Message); } }); Item("Join a game", () => { net = NetLink.Client(playerName); findT = 0; Show(Page.Join); }); Item("Settings", () => Show(Page.Settings)); break;
                case Page.Join: foreach (var g in net.Games.ToArray()) { var q = g; Item(q.Host + "'s game   " + q.Players + "/4", () => Connect(q.At)); } Item("Type in an address", () => Show(Page.Address)); Item("Back", ToMenu); break;
                case Page.Settings: Item("Name:  " + playerName, Rename); Item("Look speed:  " + Sens.ToString("0.0"), null, s => { Sens = Mathf.Clamp(Sens + s * .1f, .3f, 3); PlayerPrefs.SetFloat("sens", Sens); }); Item("Graphics:  " + (Gfx.Best ? "Best" : "Smoother"), null, x => Gfx.Quality(!Gfx.Best)); Item("Mic boost:  " + VoiceChat.I.Gain.ToString("0.0") + "x", null, s => VoiceChat.I.Gain = Mathf.Clamp(VoiceChat.I.Gain + s * .25f, .5f, 4)); Item("Back", () => Show(Page.Title)); break;
                case Page.Lobby: if (match.Hosting) { Item("Difficulty:  " + Rules.All[diff].Name, null, s => diff = (diff + s + 3) % 3); Item("Start the job", () => match.Begin(diff)); } Item("Leave", ToMenu); break;
                case Page.Results: if (match.Hosting) Item("Another job", Again); Item("Main menu", ToMenu); break;
            }
        }
        TouchScreenKeyboard keys; void Rename() { keys = TouchScreenKeyboard.Open(playerName, TouchScreenKeyboardType.Default, false); }
        void Lobby(NetLink n) { net = n; match = Match.Create(n, playerName); match.Toast = Toast; VoiceChat.I.Forget(); Mix.Reset(); Show(Page.Lobby); }
        void Connect(System.Net.IPEndPoint at) { if (at == null) { Toast("That address doesn't look right."); return; } if (waiting) return; net.Join(at); Toast("Connecting..."); StartCoroutine(Wait()); }
        bool waiting;
        System.Collections.IEnumerator Wait() { waiting = true; float t = 0; var n = net; bool made = false; while (t < 6 && net == n && n != null) { if (!made) { match = Match.Create(n, playerName); match.Toast = Toast; made = true; } if (n.Connected) { match.MeId = n.Me; waiting = false; VoiceChat.I.Forget(); Show(Page.Lobby); yield break; } if (n.WasFull) break; t += Time.unscaledDeltaTime; yield return null; } waiting = false; if (net != n) yield break; Toast(n.WasFull ? "That game is full or already started." : "Couldn't reach that game."); if (match) Destroy(match.gameObject); match = null; n.Dispose(); net = NetLink.Client(playerName); findT = 0; if (page != Page.Address) Show(Page.Join); }
        void Again() { var n = net; var old = match; var names = old.Mates.Values.Select(m => (m.Id, m.Name)).ToList(); Destroy(old.gameObject); match = null; Fresh(); if (n != null) n.Open = true; match = Match.Create(n, playerName); match.Toast = Toast; foreach (var (id, nm) in names) if (id != 0) match.Mates[id] = new Mate { Id = id, Name = nm }; match.SendNamesNow(); Show(Page.Lobby); TitleView(); }
        /// <summary>The host went back to the lobby, so follow along.</summary>
        public void FollowToLobby() { if (page != Page.Results || match == null || match.Hosting) return; var n = net; Destroy(match.gameObject); Fresh(); match = Match.Create(n, playerName); match.MeId = n.Me; match.Toast = Toast; Show(Page.Lobby); TitleView(); }

        void Menus()
        {
            if (keys != null) { if (keys.status == TouchScreenKeyboard.Status.Done) { var t = keys.text.Trim(); if (t.Length > 0) { playerName = t.Substring(0, Mathf.Min(16, t.Length)); PlayerPrefs.SetString("name", playerName); } keys = null; } else if (keys.status != TouchScreenKeyboard.Status.Visible) keys = null; else return; }
            if (page == Page.Join && (findT -= Time.deltaTime) <= 0) { findT = 1; net.Search(); } if (page == Page.Address) { Digits(); return; }
            Fill(); pick = Mathf.Clamp(pick, 0, list.Count - 1); if (Pad.Up) { pick = (pick + list.Count - 1) % list.Count; Tick(); } if (Pad.Down) { pick = (pick + 1) % list.Count; Tick(); } if (Pad.Left && list[pick].side != null) { list[pick].side(-1); Tick(); } if (Pad.Right && list[pick].side != null) { list[pick].side(1); Tick(); } if (Pad.Ok && pageT > .25f && list[pick].go != null) { Art.Play("latch", Vector3.zero, .5f, 4, 1, true); list[pick].go(); } else if (Pad.Back && (page == Page.Settings || page == Page.Join)) { if (page == Page.Join) ToMenu(); else Show(Page.Title); }
        }
        void Tick() => Art.Play("tick", Vector3.zero, .6f, 4, 1, true);
        void Digits() { if (Pad.Left) digit = (digit + 14) % 15; if (Pad.Right) digit = (digit + 1) % 15; if (address[digit] == '.') digit = Mathf.Clamp(digit + (Pad.Left ? -1 : 1), 0, 14); int s = Pad.Up ? 1 : Pad.Down ? 9 : 0; if (s > 0) { var c = address.ToCharArray(); c[digit] = (char)('0' + (c[digit] - '0' + s) % 10); address = new string(c); Tick(); } if (Pad.Back) Show(Page.Join); if (Pad.Ok && pageT > .25f) { var parts = address.Split('.').Select(int.Parse).ToArray(); if (parts.Any(q => q > 255)) Toast("Each number has to be 255 or lower."); else { var ep = NetLink.Address(string.Join(".", parts)); Show(Page.Join); Connect(ep); } } }

        // ---------- during a job ----------
        void InPlay()
        {
            var me = match ? match.Me : null; if (me == null) return; if (Pad.Menu) { paused = !paused; pick = 0; journal = ask = false; } if (paused) { if (Pad.Up || Pad.Down) pick ^= 1; if (Pad.Ok) { if (pick == 0) paused = false; else ToMenu(); } return; }
            if (note != null) { if (Pad.Interact || Pad.Back || match.Hunting) note = null; return; } briefT -= Time.deltaTime; if (Pad.Journal) { journal = !journal; ask = false; Art.Play("page", Vector3.zero, .7f, 4, 1, true); }
            if (journal)
            {
                int n = 6 + GhostBook.All.Length; if (Pad.Up) { jPick = (jPick + n - 1) % n; Tick(); } if (Pad.Down) { jPick = (jPick + 1) % n; Tick(); } if (Pad.Left && jPick >= 6) jPick = Mathf.Min(5, jPick - 6); else if (Pad.Right && jPick < 6) jPick += 6;
                if (Pad.Ok) { Art.Play("scribble", Vector3.zero, .25f, 4, 1.8f, true); if (jPick < 6) marks[jPick] = (marks[jPick] + 1) % 3; else { guess = guess == jPick - 6 ? -1 : jPick - 6; match.Do(new Fx { K = Msg.Guess, A = guess }); } } if (Pad.Back) journal = false; return;
            }
            if (!me.Alive) { ask = false; return; } if (Pad.Ask) { ask = !ask; Tick(); } if (!ask) return; if (Pad.Up) { askPick = (askPick + Questions.Length - 1) % Questions.Length; Tick(); } if (Pad.Down) { askPick = (askPick + 1) % Questions.Length; Tick(); } if (Pad.Back) ask = false; if (Pad.Ok) { VoiceChat.I.Said(askPick == Questions.Length - 1 ? match.Who.Full : Questions[askPick]); ask = false; }
        }

        // ---------- drawing (1920 x 1080 page) ----------
        static readonly Color Bone = new Color(.86f, .83f, .74f), Dim = new Color(.86f, .83f, .74f, .5f), Red = new Color(.72f, .09f, .06f), Ink = new Color(.13f, .10f, .08f);
        void Box(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), white); GUI.color = Color.white; }
        void Text(string s, float x, float y, float w, int size, Color c, Font f = null, TextAnchor a = TextAnchor.UpperLeft, bool shadow = true) { st.font = f ? f : Type; st.fontSize = size; st.alignment = a; st.wordWrap = true; var r = new Rect(x, y, w, 900); if (a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleLeft) r = new Rect(x, y - 200, w, 400); if (shadow) { st.normal.textColor = new Color(0, 0, 0, c.a * .8f); GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), s, st); } st.normal.textColor = c; GUI.Label(r, s, st); }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; if (st == null) st = new GUIStyle(); float k = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f); GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * k) / 2, (Screen.height - 1080 * k) / 2), Quaternion.identity, new Vector3(k, k, 1));
            if (page == Page.Play) DrawPlay(); else DrawMenu(); if (toastT > 0 && toast.Length > 0) { var c = Bone; c.a = Mathf.Clamp01(toastT); Text(toast, 460, 880, 1000, 32, c, null, TextAnchor.MiddleCenter); }
        }
        void DrawMenu()
        {
            Box(-400, -200, 1180, 1480, new Color(0, 0, 0, page == Page.Results ? .86f : .55f)); float x = 130, y = 470; bool blink = Mathf.PerlinNoise(Time.time * 7, 1) > .28f;
            if (page != Page.Results) { Text("PHASMO", x - 6, 150, 900, 170, blink ? Bone : Dim); Box(x, 338, 560, 3, Red); }
            if (page == Page.Address) { Text("Host's address", x, y - 90, 700, 34, Dim); for (int i = 0; i < 15; i++) Text(address[i].ToString(), x + i * 42, y, 60, 60, i == digit ? Red : Bone); Text("Left and right to move, up and down to change", x, y + 110, 700, 26, Dim); return; }
            if (page == Page.Join) Text(net != null && net.Games.Count > 0 ? "Games on your network" : "Looking for games on your network...", x, y - 80, 640, 30, Dim);
            if (page == Page.Lobby) { float r = 0; Text("Crew", 900, 160, 500, 30, Dim); foreach (var m in match.Mates.Values.OrderBy(m => m.Id)) { Text(m.Name, 900, 210 + r, 600, 46, VoiceChat.I.Talking(m.Id) ? Color.white : Bone, Hand); r += 74; } if (net != null && net.Hosting) Text("Friends on your network can press Join. Your address is " + NetLink.LocalAddress(), 900, 560, 780, 28, Dim); Text("One kind of ghost records your crew during a job and plays your voices back to you. The clips stay in memory and are wiped when the job ends. Nothing is saved.", 900, 700, 780, 28, Bone); Mic(900, 850); }
            if (page == Page.Results) { var t = GhostBook.All[resultType]; bool ok = guess == resultType; Text(ok ? "You got it right." : guess < 0 ? "You never wrote down an answer." : "You wrote " + GhostBook.All[guess].Name + ".", x, 90, 620, 36, Dim); Text("It was a " + t.Name, x, 170, 640, 62, ok ? Bone : Red); Text(match.Truth + " haunted this house.\n\n" + t.Lore, x, 330, 600, 30, Dim); float r = 0; foreach (var m in match.Mates.Values) { Text(m.Name, 900, 170 + r, 500, 44, Bone, Hand); Text(m.Alive ? "made it out" : "died in the house", 1330, 178 + r, 460, 30, m.Alive ? Dim : Red); r += 80; } Text("Paid $" + earned + ".  You have $" + money + ".", 900, 560, 700, 32, Bone); y = 640; }
            Fill(); for (int i = 0; i < list.Count; i++) { bool on = i == pick; if (on) Box(x - 34, y + i * 72 + 8, 6, 40, Red); Text(list[i].t, x, y + i * 72, 760, 42, on ? Bone : Dim); if (on && list[i].side != null) Text("<  >", x + 590, y + i * 72, 120, 42, Red); }
            if (page == Page.Title) Text("Wear a headset. It can hear you.", x, 960, 700, 28, Dim);
        }
        void Mic(float x, float y) { var v = VoiceChat.I; Text(v.MicOk ? v.Listening ? "Mic on" : "Mic on. Press X to pick questions, since word recognition isn't available." : v.Problem, x, y, 780, 26, v.MicOk ? Dim : Red); Box(x, y + 74, 300, 6, new Color(1, 1, 1, .14f)); Box(x, y + 74, 300 * v.Level, 6, v.Level > .22f ? Red : Bone); }

        void DrawPlay()
        {
            var me = match ? match.Me : null; if (me == null) return; var p = Player.I; var v = VoiceChat.I;
            if (!me.Alive) { float a = dieT < DeathScene.Length ? 0 : dieT < 3.2f ? 1 : Mathf.Clamp01(1 - (dieT - 3.2f) / 2.5f); /* its face first, then the dark */ if (a > 0) Box(-400, -200, 2720, 1480, new Color(.03f, 0, 0, a)); if (dieT > DeathScene.Length + .2f && dieT < 5.4f) Text("You're one of them now.", 460, 540, 1000, 60, new Color(.72f, .09f, .06f, a), null, TextAnchor.MiddleCenter); if (dieT > 5) Text("Only the dead can hear you.", 460, 1010, 1000, 28, Dim, null, TextAnchor.MiddleCenter); }
            if (NightVision) { Text("REC", 150, 90, 200, 36, Mathf.Repeat(Time.time, 1) < .5f ? Red : Dim); Text(TimeSpan.FromSeconds(match.Clock).ToString(@"hh\:mm\:ss"), 1540, 90, 300, 36, Bone); foreach (var (x, y, w, h) in new[] { (110, 70, 70, 3), (110, 70, 3, 70), (1740, 70, 70, 3), (1807, 70, 3, 70), (110, 1007, 70, 3), (110, 940, 3, 70), (1740, 1007, 70, 3), (1807, 940, 3, 70) }) Box(x, y, w, h, Dim); }
            if (!Busy && me.Alive) { GUI.color = new Color(1, 1, 1, p.Aim ? .95f : .34f); float s = p.Aim ? 9 : 5; GUI.DrawTexture(new Rect(960 - s / 2, 540 - s / 2, s, s), soft); GUI.color = Color.white; if (p.Aim) Text("A   " + Prompt(p), 660, 616, 600, 32, Bone, null, TextAnchor.MiddleCenter); if (p.Hiding >= 0) Text(v.Level > GhostBrain.Whisper ? "It can hear you." : "Stay quiet.   A   get out", 460, 880, 1000, 32, v.Level > GhostBrain.Whisper ? Red : Dim, null, TextAnchor.MiddleCenter); }
            if (v.Sending || Pad.Walkie) { Box(120, 992, 220, 5, new Color(1, 1, 1, .12f)); Box(120, 992, 220 * v.Level, 5, v.Level > .22f && match.Hunting ? Red : Bone); if (Pad.Walkie) Text("Walkie on", 120, 948, 300, 26, Bone); } if (!v.MicOk && match.Clock < 25) Text(v.Problem, 120, 1010, 700, 24, Red);
            if (p.Held >= 0 && p.Held < match.Items.Count && me.Alive && !Busy) { var it = match.Items[p.Held]; Text(Names[(int)it.Kind], 1300, 950, 500, 30, Bone, null, TextAnchor.UpperRight); Text("RT " + Verbs[(int)it.Kind] + "    Y drop    RB next", 1200, 996, 600, 24, Dim, null, TextAnchor.UpperRight); }
            float ty = 90; foreach (var m in match.Mates.Values) if (m != me && v.Talking(m.Id)) { Text(m.Name + (m.Walkie ? "  (walkie)" : ""), 120, ty, 500, 30, Bone, Hand); ty += 46; }
            if (ask) { Box(560, 190, 800, 80 + Questions.Length * 46, new Color(0, 0, 0, .82f)); for (int i = 0; i < Questions.Length; i++) Text(i == Questions.Length - 1 ? "Say \"" + match.Who.Full + "\"" : Questions[i], 620, 226 + i * 46, 700, 30, i == askPick ? Bone : Dim); Box(588, 230 + askPick * 46, 5, 30, Red); }
            if (briefT > 0 && !Busy) { float a = Mathf.Clamp01(briefT); Box(440, 120, 1040, 190, new Color(0, 0, 0, .66f * a)); Text(match.Case.Briefing, 480, 146, 960, 27, new Color(.86f, .83f, .74f, a)); }
            if (note != null) { Box(-400, -200, 2720, 1480, new Color(0, 0, 0, .6f)); Box(560, 220, 800, 560, new Color(.70f, .63f, .49f)); Text(note, 630, 290, 660, 40, Ink, Hand, TextAnchor.UpperLeft, false); Text("A   put it down", 630, 720, 600, 24, new Color(.13f, .10f, .08f, .55f), null, TextAnchor.UpperLeft, false); }
            if (journal) DrawJournal(); if (paused) { Box(-400, -200, 2720, 1480, new Color(0, 0, 0, .7f)); Text("The game doesn't stop while this is open.", 560, 380, 800, 30, Dim, null, TextAnchor.MiddleCenter); Text("Keep going", 560, 500, 800, 48, pick == 0 ? Bone : Dim, null, TextAnchor.MiddleCenter); Text("Leave the job", 560, 590, 800, 48, pick == 1 ? Red : Dim, null, TextAnchor.MiddleCenter); }
        }
        static readonly string[] Names = { "EMF reader", "Thermometer", "Ghost box", "UV light", "Camcorder", "Ghost book", "Candle", "Salt", "Smoke bundle", "Ward" }, Verbs = { "switch", "switch", "switch", "switch", "switch", "place", "light", "pour", "burn", "place" };
        string Prompt(Player p) { switch (p.Aim.Kind) { case Use.Door: return World.I.Doors[p.Aim.Index].Open > .5f ? "Close" : "Open"; case Use.Light: return "Light switch"; case Use.Fuse: return World.I.Power ? "Turn the power off" : "Turn the power on"; case Use.Hide: return "Hide"; case Use.Leave: return "Drive away"; case Use.Note: return "Read"; default: return "Take " + Names[(int)p.AimItem.Kind].ToLowerInvariant(); } }
        void DrawJournal()
        {
            Box(-400, -200, 2720, 1480, new Color(0, 0, 0, .55f)); Box(250, 80, 1420, 920, new Color(.70f, .63f, .49f)); Box(955, 80, 10, 920, new Color(.42f, .36f, .27f)); Box(250, 80, 1420, 8, new Color(.42f, .36f, .27f)); var faint = new Color(.13f, .10f, .08f, .55f); Text(match.Who.Full, 310, 120, 600, 46, Ink, Hand, TextAnchor.UpperLeft, false); Text("Your nerves: " + Mathf.RoundToInt(match.Me.Sanity) + "%", 310, 204, 600, 26, faint, null, TextAnchor.UpperLeft, false);
            var found = Enumerable.Range(0, 6).Where(i => marks[i] == 1).Select(i => (Evidence)i).ToList(); var no = Enumerable.Range(0, 6).Where(i => marks[i] == 2).Select(i => (Evidence)i).ToList(); var can = GhostBook.Possible(found, no);
            for (int i = 0; i < 6; i++) { float y = 270 + i * 92; bool on = jPick == i; if (on) Box(296, y - 6, 620, 84, new Color(.13f, .10f, .08f, .13f)); Text(marks[i] == 1 ? "X" : marks[i] == 2 ? "-" : "", 318, y - 4, 60, 44, marks[i] == 1 ? Red : faint, Hand, TextAnchor.UpperLeft, false); Box(312, y + 46, 44, 2, Ink); Text(GhostBook.EvidenceNames[i], 380, y, 520, 32, marks[i] == 2 ? faint : Ink, null, TextAnchor.UpperLeft, false); Text(GhostBook.EvidenceHow[i], 380, y + 40, 530, 21, faint, null, TextAnchor.UpperLeft, false); }
            { float gy = 836; foreach (var q in match.Goals.List) { Text((q.Done ? "X  " : "-  ") + q.Text, 310, gy, 620, 22, q.Done ? Red : Ink, null, TextAnchor.UpperLeft, false); gy += 34; } } Text("A   found / ruled out / blank", 310, 950, 600, 24, faint, null, TextAnchor.UpperLeft, false); Text("What is it?", 1010, 120, 600, 34, Ink, null, TextAnchor.UpperLeft, false);
            for (int i = 0; i < GhostBook.All.Length; i++) { var g = GhostBook.All[i]; float y = 180 + i * 43; bool on = jPick == i + 6, ok = can.Contains(g); if (on) Box(1000, y - 3, 620, 40, new Color(.13f, .10f, .08f, .13f)); Text(g.Name, 1050, y, 400, 29, ok ? Ink : new Color(.13f, .10f, .08f, .28f), null, TextAnchor.UpperLeft, false); if (guess == i) Text("O", 1010, y - 6, 60, 36, Red, Hand, TextAnchor.UpperLeft, false); if (!ok) Box(1048, y + 16, g.Name.Length * 17, 2, faint); }
            var sel = GhostBook.All[Mathf.Clamp(jPick - 6, 0, GhostBook.All.Length - 1)]; if (jPick >= 6) { Text(string.Join(",  ", sel.Clues.Select(c => GhostBook.EvidenceNames[(int)c])), 1010, 672, 610, 23, Red, null, TextAnchor.UpperLeft, false); Text(sel.Lore + "\n\n" + sel.Strength + "\n" + sel.Weakness, 1010, 736, 610, 23, Ink, null, TextAnchor.UpperLeft, false); }
        }
    }
}
