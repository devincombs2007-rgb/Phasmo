using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>Walking about the hideout. Nothing here can hurt you, so there's no stamina, flashlight or hiding.</summary>
    public partial class Player
    {
        public float LookPitch => pitch;

        public void Stroll(float dt, bool free, Vector3 home, float heading, float lift, bool rooted, bool standing)
        {
            Dead = false; Hiding = -1; Aim = null; AimItem = null; Pad.Tick();
            var off = transform.position - home;
            if (Mathf.Abs(off.x) > 9 || Mathf.Abs(off.z) > 7 || Mathf.Abs(off.y) > 3) Place(home, heading);      // first frame, or somebody moved us
            if (free) { var l = Pad.Look(1); transform.Rotate(0, l.x * Prefs.S.LookX, 0); pitch = Mathf.Clamp(pitch - l.y * Prefs.S.LookY * (Prefs.S.InvertY ? -1 : 1), -82, 82); }
            if (free && Pad.Crouch) crouch = !crouch; if (standing) crouch = false;       // nobody crouches with a ball in their hands
            var mv = free && !rooted ? Pad.Move : Vector2.zero; if (Prefs.S.RunToggle) { if (free && Pad.RunPress) running = !running; if (mv.y <= .3f) running = false; } bool run = free && (Prefs.S.RunToggle ? running : Pad.Run) && mv.y > .3f && !crouch; float sp = crouch ? .95f : run ? 3.6f : 2;
            body.height = crouch ? 1.05f : 1.7f; body.center = new Vector3(0, body.height / 2 + .02f, 0); fall = body.isGrounded ? -1 : fall - 12 * dt;
            go = Vector3.MoveTowards(go, (transform.right * mv.x + transform.forward * mv.y) * sp, dt * (mv.sqrMagnitude > .01f ? 14 : 18)); body.Move(go * dt + Vector3.up * fall * dt);
            step += new Vector2(body.velocity.x, body.velocity.z).magnitude * dt; if (step > (run ? 1.15f : .78f)) { step = 0; Art.Play("step" + Random.Range(0, 5), transform.position, crouch ? .07f : run ? .4f : .2f, 6, Random.Range(.9f, 1.1f)); }
            height = Mathf.Lerp(height, crouch ? .95f : World.HeadOut, dt * 9);
            Cam.transform.localPosition = new Vector3(0, height + lift, 0); Cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            Torch.enabled = false; glove.SetActive(false);
        }
        public float Pace { get { var v = body.velocity; return new Vector2(v.x, v.z).magnitude; } }
        public bool Crouching => crouch;
    }
}
