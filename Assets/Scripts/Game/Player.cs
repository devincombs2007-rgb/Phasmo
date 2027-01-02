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
        /// <summary>A stick with the player's own dead zone, read raw so a small one really is small.</summary>
        static Vector2 Shaped(UnityEngine.InputSystem.Controls.StickControl stick, float dead) { var r = stick.ReadUnprocessedValue(); Stick.Shape(r.x, r.y, dead, out float x, out float y); return new Vector2(x, y); }
        public static Vector2 Move { get { var v = G != null ? Shaped(G.leftStick, Prefs.S.LeftDead) : Vector2.zero; if (K != null) v += new Vector2((K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0), (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0)); return Vector2.ClampMagnitude(v, 1); } }
        public static bool RunPress => B(g => g.leftStickButton, Key.LeftShift); public static void Quiet() { rumble = 0; G?.SetMotorSpeeds(0, 0); }
        public static Vector2 Look(float sens) { var v = Vector2.zero; if (G != null) { var s = Shaped(G.rightStick, Prefs.S.RightDead); if (Prefs.S.InvertX) s.x = -s.x; v += s * s.magnitude * 175 * sens * Time.deltaTime; } if (M != null) v += M.delta.ReadValue() * .07f * sens; return v; }
        public static bool Interact => B(g => g.buttonSouth, Key.E); public static bool Use => B(g => g.rightTrigger, Key.F) || M != null && M.leftButton.wasPressedThisFrame; public static bool Drop => B(g => g.buttonNorth, Key.G); public static bool Next => B(g => g.rightShoulder, Key.Q); public static bool Torch => B(g => g.leftShoulder, Key.T); public static bool Crouch => B(g => g.buttonEast, Key.C); public static bool Run => B(g => g.leftStickButton, Key.LeftShift, true); public static bool Walkie => B(g => g.leftTrigger, Key.V, true); public static bool Journal => B(g => g.selectButton, Key.J); public static bool Ask => B(g => g.buttonWest, Key.R); public static bool Holding => B(g => g.buttonSouth, Key.E, true); public static bool Menu => B(g => g.startButton, Key.Escape);
        public static bool Up => B(g => g.dpad.up, Key.UpArrow); public static bool Down => B(g => g.dpad.down, Key.DownArrow); public static bool Left => B(g => g.dpad.left, Key.LeftArrow); public static bool Right => B(g => g.dpad.right, Key.RightArrow); public static bool Ok => B(g => g.buttonSouth, Key.Enter); public static bool Back => B(g => g.buttonEast, Key.Backspace);
        static float rumble; public static void Rumble(float low, float high, float time) { if (!Prefs.S.Vibration) return; rumble = Mathf.Max(rumble, time); G?.SetMotorSpeeds(low, high); }
        public static void Tick() { if (rumble > 0 && (rumble -= Time.unscaledDeltaTime) <= 0) G?.SetMotorSpeeds(0, 0); }
    }

    public partial class Player : MonoBehaviour
    {
        public static Player I; public Camera Cam; public Light Torch; public bool TorchOn = true, Locked; public int Hiding = -1; public int Held = -1; public Usable Aim; public Item AimItem; CharacterController body; Vector3 go; float lean, breatheT; float pitch, fall, step, height = World.HeadOut, bob, stamina = 5, torchJitter, hideT; bool crouch, running; public float Stamina01 => stamina / 5; Transform hand; GameObject glove; Vector3 sway; public float Loud; public bool Dead; public float Shake; int slot; float equip = 1, press, shutter, wantedT; int shown = -1, wanted = -1; public Vector3 Head => Cam.transform.position; public float Yaw => transform.eulerAngles.y; float seen;
        Match Mt => Match.I;
        public static Player Create()
        {
            var p = I = new GameObject("Player").AddComponent<Player>(); p.body = p.gameObject.AddComponent<CharacterController>(); p.body.height = 1.7f; p.body.radius = .2f; p.body.center = new Vector3(0, .87f, 0); p.body.stepOffset = .32f; p.body.skinWidth = .02f;
            p.Cam = App.I.Cam; p.Cam.transform.SetParent(p.transform, false); p.hand = new GameObject("hand").transform; p.hand.SetParent(p.Cam.transform, false);
            var t = new GameObject("torch"); t.transform.SetParent(p.Cam.transform, false); t.transform.localPosition = new Vector3(.17f, -.15f, .1f); p.Torch = Gfx.Torch(t, 34); p.NewGlove(); var hl = new GameObject("hand light"); hl.transform.SetParent(p.Cam.transform, false); hl.transform.localPosition = new Vector3(-.05f, .16f, .12f); Gfx.HandLight(hl); Breath.Give(p.gameObject, null); return p;
        }
        public void Place(Vector3 at, float yaw) { body.enabled = false; transform.position = at; transform.rotation = Quaternion.Euler(0, yaw, 0); body.enabled = true; pitch = 0; Hiding = -1; Held = wanted = -1; Dead = false; crouch = false; TorchOn = true; stamina = 5; Shake = 0; go = Vector3.zero; running = false; }
        /// <summary>Out of the job: nothing in your hand and no beam over the menus.</summary>
        int gloveLook;
        /// <summary>The hand you see is the hand of whoever you're playing.</summary>
        void NewGlove()
        {
            if (glove) Destroy(glove);
            gloveLook = Cast.Clamp(Prefs.S.Character);
            glove = Art.Make(gloveLook == 0 ? "fphand" : "fphand" + (gloveLook + 1), Cam.transform); Gfx.InHand(glove.GetComponent<Renderer>(), true); glove.SetActive(false);
        }
        public void PutAway() { Torch.enabled = false; glove.SetActive(false); Dead = false; Held = wanted = -1; Shake = 0; }

        void Update()
        {
            Pad.Tick(); var m = Mt; if (m == null || !m.Running) return; var me = m.Me; if (me == null) return; float dt = Time.deltaTime; bool free = !Locked && !App.I.Busy;
            if (free) { var l = Pad.Look(1); transform.Rotate(0, l.x * Prefs.S.LookX, 0); pitch = Mathf.Clamp(pitch - l.y * Prefs.S.LookY * (Prefs.S.InvertY ? -1 : 1), -82, 82); }
            Walk(dt, free, m, me); if (free) Hands(m, me);
            Shake = Mathf.MoveTowards(Shake, 0, dt * 1.2f); float hw = crouch ? .95f : World.HeadOut; if (Hiding >= 0) hw = 1.5f; height = Mathf.Lerp(height, hw, dt * 9); var flat = body.velocity; flat.y = 0; float pace = flat.magnitude; bob += pace * dt * Mathf.PI / (2.1f * (pace > 2.4f ? 1.15f : .78f)); float amp = body.isGrounded ? .022f * Mathf.Clamp01(pace / 1.6f) * (pace > 2.4f ? 1.35f : 1) * Prefs.S.Bob : 0; breatheT += dt * Mathf.Lerp(1.5f, 3.4f, 1 - stamina / 5); lean = Mathf.Lerp(lean, -Vector3.Dot(flat, transform.right) * .55f * Prefs.S.Bob, dt * 6); float air = Mathf.Sin(breatheT) * Mathf.Lerp(.0025f, .008f, 1 - stamina / 5);
            Cam.transform.localPosition = new Vector3(Mathf.Sin(bob * 2.1f) * amp * .6f, height + air + Mathf.Abs(Mathf.Sin(bob * 2.1f)) * amp, 0) + Random.insideUnitSphere * Shake * .035f; Cam.transform.localRotation = Quaternion.Euler(pitch + Mathf.PerlinNoise(Time.time * 9, 0) * Shake * 4, Mathf.PerlinNoise(0, Time.time * 9) * Shake * 4, lean + Mathf.Sin(bob * 2.1f) * amp * 16);
            TorchLight(dt, m, me); HoldItem(dt, m); Loud = Mathf.Max(VoiceChat.I.Level, body.velocity.magnitude > 2.6f ? .3f : 0);
            Notice(m); me.Pos = transform.position; me.Yaw = Yaw; me.Pitch = pitch; me.Noise = Loud; me.Crouch = crouch; me.Run = !crouch && body.velocity.magnitude > 2.6f; me.Torch = Torch.enabled; me.Hidden = Hiding >= 0 || Tucked(m); me.Held = Held;
        }
        /// <summary>Crouched right behind big furniture with your light off also counts as hiding, as long as it can't see you.</summary>
        bool Tucked(Match m) => crouch && !TorchOn && Hiding < 0 && !Dead && (m.Dreadful ? m.Hell && m.Hell.Shown && Physics.Linecast(m.Hell.Head, Head, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore) : m.Hunting && m.Ghost && Physics.Linecast(m.Ghost.transform.position + Vector3.up * 1.7f, Head, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore));

        /// <summary>Counts what you actually saw or measured toward the side jobs.</summary>
        void Notice(Match m)
        {
            if (Dead || Held < 0 || Held >= m.Items.Count || !m.Ghost) return; var i = m.Items[Held]; if (!i.On) return; var g = m.Ghost.transform.position + Vector3.up * 1.4f; bool wild = m.Hunting && Vector3.Distance(g, Head) < 9;
            switch (i.Kind)
            {
                case Gear.Camcorder: bool aim = Vector3.Angle(Cam.transform.forward, g - Head) < 26 && Vector3.Distance(g, Head) < m.Reach(CareerTool.Camcorder) && !Physics.Linecast(Head, g, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore); if (aim && m.Ghost.Seen) m.Did("film"); if (m.Ghost.OrbSeen(Head, Cam.transform.forward)) m.Did("lights"); break;
                case Gear.Emf: if (!wild && i.View.EmfNow == 5) m.Did("emf5"); break; case Gear.Thermometer: if (i.View.TempNow < 0 && m.Me.Inside) m.Did("freezing"); break;
                case Gear.Uv: foreach (var k in m.Prints) if (k.Value > Time.time && k.Key >= 0 && World.I.Doors[k.Key].Pivot && Vector3.Distance(World.I.Doors[k.Key].Pivot.position + Vector3.up, Head) < m.Reach(CareerTool.Uv) && Vector3.Angle(Cam.transform.forward, World.I.Doors[k.Key].Pivot.position + Vector3.up - Head) < 45) m.Did("uv");
                    foreach (var print in m.Ghost.LitPrints()) if (print.foot && Vector3.Distance(print.at, Head) < m.Reach(CareerTool.Uv) && Vector3.Angle(Cam.transform.forward, print.at - Head) < 45) m.Did("uv"); break;
            }
        }

        void Walk(float dt, bool free, Match m, Mate me)
        {
            if (Hiding >= 0) { var h = World.I.Hides[Hiding]; transform.position = Vector3.Lerp(transform.position, h.Inside, dt * 8); hideT += dt; if (free && hideT > .5f && Pad.Interact) { m.Do(new Fx { K = Msg.Hide, A = Hiding }); Place2(h.Out); Hiding = -1; hideT = 0; } return; }
            hideT += dt; var mv = free ? Pad.Move : Vector2.zero; if (free && Pad.Crouch) crouch = !crouch; if (Prefs.S.RunToggle) { if (free && Pad.RunPress) running = !running; if (mv.y <= .3f) running = false; } bool run = free && (Prefs.S.RunToggle ? running : Pad.Run) && mv.y > .3f && stamina > .1f && !crouch; stamina = Mathf.Clamp(stamina + (run ? -dt : dt * .6f), 0, 5); float sp = Dead ? 3.2f : crouch ? .95f : run ? 3.1f : 1.65f;
            body.height = crouch ? 1.05f : 1.7f; body.center = new Vector3(0, body.height / 2 + .02f, 0); fall = body.isGrounded ? OnStairs() ? -3.2f : -1 : fall - 12 * dt; /* going down, stay on the treads */ go = Vector3.MoveTowards(go, (transform.right * mv.x + transform.forward * mv.y) * sp, dt * (mv.sqrMagnitude > .01f ? 11 : 15));
            // The dead can't work a door handle, so doors and walls stop meaning anything to them.
            if (Dead) { body.enabled = false; var q = transform.position + go * dt; float level = World.I.House.FloorAt(q.x, q.z); if (q.y > level + House.Over) level = 0; /* drifting through the yard, not the cellar under it */ float qx = q.x, qz = q.z; World.I.House.Keep(ref qx, ref qz, .2f); transform.position = new Vector3(qx, Mathf.MoveTowards(q.y, level, dt * 4), qz); return; }
            body.Move(go * dt + Vector3.up * fall * dt); if (transform.position.y < -6) Place2(World.I.VanSpot + Vector3.up);
            // The open hole has an edge you can stand at and look over, and no way down.
            if (m.HasDemon && m.Openness > .2f && World.I.Underground(transform.position)) { var q = transform.position; var rim = Summoning.Rim(World.I.House, new P(q.x, q.z), Rite.HoleRadius + .22f); if (rim.x != q.x || rim.z != q.z) Place2(new Vector3(rim.x, q.y, rim.z)); }
            int foot = (int)(bob * 2.1f / Mathf.PI); if (foot != (int)step) { step = foot; if (!Dead) Art.Play(Homestead.Step(transform.position), transform.position, crouch ? .07f : run ? .5f : .24f, 6, Random.Range(.9f, 1.1f)); }
        }
        bool OnStairs() { var r = World.I.Here(transform.position); return r != null && r.rb > r.ra; }
        void Place2(Vector3 p) { body.enabled = false; transform.position = p; body.enabled = true; }

        readonly List<Item> mine = new List<Item>();
        bool Carried(int id) { for (int k = 0; k < mine.Count; k++) if (mine[k].Id == id) return true; return false; }
        void Hands(Match m, Mate me)
        {
            if (Pad.Torch) { TorchOn = !TorchOn; Art.Play("switch", Head, .4f, 4, 1.4f); } Aim = null; AimItem = null; bool pulling = m.Pulling(this, Time.deltaTime);
            // The dead have three buttons left: rock something, breathe on someone, blink a light.
            if (Dead) { if (Pad.Ask) m.AskStir(DeadStir.Move, Yaw); if (Pad.Drop) m.AskStir(DeadStir.Breath, Yaw); if (Pad.Use) m.AskStir(DeadStir.Blink, Yaw); return; }
            if (Hiding >= 0) return;
            if (Physics.Raycast(Head, Cam.transform.forward, out var h, 2.1f, 1 << World.UsableLayer | 1 << World.SolidLayer, QueryTriggerInteraction.Collide)) { var u = h.collider.GetComponent<Usable>(); if (u != null) { Aim = u; if (u.Kind == Use.Item) AimItem = m.Items[u.Index]; } }
            if (Aim == null) { float best = .16f; foreach (var i in m.Items) if (i.Holder < 0) { var d = i.View.transform.position - Head; if (d.magnitude > 2.3f) continue; float off = Vector3.Cross(Cam.transform.forward, d).magnitude; if (Vector3.Dot(d, Cam.transform.forward) > 0 && off < best && !Walled(Head, i.View.transform.position + Vector3.up * .05f)) { best = off; AimItem = i; Aim = i.View.GetComponent<Usable>(); } } }
            if (pulling) { Aim = null; AimItem = null; }   // A is for getting hold of them, not for the door behind them
            mine.Clear(); foreach (var i in m.Items) if (i.Holder == m.MeId) mine.Add(i); // Picked up: put it in hand only once the host agrees it is yours.
            if (wanted >= 0) { if (Carried(wanted)) { Held = wanted; wanted = -1; } else if (Time.time > wantedT) wanted = -1; }
            if (Held >= 0 && !Carried(Held)) Held = -1; if (Held < 0 && mine.Count > 0) Held = mine[mine.Count - 1].Id; if (Pad.Next && mine.Count > 1) { Held = mine[(mine.FindIndex(i => i.Id == Held) + 1) % mine.Count].Id; Art.Play("pickup", Head, .25f, 4); }
            if (Pad.Interact && Aim != null && Aim.Kind != Use.Note && Aim.Kind != Use.Leave) reach = 1;
            if (Pad.Interact && Aim != null) switch (Aim.Kind)
            {
                case Use.Door: m.Do(new Fx { K = Msg.Door, A = Aim.Index }); break; case Use.Light: m.Do(new Fx { K = Msg.Light, A = Aim.Index }); break; case Use.Fuse: m.Do(new Fx { K = Msg.Fuse }); break;
                case Use.Hide: if (m.IAmWorn) { App.I.Toast("It won't hide."); break; } if (hideT < .5f) break; Hiding = Aim.Index; hideT = 0; crouch = false; m.Do(new Fx { K = Msg.Hide, A = Hiding }); transform.rotation = Quaternion.Euler(0, World.I.Hides[Hiding].Yaw, 0); pitch = 0; break;
                case Use.Gadget: ((Gadget)Aim).Press(); break; case Use.Board: m.Do(new Fx { K = Msg.Sit, A = m.Sitting(m.MeId) ? 0 : 1 }); break; case Use.Leave: m.Do(new Fx { K = Msg.Leave }); break; case Use.Note: App.I.ReadNote(Aim.Index); break;
                case Use.Item: if (mine.Count >= 3) App.I.Toast("Your hands are full. Drop something first."); else { wanted = AimItem.Id; wantedT = Time.time + 2; m.Do(new Fx { K = Msg.Take, A = AimItem.Id }); } break;
            }
            // A candle standing somewhere can be lit where it is, bare-handed or with the lighter.
            if (Pad.Use && AimItem != null && AimItem.Holder < 0 && AimItem.Kind == Gear.Candle && (Held < 0 || m.Items[Held].Kind == Gear.Lighter)) { press = 1; m.Do(new Fx { K = Msg.Use, A = AimItem.Id }); return; }
            if (Held < 0) return;
            var it = m.Items[Held]; bool use = Pad.Use, drop = Pad.Drop; if (!use && !drop) return; if (use) press = 1;
            if (use && it.Kind == Gear.Photo) { if (Time.time >= shutter) snap = 1; TakePhoto(m); return; }
            var spot = Floor(out bool ok); bool placed = GearBook.NeedsFloor(it.Kind);
            if (use) { if (placed && !ok) { App.I.Toast("Aim at the floor to set it down."); return; } m.Do(new Fx { K = Msg.Use, A = Held, X = spot.x, Y = spot.y, Z = spot.z, W = Yaw }); } else m.Do(new Fx { K = Msg.Drop, A = Held, X = spot.x, Y = spot.y, Z = spot.z, W = Yaw });
        }
        /// <summary>
        /// Something solid well short of it: a wall, not the shelf or table it is lying on. Not asked inside the truck,
        /// where the edge of one shelf crosses the view of the one below and near enough has to do.
        /// </summary>
        static bool Walled(Vector3 eye, Vector3 at)
        {
            if (InTruck(eye) && InTruck(at)) return false; var d = at - eye; return Physics.Raycast(eye, d.normalized, out _, d.magnitude - .2f, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore);
        }
        static bool InTruck(Vector3 at) { var p = World.I.Van.InverseTransformPoint(at); return Mathf.Abs(p.x) < 1.28f && p.z > -2.45f && p.z < 2.2f; }
        /// <summary>Works out what is really in the frame, then sends the picture off to be developed.</summary>
        void TakePhoto(Match m)
        {
            if (Time.time < shutter) return; shutter = Time.time + 1.4f;
            if (m.Album.Left <= 0) { App.I.Toast("Out of film."); Art.Play("tick", Head, .4f, 4, .8f); return; }
            var seen = new List<Sighting>(); var fwd = Cam.transform.forward;
            void Look(Subject what, Vector3 at) { var d = at - Head; float dist = d.magnitude, off = Vector3.Angle(fwd, d); if (PhotoBook.Stars(dist, off) > 0 && !Physics.Linecast(Head, at, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) seen.Add(new Sighting(what, dist, off)); }
            bool caught = false;
            if (m.Ghost)
            {
                var g = m.Ghost.transform.position + Vector3.up * 1.25f; bool there = m.Ghost.Seen;
                // Now and then the film catches what your eyes didn't.
                if (!there && !m.Hunting && Vector3.Distance(g, Head) < 7 && Vector3.Angle(fwd, g - Head) < 26) caught = Random.value < .22f;
                if (there || caught) Look(Subject.Ghost, g);
                foreach (var print in m.Ghost.LitPrints()) Look(print.foot ? Subject.Footprint : Subject.Handprint, print.at);
            }
            foreach (var q in m.Mates.Values) if (!q.Alive && q.Id != m.MeId && q.View) Look(Subject.Body, q.View.transform.position + Vector3.up * .3f);   // where it fell, not where their spirit has got to
            foreach (var i in m.Items) { if (i.Holder >= 0 || !i.Spent) continue; if (i.Kind == Gear.Salt && i.On) Look(Subject.Salt, i.Pos + Vector3.up * .06f); else if (i.Kind == Gear.Book) Look(Subject.Writing, i.Pos + Vector3.up * .08f); else if (i.Kind == Gear.Ward) Look(Subject.Ward, i.Pos + Vector3.up * .06f); }
            var best = PhotoBook.Best(seen); int stars = best.What == Subject.Nothing ? 0 : PhotoBook.Stars(best.Distance, best.OffCentre);
            m.Snap(best.What, stars, Head, Yaw, pitch, caught && best.What == Subject.Ghost); Art.Play("switch", Head, .6f, 5, .7f);
        }
        Vector3 Floor(out bool ok)
        {
            if (Physics.Raycast(Head, Cam.transform.forward, out var h, 3, 1 << World.SolidLayer) && h.normal.y > .7f) { ok = true; var on = h.point; World.I.House.Keep(ref on.x, ref on.z, .35f); return on; }  // never over the fence, where nobody could fetch it
            // Never through a wall: if something solid is between you and the spot, it goes down at your feet.
            ok = false; var chest = transform.position + Vector3.up * .6f; var ahead = chest + transform.forward * .45f; if (Physics.Linecast(chest, ahead, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) return transform.position; return Physics.Raycast(ahead, Vector3.down, out h, 4, 1 << World.SolidLayer) ? h.point : transform.position;
        }
        void TorchLight(float dt, Match m, Mate me)
        {
            float g = m.Ghost ? Vector3.Distance(m.Ghost.transform.position, transform.position) : 99; bool bad = m.Hunting && g < 9 || m.Dreadful && m.Hell && Vector3.Distance(m.Hell.Stands, transform.position) < 9 || Haunting.I.TorchSick > 0; torchJitter = bad ? (Mathf.PerlinNoise(Time.time * 21, 3) > .5f ? 1 : .06f) : 1; var i = Held >= 0 && Held < m.Items.Count ? m.Items[Held] : null; bool cam = i != null && i.Kind == Gear.Camcorder && i.On, uv = i != null && i.Kind == Gear.Uv && i.On; App.I.NightVision = cam && !Dead;
            Torch.enabled = TorchOn && !Dead && !cam && !uv && Hiding < 0 && !m.Smothered && !m.Blinking(m.MeId) && !(m.IAmWorn && m.Surfacing(m.MeId) && Mathf.PerlinNoise(Time.time * 19, .3f) > .45f); Gfx.Power(Torch, 34 * torchJitter); Torch.transform.localRotation = Quaternion.Slerp(Torch.transform.localRotation, Quaternion.Euler(1 + sway.y * 3, -1.5f + sway.x * 3, 0), dt * 8);
        }
        public void Die() { if (Dead) return; Dead = true; if (Hiding >= 0 && Hiding < World.I.Hides.Count) Place2(World.I.Hides[Hiding].Out); Hiding = -1; Shake = 1; Pad.Rumble(1, 1, 1.2f); Art.Play("kill", Head, 1, 20, 1, true); App.I.Killed(); Held = wanted = -1; }
    }

    /// <summary>A piece of ghost-hunting gear, in the world or in someone's hand.</summary>
    public partial class ItemView : MonoBehaviour
    {
        Item it; Renderer rend; Light glow; AudioSource loop, hiss; TextMesh text; Transform needle; float beepT, puff, swing; Cloud smoke; GameObject flame, led, idle; Transform head, legs; float askT, tripT, blipT, falling = 1; Vector3 fallFrom, fallTo; static readonly string[] Models = { "emf", "thermometer", "radio", "uvlight", "camcorder", "book", "candle", "salt", "smoke", "ward" }; public int EmfNow; public float TempNow = 15; /// <summary>Carried but not in the hand: it gives off no light.</summary>
        public bool Stowed; string answer = ""; float answerT; /// <summary>The word it just said, on the spirit radio's own screen.</summary>
        static readonly float[] HissAt = { 0, 0, .1f, .17f, .26f, .34f };
        /// <summary>The static under the beeps, thicker the higher it reads.</summary>
        void Hiss(int level, float dt)
        {
            if (!hiss) return; float want = HissAt[Mathf.Clamp(level, 0, 5)] * Mix.Gain(Cue.Tool);
            hiss.volume = Mathf.MoveTowards(hiss.volume, want, dt * 1.6f); if (hiss.volume > .002f) { if (!hiss.isPlaying) hiss.Play(); } else if (hiss.isPlaying) hiss.Stop();
        }
        public void Answer(string w) { answer = w.ToUpperInvariant(); textKey = int.MinValue; answerT = Match.I ? Match.I.Reach(CareerTool.Radio) : 5; askT = 0; }
        /// <summary>A question was asked within earshot of this spirit radio.</summary>
        public void Listen(string question = null) { askT = 2.8f; answerT = 0; textKey = int.MinValue; asked = string.IsNullOrEmpty(question) || question.Length > 30 ? null : question.ToUpperInvariant(); }
        string asked;
        /// <summary>A motion sensor saw something.</summary>
        public void Trip() { tripT = 1.8f; Art.Play("beep3", transform.position, .45f, 9, 1.2f); }
        /// <summary>A listening post picked up a noise.</summary>
        public void Blip(float loud) { blipT = .3f + loud; }
        readonly GameObject[] leds = new GameObject[5]; GameObject scrawl;
        public static ItemView Create(Item i)
        {
            bool built = (int)i.Kind >= Models.Length; var g = built ? Props.Make(i.Kind) : Art.Make(Models[(int)i.Kind]); g.layer = World.UsableLayer; var v = g.AddComponent<ItemView>(); v.it = i; v.rend = g.GetComponent<Renderer>(); var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = built ? new Vector3(.2f, .2f, .2f) : Vector3.Max(c.size, new Vector3(.22f, .16f, .22f)); var u = g.AddComponent<Usable>(); u.Kind = Use.Item; u.Index = i.Id;
            if (i.Kind == Gear.Emf) for (int k = 0; k < 5; k++) { var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(g.transform, false); q.transform.localPosition = new Vector3(-.022f + .011f * k, .0285f, .035f); q.transform.localScale = Vector3.one * .008f; q.GetComponent<Renderer>().sharedMaterial = Art.Mat(k < 2 ? "led_green" : k < 4 ? "bulb" : "led_red"); q.SetActive(false); v.leds[k] = q; }
            if (i.Kind == Gear.Emf) { var pin = new GameObject("needle").transform; pin.SetParent(g.transform, false); pin.localPosition = new Vector3(0, .0262f, .044f); var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(bar.GetComponent<Collider>()); bar.transform.SetParent(pin, false); bar.transform.localPosition = new Vector3(0, 0, .013f); bar.transform.localScale = new Vector3(.0009f, .0006f, .026f); bar.GetComponent<Renderer>().sharedMaterial = Art.Mat("led_red"); v.needle = pin; } if (i.Kind == Gear.Thermometer) v.Label(new Vector3(0, .031f, -.0605f), Quaternion.identity, .0042f); if (i.Kind == Gear.Radio) v.Label(new Vector3(0, .0262f, .022f), Quaternion.Euler(90, 0, 0), .0036f);
            if (i.Kind == Gear.Uv) { v.glow = v.Lamp(LightType.Spot, new Color(.42f, .16f, 1), 11, 7); v.glow.spotAngle = 66; v.glow.transform.localPosition = Vector3.forward * .125f; } if (i.Kind == Gear.Candle) { v.glow = v.Lamp(LightType.Point, new Color(1, .56f, .22f), 1.6f, 5); v.glow.transform.localPosition = Vector3.up * .27f; v.flame = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(v.flame.GetComponent<Collider>()); v.flame.transform.SetParent(g.transform, false); v.flame.transform.localPosition = Vector3.up * .232f; v.flame.transform.localScale = new Vector3(.009f, .030f, .009f); v.flame.GetComponent<Renderer>().sharedMaterial = Art.Mat("bulb"); }
            if (i.Kind == Gear.Radio) { v.loop = Art.Loop(g, "static", .32f, false, 7); Spatial.On(v.loop, 7); } if (i.Kind == Gear.Emf && Art.Has("emf_static")) { v.hiss = Art.Loop(g, "emf_static", 0, false, 6); Spatial.On(v.hiss, 6); } if (i.Kind == Gear.Smoke) v.smoke = Gfx.Smoke(g.transform);
            if (i.Kind == Gear.Lighter) { v.glow = v.Lamp(LightType.Point, new Color(1, .6f, .26f), .4f, 2.8f); v.glow.transform.localPosition = Vector3.up * .085f; v.flame = Props.Ball(g.transform, "bulb", Vector3.up * .062f, new Vector3(.008f, .02f, .008f)); }
            if (i.Kind == Gear.Motion) { v.led = Props.Ball(g.transform, "led_red", new Vector3(0, .044f, .004f), Vector3.one * .012f); v.idle = Props.Ball(g.transform, "led_green", new Vector3(.02f, .044f, .004f), Vector3.one * .006f); }
            if (i.Kind == Gear.Listener) v.led = Props.Ball(g.transform, "led_green", new Vector3(-.012f, .128f, 0), Vector3.one * .012f);
            if (i.Kind == Gear.Tripod) { v.head = g.transform.Find("head"); v.legs = g.transform.Find("legs"); v.led = Props.Ball(v.head, "led_red", new Vector3(0, .095f, .04f), Vector3.one * .012f); }
            if (i.Kind == Gear.Photo) v.Label(new Vector3(-.018f, -.002f, -.027f), Quaternion.identity, .0032f);
            if (v.led) v.led.SetActive(false); if (v.idle) v.idle.SetActive(false); v.Kindle(); v.Changed(-1, false); return v;
        }
        void Label(Vector3 p, Quaternion r, float s) { var g = new GameObject("text"); g.transform.SetParent(transform, false); g.transform.localPosition = p; g.transform.localRotation = r; text = g.AddComponent<TextMesh>(); text.characterSize = s; text.fontSize = 48; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = new Color(.55f, 1, .62f); text.font = App.I.Type; g.GetComponent<MeshRenderer>().sharedMaterial = text.font.material; }
        Light Lamp(LightType t, Color c, float power, float range) { var g = new GameObject("lamp"); g.transform.SetParent(transform, false); return Gfx.Lamp(g, t, c, power, range, true, .012f); }
        public void Show(bool on) { if (parts == null) parts = GetComponentsInChildren<Renderer>(true); else if (on == shown) return; shown = on; foreach (var r in parts) r.enabled = on; }
        Renderer[] parts; bool shown; int textKey = int.MinValue;
        /// <summary>What a reading tool in the hand is saying, big enough for the sofa. Null for anything else. Only rebuilt when it changes.</summary>
        public string Readout { get; private set; } public bool Alarm { get; private set; }
        static readonly string[] EmfText = { "EMF 0", "EMF 1", "EMF 2", "EMF 3", "EMF 4", "EMF 5" };
        /// <summary>Where the glove closes around each thing, from the camera's point of view.</summary>
        public Vector3 Grip { get { switch (it.Kind) { case Gear.Emf: return new Vector3(.034f, -.075f, -.045f); case Gear.Thermometer: return new Vector3(0, -.035f, -.045f); case Gear.Radio: return new Vector3(.045f, -.065f, -.04f); case Gear.Book: return new Vector3(.02f, -.02f, -.07f); case Gear.Camcorder: return new Vector3(.03f, .0f, -.02f); case Gear.Uv: return new Vector3(0, 0, -.045f); case Gear.Ward: return new Vector3(0, -.12f, 0); case Gear.Candle: return new Vector3(0, .01f, 0); case Gear.Photo: return new Vector3(.058f, -.025f, -.015f); case Gear.Lighter: return new Vector3(0, -.015f, 0); case Gear.Tripod: return new Vector3(.03f, 0, -.02f); case Gear.Motion: return new Vector3(.02f, -.035f, -.02f); case Gear.Listener: return new Vector3(0, .02f, 0); case Gear.Cross: return new Vector3(.005f, -.012f, -.02f); case Gear.Flask: return new Vector3(.012f, .045f, -.03f); default: return new Vector3(0, -.01f, 0); } } }
        public void HoldPose(out Vector3 p, out Quaternion r)
        {
p = new Vector3(.16f, -.14f, .42f); r = Quaternion.identity; switch (it.Kind) { case Gear.Emf: p.y = -.11f; r = Quaternion.Euler(-52, 0, 0); break; case Gear.Thermometer: p = new Vector3(.15f, -.12f, .40f); break; case Gear.Radio: p = new Vector3(.16f, -.13f, .44f); r = Quaternion.Euler(-60, 0, 0); break; case Gear.Book: p = new Vector3(.13f, -.19f, .44f); r = Quaternion.Euler(-30, 0, 0); break; case Gear.Camcorder: p = new Vector3(.20f, -.15f, .42f); break; case Gear.Ward: p = new Vector3(.16f, -.06f, .44f); break; case Gear.Candle: case Gear.Salt: case Gear.Smoke: p = new Vector3(.16f, -.17f, .42f); break; case Gear.Photo: p = new Vector3(.13f, -.11f, .36f); break; case Gear.Lighter: p = new Vector3(.14f, -.13f, .34f); break; case Gear.Pills: p = new Vector3(.14f, -.15f, .36f); break; case Gear.Motion: p = new Vector3(.15f, -.13f, .40f); r = Quaternion.Euler(-12, 0, 0); break; case Gear.Listener: p = new Vector3(.16f, -.19f, .42f); break; case Gear.Tripod: p = new Vector3(.20f, -.17f, .44f); break; case Gear.Spike: p = new Vector3(.15f, -.11f, .40f); r = Quaternion.Euler(-35, 0, 0); break; case Gear.Gourd: p = new Vector3(.16f, -.21f, .42f); break; case Gear.Cross: p = it.On ? new Vector3(.05f, -.13f, .46f) : new Vector3(.18f, -.24f, .42f); r = it.On ? Quaternion.Euler(-4, 6, 0) : Quaternion.Euler(30, -20, -14); break; case Gear.Flask: p = new Vector3(.15f, -.18f, .38f); break; }
        }
        float Rest => GearBook.IsKeepsake(it.Kind) ? Keepsakes.Rest(it.Kind) : it.Kind switch { Gear.Cross => .012f, Gear.Flask => .001f, Gear.Camcorder => .08f, Gear.Emf => .026f, Gear.Radio => .03f, Gear.Uv => .03f, Gear.Thermometer => .09f, Gear.Ward => .02f, Gear.Smoke => .02f, Gear.Photo => .045f, Gear.Lighter => .029f, Gear.Motion => .029f, Gear.Tripod => it.On ? 0 : .09f, _ => 0 };
        float hop;
        /// <summary>Something flung it from there to where it now lies.</summary>
        public void Tossed(Vector3 from)
        {
            fallFrom = from + Vector3.up * Rest; fallTo = transform.position; falling = 0; hop = .7f; transform.position = fallFrom; Tumble.Begin(gameObject, it, transform.rotation * Quaternion.Euler(160, 90, 40));
        }
        public void Changed(int old, bool was)
        {
            bool held = it.Holder >= 0, gone = it.Kind == Gear.Pills && it.Spent; var box = GetComponent<BoxCollider>(); box.enabled = !held && !gone; bool mine = held && Match.I != null && it.Holder == Match.I.MeId; foreach (var q in GetComponentsInChildren<Renderer>(true)) Gfx.InHand(q, mine); Show(!gone);
            bool stand = it.Kind == Gear.Tripod && !held && it.On; if (legs) { legs.gameObject.SetActive(stand); head.localPosition = stand ? Vector3.up * 1.09f : Vector3.zero; box.center = stand ? Vector3.up * 1.08f : Vector3.zero; }
            if (held) falling = 1; if (held && it.Kind == Gear.Spike) Keepsakes.Pose(transform, false);
            else
            {
                var from = transform.position; var turned = transform.rotation; transform.position = it.Pos + Vector3.up * Rest; transform.rotation = Quaternion.Euler(it.Kind == Gear.Ward || it.Kind == Gear.Smoke || it.Kind == Gear.Cross ? 90 : 0, it.Yaw, 0); if (it.Kind == Gear.Spike) { Keepsakes.Pose(transform, it.Spent); if (it.Spent) transform.position = it.Pos + Vector3.up * .02f; }
                // It leaves your hand and lands, instead of jumping to the floor.
                if (old >= 0 && !gone && !stand && !(it.Kind == Gear.Salt && it.Spent) && Vector3.Distance(from, transform.position) < 3) { fallFrom = from; fallTo = transform.position; falling = 0; transform.position = from; Tumble.Begin(gameObject, it, turned); }
            }
            if (old >= 0 != held && World.I != null) Art.Play("pickup", transform.position, .35f, 6); if (glow) glow.enabled = it.On; if (flame) flame.SetActive(it.On); if (it.On != was && it.Kind != Gear.Salt && it.Kind != Gear.Cross) Art.Play(it.Kind == Gear.Candle ? it.On ? "match" : "blow" : it.Kind == Gear.Smoke || it.Kind == Gear.Lighter && it.On ? "match" : "switch", transform.position, .5f, 7); if (loop) { if (it.On && !loop.isPlaying) loop.Play(); if (!it.On) loop.Stop(); } if (smoke) { if (it.On && !was) { smoke.Play(); puff = 6; burnt = 0; } }
            if (it.Kind == Gear.Salt && it.Spent && !held) { GetComponent<MeshFilter>().sharedMesh = Art.MeshOf("saltpile"); rend.sharedMaterials = new[] { Art.Mat("enamel") }; transform.position = it.Pos + Vector3.up * .004f; if (it.On) transform.localScale = new Vector3(1.45f, .4f, 1.45f); if (old >= 0) Art.Play("salt", it.Pos, .6f, 6); }
            if (it.Kind == Gear.Ward && it.Spent) rend.sharedMaterials = rend.sharedMaterials.Select(_ => Art.Mat("bark")).ToArray(); if (it.Kind == Gear.Book && it.Spent && scrawl == null) Scrawl();
        }
        void Scrawl()
        {
            scrawl = new GameObject("scrawl"); scrawl.transform.SetParent(transform, false); scrawl.transform.localPosition = new Vector3(.085f, .032f, 0); scrawl.transform.localRotation = Quaternion.Euler(90, 0, Random.Range(-9f, 9f)); var t = scrawl.AddComponent<TextMesh>(); var lines = new[] { "GET OUT", "MINE", "I SEE YOU", "HE LIED", "STILL HERE", "COLD COLD\nCOLD" }; t.text = lines[(GhostView.Seed % 9973 + it.Id) % lines.Length]; t.characterSize = .0075f; t.fontSize = 60; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; parts = null; t.font = App.I.Hand; t.color = new Color(.12f, .01f, .01f); scrawl.GetComponent<MeshRenderer>().sharedMaterial = t.font.material; Art.Play("scribble", transform.position, .8f, 9);
        }
        /// <summary>The thermometer's little screen.</summary>
        void Degrees(bool wild)
        {
            bool lost = it.On && wild && Mathf.PerlinNoise(Time.time * 11, it.Id) > .55f, cold = TempNow < 0; int f = Mathf.RoundToInt(TempNow * 1.8f + 32), key = !it.On ? -1000 : lost ? -999 : f * 2 + (cold ? 1 : 0);
            if (key == textKey) return; textKey = key; string shownAs = !it.On ? "" : lost ? "--" : f + "°F"; text.text = shownAs; text.color = cold ? new Color(.5f, .8f, 1) : new Color(.55f, 1, .62f); Alarm = cold && !lost; Readout = !it.On ? null : Alarm ? shownAs + "  FREEZING" : shownAs;
        }
        /// <summary>The spirit radio's little screen: scanning, listening, then the word or nothing.</summary>
        void RadioScreen(bool wild)
        {
            bool said = answerT > 0, blank = said && Mathf.Repeat(answerT, .5f) <= .1f; int dots = 1 + (int)Mathf.Repeat(Time.time * 6, 6), sweep = (int)(Time.time * 8);
            int key = !it.On ? -1 : wild ? -2 : said ? blank ? -3 : -4 : askT > 1.1f ? -10 - dots : askT > 0 ? -5 : sweep;
            if (key == textKey) return; textKey = key; Alarm = it.On && !wild && said;
            Readout = !it.On ? null : wild ? "NO SIGNAL" : said ? "\"" + answer + "\"" : askT > 1.1f ? asked != null ? asked + "  ..." : "LISTENING..." : askT > 0 ? "NO ANSWER" : "SCANNING";
            text.text = !it.On ? "" : wild ? "- - -\nNO SIGNAL" : said ? blank ? "" : answer : askT > 1.1f ? "LISTENING\n" + "......".Substring(0, dots) : askT > 0 ? "NO ANSWER" : "SCAN  " + (87.5f + Mathf.Repeat(sweep * .39f, 20)).ToString("0.0") + "\n" + "|||||||||||||".Substring(0, 1 + Mathf.Clamp((int)(Mathf.PerlinNoise(sweep * .75f, 2) * 12), 0, 12));
            text.color = said ? new Color(1, .35f, .25f) : new Color(.55f, 1, .62f);
        }
        /// <summary>The needle wanders, and in a hard freeze it wanders a lot. It never shows a minus for air that is not below zero.</summary>
        static float Sensed(float true_, float outdoor)
        {
            float shake = Mathf.Sin(Time.time * .7f) * .5f; if (outdoor <= -4) shake += (Mathf.PerlinNoise(Time.time * .9f, .3f) - .5f) * 2.6f;
            return true_ >= 0 ? Mathf.Max(.1f, true_ + shake) : true_ + Mathf.Min(shake, -true_ * .5f);
        }
        void Update()
        {
            var m = Match.I; if (m == null || !m.Running || m.Ghost == null) return; float dt = Time.deltaTime; if (m.Over) { if (loop && loop.isPlaying) loop.Stop(); if (hiss && hiss.isPlaying) hiss.Stop(); return; }   // the job is done: no static or beeping over the results
            if (it.Holder >= 0 && it.Holder != m.MeId && m.Mates.TryGetValue(it.Holder, out var o) && o.View) { bool show = o.Held == it.Id && o.Alive; Show(show); var h = o.View.Hand; transform.position = h.position + h.up * .05f; transform.rotation = o.View.transform.rotation; }
            if (falling < 1) { falling = Mathf.Min(1, falling + dt * 3.2f); var at = Vector3.Lerp(fallFrom, fallTo, falling); at.y = Mathf.Lerp(fallFrom.y, fallTo.y, falling * falling) + hop * 4 * falling * (1 - falling); if (falling >= 1) hop = 0; transform.position = at; if (falling >= 1) Art.Play("thud", fallTo, .12f, 6, 1.8f); }
            var here = transform.position; var g = m.Ghost; bool wild = m.Hunting && Vector3.Distance(g.transform.position, here) < 9 || m.Rising && m.Hell && Vector3.Distance(m.Hell.Stands, here) < 7;   // nothing electric likes what is under the floor
            Stowed = it.Holder >= 0 && (it.Holder == m.MeId ? Player.I.Held != it.Id : !m.Mates.TryGetValue(it.Holder, out var keeper) || keeper.Held != it.Id);
            if (flame) flame.SetActive(it.On && !Stowed); if (glow) glow.enabled = it.On && !Stowed;
            switch (it.Kind)
            {
                case Gear.Emf: int e = it.On ? wild ? 1 + Mathf.Clamp((int)(Mathf.PerlinNoise(Time.time * 7, it.Id + .5f) * 4), 0, 3) : g.Emf(here) : 0; EmfNow = e; Readout = it.On ? EmfText[Mathf.Clamp(e, 0, 5)] : null; Alarm = e == 5; for (int k = 0; k < 5; k++) leds[k].SetActive(k < e); swing = Mathf.Lerp(swing, it.On ? e * 18 - 45 + Mathf.PerlinNoise(Time.time * 9, it.Id) * 5 : -52, dt * 9); needle.localRotation = Quaternion.Euler(0, swing, 0); beepT -= dt; if (e > 1 && beepT <= 0) { beepT = .62f - e * .1f; Art.Play("beep" + e, here, .45f, 7); } Hiss(e, dt); break;
                case Gear.Thermometer: if (it.On) TempNow = Mathf.Lerp(TempNow, Sensed(g.Temperature(here), m.OutdoorC), dt * m.Reach(CareerTool.Thermometer)); Degrees(wild); break;
                case Gear.Radio: answerT -= dt; askT -= dt; RadioScreen(wild); if (loop) loop.volume = (wild ? .55f : answerT > 0 ? .12f : askT > 1.1f ? .5f : .3f) * Mix.Gain(Cue.Tool); break;
                case Gear.Candle: if (it.On) { float f = Mathf.PerlinNoise(Time.time * 6, it.Id); Gfx.Power(glow, 1.25f + f * .8f - (wild ? .8f : 0)); flame.transform.localScale = new Vector3(.009f, .026f + f * .012f, .009f); } break;
                case Gear.Smoke: if (puff > 0 && (puff -= dt) <= 0) smoke.Stop(); break;
                // The flame gutters when something cold is close.
                case Gear.Lighter: if (it.On) { bool near = Vector3.Distance(g.transform.position, here) < 3.5f; float f = Mathf.PerlinNoise(Time.time * (near ? 19 : 5), it.Id); Gfx.Power(glow, near ? .12f + f * .4f : .34f + f * .14f); flame.transform.localScale = new Vector3(.008f, near ? .006f + f * .026f : .018f + f * .006f, .008f); } break;
                case Gear.Motion: tripT -= dt; led.SetActive(it.On && tripT > 0 && Mathf.Repeat(tripT, .3f) > .1f); idle.SetActive(it.On && tripT <= 0 && Mathf.Repeat(Time.time + it.Id * .37f, 2.4f) < .1f); break;
                case Gear.Listener: blipT -= dt; led.SetActive(it.On && (blipT > 0 || Mathf.Repeat(Time.time + it.Id * .53f, 3) < .06f)); break;
                case Gear.Tripod: led.SetActive(it.On && it.Holder < 0 && Mathf.Repeat(Time.time, 1.3f) < .7f); break;
                case Gear.Photo: if (textKey != m.Album.Left) { textKey = m.Album.Left; text.text = textKey.ToString(); } break;
                case Gear.Uv: if (glow) glow.enabled = it.On && !Stowed && (!wild || Mathf.PerlinNoise(Time.time * 20, 7) > .5f); break;
            }
            Shine(dt, m, wild);
        }
    }

    /// <summary>A teammate you can see.</summary>
    public partial class MateView : MonoBehaviour
    {
        public int Look;
        /// <summary>One of their recorded lines, from where their mouth is.</summary>
        public AudioSource Say(string id)
        {
            if (!Prefs.S.HisVoice || !Art.Has(Cast.Clip(Look, id))) return null;
            var s = Art.Play(Cast.Clip(Look, id), transform.position + Vector3.up * 1.6f, .9f, 12); if (s == null) return null;
            if (Vector3.Distance(s.transform.position, Player.I ? Player.I.Head : transform.position) < 14) Barks.Spoke(s.clip.length);
            s.transform.SetParent(transform, true); var mouth = GetComponent<Mouth>(); if (mouth) mouth.Speak(s);
            Captions.Log.Add(m.Name + ": \"" + Chatter.Text(Look, id) + "\"", "", true, s.clip.length + .8f);
            return s;
        }
        Mate m; Puppet pup; Light torch; public Transform Hand => pup.Hand; Vector3 vel, last; float step;
        public static MateView Create(Mate m) { var p = Art.MakePuppet(Cast.Models[Cast.Clamp(m.Look)]); var v = p.gameObject.AddComponent<MateView>(); v.Look = m.Look; Mouth.Give(p, m); Breath.Give(p.gameObject, m); v.useGUILayout = false; v.m = m; v.pup = p; p.transform.position = v.last = m.Pos; var t = new GameObject("torch"); t.transform.SetParent(p.transform, false); v.torch = Gfx.Torch(t, 26); var c = p.gameObject.AddComponent<CapsuleCollider>(); c.isTrigger = true; c.height = 1.75f; c.center = Vector3.up * .9f; c.radius = .25f; return v; }
        /// <summary>They went down here. The body shows even if they were hiding, and stays put.</summary>
        public void Fall(Vector3 at) { transform.position = last = at; pup.Skin.enabled = true; torch.enabled = false; }
        /// <summary>The gamertag over a friend's head. Walls hide it, and so do closets and death.</summary>
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !m.Alive || m.Hidden || Player.I == null || App.I.NightVision || VanStation.Viewing || Cutscene.Showing) return; var cam = Player.I.Cam; var at = pup.Head.position + Vector3.up * .34f; float d = Vector3.Distance(cam.transform.position, at); if (d > 16 || Physics.Linecast(cam.transform.position, at, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore)) return;
            var q = cam.WorldToScreenPoint(at); if (q.z < .2f) return; float k = Screen.height / 1080f * Mathf.Lerp(1.15f, .7f, d / 16); if (tag == null) tag = new GUIStyle { alignment = TextAnchor.MiddleCenter, font = App.I.Type }; tag.fontSize = Mathf.RoundToInt(26 * k); float a = Mathf.Clamp01((16 - d) / 4) * .9f; var r = new Rect(q.x - 250, Screen.height - q.y - 20, 500, 40);
            tag.normal.textColor = new Color(0, 0, 0, a * .8f); GUI.Label(new Rect(r.x + 2 * k, r.y + 2 * k, r.width, r.height), m.Name, tag); tag.normal.textColor = VoiceChat.I.Talking(m.Id) ? new Color(.62f, 1, .66f, a) : new Color(1, 1, 1, a); GUI.Label(r, m.Name, tag);
        }
        new GUIStyle tag;
    }
}
