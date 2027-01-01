using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using NetLink = Phasmo.Core.Net;
namespace Phasmo
{
    /// <summary>Starts the game and moves between the front end and a job. The screens are in App.Menus.cs and App.Hud.cs.</summary>
    public partial class App : MonoBehaviour
    {
        enum Page { Boot, Title, Welcome, Join, Lobby, Play, Results }
        /// <summary>A screen laid over whatever page you came from.</summary>
        enum Panel { None, Settings, HowTo, Credits }
        /// <summary>A card that covers the screen while something loads, and can stay up to be read.</summary>
        sealed class Card { public string Title, Body = "", Voice, Tip; public Action Work; public float Age, Delay, Min = .5f, Max = 30; public int Frames; public bool Wait; }
        sealed class Choice { public string Question, Yes; public Action Do; public int Pick = 1; }

        public static App I; public Camera Cam; public Font Type, Hand; public bool NightVision;
        Page page = Page.Boot; Panel panel; Card card; Choice confirm; NetLink net; Match match; Coroutine joining;
        int diff = 1, money, pick, freed = -1; string playerName, toast = ""; float toastT, pageT, findT, dieT = -1;
        bool ready, dirty, sawStarting, hadPad; Music music; AudioSource ui;

        /// <summary>True whenever the sticks and buttons belong to a screen and not to the player's body.</summary>
        public bool Busy => page != Page.Play || note != null || journal || ask || paused || card != null || confirm != null || keys != null || panel != Panel.None || Cutscene.Showing || Time.frameCount == freed;
        /// <summary>A solo game stops completely while paused. With friends it carries on.</summary>
        public bool Frozen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (I == null) DontDestroyOnLoad(new GameObject("PHASMO").AddComponent<App>().gameObject); }

        void Awake()
        {
            I = this; useGUILayout = false; Application.targetFrameRate = 120; QualitySettings.vSyncCount = 0;   // runs free, never past 120
            Application.runInBackground = true; Type = Resources.Load<Font>("Fonts/type"); Hand = Resources.Load<Font>("Fonts/hand"); Ui.Init(Type);
            Prefs.Load(); money = Bank(LoadCareer()); diff = JobSetup.Index(Phasmo.Core.Difficulty.Load(PlayerPrefs.GetString("difficulty", "1|P1"))); playerName = PlayerPrefs.GetString("name", "");
            if (playerName.Length == 0) { playerName = "Player " + UnityEngine.Random.Range(10, 99); PlayerPrefs.SetString("name", playerName); }
            foreach (var c in FindObjectsByType<Camera>()) Destroy(c.gameObject);
            var g = new GameObject("Camera") { tag = "MainCamera" }; DontDestroyOnLoad(g); Cam = g.AddComponent<Camera>(); Cam.nearClipPlane = .04f; Cam.farClipPlane = 200; /* to the far ridge */ g.AddComponent<AudioListener>(); if (Health.Safe == 0) g.AddComponent<MasterLimiter>(); Gfx.Camera(Cam); Gfx.Look();
            music = gameObject.AddComponent<Music>(); gameObject.AddComponent<Soundscape>(); gameObject.AddComponent<HuntScore>();
            gameObject.AddComponent<Barks>(); ui = gameObject.AddComponent<AudioSource>(); ui.ignoreListenerPause = true; ui.spatialBlend = 0; ui.bypassReverbZones = true; ui.playOnAwake = false;
            VoiceChat.Create(); Haunting.Create(); Prefs.Apply(); Health.Woke();
        }
        /// <summary>The house takes a moment to build, so the loading screen is shown first.</summary>
        System.Collections.IEnumerator Start()
        {
            yield return null; yield return null;
            while (Health.Holding) yield return null;   // loading the house as an app would only get the game killed
            Health.Stage("loading the house"); foreach (var step in Warmup.Load(MapBook.At(0))) yield return step;
            Health.Stage("building the house"); World.Build(); Health.Stage("making the player"); Player.Create(); Dust.Create(); TitleView(); Prefs.Apply();
            Show(PlayerPrefs.GetInt("welcomed", 0) == 0 ? Page.Welcome : Page.Title); Health.Ready(); Warmup.Begin();
        }

        void TitleView() { Player.I.PutAway(); Player.I.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); Cam.transform.SetPositionAndRotation(new Vector3(4.4f, 1.2f, -7.8f), Quaternion.Euler(-3, 12, 0)); World.I.Power = true; if (World.I.House.Farm) { World.I.Lights[1].On = true; World.I.Lights[6].On = true; } }
        void Show(Page p) { page = p; pick = 0; pageT = 0; LetGo(); }
        public void Toast(string s) { toast = s; toastT = 4.5f; }
        void Blip(string clip, float volume) { var c = Art.Clip(clip); if (c) ui.PlayOneShot(c, volume * Prefs.S.Effects); }

        void CloseAll()
        {
            Cutscene.Stop(); Music.Stop(); arrivalDue = false;
            if (panel != Panel.None) ClosePanel();
            card = null; confirm = null; keys = null; journal = ask = paused = calibrating = false; note = null;
        }

        // ---------- the job ----------
        public void StartPlaying(Vector3 at, float yaw)
        {
            foreach (var l in World.I.Lights) l.On = false; Player.I.Place(at, yaw);
            CloseAll(); ready = false; dirty = true; dieT = -1; Cursor.lockState = CursorLockMode.Locked; Captions.Log.Clear(); ResetJob(at, yaw); Show(Page.Play);
            card = new Card { Title = match.Terms.Name + ", " + JobSetup.Name(match.Sky).ToLowerInvariant(), Body = match.Case.Briefing, Voice = match.Case.Phone, Tip = match.LoadTip.Length > 0 ? match.LoadTip : Tips[UnityEngine.Random.Range(0, Tips.Length)], Wait = true, Min = 1, Max = 25 };
            arrivalDue = true;
        }
        public void Killed() { CutToDeath(); dieT = 0; journal = ask = false; note = null; }
        public void ShowResults(int type)
        {
            CloseAll(); Freeze(false); Pad.Quiet(); toastT = 0; var me = match.Me;
            if (me != null) guess = me.Guess;   // the host's copy, which survives a dropped connection
            resultType = type; bool right = guess == type; died = me != null && !me.Alive; basePay = right ? (int)(120 * match.Terms.RewardMultiplier) : 25;
            lostPay = died ? basePay - basePay / 2 : 0; sidePay = match.GoalPay + match.ErrandPay; earned = basePay - lostPay + sidePay; jobTime = match.Clock;
            xpGained = 0; levelUp = false; storyOpen = false; if (tutorial != null) TutorialSeen(); PlayerPrefs.Save();   // Settle pays it in
            Captions.Log.Clear(); Show(Page.Results); EndingScene.Play(match, type, guess);
        }
        public void ReadNote(int i) { note = match.Case.Notes[i]; noteFrame = Time.frameCount; notesRead.Add(i); Art.Play("page", Vector3.zero, .7f, 4, 1, true); }

        // ---------- getting into and out of games ----------
        public void ToMenu()
        {
            StopAllCoroutines(); joining = null; CloseAll(); Freeze(false); Pad.Quiet(); VoiceChat.I.Forget(); Mix.Reset(); Captions.Log.Clear();
            if (match) { Destroy(match.gameObject); match = null; } net?.Dispose(); net = null; NightVision = false; Cursor.lockState = CursorLockMode.None; Show(Page.Title);
            // Only a house that has had a job in it needs putting back, and that takes long enough to say so.
            if (dirty) card = new Card { Title = "Heading back", Work = () => { Fresh(); TitleView(); } }; else TitleView();
        }
        void Fresh() { NightVision = false; Player.I.transform.SetParent(null); if (World.I) DestroyImmediate(World.I.gameObject); World.Build(); dirty = false; Resources.UnloadUnusedAssets(); }
        void OnApplicationQuit() => net?.Dispose();

        void Host() { try { OpenLobby(NetLink.Host(playerName)); } catch (Exception e) { Toast("Couldn't host: " + e.Message); } }
        void Browse() { try { net?.Dispose(); net = NetLink.Client(playerName); findT = 0; Show(Page.Join); } catch (Exception e) { Toast("Couldn't look for games: " + e.Message); } }
        void OpenLobby(NetLink n) { net = n; match = Match.Create(n, playerName); match.Toast = Toast; ready = false; sawStarting = false; VoiceChat.I.Forget(); Mix.Reset(); Show(Page.Lobby); }

        void Connect(System.Net.IPEndPoint at)
        {
            if (at == null) { Toast("That address doesn't look right."); return; }
            if (joining != null || net == null) return; net.Join(at); pick = 0; joining = StartCoroutine(Wait(at));
        }
        System.Collections.IEnumerator Wait(System.Net.IPEndPoint at)
        {
            float t = 0; var n = net; match = Match.Create(n, playerName); match.Toast = Toast;
            while (t < 6 && net == n)
            {
                if (n.Connected)
                {
                    match.MeId = n.Me; joining = null; ready = false; sawStarting = false; PlayerPrefs.SetString("address", at.Address + (at.Port == NetLink.Port ? "" : ":" + at.Port)); PlayerPrefs.Save(); VoiceChat.I.Forget();
                    if (!match.Running) Show(Page.Lobby); yield break;
                }
                if (n.WasFull) break; t += Time.unscaledDeltaTime; yield return null;
            }
            if (net != n) yield break; Toast(n.Refused.Length > 0 ? n.Refused : "Couldn't reach that game."); joining = null; DropJoin();
        }
        void CancelJoin() { if (joining != null) StopCoroutine(joining); joining = null; DropJoin(); }
        void DropJoin() { if (match) Destroy(match.gameObject); match = null; net?.Dispose(); net = null; Browse(); }

        void TryStart()
        {
            var waiting = match.Crew.Waiting(match.Mates.Keys);
            if (waiting.Count == 0) { Drive(); return; }
            var who = waiting.Count == 1 ? match.Mates[waiting[0]].Name + " isn't ready." : waiting.Count + " of your crew aren't ready.";
            Confirm(who + " Start anyway?", "Start", Drive);
        }
        void Drive()
        {
            match.Starting(); var m = match; var d = diff; PlayerPrefs.SetString("difficulty", JobSetup.Terms(d).Save());
            card = new Card { Title = "Driving out", Delay = .45f, Work = () => { if (match == m) m.Begin(d); } };
        }
        void Again()
        {
            card = new Card { Title = "Next job", Work = () =>
            {
                var n = net; var old = match; if (!old) return; var names = old.Mates.Values.Select(m => (m.Id, m.Name)).ToList(); Destroy(old.gameObject); match = null; Fresh(); if (n != null) n.Open = true;
                match = Match.Create(n, playerName); match.Toast = Toast; foreach (var (id, nm) in names) if (id != 0) match.Mates[id] = new Mate { Id = id, Name = nm }; match.SendNamesNow(); sawStarting = false; Show(Page.Lobby); TitleView();
            } };
        }
        /// <summary>The host went back to the lobby, so follow along.</summary>
        public void FollowToLobby()
        {
            if (page != Page.Results || match == null || match.Hosting) return;
            var n = net; CloseAll(); Destroy(match.gameObject); Fresh(); match = Match.Create(n, playerName); match.MeId = n.Me; match.Toast = Toast; ready = false; sawStarting = false; Show(Page.Lobby); TitleView();
        }

        // ---------- every frame ----------
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            pageT += dt; if (card == null && !Cutscene.Showing) toastT -= dt; /* a message waits for the loading card to go */ Captions.Log.Tick(Frozen ? 0 : dt);
            if (page == Page.Boot) return;
            Mix.Tick(); music.Tick(page != Page.Play && page != Page.Lobby, page == Page.Lobby, Cutscene.Showing || calibrating, dt);
            if (page != Page.Play) net?.Poll(); if (dieT >= 0) dieT += Time.deltaTime; SetMood(); WatchPad();
            if (match && !match.Running) LobbyStep(dt);
            var nav = Nav.Read(dt);
            if (card != null) CardStep(nav, dt);
            else if (confirm != null) ConfirmInput(nav);
            else if (keys != null) KeysInput(nav);
            else if (calibrating) CalibrateInput(nav);
            else if (panel != Panel.None) PanelInput(nav);
            else if (CutsceneInput(nav, dt)) { }
            else if (page == Page.Play) InPlay(nav);
            else if (page != Page.Lobby || !HideoutInput(nav, dt)) Front(nav, dt);
            HideoutKeep(); CutsceneKeep();
            if (page == Page.Play) Track(dt);
            Freeze(page == Page.Play && paused && match && match.Net == null);
            if (page != Page.Play && page != Page.Results && !HideoutOpen) Cam.transform.rotation = Quaternion.Euler(-3 + Mathf.Sin(Time.time * .21f) * .5f, 12 + Mathf.Sin(Time.time * .13f) * 1.4f, 0);
        }
        void SetMood()
        {
            var me = match ? match.Me : null; bool play = page == Page.Play && me != null; bool dead = play && !me.Alive && !DeathScene.Playing; float mad = play && !dead ? 1 - me.Sanity / 100 : .2f, fear = Haunting.I ? Haunting.I.Fear : 0, beat = Haunting.I ? Haunting.I.Pulse : 0; if (play && !dead && match.Surfacing(match.MeId)) mad = 1; Gfx.Mood(NightVision && !Cutscene.Showing, dead, mad, fear, beat);
        }
        void Freeze(bool on)
        {
            if (on == Frozen) return; Frozen = on; Time.timeScale = on ? 0 : 1; AudioListener.pause = on; if (on) Pad.Quiet();
        }
        void CardStep(Nav nav, float dt)
        {
            var c = card; c.Frames++; c.Age += dt;
            if (c.Work != null)
            {
                if (c.Frames < 3 || c.Age < c.Delay) return;   // let the card reach the screen before the game stalls
                var work = c.Work; c.Work = null;
                try { work(); } catch (Exception e) { Debug.LogException(e); Toast("Something went wrong: " + e.Message); if (card == c) card = null; }
                return;
            }
            if (c.Age > c.Max || c.Age > c.Min && (!c.Wait || nav.Ok)) { card = null; freed = Time.frameCount; }
        }
        /// <summary>Keeps the crew list current while nobody is in the house yet.</summary>
        void LobbyStep(float dt)
        {
            if (page != Page.Lobby) return; var v = VoiceChat.I; if (match.Hosting) match.Crew.Difficulty = diff; match.LobbyTick(dt, ready, v.MicOk && Prefs.S.MicOn);
            if (match.Hosting) return; bool starting = match.Crew.Starting;
            if (starting && !sawStarting) { CloseAll(); card = new Card { Title = "Driving out", Min = 12, Max = 12 }; }
            sawStarting = starting;
        }

        // ---------- the console around us ----------
        void WatchPad()
        {
            bool has = Gamepad.current != null;
            if (hadPad && !has) { Toast("Controller disconnected. Reconnect it to carry on."); Pause(); }
            hadPad = has;
        }
        /// <summary>Pressing the Xbox button takes the screen away, so pause and keep what was changed.</summary>
        void OnApplicationFocus(bool has)
        {
            if (has || I != this || page == Page.Boot) return;
            if (changed) Prefs.Save(); PlayerPrefs.Save(); Pad.Quiet(); Pause();
        }
    }
}
