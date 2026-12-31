using System.Collections;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>More private scares, and the quiet that comes before the big ones.</summary>
    public partial class Haunting
    {
        float torchOut; Vector3 duck;
        /// <summary>A big one sometimes waits: everything goes silent first, long enough to notice.</summary>
        void Play(Scare k, Match m, Player p)
        {
            bool big = k == Scare.BehindYou || k == Scare.FarFigure || k == Scare.FakeHunt || k == Scare.WindowFace;
            if (big && Random.value < .6f) StartCoroutine(Hushed(k, m, p)); else Go(k, m, p);
        }
        void Go(Scare k, Match m, Player p) { Mix.Private = true; try { Do(k, m, p); } finally { Mix.Private = false; } }
        IEnumerator Hushed(Scare k, Match m, Player p)
        {
            var w = World.I; float wait = Random.Range(2.4f, 4.2f); for (float t = 0; t < wait; t += Time.deltaTime) { if (World.I != w || !p || p.Dead || m.Hunting) yield break; w.Hush = 0; yield return null; }
            Go(k, m, p);
        }
        void LateUpdate()
        {
            var p = Player.I; var m = Match.I; if (torchOut <= 0 || p == null || m == null || !m.Running || m.Hunting) return;
            // Dying first, then dead: the light is the thing you were relying on.
            Gfx.Power(p.Torch, torchOut > 2 && Mathf.PerlinNoise(Time.time * 23, 9) > .5f ? 12 : 0);
        }

        void More(Scare k, Match m, Player p)
        {
            var w = World.I; var f = p.Cam.transform.forward; f.y = 0; f.Normalize(); var side = p.transform.right; var pos = p.transform.position;
            switch (k)
            {
                case Scare.Knocks: if (Wall(p, out var at)) StartCoroutine(Knocking(at)); break;
                case Scare.Running: StartCoroutine(Past(pos - f * 1.8f, side * (Random.value < .5f ? 1 : -1))); w.Hush = .1f; break;
                case Scare.Scratching: if (Wall(p, out var here)) StartCoroutine(Claws(here, side)); break;
                case Scare.TorchDies:
                    torchOut = Random.Range(2.8f, 3.8f); w.Hush = 0; Art.Play("switch", p.Head, .5f, 4, .7f);
                    if (m.Me.Sanity < 50) StartCoroutine(Waiting(p)); break;
                case Scare.Peek: Peek(p, f); break;
            }
        }
        /// <summary>The nearest wall around head height.</summary>
        bool Wall(Player p, out Vector3 at)
        {
            at = default; float near = 3.5f; bool found = false;
            for (int i = 0; i < 8; i++) if (Physics.Raycast(p.Head, Quaternion.Euler(0, i * 45 + 22, 0) * Vector3.forward, out var h, near, 1 << World.SolidLayer)) { float d = Vector3.Distance(p.Head, h.point); if (d < near && d > .4f) { near = d; at = h.point; found = true; } }
            return found;
        }
        IEnumerator Knocking(Vector3 at) { for (int i = 0; i < 3; i++) { Mix.Private = true; Art.Play("knock", at, .7f, 8, .8f); Mix.Private = false; yield return new WaitForSeconds(.5f); } }
        IEnumerator Past(Vector3 around, Vector3 way) { for (int i = 0; i < 9; i++) { Mix.Private = true; Art.Play("ghoststep" + Random.Range(0, 4), around + way * (i - 4) * .7f, .5f, 9, 1.2f); Mix.Private = false; yield return new WaitForSeconds(.16f); } }
        IEnumerator Claws(Vector3 at, Vector3 way) { for (int i = 0; i < 4; i++) { Mix.Private = true; Art.Play("scribble", at + way * (i * .35f - .5f), .6f, 7, .45f); Mix.Private = false; yield return new WaitForSeconds(.45f); } }
        /// <summary>When the light comes back, sometimes it was not alone in the dark.</summary>
        IEnumerator Waiting(Player p)
        {
            float wait = torchOut - .1f; yield return new WaitForSeconds(wait); if (!p || p.Dead || figure || Random.value > .55f) yield break;
            var f = p.Cam.transform.forward; f.y = 0; f.Normalize(); var w = World.I; var here = p.transform.position; var to = here + f * 1.7f; var a = new P(here.x, here.z); var b = new P(to.x, to.z);
            if (!w.Nav.Walkable(b) || !w.Nav.Sees(a, b, w.DoorClosed)) yield break;
            Mix.Private = true; Spawn(GhostView.Model, new Vector3(to.x, 0, to.z), "stand", "turn", 1.5f); Mix.Private = false;
        }
        /// <summary>Somebody leaning round a doorframe, watching. Look straight at it and it isn't there.</summary>
        void Peek(Player p, Vector3 f)
        {
            var w = World.I; var pos = p.transform.position;
            foreach (var d in w.Doors.Where(x => x.Def.b != "Outside" && !x.Closed).OrderBy(_ => Random.value))
            {
                var mid = new Vector3(d.Def.x, 0, d.Def.z); float far = Vector3.Distance(mid, pos); if (far < 2.8f || far > 9 || Vector3.Angle(f, mid - pos) > 70) continue;
                var along = d.Def.axis == "x" ? Vector3.right : Vector3.forward; var from = d.Def.axis == "x" ? Vector3.forward * Mathf.Sign(d.Def.z - pos.z) : Vector3.right * Mathf.Sign(d.Def.x - pos.x);
                float s = Random.value < .5f ? 1 : -1; var at = mid + along * (s * (d.Def.width / 2 - .06f)) + from * .22f; var head = at + Vector3.up * 1.7f;
                if (Physics.Linecast(p.Head, head, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) continue;
                duck = along * s; Spawn(GhostView.Model, at, "stand", "peek", 12); figure.transform.rotation = figure.transform.rotation * Quaternion.Euler(0, 0, s * (d.Def.axis == "x" ? 14 : -14)); return;
            }
        }
    }
}
