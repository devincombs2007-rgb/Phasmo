using UnityEngine;

namespace Phasmo
{
    /// <summary>The grandfather clock's door creaks open while nobody is looking. Look at it and the pendulum stops dead,
    /// off to one side. Look away again and the door is shut. Dressing only: it is never evidence. See Tools/split_clock.py.</summary>
    public class Longcase : MonoBehaviour
    {
        const float Open = 108;
        Transform door, bob; float wait = 50, showing, angle, beat; bool seen;

        void Start()
        {
            var whole = GetComponent<MeshRenderer>(); if (whole) whole.enabled = false;
            Part("clockcase", Vector3.zero); door = Part("clockdoor", new Vector3(-.137f, 0, .1f)); bob = Part("clockbob", new Vector3(0, 1.34f, 0));
        }

        Transform Part(string model, Vector3 at) { var g = Art.Make(model, transform, at); g.layer = gameObject.layer; return g.transform; }

        void Update()
        {
            var cam = Camera.main; if (!cam || !door) return;
            var w = World.I; var m = Match.I; bool calm = !(m != null && (m.Hunted || m.Rising)) && w.Hush > .6f;
            var to = transform.position + Vector3.up - cam.transform.position; bool looking = Vector3.Angle(cam.transform.forward, to) < 45 && to.magnitude < 11;
            Step(Time.deltaTime, calm, looking, looking && Clear(cam.transform.position), to.magnitude);
        }

        /// <summary>Nothing solid between you and it. Its own box is a separate object, so a hit right at the clock counts as seeing it.</summary>
        bool Clear(Vector3 from)
        {
            var at = transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(from, at, out var hit, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore) || (hit.point - at).sqrMagnitude < .36f;
        }

        void Step(float dt, bool calm, bool looking, bool sees, float far)
        {
            if (showing <= 0 && angle <= 0)
            {
                wait -= dt; if (wait > 0 || !calm || looking || far > 9) return;
                wait = Random.Range(100, 220); showing = Random.Range(14, 22); seen = false; beat = 0; Art.Play("amb_creak0", transform.position + Vector3.up, .5f, 10, .65f);
                return;
            }
            if (sees) seen = true;
            showing -= dt;
            // Once you have caught it, it waits for you to look away.
            if (!calm || (seen && !looking)) showing = 0;
            float target = showing > 0 || (seen && looking) ? Open : 0;
            angle = Mathf.MoveTowards(angle, target, dt * (target > 0 ? 32 : seen || !calm ? 320 : 45));
            if (!seen) { beat += dt; bob.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(beat * Mathf.PI) * 6); }
            door.localRotation = Quaternion.Euler(0, -angle, 0);
            if (angle <= 0 && showing <= 0) { bob.localRotation = Quaternion.identity; Art.Play("latch", transform.position + Vector3.up, .4f, 8, .8f); }
        }
    }
}
