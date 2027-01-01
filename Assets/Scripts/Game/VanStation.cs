using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>Something in the world with its own prompt and its own answer to the A button.</summary>
    public class Gadget : Usable { public System.Func<string> Label; public System.Action Press; }

    /// <summary>
    /// Inside the truck: the gear wall, the camera screen, the site map, the status board and the photos pinned up.
    /// It also owns the two extra cameras that take the pictures and feed the monitor.
    /// </summary>
    public partial class VanStation : MonoBehaviour
    {
        const int MainHides = ~(1 << 10 | 1 << 11), FeedSees = ~(1 << 11), PhotoSees = ~(1 << 10);
        // The same numbers as farm.van() and gear.vanrig(), in the truck's own space.
        const float ShelfX = -1.08f, FirstSlot = .60f, SlotStep = .30f; static readonly float[] Shelves = { 1.45f, 1.9f, 1.0f };
        static readonly Vector3 Glass = new Vector3(0, 1.98f, 2.17f);
        static VanStation current;
        /// <summary>This player is at the monitor, looking at a camera.</summary>
        public static bool Watching => current && (current.watching || current.open);

        Match m; Transform van; 
        Camera photoCam, feedCam; Light flash, illuminator, lit; float flashT, feedT; bool watching;
        RenderTexture feedTex; Renderer screen; Material feedMat; TextMesh screenText, boardText; readonly Transform[] bars = new Transform[ActivityMeter.Samples];
        readonly ActivityMeter meter = new ActivityMeter(); float boardT; string lastEvent = ""; float lastEventAt;
        readonly Dictionary<int, float> heard = new Dictionary<int, float>(); int feed;
        class Picture { public RenderTexture Tex; public Material Mat; public Vector3 Pos; public Quaternion Rot; public bool Caught; public PhotoBook.Shot Shot; }
        readonly Queue<Picture> develop = new Queue<Picture>(); readonly List<Picture> pictures = new List<Picture>(); Picture print; float printT;
        readonly List<Object> owned = new List<Object>(); Texture2D white; GUIStyle style;

        public static VanStation Create(Match match)
        {
            var g = new GameObject("van station"); g.transform.SetParent(World.I.transform, false); var s = current = g.AddComponent<VanStation>(); s.useGUILayout = false; s.m = match; s.van = World.I.Van;
            s.Cameras(); s.Panels(); s.SiteMap(); match.OnGhost += s.Heard; return s;
        }
        void OnDestroy()
        {
            if (open || closing) { if (Player.I) Player.I.Locked = false; } if (bigTex) { bigTex.Release(); Destroy(bigTex); }
            if (current == this) current = null; if (m) m.OnGhost -= Heard;
            if (feedTex) feedTex.Release(); foreach (var p in pictures) if (p.Tex) p.Tex.Release();
            foreach (var o in owned) { if (o is VolumeProfile grade) foreach (var part in grade.components) Destroy(part); if (o) Destroy(o); } if (feedTex) Destroy(feedTex);
        }

        // ---------- gear wall ----------
        /// <summary>Where the i-th piece of gear waits on the shelves, and which way it faces. Ten to a shelf.</summary>
        public Vector3 Stock(int i, out float yaw)
        {
            yaw = van.eulerAngles.y - 90 + ((i * 37) % 17 - 8); return van.TransformPoint(new Vector3(ShelfX, Shelves[i / 10 % 3], FirstSlot - i % 10 * SlotStep));
        }

        // ---------- site map ----------
        readonly List<Transform> dots = new List<Transform>(); float mapScale, mapX, mapZ; Vector2 lower;
        // Anything below ground lies north of the house, so the map draws it as a second plan alongside.
        Vector2 Plan(Room r, float x, float z) => r != null && r.below ? new Vector2(x + lower.x, z + lower.y) : new Vector2(x, z);
        static readonly Vector3 MapAt = new Vector3(-.86f, 1.98f, 2.168f);
        Vector3 OnMap(float x, float z, float lift) => new Vector3(MapAt.x + (x - mapX) * mapScale, MapAt.y + (z - mapZ) * mapScale, MapAt.z - lift);
        GameObject Bar(string mat, Vector3 at, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(b.GetComponent<Collider>()); b.transform.SetParent(van, false); b.transform.localPosition = at; b.transform.localScale = size;
            var r = b.GetComponent<Renderer>(); r.sharedMaterial = Art.Mat(mat); r.shadowCastingMode = ShadowCastingMode.Off; owned.Add(b); return b;
        }
        void SiteMap()
        {
            var rooms = World.I.House.rooms; var above = rooms.Where(r => !r.below).ToArray(); var below = rooms.Where(r => r.below).ToArray(); lower = below.Length > 0 ? new Vector2(above.Max(r => r.x1) + 1 - below.Min(r => r.x0), above.Min(r => r.z0) - below.Min(r => r.z0)) : Vector2.zero;
            float x0 = rooms.Min(r => Plan(r, r.x0, r.z0).x), x1 = rooms.Max(r => Plan(r, r.x1, r.z1).x), z0 = rooms.Min(r => Plan(r, r.x0, r.z0).y), z1 = rooms.Max(r => Plan(r, r.x1, r.z1).y);
            mapScale = Mathf.Min(.54f / (x1 - x0), .42f / (z1 - z0)); mapX = (x0 + x1) / 2; mapZ = (z0 + z1) / 2;
            Screen(MapAt + new Vector3(0, 0, .002f), .6f, .5f, Art.Mat("screen"));
            foreach (var r in rooms)
            {
                float w = (r.x1 - r.x0) * mapScale, h = (r.z1 - r.z0) * mapScale;
                var a = Plan(r, r.x0, r.z0); var b = Plan(r, r.x1, r.z1); var c = (a + b) * .5f;
                Bar("led_green", OnMap(c.x, a.y, 0), new Vector3(w, .0025f, .001f)); Bar("led_green", OnMap(c.x, b.y, 0), new Vector3(w, .0025f, .001f));
                Bar("led_green", OnMap(a.x, c.y, 0), new Vector3(.0025f, h, .001f)); Bar("led_green", OnMap(b.x, c.y, 0), new Vector3(.0025f, h, .001f));
                var text = r.passage && r.below ? "Stairs" : r.name; float longest = text.Split(' ').Max(q => q.Length);          // small rooms on a big map get small lettering
                var name = Words(OnMap(c.x, c.y, .002f), Mathf.Min(below.Length > 0 ? .0012f : .0014f, w / Mathf.Max(1, longest) * .14f), new Color(.55f, 1, .62f), TextAnchor.MiddleCenter); name.text = text.Replace(" ", "\n");
            }
            Words(MapAt + new Vector3(-.28f, .235f, -.002f), .0022f, new Color(.55f, 1, .62f), TextAnchor.UpperLeft).text = "SITE  red: cameras  yellow: sensors";
        }
        void Dot(ref int n, string mat, Vector3 world, float size)
        {
            var room = World.I.Here(world); if (room == null) return; var at = Plan(room, world.x, world.z);
            if (n == dots.Count) dots.Add(Bar(mat, Vector3.zero, Vector3.one).transform);
            var d = dots[n++]; d.gameObject.SetActive(true); d.GetComponent<Renderer>().sharedMaterial = Art.Mat(mat);
            d.localPosition = OnMap(at.x, at.y, .006f); d.localScale = new Vector3(size, size, .002f);
        }
        // Who is in which room, and where the cameras and sensors were left.
        void Plot()
        {
            int n = 0;
            foreach (var i in m.Items)
            {
                if (!i.On || i.Holder >= 0) continue;
                if (i.Kind == Gear.Tripod) Dot(ref n, "led_red", i.Pos, .011f);
                else if (i.Kind == Gear.Motion || i.Kind == Gear.Listener) Dot(ref n, "yellow_plastic", i.Pos, .009f);
            }
            foreach (var q in m.Mates.Values) if (q.Alive) Dot(ref n, "paper", q.Pos, .013f);
            for (int i = n; i < dots.Count; i++) dots[i].gameObject.SetActive(false);
        }

        // ---------- cameras ----------
        Camera Aux(string name, int volumes, float fov)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var c = g.AddComponent<Camera>(); c.enabled = false; c.fieldOfView = fov; c.nearClipPlane = .12f; c.farClipPlane = 120;
            var d = g.AddComponent<HDAdditionalCameraData>(); d.volumeLayerMask = volumes; d.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky; d.antialiasing = HDAdditionalCameraData.AntialiasingMode.None; d.customRenderingSettings = true;
            foreach (var f in new[] { FrameSettingsField.SSGI, FrameSettingsField.SSR, FrameSettingsField.SSAO, FrameSettingsField.Volumetrics, FrameSettingsField.ReprojectionForVolumetrics, FrameSettingsField.ContactShadows, FrameSettingsField.MotionBlur, FrameSettingsField.MotionVectors }) { d.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; d.renderingPathCustomFrameSettings.SetEnabled(f, false); }
            return c;
        }
        VolumeProfile Grade(int layer, float exposure, float post, float saturation, Color filter, float grainAmount, float vignetteAmount)
        {
            var g = new GameObject("camera grade"); g.layer = layer; g.transform.SetParent(transform, false); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 20; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p; owned.Add(p);
            var ex = p.Add<Exposure>(); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(exposure);
            var c = p.Add<ColorAdjustments>(); c.postExposure.Override(post); c.saturation.Override(saturation); c.colorFilter.Override(filter); c.contrast.Override(10);
            p.Add<FilmGrain>().intensity.Override(grainAmount); p.Add<Vignette>().intensity.Override(vignetteAmount); p.Add<LensDistortion>().intensity.Override(0); p.Add<ChromaticAberration>().intensity.Override(0);
            return p;
        }
        void Cameras()
        {
            var main = App.I.Cam.GetComponent<HDAdditionalCameraData>(); if (main) main.volumeLayerMask = MainHides;
            Grade(10, -2.5f, 1.4f, -100, new Color(.45f, 1, .52f), 1, .45f);    // monitor: night vision
            Grade(11, 0, .3f, -10, Color.white, .35f, .34f);                    // photographs: whatever the flash shows
            photoCam = Aux("instant camera", PhotoSees, 58); photoCam.nearClipPlane = .55f;   /* past whatever is in your hands */ feedCam = Aux("watch camera", FeedSees, 74);
            var f = new GameObject("flash"); f.transform.SetParent(transform, false); flash = Gfx.Lamp(f, LightType.Point, new Color(.93f, .96f, 1), 26, 13, true, .03f, 0); flash.enabled = false;
            var ir = new GameObject("infrared"); ir.transform.SetParent(feedCam.transform, false); illuminator = Gfx.Lamp(ir, LightType.Spot, new Color(.8f, .9f, 1), 4, 10, false, .05f, 0); illuminator.spotAngle = 105; illuminator.enabled = false;
            feedTex = new RenderTexture(480, 270, 24); feedCam.targetTexture = feedTex;
        }

        // ---------- panels ----------
        TextMesh Words(Vector3 at, float size, Color c, TextAnchor anchor)
        {
            var g = new GameObject("text"); g.transform.SetParent(van, false); g.transform.localPosition = at; var t = g.AddComponent<TextMesh>(); t.characterSize = size; t.fontSize = 48; t.anchor = anchor; t.alignment = TextAlignment.Left; t.color = c; t.font = App.I.Type; g.GetComponent<MeshRenderer>().sharedMaterial = t.font.material; owned.Add(g); return t;
        }
        GameObject Fit(GameObject g) { owned.Add(g); return g; }
        Renderer Screen(Vector3 at, float w, float h, Material mat) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(van, false); q.transform.localPosition = at; q.transform.localScale = new Vector3(w, h, 1); var r = q.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; owned.Add(q); return r; }
        void Panels()
        {
            // Desk, gear wall and screen frames are one model; the glass, writing and aiming boxes go on here.
            Fit(Art.Make("vanrig", van));
            feedMat = new Material(Art.Mat("fx_screen")); feedMat.SetTexture("_UnlitColorMap", feedTex); owned.Add(feedMat);
            screen = Screen(Glass, .9f, .506f, Art.Mat("screen")); screenText = Words(Glass + new Vector3(-.41f, .23f, -.003f), .0065f, new Color(.55f, 1, .62f), TextAnchor.UpperLeft);
            var u = Aim("monitor", Glass, new Vector3(.96f, .57f, .09f)); u.Label = () => "Look at the screens"; u.Press = Sit;
            var at = new Vector3(.86f, 1.98f, 2.17f); Screen(at, .52f, .58f, Art.Mat("screen"));
            var w = Aim("status board", at, new Vector3(.56f, .62f, .09f)); w.Label = u.Label; w.Press = Sit;
            var map = Aim("site map", new Vector3(-.86f, 1.98f, 2.17f), new Vector3(.64f, .54f, .09f)); map.Label = u.Label; map.Press = Sit;
            boardText = Words(at + new Vector3(-.23f, .27f, -.003f), .0038f, new Color(.62f, 1, .68f), TextAnchor.UpperLeft);
            for (int i = 0; i < bars.Length; i++) bars[i] = Bar("led_green", at, Vector3.zero).transform;
        }
        Gadget Aim(string name, Vector3 at, Vector3 size)
        {
            var hit = new GameObject(name); hit.layer = World.UsableLayer; hit.transform.SetParent(van, false); hit.transform.localPosition = at + new Vector3(0, 0, -.02f);
            var box = hit.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = size; var u = hit.AddComponent<Gadget>(); u.Kind = Use.Gadget; owned.Add(hit); return u;
        }

        readonly List<Item> cameras = new List<Item>(); int captioned = -99;
        List<Item> Cams() { cameras.Clear(); foreach (var i in m.Items) if (i.Kind == Gear.Tripod && i.On && i.Holder < 0) cameras.Add(i); return cameras; }

        // ---------- what reaches the van ----------
        static string RoomName(Vector3 at) => World.I.Here(at)?.name ?? "Outside";
        public void Motion(Vector3 at) { lastEvent = "Motion: " + RoomName(at); Log(lastEvent); lastEventAt = m.Clock; boardT = 0; }
        void Heard(Happening e)
        {
            meter.Add(e.Act); var house = World.I.House;
            foreach (var i in m.Items)
            {
                if (i.Kind != Gear.Listener || !i.On || i.Holder >= 0) continue; var a = World.I.Here(i.Pos); float loud = Sensors.Loudness(e.Act, P.Dist(e.At, new P(i.Pos.x, i.Pos.z)), a != null && a == house.RoomAt(e.At.x, e.At.z));
                if (loud < .06f) continue; heard[i.Id] = Mathf.Max(loud, heard.TryGetValue(i.Id, out var v) ? v : 0); i.View.Blip(loud); lastEvent = "Noise: " + RoomName(i.Pos); Log(lastEvent); lastEventAt = m.Clock;
            }
        }

        // ---------- photographs ----------
        public void Develop(PhotoBook.Shot shot, Vector3 pos, Quaternion rot, bool caught, bool mine, bool quiet = false)
        {
            var p = new Picture { Tex = new RenderTexture(360, 240, 24), Pos = pos, Rot = rot, Caught = caught, Shot = shot };
            p.Mat = new Material(Art.Mat("fx_screen")); p.Mat.SetTexture("_UnlitColorMap", p.Tex); owned.Add(p.Mat); owned.Add(p.Tex);
            int n = pictures.Count; pictures.Add(p); develop.Enqueue(p); if (mine) { print = p; printT = 4.5f; }
            var at = new Vector3(1.215f, 2.19f - .21f * (n / 5 % 3), .65f - .25f * (n % 5));
            Fit(Props.Box(van, "paper", .004f, .162f, .222f, .001f, at + new Vector3(.006f, -.006f, 0))); Screen(at, .21f, .14f, p.Mat).transform.localRotation = Quaternion.Euler(0, 90, 0);
            if (!quiet) { Art.Play("latch", pos, .7f, 9, 1.7f); Art.Play("page", van.TransformPoint(at), .4f, 6, 1.4f); }
        }

        void Update()
        {
            if (m == null || !m.Running) return; float dt = Time.deltaTime; meter.Tick(dt); printT -= dt;
            if (flashT > 0 && (flashT -= dt) <= 0) flash.enabled = false;
            ViewInput(); var me = m.Me; var head = Player.I.Head; var monitor = van.TransformPoint(Glass);
            watching = me != null && me.Alive && Vector3.Distance(head, monitor) < 3.6f && Vector3.Angle(Player.I.Cam.transform.forward, monitor - head) < 48;
            if ((boardT -= dt) <= 0) { boardT = .5f; Board(); Plot(); }
        }

        void Board()
        {
            var s = "CREW           NERVES\n"; foreach (var q in m.Mates.Values.OrderBy(q => q.Id)) s += (q.Name.Length > 12 ? q.Name.Substring(0, 12) : q.Name).PadRight(15) + (q.Alive ? (Mathf.RoundToInt(q.Sanity / 5) * 5) + "%" : "----") + "\n";
            s += "\nPHOTOS " + m.Album.Shots.Count + "/" + PhotoBook.Film + "   $" + m.Album.Total + "\n";
            int posts = 0; foreach (var i in m.Items) if (i.Kind == Gear.Listener && i.On && i.Holder < 0) { heard.TryGetValue(i.Id, out var v); heard[i.Id] = v * .8f; var room = RoomName(i.Pos); s += (room.Length > 12 ? room.Substring(0, 12) : room).PadRight(14) + new string('|', Mathf.Clamp(Mathf.RoundToInt(v * 8), 0, 8)) + "\n"; if (++posts == 2) break; }
            if (lastEvent.Length > 0 && m.Clock - lastEventAt < 90) s += lastEvent + "  " + Mathf.RoundToInt(m.Clock - lastEventAt) + "s\n";
            boardText.text = s + "\nACTIVITY " + meter.Level;
            for (int i = 0; i < bars.Length; i++) { float h = .005f + meter.History[i] * .011f; if (i == bars.Length - 1) h = Mathf.Max(h, .005f + meter.Level * .011f); bars[i].localScale = new Vector3(.014f, h, .002f); bars[i].localPosition = new Vector3(.645f + i * .0196f, 1.73f + h / 2, 2.163f); }
        }

        // One extra camera at most renders in a frame. It is switched on here, after everything has moved.
        void LateUpdate()
        {
            photoCam.enabled = feedCam.enabled = false; illuminator.enabled = false; if (m == null || !m.Running) return;
            var cams = Cams(); bool jammed = m.Hunting; Item cam = cams.Count > 0 ? cams[feed % cams.Count] : null;
            int caption = cam == null ? -1 : jammed ? -2 : cam.Id * 64 + feed % cams.Count;
            if (caption != captioned) { captioned = caption; screenText.text = cam == null ? "\n\n   NO CAMERAS OUT" : jammed ? "\n\n     NO SIGNAL" : "CAM " + (feed % cams.Count + 1) + "  " + RoomName(cam.Pos); }
            var want = cam != null && !jammed ? feedMat : Art.Mat("screen"); if (screen.sharedMaterial != want) screen.sharedMaterial = want;

            if (develop.Count > 0)
            {
                var p = develop.Dequeue(); photoCam.transform.SetPositionAndRotation(p.Pos, p.Rot); photoCam.targetTexture = p.Tex; photoCam.enabled = true;
                flash.transform.position = p.Pos + p.Rot * new Vector3(.03f, .06f, .05f); flash.enabled = true; flashT = .09f;
                if (p.Caught && m.Ghost) m.Ghost.Reveal(); return;
            }
            if (cam == null || jammed) return;
            // Only drawn for someone close enough and facing it: a second view of the house is not free.
            var to = screen.transform.position - Player.I.Head; if (!open && (to.magnitude > 9 || Vector3.Dot(Player.I.Cam.transform.forward, to.normalized) < .35f) || (feedT -= Time.deltaTime) > 0) return; feedT = open ? .066f : watching ? .09f : .5f;
            feedCam.targetTexture = open ? bigTex : feedTex;
            var rot = Quaternion.Euler(9, cam.Yaw, 0); feedCam.transform.SetPositionAndRotation(cam.Pos + Vector3.up * 1.1f, rot); feedCam.enabled = true;
            illuminator.enabled = Vector3.Distance(Player.I.Head, cam.Pos) > 8;
            if ((watching || open) && m.Ghost)
            {
                var from = feedCam.transform.position; var ahead = rot * Vector3.forward;
                if (m.Ghost.OrbSeen(from, ahead)) m.Did("lights"); var g = m.Ghost.transform.position + Vector3.up * 1.3f;
                if (m.Ghost.Seen && Vector3.Angle(ahead, g - from) < 34 && !Physics.Linecast(from, g, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) m.Did("film");
            }
        }

        static void Page() { float k = Mathf.Min(UnityEngine.Screen.width / 1920f, UnityEngine.Screen.height / 1080f); GUI.matrix = Matrix4x4.TRS(new Vector3((UnityEngine.Screen.width - 1920 * k) / 2, (UnityEngine.Screen.height - 1080 * k) / 2, 0), Quaternion.identity, new Vector3(k, k, 1)); }
        public int Pictures => pictures.Count;
        /// <summary>The four best photographs of the job, two by two, on the results screen.</summary>
        public void Prints(float x, float y)
        {
            int i = 0;
            foreach (var p in pictures.OrderByDescending(p => p.Shot.Pay).Take(4))
            {
                float px = x + i % 2 * 196, py = y + i / 2 * 160; i++;
                Ui.Box(px, py, 184, 150, new Color(.88f, .85f, .76f)); GUI.DrawTexture(new Rect(px + 8, py + 8, 168, 112), p.Tex, ScaleMode.StretchToFill, false);
                Ui.Text("$" + p.Shot.Pay + "  " + PhotoBook.Title(p.Shot.What), px + 8, py + 123, 172, 17, Ui.Ink, null, TextAnchor.UpperLeft, false);
            }
        }
        // The print you just took, developing in the corner of your eye.
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || m == null) return;
            if (!white) white = Texture2D.whiteTexture; if (style == null) style = new GUIStyle { font = App.I.Type };
            if (m.Over) return;   // the results screen draws the prints itself
            if (open) { GUI.depth = 1; Page(); DrawView(); GUI.matrix = Matrix4x4.identity; return; }   // behind the HUD, so captions still show
            if (print == null || printT <= 0 || App.I.Busy) return; Page();
            float a = Mathf.Clamp01(printT * 1.5f), slide = Mathf.Clamp01((4.5f - printT) * 4), x = 90, y = 1080 - 390 * slide;
            GUI.color = new Color(.88f, .85f, .76f, a); GUI.DrawTexture(new Rect(x, y, 380, 320), white);
            GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(x + 16, y + 16, 348, 232), print.Tex, ScaleMode.StretchToFill, false);
            style.fontSize = 26; style.normal.textColor = new Color(.13f, .10f, .08f, a); GUI.Label(new Rect(x + 18, y + 256, 350, 40), PhotoBook.Title(print.Shot.What) + (print.Shot.Pay > 0 ? "   +$" + print.Shot.Pay : ""), style);
            for (int i = 0; i < 3; i++) { GUI.color = i < print.Shot.Stars ? new Color(.72f, .09f, .06f, a) : new Color(.13f, .10f, .08f, a * .22f); GUI.DrawTexture(new Rect(x + 18 + i * 30, y + 292, 20, 14), white); }
            style.fontSize = 20; style.normal.textColor = new Color(.13f, .10f, .08f, a * .6f); GUI.Label(new Rect(x + 200, y + 288, 180, 30), m.Album.Left + " left", style);
            GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
    }
}
