using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// The start of a job: your headlights coming up the lane, the house, and walking up the ramp into the truck to end
    /// exactly where your own eyes are. Somebody is already waiting, if you're looking. The crew talk over it. Somebody
    /// who hasn't finished the tutorial tips yet gets the long version, where they brief each other on the job while the
    /// camera shows the shelves, a hiding place and the front door.
    /// </summary>
    public sealed class ArrivalScene : Cutscene
    {
        /// <summary>Anyone who gets in later than this is joining a job, not arriving at it.</summary>
        public const float Latest = 40;
        /// <summary>The long version holds your camera for most of a minute, so only a night that gives you at least this long before it can hunt.</summary>
        public const float BriefingNeeds = 60;
        const float Drive = 3.4f, House = 2.8f, Ramp = 2.6f, Ground = -.4f, Pause = .3f;
        static readonly Vector3 Verge = new Vector3(4.75f, Ground, -15.2f);
        enum View { Lane, Front, Shelves, Closet, Door, Ramp }
        struct Said { public float At, Length; public int Look; public string Id, Name; }

        /// <summary>Along the front of the building from where the farm has it, and the front window somebody stands in.</summary>
        Vector3 shift, pane; Puppet figure; Light left, right, behind; float crunch, step;
        View[] views; float[] starts, lengths; Vector3 closet, closetFront, closetEye, shelf;
        public bool Briefed { get; private set; }

        public static void Play(Match match)
        {
            bool full = PlayerPrefs.GetInt("tutorial", 0) == 0 && match.Known != null && match.Known.Rules.Grace >= BriefingNeeds;
            var crew = match.Mates.Values.OrderBy(q => q.Id).ToList(); int seed = GhostView.Seed & 0xffff;
            var lines = new List<(View view, Said said)>();
            Said Line(int speaker, string id)
            {
                var q = crew[speaker]; int look = Cast.Clamp(q.Id == match.MeId ? Prefs.S.Character : q.Look); var clip = Art.Clip(Cast.Clip(look, id));
                return new Said { Look = look, Id = id, Name = q.Id == match.MeId ? "" : q.Name, Length = clip ? clip.length : 2.4f };
            }
            if (full) foreach (var (shot, id, speaker) in Briefing.Casting(crew.Count, seed % crew.Count)) lines.Add(((View)shot, Line(speaker, id)));
            else
            {
                lines.Add((View.Lane, Line(seed % crew.Count, (seed & 16) == 0 ? "arrive1" : "arrive3")));
                lines.Add((View.Ramp, Line((seed + 1) % crew.Count, (seed & 32) == 0 ? "arrive2" : "arrive4")));
            }

            var views = full ? new[] { View.Lane, View.Front, View.Shelves, View.Closet, View.Door, View.Ramp } : new[] { View.Lane, View.Front, View.Ramp };
            var lengths = new float[views.Length];
            for (int i = 0; i < views.Length; i++)
            {
                float talk = lines.Where(l => l.view == views[i]).Sum(l => l.said.Length + Pause);
                lengths[i] = views[i] == View.Lane ? Drive : views[i] == View.Front ? House : Ramp;
                if (full) lengths[i] = Mathf.Max(lengths[i], talk + (views[i] == View.Lane ? 1.2f : .5f));
                // The short one keeps its shape; only the ramp waits for a long last line.
                else if (views[i] == View.Ramp) lengths[i] = Mathf.Clamp(talk - .3f, Ramp, 4.4f);
            }

            var s = Begin<ArrivalScene>(match, lengths);
            s.Briefed = full; s.views = views; s.lengths = lengths; s.starts = new float[views.Length]; for (int i = 1; i < views.Length; i++) s.starts[i] = s.starts[i - 1] + lengths[i - 1];
            s.figure = s.Figure(GhostView.Model); s.left = s.Headlight(); s.right = s.Headlight(); s.behind = s.Glow(LightType.Point, new Color(1, .66f, .34f), 2.2f, 4.5f);
            s.shift = Vector3.right * s.w.FrontShift;
            var front = s.w.House.windows.Where(q => q.axis == "x" && q.z < 1).OrderBy(q => Mathf.Abs(q.x - (2.9f + s.shift.x))).FirstOrDefault(); s.pane = new Vector3(front != null ? front.x : 2.9f + s.shift.x, 0, .45f);
            if (full) s.Scout(seed);
            s.Title = match.Contract != null ? match.Contract.Place : s.w.Map.Name; s.Under = match.Terms.Name + ", " + JobSetup.Name(match.Sky).ToLowerInvariant();

            float drive = lengths[0], house = lengths[1]; var van = s.w.Van.position + Vector3.up * 1.2f;
            s.reel.At(0, () => Music.Play("mus_arrival", .25f, true));
            s.reel.At(0, () => s.Sound("engine", Vector3.zero, .55f, 9, .62f, true)).At(2.4f, () => s.Sound("engine", Vector3.zero, .4f, 9, .55f, true))
                .At(2.3f, () => s.Sound("sting", Vector3.zero, .22f, 9, .7f, true))
                .At(drive, () => s.Sound("creak", Vector3.zero, .35f, 9, .5f, true))                        // brakes
                .At(drive + .9f, () => s.Sound("whisper4", Vector3.zero, .3f, 9, .85f, true))
                .At(drive + 2.1f, () => s.Sound("latch", Vector3.zero, .5f, 9, .7f, true))                  // engine off
                .At(drive + house, () => s.Sound("slam", van, .55f, 16, .8f));
            for (int i = 0; i < views.Length; i++)
            {
                // The short version's two lines fall where they always have: as the house comes up, and on the ramp.
                float at = full ? s.starts[i] + (views[i] == View.Lane ? 1 : .3f) : views[i] == View.Lane ? drive + .3f : drive + house + .2f;
                foreach (var (view, said) in lines)
                {
                    if (view != views[i]) continue; var line = said; s.reel.At(at, () => s.Speak(line.Look, line.Id, line.Name)); at += line.Length + Pause;
                }
            }
        }

        /// <summary>Picks the things the long version points the camera at.</summary>
        void Scout(int seed)
        {
            var near = m.Items.Where(i => i.View && (i.View.transform.position - w.Van.position).sqrMagnitude < 16).ToList();
            shelf = w.Van.position + Vector3.up * 1.2f; if (near.Count > 0) { var sum = Vector3.zero; foreach (var i in near) sum += i.View.transform.position; shelf = sum / near.Count; }
            var spots = GhostBrain.HideSpots(w.House); if (spots.Length == 0) { closet = closetFront = closetEye = Vector3.zero; return; }
            var h = spots[seed % spots.Length]; closet = w.OnFloor(h.At.x, h.At.z); closetFront = w.OnFloor(h.Front.x, h.Front.z);
            var out_ = closetFront - closet; out_.y = 0; out_.Normalize(); var side = new Vector3(out_.z, 0, -out_.x);
            var eye = m.Known.Nav.Nearest(new P(closet.x + out_.x * 2 + side.x * .9f, closet.z + out_.z * 2 + side.z * .9f)); closetEye = w.OnFloor(eye.x, eye.z);
        }

        Light Headlight() { var l = Glow(LightType.Spot, new Color(1, .93f, .78f), 55, 30, true, .8f); l.spotAngle = 52; l.innerSpotAngle = 14; return l; }

        protected override bool Fits(Player p) { var me = m.Me; return me != null && me.Alive && !m.Over && !m.Hunting && App.I.OnPlay; }
        protected override void Over(bool skipped) => Barks.Hush();

        protected override void Frame(Player p, float dt)
        {
            float u = reel.U, t = reel.Time, into = reel.Into; var view = views[reel.Shot];
            float drive = lengths[0], house = lengths[1];
            // the words come in over the house and are gone before the ramp
            TitleAlpha = Mathf.Min(Reel.Ramp(t, drive - .6f, drive), 1 - Reel.Ramp(t, drive + house - .5f, drive + house));
            Black = 1 - Reel.Ramp(t, 0, .6f);
            left.enabled = right.enabled = view == View.Lane; figure.gameObject.SetActive(false); behind.enabled = false;
            if (view == View.Lane)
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
            else if (view == View.Front)
            {
                HideTruck();
                var at = shift + Vector3.Lerp(new Vector3(3.4f, .8f, -8.1f), new Vector3(4.05f, .95f, -6.9f), Reel.Ease(u));
                LookFrom(at, shift + Vector3.Lerp(new Vector3(6.2f, 1.3f, 0), new Vector3(5.4f, 1.3f, 0), Reel.Ease(u)), 50);
                // A lamp stutters on behind the front window, with somebody in front of it.
                bool lit = into > .9f && into < 1.75f && (into > 1.15f || Mathf.PerlinNoise(t * 31, 1) > .5f);
                behind.enabled = lit; behind.transform.position = pane + new Vector3(0, 1.9f, 1.1f);
                if (into > .9f && into < 1.75f) Stand(figure, pane, 180);
            }
            else if (view == View.Shelves)
            {
                ShowTruck();
                var from = w.Van.TransformPoint(Vector3.Lerp(new Vector3(.5f, 1.95f, -1.5f), new Vector3(-.4f, 1.8f, -1), Reel.Ease(u)));
                LookFrom(from, shelf, 58);
                behind.enabled = true; behind.transform.position = from + Vector3.up * .3f;
            }
            else if (view == View.Closet)
            {
                var from = Vector3.Lerp(closetEye, Vector3.Lerp(closetEye, closetFront, .3f), Reel.Ease(u)) + Vector3.up * 1.55f;
                LookFrom(from, closet + Vector3.up * 1.15f, 60, .001f);
                behind.enabled = Mathf.PerlinNoise(t * 9, 4) > .25f; behind.transform.position = closetFront + Vector3.up * 2.2f;
                // Something stops outside the door, and doesn't move until you look away.
                if (into > lengths[reel.Shot] * .45f && into < lengths[reel.Shot] * .8f) Stand(figure, closetFront, Yaw(closetFront, closet));
            }
            else if (view == View.Door)
            {
                HideTruck();
                var at = shift + Vector3.Lerp(new Vector3(5.9f, 1.4f, -4.6f), new Vector3(6.6f, 1.55f, -2.9f), Reel.Ease(u));
                LookFrom(at, shift + new Vector3(7, 1.35f, 0), 54);
                behind.enabled = true; behind.transform.position = shift + new Vector3(7, 2.25f, -.7f);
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
