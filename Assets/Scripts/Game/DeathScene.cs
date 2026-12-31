using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>The last thing you see: it takes hold of your eyes and brings its face to yours. Then black.</summary>
    public class DeathScene : MonoBehaviour
    {
        public const float Length = 1.45f;
        static DeathScene now; public static bool Playing => now;
        Puppet face; Light under; float t, yaw, size;

        public static void Play(Vector3 killer, string model, float size)
        {
            var p = Player.I; if (p == null) return; if (now) Destroy(now.gameObject);
            var s = now = new GameObject("death scene").AddComponent<DeathScene>(); var d = killer - p.transform.position; s.yaw = d.x * d.x + d.z * d.z < .001f ? p.Yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; s.size = size;
            s.face = Art.MakePuppet(model); s.face.transform.SetParent(s.transform, false); s.face.transform.localScale = Vector3.one * size; s.face.Play("kill", 0, true); s.face.transform.position = p.transform.position - Vector3.up * 30;
            var l = new GameObject("under light"); l.transform.SetParent(s.transform, false); s.under = Gfx.Lamp(l, LightType.Point, new Color(.78f, .86f, 1), .16f, 1.5f, false, .05f, 0);
        }
        void LateUpdate()
        {
            var p = Player.I; var m = Match.I; t += Time.deltaTime; if (p == null || !p.Dead || m == null || !m.Running || t > Length) { Destroy(gameObject); return; }
            var cam = p.Cam.transform; float turn = Mathf.SmoothStep(0, 1, t / .16f); cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.Euler(2, yaw, Mathf.Sin(t * 31) * 2.5f), turn);
            var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var eye = cam.position;
            // It holds off for a breath, then all at once it is against your face.
            float near = Mathf.Lerp(.82f, .52f, Mathf.Clamp01(t / .75f)); if (t > .75f) near = Mathf.Lerp(.52f, .24f, Mathf.Clamp01((t - .75f) / .14f));
            if (Physics.Raycast(eye, ahead, out var wall, near + .2f, 1 << World.SolidLayer)) near = Mathf.Max(.2f, Vector3.Distance(eye, wall.point) - .2f);   // never behind a wall
            face.transform.rotation = Quaternion.Euler(0, yaw + 180, Mathf.PerlinNoise(t * 23, 5) * 10 - 5); if (face.Head) face.transform.position += eye + ahead * near - Vector3.up * .07f * size - face.Head.position;
            float shake = t > .75f ? .014f : .004f; cam.position = eye + Random.insideUnitSphere * shake;
            under.transform.position = eye + ahead * (near * .45f) - Vector3.up * .28f; Gfx.Power(under, Mathf.PerlinNoise(t * 19, 1) > .34f ? .16f : .01f);
        }
        void OnDestroy() { if (now == this) now = null; }
    }
}
