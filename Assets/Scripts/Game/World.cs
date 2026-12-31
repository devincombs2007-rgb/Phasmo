using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    public enum Use { Door, Light, Fuse, Item, Hide, Leave }
    /// <summary>Anything the player can aim at and press.</summary>
    public class Usable : MonoBehaviour { public Use Kind; public int Index; }

    public class DoorView { public DoorDef Def; public Transform Pivot; public float Open, Shown; public Collider Box; public bool Closed => Open < .25f; }
    public class LightView { public LightDef Def; public Light Lamp; public Transform Switch; public Renderer Bulb; public bool On; public float Flicker; public Room Room; }
    public class HideView { public Furniture F; public Transform L, R; public float Open; public Vector3 Inside, Out; public float Yaw; }

    /// <summary>Builds the farmhouse from the same layout file Blender used.</summary>
    public class World : MonoBehaviour
    {
        public const int SolidLayer = 8, UsableLayer = 9; public const float HeadOut = 1.62f;
        public static World I; public House House; public NavGrid Nav; public readonly List<DoorView> Doors = new List<DoorView>(); public readonly List<LightView> Lights = new List<LightView>(); public readonly List<HideView> Hides = new List<HideView>(); public bool Power = true; public Transform Van; public AudioSource Wind, Crickets, Room; public float Hush = 1; public Vector3 VanSpot;
        static readonly Dictionary<string, float> Tall = new Dictionary<string, float> { { "sofa", .75f }, { "armchair", .8f }, { "coffee_table", .45f }, { "fireplace", 2.7f }, { "tv", 1 }, { "bookshelf", 2 }, { "clock", 2.1f }, { "counter", .92f }, { "stove", 1 }, { "fridge", 1.5f }, { "table", .77f }, { "chair", .9f }, { "bed", .7f }, { "nightstand", .62f }, { "dresser", .86f }, { "tub", .62f }, { "toilet", .7f }, { "sink", .9f }, { "washer", 1 }, { "heater", 1.6f }, { "crib", 1 }, { "rocking_chair", 1 }, { "toy_chest", .45f }, { "dollhouse", .85f }, { "hall_table", .8f }, { "coat_rack", 1.7f } };

        public static World Build()
        {
            var w = I = new GameObject("World").AddComponent<World>(); w.House = JsonUtility.FromJson<House>(Resources.Load<TextAsset>("house").text); w.Nav = new NavGrid(w.House); var h = w.House; var root = w.transform;
            foreach (var n in new[] { "shell", "outside" }) { var g = Art.Make(n, root); g.layer = SolidLayer; g.AddComponent<MeshCollider>().sharedMesh = Art.MeshOf(n); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided; }
            foreach (var f in h.furniture)
            {
                var g = Art.Make(f.kind, root, new Vector3(f.x, 0, f.z), f.rot); g.layer = SolidLayer;
                if (f.hide) { w.AddHide(f, g); continue; } if (f.sx <= 0 || !Tall.TryGetValue(f.kind, out float tall)) continue;
                var c = new GameObject("solid").AddComponent<BoxCollider>(); c.gameObject.layer = SolidLayer; c.transform.SetParent(root, false); c.transform.position = new Vector3(f.x, tall / 2, f.z); c.size = new Vector3(f.sx, tall, f.sz);
            }
            for (int i = 0; i < h.doors.Length; i++)
            {
                var d = h.doors[i]; if (d.arch) { w.Doors.Add(new DoorView { Def = d, Open = 1 }); continue; } var piv = new GameObject(d.name).transform; piv.SetParent(root, false); bool x = d.axis == "x"; piv.position = x ? new Vector3(d.x - d.width / 2 + .012f, .008f, d.z) : new Vector3(d.x, .008f, d.z - d.width / 2 + .012f);
                var leaf = Art.Make("door", piv); leaf.transform.localScale = new Vector3((d.width - .024f) / .93f, 1, 1); leaf.layer = UsableLayer; var b = leaf.AddComponent<BoxCollider>(); b.center = new Vector3(.465f, 1.025f, 0); b.size = new Vector3(.93f, 2.05f, .05f); var u = leaf.AddComponent<Usable>(); u.Kind = Use.Door; u.Index = i; var v = new DoorView { Def = d, Pivot = piv, Box = b }; w.Doors.Add(v); w.PoseDoor(v);
            }
            for (int i = 0; i < h.lights.Length; i++)
            {
                var l = h.lights[i]; var go = new GameObject("lamp " + l.room); go.transform.SetParent(root, false); go.transform.position = new Vector3(l.x, h.ceiling - .36f, l.z); var L = go.AddComponent<Light>(); L.type = LightType.Point; L.color = new Color(1, .68f, .38f); L.range = 8.5f; L.intensity = 0; L.shadows = LightShadows.Soft; L.shadowStrength = 1; L.shadowNearPlane = .3f;
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bulb.GetComponent<Collider>()); bulb.transform.SetParent(go.transform, false); bulb.transform.localPosition = new Vector3(0, .1f, 0); bulb.transform.localScale = Vector3.one * .1f; var br = bulb.GetComponent<Renderer>(); br.sharedMaterial = Art.Mat("bulb"); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var sw = GameObject.CreatePrimitive(PrimitiveType.Cube); sw.name = "switch"; sw.layer = UsableLayer; sw.transform.SetParent(root, false); sw.transform.position = new Vector3(l.sx, 1.2f, l.sz); sw.transform.rotation = Quaternion.Euler(0, l.sr, 0); sw.transform.localScale = new Vector3(.075f, .12f, .03f); sw.GetComponent<Renderer>().sharedMaterial = Art.Mat("wax"); sw.GetComponent<BoxCollider>().size = new Vector3(2.2f, 1.8f, 3); var u = sw.AddComponent<Usable>(); u.Kind = Use.Light; u.Index = i;
                w.Lights.Add(new LightView { Def = l, Lamp = L, Switch = sw.transform, Bulb = br, Room = h.RoomNamed(l.room) });
            }
            var fb = new GameObject("fuse"); fb.layer = UsableLayer; fb.transform.SetParent(root, false); fb.transform.position = new Vector3(h.fuseX, 1.5f, h.fuseZ); fb.AddComponent<BoxCollider>().size = new Vector3(.3f, .7f, .5f); fb.AddComponent<Usable>().Kind = Use.Fuse;
            w.Van = Art.Make("van", root, new Vector3(h.truckX, -.4f, h.truckZ), 160).transform; w.Van.gameObject.layer = SolidLayer; var vb = w.Van.gameObject.AddComponent<BoxCollider>(); vb.center = new Vector3(0, 1, .25f); vb.size = new Vector3(2, 2, 4.7f); w.VanSpot = w.Van.TransformPoint(new Vector3(0, 0, -3.1f));
            var lv = new GameObject("leave"); lv.layer = UsableLayer; lv.transform.SetParent(w.Van, false); lv.transform.localPosition = new Vector3(.55f, 1.4f, -2.2f); lv.AddComponent<BoxCollider>().size = new Vector3(.55f, .7f, .25f); lv.AddComponent<Usable>().Kind = Use.Leave;
            var vl = new GameObject("van light").AddComponent<Light>(); vl.transform.SetParent(w.Van, false); vl.transform.localPosition = new Vector3(0, 1.8f, -2.6f); vl.type = LightType.Point; vl.range = 6; vl.intensity = 2.2f; vl.color = new Color(.78f, .88f, 1); vl.shadows = LightShadows.None;
            var moon = new GameObject("moon").AddComponent<Light>(); moon.type = LightType.Directional; moon.transform.SetParent(root, false); moon.transform.rotation = Quaternion.Euler(38, 28, 0); moon.color = new Color(.55f, .68f, 1); moon.intensity = .22f; moon.shadows = LightShadows.Soft; RenderSettings.sun = moon;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.018f, .024f, .042f); RenderSettings.ambientEquatorColor = new Color(.012f, .014f, .022f); RenderSettings.ambientGroundColor = new Color(.006f, .006f, .008f); RenderSettings.skybox = null; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(.010f, .015f, .026f); RenderSettings.fogDensity = .032f;
            var cube = new Cubemap(16, TextureFormat.RGBAHalf, true); for (int f = 0; f < 6; f++) for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) cube.SetPixel((CubemapFace)f, x, y, Color.Lerp(new Color(.004f, .004f, .006f), new Color(.030f, .038f, .060f), f == 2 ? 1 : f == 3 ? 0 : 1 - y / 15f)); cube.Apply(true); RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube;
            w.Wind = Art.Loop(w.gameObject, "wind", .3f, true); w.Crickets = Art.Loop(w.gameObject, "crickets", .2f, true); w.Room = Art.Loop(w.gameObject, "house", 0, true); w.Wind.Play(); w.Crickets.Play(); w.Room.Play(); var ck = h.furniture.First(f => f.kind == "clock"); var ct = new GameObject("clock tick").AddComponent<Ticker>(); ct.transform.SetParent(root, false); ct.transform.position = new Vector3(ck.x, 1.6f, ck.z); return w;
        }
        void AddHide(Furniture f, GameObject g)
        {
            float hw = f.kind == "wardrobe" ? .69f : f.kind == "pantry" ? .54f : .64f, d = f.kind == "wardrobe" ? .325f : .3f; var t = g.transform; var v = new HideView { F = f, Yaw = f.rot };
            for (int s = 1; s >= -1; s -= 2) { var q = Art.Make(f.kind + "_door", t, new Vector3(-s * hw, .09f, d)); q.transform.localScale = new Vector3(s, 1, 1); q.layer = UsableLayer; var b = q.AddComponent<BoxCollider>(); b.center = new Vector3(hw / 2, 1, 0); b.size = new Vector3(hw, 2, .06f); var u = q.AddComponent<Usable>(); u.Kind = Use.Hide; u.Index = Hides.Count; if (s > 0) v.L = q.transform; else v.R = q.transform; }
            var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1.05f, -d + .03f); c.size = new Vector3(hw * 2, 2.1f, .06f); v.Inside = t.TransformPoint(new Vector3(0, 0, -.02f)); v.Out = t.TransformPoint(new Vector3(0, 0, d + .55f)); Hides.Add(v);
        }
        public void PoseDoor(DoorView v) { float a = v.Shown * 98; v.Pivot.rotation = Quaternion.Euler(0, (v.Def.axis == "x" ? 0 : -90) - a, 0); }
        public bool Lit(Room r) => Power && r != null && Lights.Any(l => l.On && l.Room == r);
        public bool DoorClosed(DoorDef d) { foreach (var v in Doors) if (v.Def == d) return v.Closed; return false; }
        /// <summary>Lights stutter near an angry ghost.</summary>
        public void Flicker(Vector3 at, float range, float time) { foreach (var l in Lights) if (Vector3.Distance(l.Lamp.transform.position, at) < range) l.Flicker = Mathf.Max(l.Flicker, time); }
        void Update()
        {
            float dt = Time.deltaTime; var cam = Camera.main ? Camera.main.transform.position : Vector3.zero;
            foreach (var d in Doors) if (d.Pivot != null && !Mathf.Approximately(d.Shown, d.Open)) { d.Shown = Mathf.MoveTowards(d.Shown, d.Open, dt * 1.7f); PoseDoor(d); }
            foreach (var h in Hides) { h.L.localRotation = Quaternion.Euler(0, -h.Open * 95, 0); h.R.localRotation = Quaternion.Euler(0, h.Open * 95, 0); h.Open = Mathf.MoveTowards(h.Open, 0, dt * 1.4f); }
            var near = Lights.OrderBy(l => (l.Lamp.transform.position - cam).sqrMagnitude).Take(2).ToList();
            foreach (var l in Lights) { l.Flicker -= dt; bool on = l.On && Power; if (l.Flicker > 0) on = on && Mathf.PerlinNoise(Time.time * 17, l.Def.x) > .48f; l.Lamp.intensity = Mathf.MoveTowards(l.Lamp.intensity, on ? 5.2f : 0, dt * 60); l.Lamp.enabled = l.Lamp.intensity > .01f; l.Lamp.shadows = near.Contains(l) ? LightShadows.Soft : LightShadows.None; l.Bulb.enabled = on; }
            bool inside = House.RoomAt(cam.x, cam.z) != null; Hush = Mathf.MoveTowards(Hush, 1, dt * .06f); Wind.volume = Mathf.Lerp(Wind.volume, (inside ? .10f : .34f) * Hush, dt * 2); Crickets.volume = Mathf.Lerp(Crickets.volume, (inside ? .03f : .22f) * Hush, dt * 2); Room.volume = Mathf.Lerp(Room.volume, (inside ? .42f : 0) * Hush, dt * 2);
        }
    }
    public class Ticker : MonoBehaviour { float t; void Update() { t += Time.deltaTime; if (t < 1) return; t = 0; if (World.I.Hush > .5f) Art.Play("tick", transform.position, .35f, 6); } }
}
