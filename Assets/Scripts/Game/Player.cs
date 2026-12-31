using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>Controller first, keyboard and mouse second.</summary>
    public static class Pad
    {
        static Gamepad G => Gamepad.current; static Keyboard K => Keyboard.current; static Mouse M => Mouse.current;
        static bool B(Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> g, Key k, bool hold = false) { bool r = false; if (G != null) { var b = g(G); r = hold ? b.isPressed : b.wasPressedThisFrame; } if (!r && K != null && k != Key.None) r = hold ? K[k].isPressed : K[k].wasPressedThisFrame; return r; }
        public static Vector2 Move { get { var v = G != null ? G.leftStick.ReadValue() : Vector2.zero; if (K != null) v += new Vector2((K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0), (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0)); return Vector2.ClampMagnitude(v, 1); } }
        public static Vector2 Look(float sens) { var v = Vector2.zero; if (G != null) { var s = G.rightStick.ReadValue(); v += s * s.magnitude * 175 * sens * Time.deltaTime; } if (M != null) v += M.delta.ReadValue() * .07f * sens; return v; }
        public static bool Interact => B(g => g.buttonSouth, Key.E); public static bool Use => B(g => g.rightTrigger, Key.F) || M != null && M.leftButton.wasPressedThisFrame; public static bool Drop => B(g => g.buttonNorth, Key.G); public static bool Next => B(g => g.rightShoulder, Key.Q); public static bool Torch => B(g => g.leftShoulder, Key.T); public static bool Crouch => B(g => g.buttonEast, Key.C); public static bool Run => B(g => g.leftStickButton, Key.LeftShift, true); public static bool Walkie => B(g => g.leftTrigger, Key.V, true); public static bool Journal => B(g => g.selectButton, Key.J); public static bool Ask => B(g => g.buttonWest, Key.R); public static bool Menu => B(g => g.startButton, Key.Escape);
        public static bool Up => B(g => g.dpad.up, Key.UpArrow); public static bool Down => B(g => g.dpad.down, Key.DownArrow); public static bool Left => B(g => g.dpad.left, Key.LeftArrow); public static bool Right => B(g => g.dpad.right, Key.RightArrow); public static bool Ok => B(g => g.buttonSouth, Key.Enter); public static bool Back => B(g => g.buttonEast, Key.Backspace);
        static float rumble; public static void Rumble(float low, float high, float time) { rumble = Mathf.Max(rumble, time); G?.SetMotorSpeeds(low, high); }
        public static void Tick() { if (rumble > 0 && (rumble -= Time.unscaledDeltaTime) <= 0) G?.SetMotorSpeeds(0, 0); }
    }

    public class Player : MonoBehaviour
    {
        public static Player I; public Camera Cam; public Light Torch; public bool TorchOn = true, Locked; public int Hiding = -1; public int Held = -1; public Usable Aim; public Item AimItem; CharacterController body; float pitch, fall, step, height = World.HeadOut, bob, stamina = 5, torchJitter, hideT; bool crouch; Transform hand; Vector3 sway; public float Loud; public bool Dead; public float Shake; int slot; public Vector3 Head => Cam.transform.position; public float Yaw => transform.eulerAngles.y; float seen;
        Match Mt => Match.I;
        public static Player Create()
        {
            var p = I = new GameObject("Player").AddComponent<Player>(); p.body = p.gameObject.AddComponent<CharacterController>(); p.body.height = 1.7f; p.body.radius = .2f; p.body.center = new Vector3(0, .87f, 0); p.body.stepOffset = .32f; p.body.skinWidth = .02f;
            p.Cam = App.I.Cam; p.Cam.transform.SetParent(p.transform, false); p.hand = new GameObject("hand").transform; p.hand.SetParent(p.Cam.transform, false);
            var t = new GameObject("torch"); t.transform.SetParent(p.Cam.transform, false); t.transform.localPosition = new Vector3(.17f, -.15f, .1f); p.Torch = MakeTorch(t); return p;
        }
        public static Light MakeTorch(GameObject g) { var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 56; l.innerSpotAngle = 16; l.range = 17; l.intensity = 34; l.color = new Color(1, .94f, .82f); l.shadows = LightShadows.Soft; l.shadowNearPlane = .15f; l.cookie = null; return l; }
        public void Place(Vector3 at, float yaw) { body.enabled = false; transform.position = at; transform.rotation = Quaternion.Euler(0, yaw, 0); body.enabled = true; pitch = 0; Hiding = -1; Held = -1; Dead = false; crouch = false; TorchOn = true; }

        void Update()
        {
            Pad.Tick(); var m = Mt; if (m == null || !m.Running) return; var me = m.Me; if (me == null) return; float dt = Time.deltaTime; bool free = !Locked && !App.I.Busy;
            if (free) { var l = Pad.Look(App.I.Sens); transform.Rotate(0, l.x, 0); pitch = Mathf.Clamp(pitch - l.y, -82, 82); }
            Walk(dt, free, m, me); if (free) Hands(m, me);
            Shake = Mathf.MoveTowards(Shake, 0, dt * 1.2f); float hw = crouch ? .95f : World.HeadOut; if (Hiding >= 0) hw = 1.5f; height = Mathf.Lerp(height, hw, dt * 9); bob += body.velocity.magnitude * dt; float amp = body.isGrounded ? .018f : 0;
            Cam.transform.localPosition = new Vector3(Mathf.Sin(bob * 2.1f) * amp * .6f, height + Mathf.Abs(Mathf.Sin(bob * 2.1f)) * amp, 0) + Random.insideUnitSphere * Shake * .035f; Cam.transform.localRotation = Quaternion.Euler(pitch + Mathf.PerlinNoise(Time.time * 9, 0) * Shake * 4, Mathf.PerlinNoise(0, Time.time * 9) * Shake * 4, Mathf.Sin(bob * 2.1f) * .25f);
            TorchLight(dt, m, me); HoldItem(dt, m); Loud = Mathf.Max(VoiceChat.I.Level, body.velocity.magnitude > 2.6f ? .3f : 0);
            me.Pos = transform.position; me.Yaw = Yaw; me.Pitch = pitch; me.Noise = Loud; me.Crouch = crouch; me.Run = !crouch && body.velocity.magnitude > 2.6f; me.Torch = TorchOn && !Dead; me.Hidden = Hiding >= 0 || Tucked(m); me.Held = Held;
        }
        /// <summary>Crouched right behind big furniture with your light off also counts as hiding, as long as it can't see you.</summary>
        bool Tucked(Match m) => false;

        void Walk(float dt, bool free, Match m, Mate me)
        {
            if (Hiding >= 0) { var h = World.I.Hides[Hiding]; transform.position = Vector3.Lerp(transform.position, h.Inside, dt * 8); hideT += dt; if (free && hideT > .5f && Pad.Interact) { m.Do(new Fx { K = Msg.Hide, A = Hiding }); Place2(h.Out); Hiding = -1; hideT = 0; } return; }
            hideT += dt; var mv = free ? Pad.Move : Vector2.zero; if (free && Pad.Crouch) crouch = !crouch; bool run = free && Pad.Run && mv.y > .3f && stamina > .1f && !crouch; stamina = Mathf.Clamp(stamina + (run ? -dt : dt * .6f), 0, 5); float sp = Dead ? 3.2f : crouch ? .95f : run ? 3.1f : 1.65f;
            body.height = crouch ? 1.05f : 1.7f; body.center = new Vector3(0, body.height / 2 + .02f, 0); fall = body.isGrounded ? -1 : fall - 12 * dt; body.Move((transform.right * mv.x + transform.forward * mv.y) * sp * dt + Vector3.up * fall * dt); if (transform.position.y < -6) Place2(World.I.VanSpot + Vector3.up);
            step += new Vector2(body.velocity.x, body.velocity.z).magnitude * dt; if (step > (run ? 1.15f : .78f)) { step = 0; if (!Dead) Art.Play("step" + Random.Range(0, 5), transform.position, crouch ? .07f : run ? .5f : .24f, 6, Random.Range(.9f, 1.1f)); }
        }
        void Place2(Vector3 p) { body.enabled = false; transform.position = p; body.enabled = true; }

        void Hands(Match m, Mate me)
        {
            if (Pad.Torch) { TorchOn = !TorchOn; Art.Play("switch", Head, .4f, 4, 1.4f); } Aim = null; AimItem = null; if (Dead || Hiding >= 0) return;
            if (Physics.Raycast(Head, Cam.transform.forward, out var h, 2.1f, 1 << World.UsableLayer | 1 << World.SolidLayer, QueryTriggerInteraction.Collide)) { var u = h.collider.GetComponent<Usable>(); if (u != null) { Aim = u; if (u.Kind == Use.Item) AimItem = m.Items[u.Index]; } }
            if (Aim == null) { float best = .16f; foreach (var i in m.Items) if (i.Holder < 0) { var d = i.View.transform.position - Head; if (d.magnitude > 2.3f) continue; float off = Vector3.Cross(Cam.transform.forward, d).magnitude; if (Vector3.Dot(d, Cam.transform.forward) > 0 && off < best) { best = off; AimItem = i; Aim = i.View.GetComponent<Usable>(); } } }
            var mine = m.Items.Where(i => i.Holder == m.MeId).ToList(); if (Held >= 0 && !mine.Any(i => i.Id == Held)) Held = -1; if (Held < 0 && mine.Count > 0) Held = mine[mine.Count - 1].Id; if (Pad.Next && mine.Count > 1) { Held = mine[(mine.FindIndex(i => i.Id == Held) + 1) % mine.Count].Id; Art.Play("pickup", Head, .25f, 4); }
            if (Pad.Interact && Aim != null) switch (Aim.Kind)
            {
                case Use.Door: m.Do(new Fx { K = Msg.Door, A = Aim.Index }); break; case Use.Light: m.Do(new Fx { K = Msg.Light, A = Aim.Index }); break; case Use.Fuse: m.Do(new Fx { K = Msg.Fuse }); break;
                case Use.Hide: if (hideT < .5f) break; Hiding = Aim.Index; hideT = 0; crouch = false; m.Do(new Fx { K = Msg.Hide, A = Hiding }); transform.rotation = Quaternion.Euler(0, World.I.Hides[Hiding].Yaw, 0); pitch = 0; break;
                case Use.Leave: m.Do(new Fx { K = Msg.Leave }); break;
                case Use.Item: if (mine.Count >= 3) App.I.Toast("Your hands are full. Drop something first."); else { m.Do(new Fx { K = Msg.Take, A = AimItem.Id }); Held = AimItem.Id; } break;
            }
            if (Held < 0) { if (Pad.Use && AimItem != null && AimItem.Kind == Gear.Candle) m.Do(new Fx { K = Msg.Use, A = AimItem.Id }); return; }
            var it = m.Items[Held]; bool use = Pad.Use, drop = Pad.Drop; if (!use && !drop) return; var spot = Floor(out bool ok); bool placed = it.Kind == Gear.Salt || it.Kind == Gear.Book || it.Kind == Gear.Ward;
            if (use) { if (placed && !ok) { App.I.Toast("Aim at the floor to place it."); return; } m.Do(new Fx { K = Msg.Use, A = Held, X = spot.x, Y = spot.y, Z = spot.z, W = Yaw }); } else m.Do(new Fx { K = Msg.Drop, A = Held, X = spot.x, Y = spot.y, Z = spot.z, W = Yaw });
        }
        Vector3 Floor(out bool ok)
        {
            if (Physics.Raycast(Head, Cam.transform.forward, out var h, 3, 1 << World.SolidLayer) && h.normal.y > .7f) { ok = true; return h.point; }
            ok = false; var ahead = transform.position + Vector3.up * .6f + transform.forward * .45f; return Physics.Raycast(ahead, Vector3.down, out h, 4, 1 << World.SolidLayer) ? h.point : transform.position;
        }
        void TorchLight(float dt, Match m, Mate me)
        {
            float g = m.Ghost ? Vector3.Distance(m.Ghost.transform.position, transform.position) : 99; bool bad = m.Hunting && g < 9 || Haunting.I.TorchSick > 0; torchJitter = bad ? (Mathf.PerlinNoise(Time.time * 21, 3) > .5f ? 1 : .06f) : 1; var i = Held >= 0 && Held < m.Items.Count ? m.Items[Held] : null; bool cam = i != null && i.Kind == Gear.Camcorder && i.On, uv = i != null && i.Kind == Gear.Uv && i.On; App.I.NightVision = cam && !Dead;
            Torch.enabled = TorchOn && !Dead && !cam && !uv && Hiding < 0; Torch.intensity = 34 * torchJitter; Torch.transform.localRotation = Quaternion.Slerp(Torch.transform.localRotation, Quaternion.Euler(1 + sway.y * 3, -1.5f + sway.x * 3, 0), dt * 8);
        }
        void HoldItem(float dt, Match m)
        {
            sway = Vector3.Lerp(sway, Vector3.ClampMagnitude(new Vector3(-Pad.Look(1).x, -Pad.Look(1).y) * .1f, 1), dt * 7); foreach (var i in m.Items) { if (i.Holder != m.MeId) continue; bool show = i.Id == Held && !Dead && Hiding < 0; i.View.Show(show); if (!show) { i.View.transform.position = transform.position + Vector3.up; continue; } var t = i.View.transform; i.View.HoldPose(out var p, out var r); t.position = Cam.transform.TransformPoint(p + sway * .02f + new Vector3(Mathf.Sin(bob * 2.1f) * .006f, Mathf.Abs(Mathf.Sin(bob * 2.1f)) * -.006f, 0)); t.rotation = Cam.transform.rotation * r; }
        }
        public void Die() { if (Dead) return; Dead = true; Hiding = -1; Shake = 1; Pad.Rumble(1, 1, 1.2f); Art.Play("kill", Head, 1, 20, 1, true); App.I.Killed(); Held = -1; }
    }

    /// <summary>A piece of ghost-hunting gear, in the world or in someone's hand.</summary>
    public class ItemView : MonoBehaviour
    {
        Item it; Renderer rend; Light glow; AudioSource loop; TextMesh text; float beepT, puff; ParticleSystem smoke; GameObject flame; static readonly string[] Models = { "emf", "thermometer", "radio", "uvlight", "camcorder", "book", "candle", "salt", "smoke", "ward" }; public int EmfNow; public float TempNow = 15; readonly GameObject[] leds = new GameObject[5]; GameObject scrawl;
        public static ItemView Create(Item i)
        {
            var g = Art.Make(Models[(int)i.Kind]); g.layer = World.UsableLayer; var v = g.AddComponent<ItemView>(); v.it = i; v.rend = g.GetComponent<Renderer>(); var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = Vector3.Max(c.size, new Vector3(.22f, .16f, .22f)); var u = g.AddComponent<Usable>(); u.Kind = Use.Item; u.Index = i.Id;
            if (i.Kind == Gear.Emf) for (int k = 0; k < 5; k++) { var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g.transform, false); q.transform.localPosition = new Vector3(-.022f + .011f * k, .0155f, .035f); q.transform.localScale = Vector3.one * .008f; q.GetComponent<Renderer>().sharedMaterial = Art.Mat(k < 2 ? "led_green" : k < 4 ? "bulb" : "led_red"); q.SetActive(false); v.leds[k] = q; }
            if (i.Kind == Gear.Thermometer) v.Label(new Vector3(0, .031f, -.0605f), Quaternion.identity, .0042f); if (i.Kind == Gear.Radio) v.Label(new Vector3(0, .0275f, .055f), Quaternion.Euler(90, 0, 0), .0050f);
            if (i.Kind == Gear.Uv) { v.glow = v.Lamp(LightType.Spot, new Color(.42f, .16f, 1), 11, 7); v.glow.spotAngle = 66; v.glow.shadows = LightShadows.Soft; } if (i.Kind == Gear.Candle) { v.glow = v.Lamp(LightType.Point, new Color(1, .56f, .22f), 1.6f, 5); v.glow.transform.localPosition = Vector3.up * .19f; v.glow.shadows = LightShadows.Soft; v.flame = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(v.flame.GetComponent<Collider>()); v.flame.transform.SetParent(g.transform, false); v.flame.transform.localPosition = Vector3.up * .148f; v.flame.transform.localScale = new Vector3(.009f, .030f, .009f); v.flame.GetComponent<Renderer>().sharedMaterial = Art.Mat("bulb"); }
            if (i.Kind == Gear.Radio) v.loop = Art.Loop(g, "static", .32f, false, 7); if (i.Kind == Gear.Smoke) v.smoke = Fog(g.transform, new Color(.62f, .60f, .56f, .16f), .35f, 26); v.Changed(-1, false); return v;
        }
        public static ParticleSystem Fog(Transform on, Color c, float size, float rate)
        {
            var g = new GameObject("fog"); g.transform.SetParent(on, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.startLifetime = 3.4f; m.startSpeed = .25f; m.startSize = size; m.startColor = c; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 160; m.gravityModifier = -.012f; var e = p.emission; e.rateOverTime = rate; var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = .05f; var o = p.sizeOverLifetime; o.enabled = true; o.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .4f, 1, 3)); var a = p.colorOverLifetime; a.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(0, 1) }); a.color = gr; g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Art.Mat("fx_smoke"); return p;
        }
        void Label(Vector3 p, Quaternion r, float s) { var g = new GameObject("text"); g.transform.SetParent(transform, false); g.transform.localPosition = p; g.transform.localRotation = r; text = g.AddComponent<TextMesh>(); text.characterSize = s; text.fontSize = 48; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = new Color(.55f, 1, .62f); text.font = App.I.Type; g.GetComponent<MeshRenderer>().sharedMaterial = text.font.material; }
        Light Lamp(LightType t, Color c, float power, float range) { var g = new GameObject("lamp"); g.transform.SetParent(transform, false); var l = g.AddComponent<Light>(); l.type = t; l.color = c; l.intensity = power; l.range = range; return l; }
        public void Show(bool on) { rend.enabled = on; foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r != rend && !(r is ParticleSystemRenderer)) r.enabled = on; }
        public void HoldPose(out Vector3 p, out Quaternion r)
        {
            p = new Vector3(.17f, -.17f, .40f); r = Quaternion.identity; switch (it.Kind) { case Gear.Emf: r = Quaternion.Euler(-52, -8, 0); break; case Gear.Thermometer: p = new Vector3(.14f, -.13f, .36f); break; case Gear.Radio: r = Quaternion.Euler(-60, -8, 0); break; case Gear.Book: p = new Vector3(.13f, -.22f, .42f); r = Quaternion.Euler(-30, -10, 0); break; case Gear.Camcorder: p = new Vector3(.24f, -.20f, .36f); break; case Gear.Ward: p = new Vector3(.17f, -.10f, .42f); break; case Gear.Candle: case Gear.Salt: case Gear.Smoke: p = new Vector3(.17f, -.22f, .40f); break; }
        }
        public void Changed(int old, bool was)
        {
            bool held = it.Holder >= 0; GetComponent<BoxCollider>().enabled = !held; Show(true); if (!held) { float up = it.Kind == Gear.Emf || it.Kind == Gear.Camcorder ? .045f : it.Kind == Gear.Radio || it.Kind == Gear.Uv ? .03f : it.Kind == Gear.Thermometer ? .09f : it.Kind == Gear.Ward ? .02f : it.Kind == Gear.Smoke ? .02f : 0; transform.position = it.Pos + Vector3.up * up; transform.rotation = Quaternion.Euler(it.Kind == Gear.Ward || it.Kind == Gear.Smoke ? 90 : 0, it.Yaw, 0); }
            if (old >= 0 != held && World.I != null) Art.Play("pickup", transform.position, .35f, 6); if (glow) glow.enabled = it.On; if (flame) flame.SetActive(it.On); if (it.On != was) Art.Play(it.Kind == Gear.Candle ? it.On ? "match" : "blow" : it.Kind == Gear.Smoke ? "match" : "switch", transform.position, .5f, 7); if (loop) { if (it.On && !loop.isPlaying) loop.Play(); if (!it.On) loop.Stop(); } if (smoke) { if (it.On) { smoke.Play(); puff = 6; } }
            if (it.Kind == Gear.Salt && it.Spent && !held) { GetComponent<MeshFilter>().sharedMesh = Art.MeshOf("saltpile"); rend.sharedMaterials = new[] { Art.Mat("enamel") }; transform.position = it.Pos + Vector3.up * .004f; if (old >= 0) Art.Play("salt", it.Pos, .6f, 6); }
            if (it.Kind == Gear.Ward && it.Spent) rend.sharedMaterials = rend.sharedMaterials.Select(_ => Art.Mat("bark")).ToArray(); if (it.Kind == Gear.Book && it.Spent && scrawl == null) Scrawl();
        }
        void Scrawl()
        {
            scrawl = new GameObject("scrawl"); scrawl.transform.SetParent(transform, false); scrawl.transform.localPosition = new Vector3(.085f, .032f, 0); scrawl.transform.localRotation = Quaternion.Euler(90, 0, Random.Range(-9f, 9f)); var t = scrawl.AddComponent<TextMesh>(); var lines = new[] { "GET OUT", "MINE", "I SEE YOU", "HE LIED", "STILL HERE", "COLD COLD\nCOLD" }; t.text = lines[Random.Range(0, lines.Length)]; t.characterSize = .0075f; t.fontSize = 60; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.font = App.I.Hand; t.color = new Color(.12f, .01f, .01f); scrawl.GetComponent<MeshRenderer>().sharedMaterial = t.font.material; Art.Play("scribble", transform.position, .8f, 9);
        }
        void Update()
        {
            var m = Match.I; if (m == null || !m.Running || m.Ghost == null) return; float dt = Time.deltaTime; if (it.Holder >= 0 && it.Holder != m.MeId && m.Mates.TryGetValue(it.Holder, out var o) && o.View) { bool show = o.Held == it.Id && o.Alive; Show(show); var h = o.View.Hand; transform.position = h.position + h.up * .05f; transform.rotation = o.View.transform.rotation; }
            var here = transform.position; var g = m.Ghost; bool wild = m.Hunting && Vector3.Distance(g.transform.position, here) < 9;
            switch (it.Kind)
            {
                case Gear.Emf: int e = it.On ? wild ? Random.Range(1, 6) : g.Emf(here) : 0; EmfNow = e; for (int k = 0; k < 5; k++) leds[k].SetActive(k < e); beepT -= dt; if (e > 1 && beepT <= 0) { beepT = .62f - e * .1f; Art.Play("beep" + e, here, .45f, 7); } break;
                case Gear.Thermometer: if (it.On) TempNow = Mathf.Lerp(TempNow, g.Temperature(here) + Mathf.Sin(Time.time * .7f) * .5f, dt * .5f); text.text = it.On ? (TempNow * 1.8f + 32).ToString("0") + "°F" : ""; text.color = TempNow < 0 ? new Color(.5f, .8f, 1) : new Color(.55f, 1, .62f); break;
                case Gear.Radio: text.text = it.On ? wild ? "- - -" : (87.5f + Mathf.Repeat(Time.time * 3.1f, 20)).ToString("0.0") : ""; if (loop) loop.volume = wild ? .55f : .3f; break;
                case Gear.Candle: if (it.On) { float f = Mathf.PerlinNoise(Time.time * 6, it.Id); glow.intensity = 1.25f + f * .8f - (wild ? .8f : 0); flame.transform.localScale = new Vector3(.009f, .026f + f * .012f, .009f); } break;
                case Gear.Smoke: if (puff > 0 && (puff -= dt) <= 0) smoke.Stop(); break;
                case Gear.Uv: if (glow) glow.enabled = it.On && !wild | Mathf.PerlinNoise(Time.time * 20, 7) > .5f; break;
            }
        }
    }

    /// <summary>A teammate you can see.</summary>
    public class MateView : MonoBehaviour
    {
        Mate m; Puppet pup; Light torch; public Transform Hand => pup.Hand; Vector3 vel, last; float step;
        static readonly Color[] Jackets = { new Color(.16f, .20f, .17f), new Color(.30f, .10f, .08f), new Color(.10f, .15f, .28f), new Color(.34f, .25f, .08f) };
        public static MateView Create(Mate m) { var p = Art.MakePuppet("hunter"); var v = p.gameObject.AddComponent<MateView>(); v.m = m; v.pup = p; Dress(p, m.Id); p.transform.position = v.last = m.Pos; var t = new GameObject("torch"); t.transform.SetParent(p.transform, false); v.torch = Player.MakeTorch(t); v.torch.intensity = 24; var c = p.gameObject.AddComponent<CapsuleCollider>(); c.isTrigger = true; c.height = 1.75f; c.center = Vector3.up * .9f; c.radius = .25f; return v; }
        public static void Dress(Puppet p, int id) { var ms = p.Skin.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name == "jacket") { ms[i] = new Material(ms[i]); ms[i].SetColor("_BaseColor", Jackets[id % 4]); } p.Skin.sharedMaterials = ms; }
        void Update()
        {
            float dt = Time.deltaTime; if (!m.Alive) { pup.Play("dead", .5f); pup.Look = Vector2.zero; torch.enabled = false; return; } transform.position = Vector3.Lerp(transform.position, m.Pos, 1 - Mathf.Exp(-dt * 14)); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, m.Yaw, 0), 1 - Mathf.Exp(-dt * 14)); vel = Vector3.Lerp(vel, (transform.position - last) / Mathf.Max(dt, .001f), dt * 8); last = transform.position; float s = new Vector2(vel.x, vel.z).magnitude;
            pup.Play(m.Crouch ? "crouch" : s > 2.4f ? "run" : s > .25f ? "walk" : "idle"); pup.Speed = s > 2.4f ? s / 2.9f : s > .25f && !m.Crouch ? s / 1.35f : 1; pup.Look = new Vector2(0, m.Pitch * .6f); pup.Skin.enabled = !m.Hidden; torch.enabled = m.Torch && !m.Hidden; torch.transform.position = pup.Head.position + transform.forward * .16f; torch.transform.rotation = Quaternion.Euler(m.Pitch, transform.eulerAngles.y, 0);
            step += s * dt; if (step > (s > 2.4f ? 1.15f : .8f)) { step = 0; Art.Play("step" + Random.Range(0, 5), transform.position, m.Crouch ? .08f : s > 2.4f ? .6f : .32f, 9, Random.Range(.9f, 1.1f)); }
        }
    }
}
