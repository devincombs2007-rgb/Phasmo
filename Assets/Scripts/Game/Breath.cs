using UnityEngine;

namespace Phasmo
{
    /// <summary>Your breath on a cold night: a little cloud in front of each face that everyone can see, and a soft
    /// sound to go with it. Each console works it out from its own thermometer reading of that spot, so nothing
    /// extra goes over the network. Thicker below freezing, which makes it a clue.</summary>
    public class Breath : MonoBehaviour
    {
        /// <summary>Degrees C under which it starts to show.</summary>
        public const float Shows = 5;
        const float Life = 1.8f; const int Puffs = 7;
        static Texture2D soft;
        Mate m; bool own; float wait = 1.5f, age = Life, strength, size; int breaths;
        GameObject cloud; Mesh mesh; Material mat; Vector3[] verts; Vector3 from, ahead, last; Color tint;

        /// <summary>"mate" is null for your own breath, which comes from your own camera.</summary>
        public static Breath Give(GameObject on, Mate mate) { var b = on.AddComponent<Breath>(); b.m = mate; b.own = mate == null; b.wait = Random.Range(.5f, 3); b.last = on.transform.position; return b; }

        /// <summary>How much of a cloud air this cold makes: nothing at 5 degrees, faint indoors with the power off, heavy below zero.</summary>
        public static float Thickness(float degrees) => degrees >= Shows ? 0 : Mathf.Clamp01((Shows - degrees) / 8) * .75f + (degrees < 0 ? .25f : 0);

        void Update()
        {
            var match = Match.I; if (match == null) return;
            float dt = Time.deltaTime; age += dt; if (age < Life) Draw(); else if (cloud) cloud.SetActive(false);
            var me = Player.I; if (me == null) return;
            var face = own ? me.Cam.transform : transform; Vector3 head = own ? face.position : face.position + Vector3.up * 1.58f;
            float pace = dt > 0 ? (face.position - last).magnitude / dt : 0; last = face.position;
            if ((wait -= dt) > 0) return;
            wait = (match.Hunting ? 1.9f : pace > 2.4f ? 2.2f : 4) * Random.Range(.88f, 1.15f);
            bool alive = own ? !me.Dead : m.Alive && !m.Hidden;
            if (!alive || match.Ghost == null || Cutscene.Showing || VanStation.Viewing || Skies.InVan(World.I, head)) return;
            strength = Thickness(match.Ghost.Temperature(head)); if (strength <= 0) return;
            Exhale(match, me, head, face.forward);
        }

        void Exhale(Match match, Player me, Vector3 head, Vector3 forward)
        {
            forward.y *= .35f; ahead = forward.normalized;
            // Your own starts lower and fainter, so it drifts up from under your chin and never fogs the view.
            from = head + ahead * (own ? .36f : .16f) - Vector3.up * (own ? .2f : .09f); size = own ? .7f : 1; age = 0; breaths++;
            if (!match.Hunting && Art.Has("exhale0"))   // in a hunt there is nothing to hear but the ghost
            {
                int look = own ? (match.Mates.TryGetValue(match.MeId, out var mine) ? mine.Look : 0) : m.Look;
                float high = look == 1 || look == 3 ? 1.14f : 1;
                var s = Art.Play("exhale" + breaths % 3, from, own ? .12f : .25f, 4, high * Random.Range(.95f, 1.05f));
                if (s) s.transform.SetParent(transform, true);
            }
            Light(me, head);
        }

        /// <summary>It is only as bright as the light that falls on it, so it never glows in a black room.</summary>
        void Light(Player me, Vector3 head)
        {
            if (cloud == null && !Make()) return;
            var w = World.I; var room = w.House.RoomAt(head.x, head.z);
            bool outside = w.House.Above(head.x, head.y, head.z) || room == null;
            float lit = outside ? .2f : w.Lit(room) ? .42f : .07f;
            if (own) { if (me.TorchOn) lit = Mathf.Max(lit, .24f); }
            else
            {
                var to = from - me.Head;
                if (me.TorchOn && to.magnitude < 9 && Vector3.Dot(to.normalized, me.Cam.transform.forward) > .82f) lit = Mathf.Max(lit, .5f);
                else lit = Mathf.Max(lit, .16f);
            }
            tint = new Color(lit * .9f, lit * .95f, lit, 0);
            cloud.SetActive(true); Draw();
        }

        void Draw()
        {
            if (cloud == null || !cloud.activeSelf) return;
            var me = Player.I; if (me == null) return;
            var eye = me.Cam.transform; float t = age / Life;
            var c = tint; c.a = strength * (own ? .22f : .55f) * Mathf.Clamp01(age / .18f) * (1 - t) * (1 - t); mat.SetColor("_UnlitColor", c);
            var right = eye.right; var up = eye.up;
            for (int i = 0; i < Puffs; i++)
            {
                float k = (i + 1f) / Puffs, turn = (i * 2.4f) + breaths;
                // Each puff runs out ahead, slows, swells and lifts as the warm air in it rises.
                var p = from + ahead * (.34f * k * (1 - Mathf.Exp(-age * 2.6f)) * size) + Vector3.up * (age * age * .045f * k)
                      + right * (Mathf.Sin(turn) * .05f * t * size) + up * (Mathf.Cos(turn) * .035f * t * size);
                float half = (.018f + .085f * Mathf.Sqrt(t) * (.4f + k * .6f)) * size;
                int v = i * 4; verts[v] = p - right * half - up * half; verts[v + 1] = p + right * half - up * half; verts[v + 2] = p + right * half + up * half; verts[v + 3] = p - right * half + up * half;
            }
            mesh.vertices = verts; mesh.bounds = new Bounds(from, Vector3.one * 3);
        }

        bool Make()
        {
            var source = Art.Mat("fx_breath"); if (source == null) return false;
            if (soft == null) soft = Soft();
            verts = new Vector3[Puffs * 4]; var uv = new Vector2[Puffs * 4]; var tris = new int[Puffs * 6];
            for (int i = 0; i < Puffs; i++)
            {
                int v = i * 4, t = i * 6; uv[v] = new Vector2(0, 0); uv[v + 1] = new Vector2(1, 0); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(0, 1);
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2; tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "breath" }; mesh.MarkDynamic(); mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris;
            mat = new Material(source); mat.SetTexture("_UnlitColorMap", soft);
            // The cloud stays where it was breathed, so it hangs in the world and not on the face.
            cloud = new GameObject("breath"); cloud.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = cloud.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cloud.SetActive(false);
            return true;
        }

        /// <summary>A round wisp, dense in the middle and ragged toward the edge, drawn here so there is no file for it.</summary>
        static Texture2D Soft()
        {
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ragged = .65f + .7f * Mathf.PerlinNoise(x * .11f, y * .11f);
                    float a = Mathf.Clamp01(1 - d); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a * a * ragged)));
                }
            t.Apply(); return t;
        }

        void OnDestroy() { if (cloud) Destroy(cloud); if (mesh) Destroy(mesh); if (mat) Destroy(mat); }
    }
}
