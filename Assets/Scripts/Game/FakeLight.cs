using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace Phasmo
{
    /// <summary>
    /// Light the console can't afford to trace, faked with a few small lamps that cast no shadows:
    /// what a flashlight throws back off a wall, what a lit floor sends up at the ceiling, and a little moon at the windows.
    /// </summary>
    public class FakeLight : MonoBehaviour
    {
        class Fill { public Light L; public LightView Of; public float Share; }
        class Spill { public Light L; public Room Room; public Vector3 At; }
        World w; readonly List<Fill> fills = new List<Fill>(); readonly List<Spill> spills = new List<Spill>();
        readonly List<ItemView> flames = new List<ItemView>(); readonly List<float> away = new List<float>(); bool[] chosen = new bool[8];
        /// <summary>The faked lamps, for the tests.</summary>
        public IEnumerable<Light> Fills { get { foreach (var f in fills) yield return f.L; } }
        public IEnumerable<Light> Moonlit { get { foreach (var s in spills) yield return s.L; } }

        static Light Soft(Transform on, string name, float angle)
        {
            var g = new GameObject(name); g.transform.SetParent(on, false);
            var l = Gfx.Lamp(g, LightType.Spot, new Color(1, 1, 1), 0, 2.8f, false, .25f, 0); l.spotAngle = angle; l.innerSpotAngle = angle * .35f; l.enabled = false; return l;
        }

        public static FakeLight Create(World world)
        {
            var f = world.gameObject.AddComponent<FakeLight>(); f.w = world; var house = world.House;
            foreach (var lamp in world.Lights)
            {
                var r = lamp.Room; var floor = LightBook.Albedo(r.floor); var l = Soft(world.transform, "floor bounce " + r.name, 172);
                float x = lamp.Def.x, z = lamp.Def.z; l.transform.position = world.OnFloor(x, z, .22f); l.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var c = LightBook.Tinted((1, .68f, .38f), floor); l.color = new Color(c.r, c.g, c.b);
                // No further than the nearer pair of walls, and never up through a cellar's own ceiling.
                l.range = Mathf.Min(r.x1 - r.x0, r.z1 - r.z0) / 2 + 1.4f; if (r.below) l.range = Mathf.Min(l.range, (r.height > 0 ? r.height : house.ceiling) - .25f);
                f.fills.Add(new Fill { L = l, Of = lamp, Share = LightBook.Luma(floor) });
            }
            foreach (var win in house.windows)
            {
                var at = new Vector3(win.x, 1.7f, win.z); var n = win.axis == "x" ? Vector3.forward : Vector3.right;
                var here = house.RoomAt(at.x + n.x * .5f, at.z + n.z * .5f); var there = house.RoomAt(at.x - n.x * .5f, at.z - n.z * .5f);
                if ((here == null) == (there == null)) continue; if (here == null) { n = -n; here = there; }
                var l = Soft(world.transform, "moon at the window", 150); l.range = 2.8f; l.transform.position = at + n * .22f; l.transform.rotation = Quaternion.LookRotation(n + Vector3.down * .55f);
                f.spills.Add(new Spill { L = l, Room = here, At = at });
            }
            return f;
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || w == null) return; var eye = cam.transform.position;
            foreach (var f in fills)
            {
                bool on = f.Of.Lamp.enabled && (f.L.transform.position - eye).sqrMagnitude < 16 * 16; f.L.enabled = on;
                if (on) Gfx.Power(f.L, LightBook.RoomFill(f.Of.Level, f.Share));
            }
            bool inside = w.Here(eye) != null; var moon = RenderSettings.sun;
            foreach (var s in spills)
            {
                bool on = inside && moon != null && (s.At - eye).sqrMagnitude < LightBook.MoonSpillSight * LightBook.MoonSpillSight && !w.Lit(s.Room); s.L.enabled = on;
                if (on) { s.L.color = moon.color; Gfx.Power(s.L, LightBook.MoonSpill); }
            }
            Flames(eye);
        }

        /// <summary>A flame's shadows are six maps apiece, so only the nearest couple get them. The rest keep close to their own wick.</summary>
        void Flames(Vector3 eye)
        {
            var m = Match.I; if (m == null || !m.Running) return; flames.Clear(); away.Clear();
            foreach (var i in m.Items)
            {
                var v = i.View; if (v == null) continue; var flame = v.Flame;
                if (flame != null) { if (flame.enabled) { flames.Add(v); away.Add(Vector3.Distance(flame.transform.position, eye)); } }
                else if (v.Violet != null && v.Violet.enabled) Gfx.Shadowed(v.Violet, (v.Violet.transform.position - eye).sqrMagnitude < 15 * 15);
            }
            if (chosen.Length < flames.Count) chosen = new bool[flames.Count + 4];
            LightBook.Nearest(away, chosen, LightBook.FlameShadows, LightBook.FlameShadowReach);
            for (int k = 0; k < flames.Count; k++)
            {
                var l = flames[k].Flame; Gfx.Shadowed(l, chosen[k]); l.range = chosen[k] ? flames[k].FlameReach : Mathf.Min(2.8f, flames[k].FlameReach);
            }
        }
    }

    /// <summary>
    /// What your flashlight lights, lights you: a soft lamp held just off whatever the beam lands on, in that surface's colour.
    /// It sits on every torch, yours and your friends'.
    /// </summary>
    public class TorchBounce : MonoBehaviour
    {
        Light torch, back; HDAdditionalLightData data; float power; Vector3 at, normal;
        public Light Back => back;
        void Awake()
        {
            torch = GetComponent<Light>(); data = GetComponent<HDAdditionalLightData>();
            var g = new GameObject("bounce"); g.transform.SetParent(transform, false);
            back = Gfx.Lamp(g, LightType.Spot, new Color(1, 1, 1), 0, 2.8f, false, .3f, 0); back.spotAngle = 172; back.innerSpotAngle = 60; back.enabled = false;
        }

        /// <summary>What the surface there is made of.</summary>
        static string Surface_(House house, Vector3 p, Vector3 n, int layer)
        {
            var room = World.I.Here(p + n * .06f);
            if (room == null) return n.y > .7f ? Footing.At(house, p.x, p.z) == Surface.Gravel ? "gravel" : "grass" : "wood";
            if (layer == World.UsableLayer) return "wood";
            return n.y > .7f ? room.floor : n.y < -.7f ? "ceiling" : room.wall;
        }

        void LateUpdate()
        {
            float want = 0;
            if (torch.enabled && World.I != null && Physics.Raycast(transform.position, transform.forward, out var hit, 10, 1 << World.SolidLayer | 1 << World.UsableLayer, QueryTriggerInteraction.Ignore))
            {
                var surface = LightBook.Albedo(Surface_(World.I.House, hit.point, hit.normal, hit.collider.gameObject.layer));
                want = LightBook.Bounce(torch.intensity / Mathf.PI * data.lightDimmer, LightBook.Luma(surface), hit.distance, Gfx.Best);
                var to = hit.point + hit.normal * .32f;
                // It slides along a wall with the beam, but jumps to a different one rather than sweeping through the corner.
                float k = (to - at).sqrMagnitude > .5f || power <= 0 ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 14);
                at = Vector3.Lerp(at, to, k); normal = k >= 1 ? hit.normal : Vector3.Lerp(normal, hit.normal, k).normalized;
                var c = LightBook.Tinted((torch.color.r, torch.color.g, torch.color.b), surface); back.color = new Color(c.r, c.g, c.b);
            }
            power = Mathf.Lerp(power, want, 1 - Mathf.Exp(-Time.deltaTime * 12)); if (want <= 0 && power < .004f) power = 0;
            bool on = torch.enabled && power > 0; back.enabled = on; if (!on) return;
            back.transform.position = at; back.transform.rotation = Quaternion.LookRotation(normal); Gfx.Power(back, power);
        }
    }
}
