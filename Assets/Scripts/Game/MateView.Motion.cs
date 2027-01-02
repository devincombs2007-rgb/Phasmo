using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// How a teammate moves: walking, running or creeping at the pace their feet are really going, hips turned into a
    /// sidestep, a chest and head that lead the body round, the right arm up only when there's something in it.
    /// All of it comes from the position, heading and stance already sent, so it looks alike on every console.
    /// </summary>
    public partial class MateView
    {
        float aimYaw, aimPitch, bodyYaw, twist, still, since; bool posed, backwards, running, turning, fallen, wasOn, wasSpent; int carriedId = -1; Item carried; Transform knuckle;

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            if (!posed) { posed = true; aimYaw = bodyYaw = m.Yaw; aimPitch = m.Pitch; knuckle = Bone(transform, "R Finger2"); pup.Posed = Carry; }
            if (!m.Alive) { Collapse(); return; }
            fallen = false;
            var goal = m.Pos; transform.position = (goal - transform.position).sqrMagnitude > 16 ? goal : Vector3.Lerp(transform.position, goal, 1 - Mathf.Exp(-dt * 14));
            var moved = transform.position - last; last = transform.position; moved.y = 0; if (moved.sqrMagnitude > 1) moved = Vector3.zero;
            vel = Vector3.Lerp(vel, moved / dt, 1 - Mathf.Exp(-dt * 9)); float s = new Vector2(vel.x, vel.z).magnitude;
            aimYaw = Mathf.LerpAngle(aimYaw, m.Yaw, 1 - Mathf.Exp(-dt * 16)); aimPitch = Mathf.Lerp(aimPitch, m.Pitch, 1 - Mathf.Exp(-dt * 12));
            bool going = s > (m.Crouch ? .18f : .25f); float want = 0;
            if (going)
            {
                // Which way the feet are going, against which way they're looking.
                float way = Mathf.DeltaAngle(aimYaw, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg);
                backwards = Mathf.Abs(way) > (backwards ? 80 : 105);
                if (backwards) way = Mathf.DeltaAngle(180, way);
                want = Mathf.Clamp(way, -70, 70);
                bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, aimYaw, dt * 420); turning = false; still = 0;
            }
            else
            {
                // Standing, the eyes go first; the feet only shuffle round once the neck has had enough.
                float off = Mathf.DeltaAngle(bodyYaw, aimYaw); if (Mathf.Abs(off) > 55) turning = true;
                if (turning) { bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, aimYaw, dt * (130 + Mathf.Abs(off) * 2)); if (Mathf.Abs(Mathf.DeltaAngle(bodyYaw, aimYaw)) < 4) turning = false; }
                backwards = false; still = turning || Mathf.Abs(off) > 12 ? 0 : still + dt;
            }
            if (!pup.enabled) { bodyYaw = aimYaw; turning = false; }                    // something else is posing them (a jump shot): square to where they look
            transform.rotation = Quaternion.Euler(0, bodyYaw, 0);
            twist = Mathf.MoveTowards(twist, want, dt * 360); pup.Twist = twist;

            running = going && !m.Crouch && Gaits.Running(running, s, 2.3f);
            string clip = going ? m.Crouch ? "sneak" : running ? "run" : "walk" : m.Crouch ? "crouch" : turning ? "turn" : "idle";
            // Stand about long enough and you have a look round.
            bool looking = clip == "idle" && (pup.Playing == "look" ? pup.At < pup.Length("look") - .25f : still > 11 + m.Id * 2.3f);
            if (looking) { if (pup.Playing != "look") still = 0; clip = "look"; }
            pup.Play(clip, clip == "crouch" || clip == "sneak" ? .25f : .2f);
            float stride = pup.Stride(clip); pup.Speed = going && stride > 0 ? Mathf.Clamp(s / stride, .3f, 2.2f) * (backwards ? -1 : 1) : 1;
            pup.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, aimYaw), -75, 75), Mathf.Clamp(aimPitch * .65f, -40, 45));

            Hands();
            pup.Skin.enabled = !m.Hidden; torch.enabled = m.Torch && !m.Hidden; torch.transform.position = pup.Head.position + transform.forward * .16f; torch.transform.rotation = Quaternion.Euler(aimPitch, aimYaw, 0);
            Uncanny();

            // A step sounds as the foot lands.
            since += dt; bool landed;
            if (pup.enabled) { int foot = going ? (int)(pup.Phase * 2) : -1; landed = foot >= 0 && foot != (int)step && since > .2f; step = foot; }
            else { step += s * dt; landed = step > (s > 2.4f ? 1.15f : .8f); if (landed) step = 0; }
            if (landed) { since = 0; Art.Play(Homestead.Step(transform.position), transform.position, m.Crouch ? .08f : running ? .6f : .32f, 9, Random.Range(.9f, 1.1f)); }
        }

        /// <summary>What is in their hand, how they hold it, and the little push when they work it.</summary>
        void Hands()
        {
            var game = Match.I; Item now = null;
            if (game != null && game.Running && m.Held >= 0 && m.Held < game.Items.Count && game.Items[m.Held].Holder == m.Id) now = game.Items[m.Held];
            if (now != null && now.Id == carriedId && (now.On != wasOn || now.Spent != wasSpent)) pup.Poke();
            carried = now; carriedId = now?.Id ?? -1; if (now != null) { wasOn = now.On; wasSpent = now.Spent; }
            pup.Hold(now == null || m.Hidden ? null : HoldFor(now.Kind));
        }
        static string HoldFor(Gear kind)
        {
            switch (kind)
            {
                case Gear.Camcorder: case Gear.Photo: return "holdcam";
                case Gear.Book: return "holdbook";
                case Gear.Candle: case Gear.Ward: case Gear.Smoke: case Gear.Lighter: case Gear.Plumb: return "holdhigh";
                case Gear.Tripod: case Gear.Salt: return "holdside";
                default: return "hold";
            }
        }
        /// <summary>Runs after the body is posed, so the thing sits in the fingers and not where they were a frame ago.</summary>
        void Carry()
        {
            if (carried == null || !m.Alive || carried.Holder != m.Id || carried.View == null) return;
            var item = carried.View; var palm = knuckle != null ? Vector3.Lerp(pup.Hand.position, knuckle.position, .8f) : pup.Hand.position;
            item.HoldPose(out _, out var tilt); bool aimed = carried.Kind == Gear.Uv || carried.Kind == Gear.Camcorder || carried.Kind == Gear.Photo;   // these point where the eyes do
            var turn = Quaternion.Euler(aimPitch * (aimed ? 1 : .3f), bodyYaw + pup.Look.x * (aimed ? 1 : .2f), 0) * tilt;
            item.transform.rotation = turn; item.transform.position = palm - turn * item.Grip;
        }

        /// <summary>Down once, away from whatever did it if there's room, and stays down.</summary>
        void Collapse()
        {
            torch.enabled = false; if (eyeL) { eyeL.SetActive(false); eyeR.SetActive(false); } pup.Look = Vector2.zero; pup.Twist = 0; pup.Hold(null); carried = null; carriedId = -1;
            if (fallen) return; fallen = true; pup.Speed = 1;
            var ghost = Match.I != null ? Match.I.Ghost : null;
            if (ghost != null) { var to = ghost.transform.position - transform.position; if (to.x * to.x + to.z * to.z > .01f) transform.rotation = Quaternion.Euler(0, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0); }
            var chest = transform.position + Vector3.up * .5f; int solid = 1 << World.SolidLayer;
            bool behind = Physics.Raycast(chest, -transform.forward, 1.4f, solid), ahead = Physics.Raycast(chest, transform.forward, 1.4f, solid);
            pup.Play(behind && !ahead ? "diefront" : "die", .18f, true);
            if (behind && ahead) transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + 90, 0);      // a tight spot: fall along it
        }
        static Transform Bone(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++) { var found = Bone(root.GetChild(i), name); if (found != null) return found; }
            return null;
        }
    }
}
