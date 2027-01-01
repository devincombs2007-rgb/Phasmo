using System.Collections;
using System.Globalization;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>The slow frights, on every player's machine: silences, feet overhead, tried handles, the clock,
    /// and a hunt that creeps back without a sound.</summary>
    public partial class GhostView
    {
        float stillT, restless = 30; bool prowl; int turned;
        /// <summary>How far the night has turned against you: 0, 1 or 2.</summary>
        public int Turned => turned;
        /// <summary>It is walking back to you making no noise at all.</summary>
        public bool Prowling => prowl;

        /// <summary>Called before anything else is shown: some things end a silence, and a hunt starting or ending ends a creep.</summary>
        void Heed(Act a)
        {
            if (a == Act.StartHunt || a == Act.EndHunt) prowl = false;
            if (stillT > 0 && (a == Act.Show || a == Act.Ear || a == Act.WarnHunt || a == Act.StartHunt)) { stillT = 0; Mix.Break(); }
        }

        void Omened(Happening e, int level, Vector3 at)
        {
            switch (e.Act)
            {
                case Act.Still: if (e.Target == GhostBrain.Everyone || Mine(e)) { stillT = float.TryParse(e.Word, NumberStyles.Float, CultureInfo.InvariantCulture, out var secs) ? secs : 4; Mix.Still(stillT); World.I.Hush = 0; } break;
                case Act.Ear: AtYourEar(e, at); break;
                case Act.Overhead: StartCoroutine(Above(at, e.Target)); break;
                case Act.Latch: { int door = DoorNamed(e.Word); StartCoroutine(Settled(door, TryHandle(door))); break; }
                case Act.DoorEase: { int door = DoorNamed(e.Word); StartCoroutine(Settled(door, Ease(door, e.Target != 0))); break; }
                case Act.Prowl: prowl = e.Word == "1"; break;
                case Act.Coax: StartCoroutine(Coax(at)); break;
                case Act.Turn: TurnOn(at, int.TryParse(e.Word, out var stage) ? stage : 1, level < 0); break;
            }
        }
        static int DoorNamed(string name) => World.I.Doors.FindIndex(d => d.Def.name == name);
        /// <summary>Words for a sound whose clip is used for other things too.</summary>
        static void Caption(string text, Vector3 at, float range)
        {
            if (Prefs.S.Subtitles < 2 || App.I == null || !App.I.Cam) return;
            var cam = App.I.Cam.transform; var d = at - cam.position; if (d.magnitude > range * 1.3f) return;
            Captions.Log.Add(text, d.magnitude > .8f ? CaptionText.Side(Mathf.Atan2(Vector3.Dot(d, cam.right), Vector3.Dot(d, cam.forward)) * Mathf.Rad2Deg) : "", false);
        }

        /// <summary>Nothing to see. Just somebody breathing, very close.</summary>
        void AtYourEar(Happening e, Vector3 at)
        {
            if (!Mine(e)) { Art.Play("breath", at + Vector3.up * 1.6f, .45f, 5, .9f); return; }   // your friends hear it on you
            var p = Player.I; var side = p.transform.right * (Random.value < .5f ? .3f : -.3f); Loud("breath", p.Head - p.transform.forward * .22f + side, .9f, 4, 1);
            Haunting.I.Jolt(.3f); Haunting.I.Owe();
        }

        /// <summary>The house has no upstairs. Somebody walks across it anyway, and stops over your head.</summary>
        IEnumerator Above(Vector3 from, int who)
        {
            var w = World.I; float top = w.House.ceiling + .35f; var to = m.Mates.TryGetValue(who, out var q) ? q.Pos : from; var end = from;
            for (int i = 0; i < 7; i++)
            {
                if (World.I != w) yield break; if (i > 3 && m.Mates.TryGetValue(who, out var now)) to = now.Pos;
                end = Vector3.Lerp(from, to, i / 6f); end.y = top; Art.Play("step_porch" + Random.Range(0, 5), end, .55f + i * .07f, 15, Random.Range(.6f, .7f)); w.Flicker(end, 2.6f, .25f); Caption("Footsteps overhead", end, 15);
                yield return new WaitForSeconds(Mathf.Lerp(.85f, .6f, i / 6f));
            }
            yield return new WaitForSeconds(1.5f); if (World.I != w) yield break; Art.Play("creak", end, .65f, 10, .55f);
        }
        /// <summary>Only looking for you: it tries the handle, twice, before the door swings.</summary>
        IEnumerator TryHandle(int door)
        {
            var w = World.I; if (door < 0 || w.Doors[door].Pivot == null) yield break; var d = w.Doors[door]; var at = d.Pivot.position + Vector3.up; int told = d.Told;
            Caption("A door handle turns", at, 12);
            for (int i = 0; i < 2; i++)
            {
                if (World.I != w || d.Told != told || d.Open > .24f) yield break; Loud("latch", at, .75f, 12, .7f); float shut = d.Open; d.Open = shut + .02f; yield return new WaitForSeconds(.22f);
                if (World.I != w || d.Told != told || Mathf.Abs(d.Open - shut - .02f) > .001f) yield break; d.Open = shut; yield return new WaitForSeconds(.9f);
            }
        }
        /// <summary>A door moves slowly by itself, open or shut. It gives way to anybody else who moves it.</summary>
        IEnumerator Ease(int door, bool open)
        {
            var w = World.I; if (door < 0 || w.Doors[door].Pivot == null) yield break; var d = w.Doors[door]; float from = d.Open, to = open ? 1 : 0, last = from; if (Mathf.Abs(from - to) < .1f) yield break; int told = d.Told;
            var at = d.Pivot.position + Vector3.up; Loud("creak", at, open ? .85f : .65f, 14, open ? .62f : .5f);
            for (float t = 0; t < 1; t += Time.deltaTime / (open ? 2f : 3.4f)) { if (World.I != w || d.Told != told || Mathf.Abs(d.Open - last) > .001f) yield break; d.Open = last = Mathf.Lerp(from, to, t * t * (3 - 2 * t)); yield return null; }
            if (World.I != w || d.Told != told || Mathf.Abs(d.Open - last) > .001f) yield break; d.Open = to; if (!open) Art.Play("latch", at, .8f, 12, .85f);
        }
        /// <summary>While it stands listening: two soft knocks, then it asks you to answer. Don't.</summary>
        IEnumerator Coax(Vector3 at)
        {
            var w = World.I; yield return new WaitForSeconds(.9f); if (World.I != w || listenT <= 0) yield break;
            var spot = w.Hides.OrderBy(h => (h.Out - at).sqrMagnitude).FirstOrDefault(); var on = spot != null && (spot.Out - at).magnitude < 2.5f ? spot.Inside + Vector3.up * 1.3f : at + Vector3.up * 1.4f;
            Loud("knock", on, .55f, 8, 1.15f); yield return new WaitForSeconds(.45f); if (World.I != w) yield break; Loud("knock", on, .55f, 8, 1.15f);
            yield return new WaitForSeconds(.7f); if (World.I != w || listenT <= 0) yield break; Loud("whisper2", on, .8f, 7, .92f);
        }
        /// <summary>The clock stops ticking, then strikes. From then on the house is awake.</summary>
        void TurnOn(Vector3 at, int stage, bool already)
        {
            turned = stage; var tick = World.I.transform.Find("clock tick"); if (tick) tick.gameObject.SetActive(false);
            if (!already) StartCoroutine(Strikes(at + Vector3.up * 1.7f, stage < 2 ? 1 : 3));   // someone joining late only finds it stopped
        }
        IEnumerator Strikes(Vector3 at, int n)
        {
            var w = World.I; for (int i = 0; i < n; i++) { if (World.I != w) yield break; Loud("gong", at, 1, 34, .5f); Caption("A clock strikes", at, 34); w.Flicker(at, 40, .35f); yield return new WaitForSeconds(2.2f); }
        }

        void Unease(float dt, bool hunt)
        {
            stillT -= dt; if (stillT > 0) World.I.Hush = 0;
            if (turned < 2 || hunt || (restless -= dt) > 0) return;
            restless = Random.Range(30f, 70f); var lit = World.I.Lights.Where(l => l.On).ToList(); if (lit.Count == 0) return;
            var lamp = lit[Random.Range(0, lit.Count)].Lamp.transform.position; World.I.Flicker(lamp, 1, .7f); Art.Play("amb_settle" + Random.Range(0, 2), lamp, .5f, 12);
        }
    }
}
