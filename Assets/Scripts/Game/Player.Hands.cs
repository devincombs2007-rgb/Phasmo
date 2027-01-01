using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// Your own hand: one thing goes down before the next comes up, it moves with your stride, drops a little at a run,
    /// comes up to your eye for a photograph, and reaches out for what you touch. Nobody else sees any of this.
    /// </summary>
    public partial class Player
    {
        float reach, jog, snap;

        void HoldItem(float dt, Match m)
        {
            if (gloveLook != Cast.Clamp(Prefs.S.Character)) NewGlove();
            sway = Vector3.Lerp(sway, Vector3.ClampMagnitude(new Vector3(-Pad.Look(1).x, -Pad.Look(1).y) * .1f, 1), dt * 7);
            // The old thing drops out of sight first; only then does the new one come up.
            if (shown != Held)
            {
                bool mine = shown >= 0 && shown < m.Items.Count && m.Items[shown].Holder == m.MeId && !Dead && Hiding < 0;
                equip = mine ? Mathf.MoveTowards(equip, 0, dt * 7) : 0; if (equip <= 0) shown = Held;
            }
            else equip = Mathf.MoveTowards(equip, 1, dt * 3.4f);
            press = Mathf.MoveTowards(press, 0, dt * 5); reach = Mathf.MoveTowards(reach, 0, dt * 2.6f); snap = Mathf.MoveTowards(snap, 0, dt * 1.8f);
            var flat = body.velocity; flat.y = 0; jog = Mathf.MoveTowards(jog, flat.magnitude > 2.4f ? 1 : 0, dt * 3.5f);
            float low = (1 - equip) * (1 - equip), push = Mathf.Sin(press * Mathf.PI), grab = Mathf.Sin(reach * Mathf.PI), step = bob * 2.1f;
            var kick = new Vector3(0, -.24f * low + .006f * push - .03f * jog, .035f * push - .025f * jog);
            var walk = new Vector3(Mathf.Sin(step) * (.006f + .006f * jog), Mathf.Abs(Mathf.Sin(step)) * -(.006f + .01f * jog), 0);
            var carry = Cam.transform.rotation * Quaternion.Euler(9 * jog + 25 * low, -6 * jog, 0);

            bool any = false;
            foreach (var i in m.Items)
            {
                if (i.Holder != m.MeId) continue; bool show = i.Id == shown && !Dead && Hiding < 0; i.View.Show(show);
                if (!show) { i.View.transform.position = transform.position + Vector3.up; continue; }
                var t = i.View.transform; i.View.HoldPose(out var p, out var r);
                if (i.Kind == Gear.Photo && snap > 0) p = Vector3.Lerp(p, new Vector3(.015f, -.05f, .3f), Mathf.Clamp01(Mathf.Sin(snap * Mathf.PI) * 1.6f));
                p += kick + sway * .02f + walk * Prefs.S.Bob;
                if (grab > 0) p += new Vector3(-.03f, .02f, .07f) * grab;                  // a free finger for the door comes with whatever you carry
                t.position = Cam.transform.TransformPoint(p); t.rotation = carry * r; any = true;
                glove.transform.position = t.position + carry * i.View.Grip; glove.transform.rotation = carry;
            }
            // With nothing in it, the hand only shows while it is reaching for something.
            if (!any && grab > .05f && !Dead && Hiding < 0)
            {
                any = true; glove.transform.position = Cam.transform.TransformPoint(Vector3.Lerp(new Vector3(.24f, -.42f, .22f), new Vector3(.1f, -.13f, .46f), grab));
                glove.transform.rotation = Cam.transform.rotation * Quaternion.Euler(-10 * grab, -8 * grab, 0);
            }
            glove.SetActive(any);
        }
    }

    /// <summary>A dropped thing turns over to lie the way it lands, instead of snapping flat as it leaves your fingers.</summary>
    public class Tumble : MonoBehaviour
    {
        Item item; Quaternion from, to; float t;
        public static void Begin(GameObject on, Item item, Quaternion held)
        {
            var one = on.GetComponent<Tumble>(); if (one == null) one = on.AddComponent<Tumble>();
            one.item = item; one.from = held; one.to = on.transform.rotation; one.t = 0; one.enabled = true; on.transform.rotation = held;
        }
        void LateUpdate()
        {
            if (item.Holder >= 0) { enabled = false; return; }
            t = Mathf.Min(1, t + Time.deltaTime * 3.2f); transform.rotation = Quaternion.Slerp(from, to, t * t); if (t >= 1) enabled = false;   // in step with the fall
        }
    }
}
