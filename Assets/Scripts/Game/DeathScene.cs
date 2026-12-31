using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// The last thing you see: it takes hold of your eyes, holds, then brings its face to yours. Black.
    /// Then your own heart, slowing, until it doesn't.
    /// </summary>
    public class DeathScene : MonoBehaviour
    {
        public const float Length = 1.6f, Lunge = .9f;
        static readonly float[] Beats = { 2.1f, 3.0f, 4.3f };
        static DeathScene now; public static bool Playing => now && now.t <= Length;
        Puppet face; Light under; float t, yaw, size; int beat; bool lunged;

        public static void Play(Vector3 killer, string model, float size)
        {
            var p = Player.I; if (p == null) return; if (now) Destroy(now.gameObject);
            var s = now = new GameObject("death scene").AddComponent<DeathScene>(); var d = killer - p.transform.position; s.yaw = d.x * d.x + d.z * d.z < .001f ? p.Yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; s.size = size;
            s.face = Art.MakePuppet(model); s.face.transform.SetParent(s.transform, false); s.face.transform.localScale = Vector3.one * size; s.face.Play("kill", 0, true); s.face.transform.position = p.transform.position - Vector3.up * 30;
            var l = new GameObject("under light"); l.transform.SetParent(s.transform, false); s.under = Gfx.Lamp(l, LightType.Point, new Color(.78f, .86f, 1), .16f, 1.5f, false, .05f, 0);
            if (World.I) { World.I.Hush = 0; World.I.Flicker(p.transform.position, 14, 5); }   // every other sound and light lets go
        }
        void LateUpdate()
        {
            var p = Player.I; var m = Match.I; t += Time.deltaTime; if (p == null || !p.Dead || m == null || !m.Running || m.Over) { Destroy(gameObject); return; }
            if (t > Length) { After(p); return; }
            var cam = p.Cam.transform; float turn = Mathf.SmoothStep(0, 1, t / .16f); cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.Euler(2, yaw, Mathf.Sin(t * 31) * (t > Lunge ? 3.5f : 1)), turn);
            var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var eye = cam.position;
            // It holds off long enough to be looked at, creeping, then all at once it is against your face.
            float near = Mathf.Lerp(.95f, .66f, Mathf.Clamp01(t / Lunge)); if (t > Lunge) near = Mathf.Lerp(.66f, .23f, Mathf.Clamp01((t - Lunge) / .11f));
            if (!lunged && t > Lunge) { lunged = true; Mix.Warning = true; Art.Play("scream", Vector3.zero, 1, 9, .82f, true); Mix.Warning = false; Pad.Rumble(1, 1, .5f); }
            if (Physics.Raycast(eye, ahead, out var wall, near + .2f, 1 << World.SolidLayer)) near = Mathf.Max(.2f, Vector3.Distance(eye, wall.point) - .2f);   // never behind a wall
            face.transform.rotation = Quaternion.Euler(0, yaw + 180, Mathf.PerlinNoise(t * 23, 5) * (t > Lunge ? 16 : 4) - (t > Lunge ? 8 : 2)); if (face.Head) face.transform.position += eye + ahead * near - Vector3.up * .07f * size - face.Head.position;
            float shake = t > Lunge ? .016f : .002f; cam.position = eye + Random.insideUnitSphere * shake;
            under.transform.position = eye + ahead * (near * .45f) - Vector3.up * .28f; Gfx.Power(under, Mathf.PerlinNoise(t * 19, 1) > (t > Lunge ? .5f : .34f) ? .18f : .008f);
        }
        /// <summary>In the dark: three beats, further apart and fainter.</summary>
        void After(Player p)
        {
            if (face) { Destroy(face.gameObject); face = null; Destroy(under.gameObject); }
            if (beat < Beats.Length && t >= Beats[beat]) { Mix.Warning = true; Art.Play("heart", p.Head, .8f - beat * .22f, 4, .85f - beat * .12f, true); Mix.Warning = false; beat++; }
            if (beat >= Beats.Length) Destroy(gameObject);
        }
        void OnDestroy() { if (now == this) now = null; }
    }
}
