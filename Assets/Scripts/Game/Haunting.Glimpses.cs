using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>What you only half see: somebody at the edge of your eye, and somebody in the mirror.</summary>
    public partial class Haunting
    {
        Glimpse glimpse; List<LookingGlass.Pane> panes; World panesOf; Puppet glass; float phantom, stared, side; P phantomAt;
        /// <summary>It has just breathed in your ear. Look in a mirror soon and it is still there.</summary>
        public void Owe() => glimpse?.Owe(12);

        void Unglass() { if (glass) Destroy(glass.gameObject); glass = null; phantom = stared = 0; }

        void Glimpses(float dt, Match m, Player p)
        {
            if (glimpse == null) return; var w = World.I; var me = m.Me; var look = p.Cam.transform.forward; var flat = look; flat.y = 0; flat.Normalize();
            // These make no sound, so they don't wait for people to stop talking.
            bool calm = me.Inside && !m.Hunted && !m.Rising && m.Ghost && !m.Ghost.Seen && !figure;
            Sideways(dt, w, p, flat, me.Sanity, calm);

            var seen = Facing(w, p, look, out var pane);
            if (glimpse.Mirror(dt, me.Sanity, seen, calm))
            {
                // Over your shoulder: a step and a half behind you, as the glass would have it.
                var right = p.transform.right; side = Random.value < .5f ? .25f : -.25f; var at = p.transform.position - flat * 1.4f + right * side;
                phantomAt = new P(at.x, at.z); phantom = 2.2f; stared = 0;
            }
            phantom -= dt;
            // Turn round and it was never there. It only lives in the glass.
            if (!seen && phantom > 0 && stared > 0) phantom = 0;

            bool real = m.Ghost && m.Ghost.Seen; var who = default(P);
            if (phantom > 0) who = phantomAt;
            else if (real) { var g = m.Ghost.transform.position; who = new P(g.x, g.z); real = w.House.RoomAt(g.x, g.z) == w.House.RoomAt(pane.X + pane.Nx * .4f, pane.Z + pane.Nz * .4f); }
            P spot = default; float feet = 0, size = 0;
            if (!seen || !(phantom > 0 || real) || !LookingGlass.Reflect(pane, new P(p.Head.x, p.Head.z), p.Head.y, who, out spot, out feet, out size)) { if (glass) glass.Skin.enabled = false; return; }   // kept: in a hunt it blinks
            if (!glass) { glass = Art.MakePuppet(GhostView.Model); glass.Play("stand", 0); glass.Skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            glass.Skin.enabled = true; glass.transform.position = new Vector3(spot.x, feet, spot.z); glass.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(pane.Nx, pane.Nz) * Mathf.Rad2Deg, 0); glass.transform.localScale = new Vector3(size, size, size * .08f);
            if (phantom <= 0) return;
            float before = stared; stared += dt; if (before < .35f && stared >= .35f) Jolt(.35f);
            if (stared > 1.2f) { phantom = 0; var mid = new Vector3(pane.X, pane.Middle, pane.Z); w.Flicker(mid, 6, .6f); w.Hush = 0; Mix.Private = true; Art.Play("creak", mid, .35f, 6, 1.4f); Mix.Private = false; }
        }

        /// <summary>Is there a mirror in front of your eyes, near enough to make anything out?</summary>
        bool Facing(World w, Player p, Vector3 look, out LookingGlass.Pane pane)
        {
            if (panesOf != w) { panesOf = w; panes = LookingGlass.In(w.House); }
            pane = default; var eye = new P(p.Head.x, p.Head.z);
            foreach (var m in panes)
            {
                var mid = new Vector3(m.X + m.Nx * .08f, m.Middle, m.Z + m.Nz * .08f); var d = mid - p.Head;
                if (d.magnitude > 4.5f || LookingGlass.Out(m, eye) < .25f || Vector3.Angle(look, d) > 30 || Physics.Linecast(p.Head, mid, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) continue;
                pane = m; return true;
            }
            return false;
        }

        /// <summary>Somebody standing where you can only just see them. Turn to look and there is nobody.</summary>
        void Sideways(float dt, World w, Player p, Vector3 flat, float sanity, bool calm)
        {
            float edge = Glimpse.SideEdge(p.Cam.fieldOfView);
            if (figure && plan == "edge") { var d = figure.transform.position - p.transform.position; d.y = 0; if (Vector3.Angle(flat, d) < edge * .45f) { Destroy(figure.gameObject); figure = null; plan = null; } return; }
            if (!glimpse.Edge(dt, sanity, calm)) return;
            var from = p.transform.position;
            for (int i = 0; i < 16; i++)
            {
                var to = from + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * Random.Range(edge * .68f, edge * .9f), 0) * flat * Random.Range(3f, 7.5f);
                var at = new P(to.x, to.z); var floor = new Vector3(to.x, 0, to.z);
                if (!w.Nav.Walkable(at) || w.House.RoomAt(at.x, at.z) == null || !w.Nav.Sees(new P(from.x, from.z), at, w.DoorClosed) || Physics.Linecast(p.Head, floor + Vector3.up * 1.6f, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) continue;
                Spawn(GhostView.Model, floor, "stand", "edge", 4); return;
            }
        }
    }
}
