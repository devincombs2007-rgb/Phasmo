using System;
using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// A short scene played by the game's own camera, on this console only. It never pauses the game and never sends
    /// anything, so whoever is still playing doesn't notice. Whatever it borrows (the camera, a door, a lamp) is put
    /// back the moment it ends, is skipped, or is thrown away.
    /// </summary>
    public abstract class Cutscene : MonoBehaviour
    {
        static Cutscene now;
        /// <summary>A scene has the camera and the buttons.</summary>
        public static bool Showing => now != null && now.live;
        public static Cutscene Current => Showing ? now : null;

        protected Match m; protected World w; protected Reel reel;
        readonly SkipHold skip = new SkipHold(); readonly List<Action> undo = new List<Action>(); readonly List<GameObject> borrowed = new List<GameObject>();
        readonly List<Renderer> hidden = new List<Renderer>(); readonly List<bool> hiddenWas = new List<bool>(); readonly List<Light> doused = new List<Light>(); readonly List<bool> dousedWas = new List<bool>(); readonly HashSet<UnityEngine.Object> seen = new HashSet<UnityEngine.Object>(); bool truckHidden;
        bool live, done; Vector3 camAt; Quaternion camTurn;

        /// <summary>Black bars top and bottom. The death scene goes without: you're still behind your own eyes.</summary>
        public virtual bool Bars => true;
        /// <summary>Words the screen draws over the scene, how solid they are, and how dark it is.</summary>
        public string Title = "", Under = ""; public float TitleAlpha, Black;
        public float SkipProgress => skip.Progress;
        public float Age => reel.Time;

        protected static T Begin<T>(Match match, params float[] shots) where T : Cutscene
        {
            Stop(); var s = new GameObject(typeof(T).Name).AddComponent<T>(); now = s; s.m = match; s.w = World.I; s.reel = new Reel(shots);
            var cam = App.I.Cam.transform; s.camAt = cam.localPosition; s.camTurn = cam.localRotation; s.live = true; return s;
        }
        /// <summary>Gone at once with everything put back: leaving, a new job, or another scene taking over.</summary>
        public static void Stop() { var s = now; now = null; if (s != null) s.Close(); }
        /// <summary>The player has seen enough.</summary>
        public static void Skip() { if (!Showing) return; now.reel.Cut(); now.Finish(true); }
        /// <summary>Reads the pad while a scene is up: hold A or B, or press Menu.</summary>
        public static void SkipInput(bool menu, float dt)
        {
            if (!Showing) return; var g = Gamepad.current; var k = Keyboard.current;
            bool down = g != null && (g.buttonSouth.isPressed || g.buttonEast.isPressed) || k != null && (k[Key.Enter].isPressed || k[Key.E].isPressed);
            if (menu || now.skip.Tick(down, dt)) Skip();
        }

        void Close() { if (done) return; Restore(); done = true; gameObject.SetActive(false); Destroy(gameObject); }
        void Finish(bool skipped)
        {
            if (!live) return; Restore(); Over(skipped);
            if (!Lingers && now == this) Stop();
        }
        void Restore()
        {
            if (!live) return; live = false;
            for (int i = 0; i < borrowed.Count; i++) if (borrowed[i]) { borrowed[i].SetActive(false); Destroy(borrowed[i]); }
            borrowed.Clear();
            for (int i = 0; i < hidden.Count; i++) if (hidden[i]) hidden[i].enabled = hiddenWas[i];
            for (int i = 0; i < doused.Count; i++) if (doused[i]) doused[i].enabled = dousedWas[i];
            hidden.Clear(); hiddenWas.Clear(); doused.Clear(); dousedWas.Clear(); seen.Clear();
            if (World.I == w) for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
            undo.Clear();
            var cam = App.I ? App.I.Cam : null; if (cam) { cam.transform.localPosition = camAt; cam.transform.localRotation = camTurn; cam.fieldOfView = Prefs.S.Fov; }
        }
        void OnDestroy() { Restore(); if (now == this) now = null; }

        void LateUpdate()
        {
            if (done) return; var p = Player.I;
            if (p == null || m == null || m != Match.I || !m.Running || World.I != w || !Fits(p)) { if (now == this) Stop(); else Close(); return; }
            float dt = Mathf.Min(Time.deltaTime, .1f);
            if (!live) { if (!Linger(p, dt) && now == this) Stop(); return; }
            reel.Advance(dt); if (!live) return;
            if (reel.Done) { Finish(false); return; }
            if (m.Ghost) m.Ghost.OffStage();   // the real one is out of the picture, so there are never two
            p.Stow(); App.I.NightVision = false; Frame(p, dt);
            for (int i = 0; i < hidden.Count; i++) if (hidden[i]) hidden[i].enabled = false;
            for (int i = 0; i < doused.Count; i++) if (doused[i]) doused[i].enabled = false;
        }

        /// <summary>False as soon as the scene no longer makes sense, say a hunt starting during the drive in.</summary>
        protected abstract bool Fits(Player p);
        protected abstract void Frame(Player p, float dt);
        /// <summary>It ran out or was skipped. Not called when it is thrown away.</summary>
        protected virtual void Over(bool skipped) { }
        /// <summary>Keeps the object alive after the camera is handed back, for sounds that trail on.</summary>
        protected virtual bool Lingers => false;
        protected virtual bool Linger(Player p, float dt) => false;

        // ---------- the camera ----------
        static Quaternion Facing(Vector3 d) => Quaternion.Euler(-Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);
        protected static float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        protected void Place(Vector3 at, Quaternion turn, float fov, float shake)
        {
            var cam = App.I.Cam; if (shake > 0) at += Random.insideUnitSphere * shake * (.35f + .65f * Prefs.S.Bob);
            cam.transform.position = at; cam.transform.rotation = turn; cam.fieldOfView = fov;
        }
        protected void LookFrom(Vector3 at, Vector3 target, float fov, float shake = 0) => Place(at, Facing(target - at), fov, shake);

        // ---------- what is on set ----------
        /// <summary>A stand-in only this player sees. Hidden until it is placed.</summary>
        protected Puppet Figure(string model, float size = 1)
        {
            var f = Art.MakePuppet(model); f.transform.SetParent(transform, false); f.transform.localScale = Vector3.one * size; borrowed.Add(f.gameObject); f.gameObject.SetActive(false); return f;
        }
        protected static void Stand(Puppet f, Vector3 feet, float yaw) { f.gameObject.SetActive(true); f.transform.position = feet; f.transform.rotation = Quaternion.Euler(0, yaw, 0); }
        protected Light Glow(LightType type, Color c, float power, float range, bool shadows = false, float haze = 1)
        {
            var g = new GameObject("scene light"); g.transform.SetParent(transform, false); borrowed.Add(g); var l = Gfx.Lamp(g, type, c, power, range, shadows, .05f, haze); l.enabled = false; return l;
        }
        protected GameObject Bulb(string material, float size)
        {
            var b = Props.Ball(transform, material, Vector3.zero, Vector3.one * size); borrowed.Add(b); b.SetActive(false); return b;
        }
        protected void Sound(string clip, Vector3 at, float vol, float range, float pitch = 1, bool flat = false)
        {
            var s = Art.Play(clip, at, vol, range, pitch, flat); if (s != null) borrowed.Add(s.gameObject);
        }
        protected void Line(string id, float volume = .85f) { var s = Barks.Say(id, volume, true); if (s != null) borrowed.Add(s.gameObject); }
        /// <summary>A line from one of the crew, over the picture. With the characters switched off it is still written out.</summary>
        protected void Speak(int look, string id, string name, float volume = .85f)
        {
            var s = Barks.Play(look, id, volume, true, name); if (s != null) { borrowed.Add(s.gameObject); return; }
            if (!Prefs.S.HisVoice) Captions.Log.Add((name.Length > 0 ? name + ": " : "") + "\"" + Chatter.Text(look, id) + "\"", "", true, 2.8f);
        }
        /// <summary>A sound that is allowed to be as loud as it likes. It outlasts the scene.</summary>
        protected static void Loud(string clip, Vector3 at, float vol, float range, float pitch) { Mix.Warning = true; Art.Play(clip, at, vol, range, pitch, true); Mix.Warning = false; }
        /// <summary>Takes something out of the picture until the scene ends.</summary>
        protected void Hide(GameObject g)
        {
            if (!g) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (seen.Add(r)) { hidden.Add(r); hiddenWas.Add(r.enabled); }
            foreach (var l in g.GetComponentsInChildren<Light>(true)) if (seen.Add(l)) { doused.Add(l); dousedWas.Add(l.enabled); }
        }
        /// <summary>The truck, what's on its shelves and whoever is standing in it, for shots that are taken from where it would be.</summary>
        protected void HideTruck()
        {
            if (truckHidden) return; truckHidden = true;
            Hide(w.Van.gameObject);
            foreach (var i in m.Items) if (i.View && (i.View.transform.position - w.Van.position).sqrMagnitude < 16) Hide(i.View.gameObject);
            foreach (var q in m.Mates.Values) if (q.View && (q.View.transform.position - w.Van.position).sqrMagnitude < 16) Hide(q.View.gameObject);
        }
        /// <summary>Puts the truck back for a later shot of the same scene.</summary>
        protected void ShowTruck()
        {
            if (!truckHidden) return; truckHidden = false;
            for (int i = 0; i < hidden.Count; i++) if (hidden[i]) hidden[i].enabled = hiddenWas[i];
            for (int i = 0; i < doused.Count; i++) if (doused[i]) doused[i].enabled = dousedWas[i];
            hidden.Clear(); hiddenWas.Clear(); doused.Clear(); dousedWas.Clear(); seen.Clear();
        }

        // Changes to the house, on this screen only. Each is undone when the scene goes.
        protected void SetLamp(int i, bool on) { if (i < 0 || i >= w.Lights.Count) return; var l = w.Lights[i]; bool was = l.On; l.On = on; undo.Add(() => l.On = was); }
        protected void SetPower(bool on) { bool was = w.Power; w.Power = on; var house = w; undo.Add(() => house.Power = was); }
        protected void FrontDoor(float open, bool atOnce)
        {
            foreach (var d in w.Doors)
            {
                if (d.Def.b != "Outside" || !d.Pivot) continue; var door = d; var house = w; float o = d.Open, s = d.Shown; d.Open = open; if (atOnce) { d.Shown = open; w.PoseDoor(d); } else d.Slam = open == 0;
                undo.Add(() => { door.Open = o; door.Shown = s; if (door.Pivot) house.PoseDoor(door); });
            }
        }
    }

    public partial class GhostView { public void OffStage() { pup.Skin.enabled = false; rim.enabled = false; } }
    public partial class Player
    {
        /// <summary>Nothing in your hands and no beam, for as long as somebody else has the camera. It all comes back by itself.</summary>
        public void Stow() { Torch.enabled = false; glove.SetActive(false); var m = Match.I; foreach (var i in m.Items) if (i.Holder == m.MeId && i.View) i.View.Show(false); }
    }
}
