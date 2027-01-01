using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// A wheelchair left in the corridor. It is nearer each time you look back. Only your own console moves it, it is
    /// not evidence, and it never goes where you are standing.
    /// </summary>
    public class Creeper : MonoBehaviour
    {
        Vector3[] spots; float[] turns; int at; float unseen, wait = 35;

        public static Creeper Create(World w)
        {
            var g = Art.Make("wheelchair", w.transform); var c = g.AddComponent<Creeper>(); g.layer = World.SolidLayer;
            var box = g.AddComponent<BoxCollider>(); box.center = new Vector3(0, .55f, 0); box.size = new Vector3(.7f, 1.1f, .9f);
            c.spots = w.House.creep.Select(s => new Vector3(s.x, s.y, s.z)).ToArray(); c.turns = w.House.creep.Select(s => s.rot).ToArray(); c.Put(0); return c;
        }
        void Put(int i) { at = i; transform.position = spots[i]; transform.rotation = Quaternion.Euler(0, turns[i], 0); }

        bool Seen(Player p, Vector3 where)
        {
            var head = where + Vector3.up * .8f; var d = head - p.Head;
            return d.magnitude < 20 && Vector3.Angle(p.Cam.transform.forward, d) < 58 && !Physics.Linecast(p.Head, head - d.normalized * .7f, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            var m = Match.I; var p = Player.I; if (m == null || !m.Running || m.Over || m.Hunted || m.Rising || p == null || p.Dead || m.Me == null || !m.Me.Inside) return;
            float dt = Time.deltaTime; wait -= dt; unseen = Seen(p, transform.position) ? 0 : unseen + dt;
            if (unseen < 2.5f || wait > 0 || m.Me.Sanity > 90) return;
            // one step nearer along the corridor, or back to the far end once it has had its fun
            int next = (at + 1) % spots.Length;
            if (Seen(p, spots[next]) || Vector3.Distance(spots[next], p.transform.position) < 2.2f) return;
            var from = transform.position; Put(next); wait = Random.Range(40, 80);
            if (next != 0) Art.Play("creak", Vector3.Lerp(from, spots[next], .5f) + Vector3.up * .3f, .45f, 10, 1.35f);
        }
    }
}
