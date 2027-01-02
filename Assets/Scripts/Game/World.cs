using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    public enum Use { Door, Light, Fuse, Item, Hide, Leave, Note, Gadget, Board }
    /// <summary>Anything the player can aim at and press.</summary>
    public class Usable : MonoBehaviour { public Use Kind; public int Index; }

    public class DoorView { public DoorDef Def; public Transform Pivot; public float Open, Shown; public int Told; /* how many times the host has set it */ public Swing Move; public bool Slam; public Collider Box; public bool Closed => Open < .25f; }
    public class LightView { public LightDef Def; public Light Lamp; public Transform Switch, Lever; public float Tip, Face; public Renderer Bulb; public bool On; public float Flicker, Blink /* one clean dip: the dead's doing */, Level, Dirty /* the first drawing of its mirror is Warmup's */, Full = World.LampPower; public bool Was; public UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData Mirror; public Room Room; public float Reach; public bool Shade = true; }
    public class HideView { public Furniture F; public Transform L, R; public float Open; public Swing Move; public Vector3 Inside, Out; public float Yaw; }

    /// <summary>Builds the farmhouse, or another map, from the same layout file Blender used.</summary>
    public partial class World : MonoBehaviour
    {
        public const int EdgeLayer = 2 /* Unity's own Ignore Raycast */, SolidLayer = 8, UsableLayer = 9; public const float HeadOut = 1.62f, LampPower = 4.3f;
        public static World I; public House House; public NavGrid Nav; public readonly List<DoorView> Doors = new List<DoorView>(); public readonly List<LightView> Lights = new List<LightView>(); public readonly List<HideView> Hides = new List<HideView>(); public bool Power = true; public Transform Van; public AudioSource Wind, Crickets, Room; public float Hush = 1; /* the weather sets these */ public float Gale, Chirp = 1; public Vector3 VanSpot; public Transform Rocker;
        /// <summary>The furniture as built, in the order the house lists it.</summary>
        public readonly List<Transform> Pieces = new List<Transform>();
        public void Turn(int piece, bool round)
        {
            if (piece >= 0 && piece < Pieces.Count) Pieces[piece].localRotation = Quaternion.Euler(0, House.furniture[piece].rot + (round ? 180 : 0), 0);
        }
        static readonly Dictionary<string, float> Tall = new Dictionary<string, float> { { "sofa", .75f }, { "armchair", .8f }, { "coffee_table", .45f }, { "fireplace", 2.7f }, { "tv", 1 }, { "bookshelf", 2 }, { "clock", 2.1f }, { "counter", .92f }, { "stove", 1 }, { "fridge", 1.5f }, { "table", .77f }, { "chair", .9f }, { "bed", .7f }, { "nightstand", .62f }, { "dresser", .86f }, { "tub", .62f }, { "toilet", .7f }, { "sink", .9f }, { "washer", 1 }, { "heater", 1.6f }, { "crib", 1 }, { "rocking_chair", 1 }, { "toy_chest", .45f }, { "dollhouse", .85f }, { "hall_table", .8f }, { "coat_rack", 1.7f }, { "covered", 1.36f }, { "shelves", 1.82f }, { "spinwheel", 1 }, { "radiostand", .9f }, { "altar", 1 }, { "cellar_rack", 2 }, { "crates", .9f }, { "cellar_bench", .95f }, { "barrels", .9f }, { "coalheap", .5f }, { "furnace", 1.6f }, { "jarshelf", 1.8f }, { "rootbin", .55f } };

        // The truck you can walk about in: floor, walls, roof, ramp and the furniture. Same numbers as farm.van().
        void Truck()
        {
            void Solid(float x, float y, float z, float sx, float sy, float sz, float pitch = 0, float yaw = 0)
            {
                var g = new GameObject("truck solid"); g.layer = SolidLayer; g.transform.SetParent(Van, false); g.transform.localPosition = new Vector3(x, y, z); g.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
                g.AddComponent<BoxCollider>().size = new Vector3(sx, sy, sz);
            }
            Solid(0, .25f, -.1f, 2.62f, .6f, 4.6f); Solid(-1.28f, 1.7f, -.1f, .06f, 2.3f, 4.6f); Solid(1.28f, 1.7f, -.1f, .06f, 2.3f, 4.6f); Solid(0, 1.7f, 2.23f, 2.62f, 2.3f, .06f); Solid(0, 2.89f, -.1f, 2.62f, .08f, 4.6f);
            Solid(0, 1.2f, 3.05f, 2.5f, 2.4f, 1.55f); Solid(0, .24f, -3.26f, 1.7f, .05f, 1.78f, -18.7f);
            for (int s = -1; s <= 1; s += 2) Solid(s * 1.82f, 1.7f, -2.8f, 1.25f, 2.3f, .06f, 0, s * 35);
            foreach (var top in new[] { 1f, 1.45f, 1.9f }) Solid(-1.08f, top - .015f, -.75f, .34f, .03f, 3f);
            Solid(0, 1.29f, 1.92f, 2.4f, .05f, .55f); Solid(1.08f, .79f, .55f, .34f, .48f, 1.5f);
        }

        public static World Build(int map = 0)
        {
            var info = MapBook.At(map); Forget(info);
            var w = I = new GameObject("World").AddComponent<World>(); w.Map = info; w.House = JsonUtility.FromJson<House>(Resources.Load<TextAsset>(info.Layout).text); w.Nav = new NavGrid(w.House); var h = w.House; var root = w.transform;
            foreach (var n in h.Farm ? new[] { "shell", "outside", "farm" } : h.shell) { var g = Art.Make(n, root); g.layer = SolidLayer; g.AddComponent<MeshCollider>().sharedMesh = Art.MeshOf(n); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided; }
            foreach (var n in h.Farm ? new[] { "dressing", "grass", "corn", "farm_horizon", "farm_fence" } : h.scenery ?? new string[0]) { var g = Art.Make(n, root); g.GetComponent<MeshRenderer>().shadowCastingMode = !(n.EndsWith("dressing") || n.EndsWith("fence")) ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; }
            foreach (var f in h.furniture)
            {
                var g = Art.Make(f.kind, root, w.OnFloor(f.x, f.z), f.rot); g.layer = SolidLayer; w.Pieces.Add(g.transform); if (f.kind == "rocking_chair") w.Rocker = g.transform;
                if (f.hide) { w.AddHide(f, g); continue; } float tall = f.tall; if (f.sx <= 0 || tall <= 0 && !Tall.TryGetValue(f.kind, out tall)) continue;
                var c = new GameObject("solid").AddComponent<BoxCollider>(); c.gameObject.layer = SolidLayer; c.transform.SetParent(root, false); c.transform.position = w.OnFloor(f.x, f.z, tall / 2); c.size = new Vector3(f.sx, tall, f.sz);
            }
            for (int i = 0; i < h.doors.Length; i++)
            {
                var d = h.doors[i]; if (d.arch) { w.Doors.Add(new DoorView { Def = d, Open = 1 }); continue; } var piv = new GameObject(d.name).transform; piv.SetParent(root, false); bool x = d.axis == "x"; piv.position = x ? new Vector3(d.x - d.width / 2 + .012f, h.FloorAt(d.x, d.z) + .008f, d.z) : new Vector3(d.x, h.FloorAt(d.x, d.z) + .008f, d.z - d.width / 2 + .012f);
                var leaf = Art.Make("door", piv); leaf.transform.localScale = new Vector3((d.width - .024f) / .93f, 1, 1); leaf.layer = UsableLayer; var b = leaf.AddComponent<BoxCollider>(); b.center = new Vector3(.465f, 1.025f, 0); b.size = new Vector3(.93f, 2.05f, .05f); var u = leaf.AddComponent<Usable>(); u.Kind = Use.Door; u.Index = i; var v = new DoorView { Def = d, Pivot = piv, Box = b }; w.Doors.Add(v); w.PoseDoor(v);
            }
            for (int i = 0; i < h.lights.Length; i++)
            {
                var l = h.lights[i]; var rm = h.RoomNamed(l.room); var go = new GameObject("lamp " + l.room); go.transform.SetParent(root, false); go.transform.position = w.OnFloor(l.x, l.z, w.CeilingOf(rm) - .36f); var L = Gfx.Lamp(go, LightType.Point, new Color(1, .68f, .38f), 0, 9.5f, true, .05f);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bulb.GetComponent<Collider>()); bulb.transform.SetParent(go.transform, false); bulb.transform.localPosition = new Vector3(0, .1f, 0); bulb.transform.localScale = Vector3.one * .1f; var br = bulb.GetComponent<Renderer>(); br.sharedMaterial = Art.Mat("bulb"); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var sw = GameObject.CreatePrimitive(PrimitiveType.Cube); sw.name = "switch"; sw.layer = UsableLayer; sw.transform.SetParent(root, false); sw.transform.position = w.OnFloor(l.sx, l.sz, 1.2f); sw.transform.rotation = Quaternion.Euler(0, l.sr, 0); sw.transform.localScale = new Vector3(.075f, .12f, .03f); sw.GetComponent<Renderer>().sharedMaterial = Art.Mat("wax"); sw.GetComponent<BoxCollider>().size = new Vector3(2.2f, 1.8f, 3); var u = sw.AddComponent<Usable>(); u.Kind = Use.Light; u.Index = i;
                w.Lights.Add(new LightView { Def = l, Lamp = L, Switch = sw.transform, Bulb = br, Room = rm, Full = rm.below ? LampPower * .55f : LampPower }); w.Lights[i].Reach = new Vector2(rm.x1 - rm.x0, rm.z1 - rm.z0).magnitude / 2 + .9f; w.Toggle(w.Lights[i], root, rm); w.Lights[i].Mirror = w.Lights.Take(i).FirstOrDefault(o => o.Room == rm)?.Mirror ?? w.MirrorRoom(rm);      // one to a room, however many lamps it has
            }
            var fb = new GameObject("fuse"); fb.layer = UsableLayer; fb.transform.SetParent(root, false); fb.transform.position = new Vector3(h.fuseX, 1.5f, h.fuseZ); fb.AddComponent<BoxCollider>().size = new Vector3(.3f, .7f, .5f); fb.AddComponent<Usable>().Kind = Use.Fuse;
            w.Van = Art.Make("van", root, new Vector3(h.truckX, -.4f, h.truckZ), 160).transform; w.Van.gameObject.layer = SolidLayer; w.Truck(); w.VanSpot = w.Van.TransformPoint(new Vector3(0, 0, -3.1f));
            var lv = new GameObject("leave"); lv.layer = UsableLayer; lv.transform.SetParent(w.Van, false); lv.transform.localPosition = new Vector3(1.15f, 1.7f, -1.9f); lv.AddComponent<BoxCollider>().size = new Vector3(.2f, .45f, .5f); lv.AddComponent<Usable>().Kind = Use.Leave;
            var vl = new GameObject("van light"); vl.transform.SetParent(w.Van, false); vl.transform.localPosition = new Vector3(0, 2.5f, -3.2f); Gfx.Lamp(vl, LightType.Point, new Color(.78f, .88f, 1), 1.8f, 8, true, .1f);
            var moon = new GameObject("moon"); moon.transform.SetParent(root, false); moon.transform.rotation = Quaternion.Euler(38, 28, 0); RenderSettings.sun = Gfx.Moon(moon);
            Homestead.Create(w); if (h.Farm) { Scarecrow.Create(root); w.BuildCellar(); } else if (h.creep != null && h.creep.Length > 1) Creeper.Create(w);
            // The barn and the back of the van mirror themselves too, so their metal and glass don't show open sky.
            if (h.Farm) Gfx.Mirror(root, new Vector3(-15.5f, 1.9f, 3.5f), new Vector3(9, 3.9f, 13)); Gfx.Mirror(root, w.Van.TransformPoint(new Vector3(0, 1.7f, -.1f)), new Vector3(2.6f, 2.4f, 4.6f));
            w.Wind = Art.Loop(w.gameObject, "wind", .3f, true); w.Crickets = Art.Loop(w.gameObject, "crickets", .2f, true); w.Room = Art.Loop(w.gameObject, "house", 0, true); w.Wind.Play(); w.Crickets.Play(); w.Room.Play(); var ck = h.furniture.FirstOrDefault(f => f.kind == "clock"); if (ck != null) { var ct = new GameObject("clock tick").AddComponent<Ticker>(); ct.transform.SetParent(root, false); ct.transform.position = new Vector3(ck.x, 1.6f, ck.z); } FakeLight.Create(w); return w;
        }
        /// <summary>Four scraps of the family's story, left where they would have been left.</summary>
        public void Notes(CaseFile c)
        {
            var spots = House.notes != null && House.notes.Length >= 4 ? House.notes.Select(n => (new Vector3(n.x, n.y, n.z), n.rot)).ToArray() : new[] { (new Vector3(4.05f, .752f, 8.0f), 24f), (new Vector3(9.75f, .945f, .42f), -12f), (new Vector3(3.2f, .441f, 2.22f), 70f), (new Vector3(12.0f, .014f, 9.35f), 145f) };
            for (int i = 0; i < 4; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "note"; Destroy(g.GetComponent<Collider>()); g.layer = UsableLayer; g.transform.SetParent(transform, false); g.transform.position = spots[i].Item1; g.transform.rotation = Quaternion.Euler(90, spots[i].Item2, 0); g.transform.localScale = new Vector3(.17f, .23f, 1); g.GetComponent<Renderer>().sharedMaterial = Art.Mat("dc_paper"); var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(1.2f, 1.2f, .12f); var u = g.AddComponent<Usable>(); u.Kind = Use.Note; u.Index = i; }
        }
        void AddHide(Furniture f, GameObject g)
        {
            float hw = f.kind == "wardrobe" ? .69f : f.kind == "pantry" ? .54f : f.kind == "locker" ? .48f : .64f, d = f.kind == "wardrobe" ? .325f : .3f; var t = g.transform; var v = new HideView { F = f, Yaw = f.rot };
            for (int s = 1; s >= -1; s -= 2) { var q = Art.Make(f.kind + "_door", t, new Vector3(-s * hw, .09f, d)); q.transform.localScale = new Vector3(s, 1, 1); q.layer = UsableLayer; var b = q.AddComponent<BoxCollider>(); b.center = new Vector3(hw / 2, 1, 0); b.size = new Vector3(hw, 2, .06f); var u = q.AddComponent<Usable>(); u.Kind = Use.Hide; u.Index = Hides.Count; if (s > 0) v.L = q.transform; else v.R = q.transform; }
            var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1.05f, -d + .03f); c.size = new Vector3(hw * 2, 2.1f, .06f); v.Inside = t.TransformPoint(new Vector3(0, 0, -.02f)); v.Out = t.TransformPoint(new Vector3(0, 0, d + .55f)); Hides.Add(v);
        }
        public void PoseDoor(DoorView v) { float a = v.Shown * 98; v.Pivot.rotation = Quaternion.Euler(0, (v.Def.axis == "x" ? 0 : -90) - a, 0); }
        /// <summary>Doors ease away and settle, bang when thrown, and jump when something hits them.</summary>
        void SwingDoor(DoorView d, float dt)
        {
            if (d.Shown != d.Move.At) d.Move.Snap(d.Shown);                 // somebody has put it there outright (a cutscene): carry on from there
            // A creep or a blow from outside is already a movement: follow it exactly.
            if (!d.Slam && d.Move.Speed == 0 && Mathf.Abs(d.Open - d.Move.At) < .05f) d.Move.Snap(d.Open);
            else d.Move.Step(d.Open, dt, d.Slam);
            if (d.Move.Resting(d.Open)) d.Slam = false;
            d.Shown = d.Move.At; PoseDoor(d);
        }
        /// <summary>The toggle on a light switch, so you can see which way it is thrown.</summary>
        void Toggle(LightView l, Transform root, Room room)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "lever"; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(root, false); g.transform.position = l.Switch.position; g.transform.localScale = new Vector3(.018f, .032f, .056f); g.GetComponent<Renderer>().sharedMaterial = Art.Mat("enamel");
            l.Lever = g.transform; l.Face = House.RoomAt(l.Def.sx, l.Def.sz) != room || Vector3.Dot(l.Switch.forward, new Vector3(room.CX, l.Switch.position.y, room.CZ) - l.Switch.position) >= 0 ? 1 : -1; /* a switch outside the room it works faces whoever stands at it */ l.Tip = 24 * l.Face; g.transform.localRotation = Quaternion.Euler(l.Tip, l.Def.sr, 0);
        }
        public bool Lit(Room r) { if (!Power || r == null) return false; foreach (var l in Lights) if (l.On && l.Room == r) return true; return false; }
        public bool DoorClosed(DoorDef d) { foreach (var v in Doors) if (v.Def == d) return v.Closed; return false; }
        /// <summary>Lights stutter near an angry ghost.</summary>
        public void Flicker(Vector3 at, float range, float time) { foreach (var l in Lights) if (Vector3.Distance(l.Lamp.transform.position, at) < range) l.Flicker = Mathf.Max(l.Flicker, time); }
        readonly LightView[] near = new LightView[3]; readonly float[] nearAt = new float[3];
        /// <summary>The three lamps with light in them that are closest to the eye. Ties go to the earlier lamp.</summary>
        void NearestLit(Vector3 eye)
        {
            near[0] = near[1] = near[2] = null; nearAt[0] = nearAt[1] = nearAt[2] = float.MaxValue;
            foreach (var l in Lights)
            {
                if (!(l.Level > .01f)) continue; float d = (l.Lamp.transform.position - eye).sqrMagnitude;
                for (int i = 0; i < 3; i++) if (d < nearAt[i]) { for (int j = 2; j > i; j--) { near[j] = near[j - 1]; nearAt[j] = nearAt[j - 1]; } near[i] = l; nearAt[i] = d; break; }
            }
        }
        void Update()
        {
            float dt = Time.deltaTime; var cam = Camera.main ? Camera.main.transform.position : Vector3.zero;
            foreach (var d in Doors) if (d.Pivot != null && !(d.Move.Resting(d.Open) && d.Shown == d.Open)) SwingDoor(d, dt);
            foreach (var h in Hides) { h.Move.Step(h.Open, dt * 2.2f, false); h.L.localRotation = Quaternion.Euler(0, -h.Move.At * 95, 0); h.R.localRotation = Quaternion.Euler(0, h.Move.At * 95, 0); h.Open = Mathf.MoveTowards(h.Open, 0, dt * 1.4f); }
            foreach (var l in Lights) { float tip = (l.On ? -24 : 24) * l.Face; if (l.Tip == tip) continue; l.Tip = Mathf.MoveTowards(l.Tip, tip, dt * 700); l.Lever.localRotation = Quaternion.Euler(l.Tip, l.Def.sr, 0); }
            // Only the nearest lamps that are on can afford shadows. The rest keep to their own room, so they don't shine through walls.
            NearestLit(cam);
            foreach (var l in Lights) { l.Flicker -= dt; bool on = l.On && Power; if (l.Flicker > 0) on = on && Mathf.PerlinNoise(Time.time * 17, l.Def.x) > .48f; if ((l.Blink -= dt) > 0) on = false; l.Level = Mathf.MoveTowards(l.Level, on ? l.Full : 0, dt * 60); bool shade = l == near[0] || l == near[1] || l == near[2]; l.Lamp.range = shade ? 9.5f : l.Reach; Gfx.Power(l.Lamp, l.Level); l.Lamp.enabled = l.Level > .01f && !(l.Room.below && Here(cam) == null); if (l.Shade != shade) { l.Shade = shade; Gfx.Shadowed(l.Lamp, shade); } l.Bulb.enabled = on; bool steady = l.On && Power; if (steady != l.Was) { l.Was = steady; l.Dirty = .35f; } if (l.Dirty > 0 && (l.Dirty -= dt) <= 0) l.Mirror.RequestRenderNextUpdate(); }
            var here = Here(cam); bool inside = here != null, under = inside && here.below; Hush = Mathf.MoveTowards(Hush, 1, dt * .06f); Wind.volume = Mathf.Lerp(Wind.volume, (under ? .03f : inside ? .10f : .34f) * (1 + Gale * 1.6f) * Hush * Mix.Gain(Cue.Ambience), dt * 6); Crickets.volume = Mathf.Lerp(Crickets.volume, (under ? 0 : inside ? .03f : .22f) * Chirp * Soundscape.NightBed * Hush * Mix.Gain(Cue.Ambience), dt * 6); Room.volume = Mathf.Lerp(Room.volume, (under ? .22f : inside ? .42f : 0) * Hush * Mix.Gain(Cue.Ambience), dt * 6);
        }
    }
    /// <summary>The scarecrow in the corn. It only moves while you aren't looking. Only you see where yours is.</summary>
    public class Scarecrow : MonoBehaviour
    {
        static readonly Vector3[] Spots = { new Vector3(2.2f, -.42f, -15.6f), new Vector3(1.2f, -.42f, -12.4f), new Vector3(-1.6f, -.42f, -6.2f), new Vector3(2.9f, -.42f, -2.9f) }; int at; float unseen, wait = 40; Renderer r;
        public static void Create(Transform root) { var g = Art.Make("scarecrow", root, Spots[0]); g.AddComponent<Scarecrow>().r = g.GetComponent<Renderer>(); }
        void Update()
        {
            var m = Match.I; var p = Player.I; if (m == null || !m.Running || m.Over || p == null || p.Dead || m.Me == null) return; float dt = Time.deltaTime; wait -= dt; var head = transform.position + Vector3.up * 2; var d = head - p.Head;
            bool seen = Vector3.Angle(p.Cam.transform.forward, d) < 58 && !Physics.Linecast(p.Head, head, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore); unseen = seen ? 0 : unseen + dt; if (unseen < 2.5f || m.Hunted) return;
            transform.rotation = Quaternion.Euler(0, Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg, 0);                         // it was facing the other way a second ago
            if (wait > 0 || at >= Spots.Length - 1 || m.Me.Sanity > 88 - at * 17) return; var next = Spots[at + 1]; if (Vector3.Distance(next, p.transform.position) < 5 || Vector3.Angle(p.Cam.transform.forward, next + Vector3.up * 2 - p.Head) < 62) return; at++; transform.position = next; wait = Random.Range(45, 90); if (m.Me.Inside) return; Art.Play("creak", next + Vector3.up, .35f, 9, .6f);
        }
    }
    public class Ticker : MonoBehaviour { float t; void Update() { t += Time.deltaTime; if (t < 1) return; t = 0; if (World.I.Hush > .5f) Art.Play("tick", transform.position, .35f, 6); } }
}
