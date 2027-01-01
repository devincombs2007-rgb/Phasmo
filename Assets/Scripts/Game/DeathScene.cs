using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// The last thing you see. It takes hold of you, you go down on your back, the lights give out, and it comes down
    /// the length of you on its hands while you're dragged. Then its face. Black, and your own heart slowing until it
    /// doesn't. Only the one it happened to sees any of this.
    /// </summary>
    public sealed class DeathScene : Cutscene
    {
        /// <summary>How long it has your eyes.</summary>
        public const float Length = 2.6f;
        const float Down = .7f, Lunge = 2.05f;
        static readonly float[] Beats = { .5f, 1.4f, 2.7f };
        Puppet face; Light under; Vector3 feet; float yaw, size, room, after; int beat; bool swapped;

        public static bool Playing => Current is DeathScene;
        public override bool Bars => false;

        public static void Play(Vector3 killer, string model, float size)
        {
            var p = Player.I; var m = Match.I; if (p == null || m == null) return;
            var s = Begin<DeathScene>(m, Length); s.size = size; s.feet = p.transform.position;
            var d = killer - s.feet; s.yaw = d.x * d.x + d.z * d.z < .001f ? p.Yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            // How far there is to be dragged before a wall is in the way.
            s.room = .6f; if (Physics.Raycast(s.feet + Vector3.up * .3f, -s.Ahead, out var wall, .9f, 1 << World.SolidLayer)) s.room = Mathf.Max(0, wall.distance - .3f);
            s.face = s.Figure(model, size); s.face.gameObject.SetActive(true); s.face.Play("kill", 0, true); s.face.transform.position = s.feet - Vector3.up * 30;
            s.under = s.Glow(LightType.Point, new Color(.78f, .86f, 1), .16f, 2.2f, false, 0); s.under.enabled = true;
            if (World.I) { World.I.Hush = 0; World.I.Flicker(s.feet, 14, 5); }   // every other sound and light lets go
            s.reel.At(.12f, () => s.Line("death", 1)).At(Down, () => { Loud("thud", Vector3.zero, 1, 9, .72f); Pad.Rumble(.9f, .4f, .25f); })
                .At(1.05f, () => Loud("breath", Vector3.zero, .7f, 9, .6f))
                .At(1.5f, () => s.Sound("creak", Vector3.zero, .6f, 9, .45f, true))
                .At(Lunge, () => { Loud("scream", Vector3.zero, 1, 9, .82f); Pad.Rumble(1, 1, .5f); });
        }

        Vector3 Ahead => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        protected override bool Fits(Player p) => p.Dead && !m.Over;

        protected override void Frame(Player p, float dt)
        {
            float t = reel.Time, fall = Reel.Ramp(t, .08f, Down), over = Reel.Ramp(t, Down, Lunge), lunge = Reel.Ramp(t, Lunge, Lunge + .09f);
            var ahead = Ahead;
            // Knocked off your feet, then hauled backwards along the floor.
            var eye = Vector3.Lerp(feet + Vector3.up * 1.6f, feet + Vector3.up * .28f - ahead * Mathf.Min(.25f, room), fall * fall) - ahead * (Reel.Ease(over) * Mathf.Max(0, room - .25f));
            float rise = Mathf.Lerp(1, 50, Reel.Ease(fall));
            float far = t < Down ? Mathf.Lerp(.95f, 1.15f, fall) : t < Lunge ? Mathf.Lerp(1.15f, .62f, Reel.Ease(over)) : Mathf.Lerp(.62f, .26f, lunge);
            var toward = Quaternion.Euler(-rise, yaw, 0) * Vector3.forward;
            if (Physics.Raycast(eye, toward, out var wall, far + .2f, 1 << World.SolidLayer)) far = Mathf.Max(.22f, wall.distance - .2f);   // never behind a wall
            var head = eye + toward * far;
            // Upright and reaching as it takes hold of you; down on all fours once you're on the floor.
            if (t > Down * .8f && !swapped) { swapped = true; face.Play(face.Has("crawl") ? "crawl" : "roar", .25f, true); }
            face.Speed = t < Down ? 1.3f : t < Lunge ? .45f : 2.2f;
            float twist = (Mathf.PerlinNoise(t * 23, 5) - .5f) * (t > Lunge ? 18 : 6);
            face.transform.rotation = Quaternion.Euler(t < Down ? 30 * fall : Mathf.Lerp(30, 52, over), yaw + 180, twist);
            if (face.Head) face.transform.position += head - Vector3.up * .05f * size - face.Head.position;
            float roll = 20 * Reel.Ease(fall) + Mathf.Sin(t * 31) * (t > Lunge ? 3.5f : .6f);
            Place(eye, Quaternion.Euler(-rise + 2, yaw, roll), Mathf.Lerp(Prefs.S.Fov, 66, fall), t > Lunge ? .016f : t > Down && t < Down + .15f ? .03f : .002f);
            under.transform.position = eye + toward * (far * .45f) - Vector3.up * .18f;
            Gfx.Power(under, Mathf.PerlinNoise(t * 19, 1) > (t > Lunge ? .5f : .34f) ? .18f : .008f);
        }

        protected override bool Lingers => true;
        /// <summary>In the dark: three beats, further apart and fainter.</summary>
        protected override bool Linger(Player p, float dt)
        {
            after += dt;
            if (beat < Beats.Length && after >= Beats[beat]) { Mix.Warning = true; Art.Play("heart", p.Head, .8f - beat * .22f, 4, .85f - beat * .12f, true); Mix.Warning = false; beat++; }
            return beat < Beats.Length;
        }
        protected override void Over(bool skipped) => App.I.DeathOver(skipped);
    }
}
