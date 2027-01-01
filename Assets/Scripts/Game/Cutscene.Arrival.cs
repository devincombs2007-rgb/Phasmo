using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// The start of a job, three shots: your headlights coming up the lane, the house, and walking up the ramp into the
    /// truck to end exactly where your own eyes are. Somebody is already waiting, if you're looking.
    /// </summary>
    public sealed class ArrivalScene : Cutscene
    {
        /// <summary>Anyone who gets in later than this is joining a job, not arriving at it.</summary>
        public const float Latest = 40;
        const float Drive = 3.4f, House = 2.8f, Ramp = 2.6f, Ground = -.4f;
        static readonly Vector3 Verge = new Vector3(4.75f, Ground, -15.2f);
        /// <summary>Along the front of the building from where the farm has it, and the front window somebody stands in.</summary>
        Vector3 shift, pane; Puppet figure; Light left, right, behind; float crunch, step;

        public static void Play(Match match)
        {
            var s = Begin<ArrivalScene>(match, Drive, House, Ramp);
            s.figure = s.Figure(GhostView.Model); s.left = s.Headlight(); s.right = s.Headlight(); s.behind = s.Glow(LightType.Point, new Color(1, .66f, .34f), 2.2f, 4.5f);
            s.shift = Vector3.right * s.w.FrontShift;
            var front = s.w.House.windows.Where(q => q.axis == "x" && q.z < 1).OrderBy(q => Mathf.Abs(q.x - (2.9f + s.shift.x))).FirstOrDefault(); s.pane = new Vector3(front != null ? front.x : 2.9f + s.shift.x, 0, .45f);
            s.Title = match.Contract != null ? match.Contract.Place : s.w.Map.Name; s.Under = match.Terms.Name + ", " + JobSetup.Name(match.Sky).ToLowerInvariant();
            var van = s.w.Van.position + Vector3.up * 1.2f;
            s.reel.At(0, () => Music.Play("mus_arrival", .25f, true));
            s.reel.At(0, () => s.Sound("engine", Vector3.zero, .55f, 9, .62f, true)).At(2.4f, () => s.Sound("engine", Vector3.zero, .4f, 9, .55f, true))
                .At(2.3f, () => s.Sound("sting", Vector3.zero, .22f, 9, .7f, true))
                .At(Drive + .3f, () => s.Line("arrive1")).At(Drive + House + .2f, () => s.Line("arrive2"))
                .At(Drive, () => s.Sound("creak", Vector3.zero, .35f, 9, .5f, true))                        // brakes
                .At(Drive + .9f, () => s.Sound("whisper4", Vector3.zero, .3f, 9, .85f, true))
                .At(Drive + 2.1f, () => s.Sound("latch", Vector3.zero, .5f, 9, .7f, true))                  // engine off
                .At(Drive + House, () => s.Sound("slam", van, .55f, 16, .8f));
        }

        Light Headlight() { var l = Glow(LightType.Spot, new Color(1, .93f, .78f), 55, 30, true, .8f); l.spotAngle = 52; l.innerSpotAngle = 14; return l; }

        protected override bool Fits(Player p) { var me = m.Me; return me != null && me.Alive && !m.Over && !m.Hunting && App.I.OnPlay; }

        protected override void Frame(Player p, float dt)
        {
            float u = reel.U, t = reel.Time; int shot = reel.Shot;
            // the words come in over the house and are gone before the ramp
            TitleAlpha = Mathf.Min(Reel.Ramp(t, Drive - .6f, Drive), 1 - Reel.Ramp(t, Drive + House - .5f, Drive + House));
            Black = 1 - Reel.Ramp(t, 0, .6f);
            left.enabled = right.enabled = shot == 0; figure.gameObject.SetActive(false); behind.enabled = false;
            if (shot == 0)
            {
                HideTruck();
                var at = shift + Vector3.Lerp(new Vector3(7.25f, 1.2f, -23.5f), new Vector3(7, 1.15f, -17.2f), Reel.Ease(u));
                float rough = Mathf.PerlinNoise(t * 7, .5f) - .5f; at.y += rough * .045f * Prefs.S.Bob;
                LookFrom(at, shift + new Vector3(6.9f, 1.05f, 0), 50, .002f * (1 - u));
                Beam(left, at, -.55f); Beam(right, at, .55f);
                // It is there while the lamps are on it. They stutter once, and it isn't.
                bool stutter = t > 2.2f && t < 2.42f; if (stutter) left.enabled = right.enabled = Mathf.PerlinNoise(t * 40, 3) > .62f;
                if (t > .5f && t < 2.32f) Stand(figure, Verge + shift, Yaw(Verge + shift, at));
                if ((crunch -= dt) <= 0) { crunch = .24f + u * .12f; Sound("step_gravel" + Random.Range(0, 5), Vector3.zero, .34f * (1 - u * .4f), 9, Random.Range(.55f, .7f), true); }
            }
            else if (shot == 1)
            {
                HideTruck();
                var at = shift + Vector3.Lerp(new Vector3(3.4f, .8f, -8.1f), new Vector3(4.05f, .95f, -6.9f), Reel.Ease(u));
                LookFrom(at, shift + Vector3.Lerp(new Vector3(6.2f, 1.3f, 0), new Vector3(5.4f, 1.3f, 0), Reel.Ease(u)), 50);
                // A lamp stutters on behind the front window, with somebody in front of it.
                float into = reel.Into; bool lit = into > .9f && into < 1.75f && (into > 1.15f || Mathf.PerlinNoise(t * 31, 1) > .5f);
                behind.enabled = lit; behind.transform.position = pane + new Vector3(0, 1.9f, 1.1f);
                if (into > .9f && into < 1.75f) Stand(figure, pane, 180);
            }
            else
            {
                ShowTruck();
                var from = w.Van.TransformPoint(new Vector3(0, 1.75f, -4.9f)); var mine = p.transform.position + Vector3.up * World.HeadOut;
                float k = Reel.Ease(u); var at = Vector3.Lerp(from, mine, k); at.y += Mathf.Abs(Mathf.Sin(u * 14)) * .025f * Prefs.S.Bob * (1 - u);
                var turn = Quaternion.Slerp(Quaternion.Euler(3, p.Yaw, 0), p.transform.rotation, k);
                Place(at, turn, Mathf.Lerp(58, Prefs.S.Fov, k), 0);
                if (u < .85f && (step -= dt) <= 0) { step = .46f; Sound("step_porch" + Random.Range(0, 5), at - Vector3.up * 1.4f, .5f, 9, Random.Range(.8f, .95f)); }
            }
        }
        void Beam(Light l, Vector3 eye, float side) { l.transform.position = eye + new Vector3(side, -.35f, .9f); l.transform.rotation = Quaternion.Euler(3, side * 4, 0); }
    }
}
