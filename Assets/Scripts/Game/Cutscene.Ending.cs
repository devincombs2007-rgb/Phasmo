using System.Linq;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>A scene that plays over the results of a job, which wait underneath it.</summary>
    public abstract class EndingScene : Cutscene
    {
        protected const float Ground = -.4f;
        /// <summary>The shots were laid out in front of the farm's door. This moves a point to stand the same way before this map's.</summary>
        protected Vector3 At(float x, float y, float z) => new Vector3(x + w.FrontShift, y, z);
        protected override bool Fits(Player p) => m.Over && App.I.OnResults;
        protected override void Over(bool skipped) { Barks.Hush(); App.I.EndingOver(); }

        /// <summary>One of those who made it says something. Every console picks the same one.</summary>
        protected void Survivor(int turn, string id)
        {
            var alive = m.Mates.Values.Where(q => q.Alive).OrderBy(q => q.Id).ToList(); if (alive.Count == 0) return;
            var q = alive[((GhostView.Seed & 0xffff) + turn) % alive.Count];
            Speak(Cast.Clamp(q.Id == m.MeId ? Prefs.S.Character : q.Look), id, q.Id == m.MeId ? "" : q.Name);
        }

        /// <summary>The job is over. Nobody left standing gets one ending, and everyone else gets the drive away.</summary>
        public static void Play(Match match)
        {
            var me = match.Me; if (me == null) { App.I.EndingOver(); return; }
            int lost = match.Mates.Values.Count(q => !q.Alive);
            if (lost == match.Mates.Count) WipeScene.Begin(match); else DepartureScene.Begin(match, !me.Alive, lost);
        }
    }

    /// <summary>
    /// Driving away. Looking back from the truck, the front door is open and someone is in it; further down the lane,
    /// they've come to the gate. If you're one of those left behind, you watch the tail lights from the porch instead.
    /// </summary>
    public sealed class DepartureScene : EndingScene
    {
        const float First = 3.4f, Second = 2.8f;
        Puppet figure; Light porch, door, tailLeft, tailRight; GameObject bulbLeft, bulbRight; bool left; float crunch;

        internal static void Begin(Match match, bool leftBehind, int lost)
        {
            var s = Begin<DepartureScene>(match, First, Second); s.left = leftBehind;
            s.figure = s.Figure(GhostView.Model); s.door = s.Glow(LightType.Point, new Color(.7f, .8f, 1), .45f, 3.2f);
            s.Title = leftBehind ? "They left without you." : lost == 0 ? "Back to town." : lost == 1 ? "One seat is empty." : "Not everyone made it back.";
            s.FrontDoor(.95f, true);
            s.reel.At(0, () => Music.Play("mus_end_home", .4f));
            s.reel.At(0, () => s.Sound("engine", Vector3.zero, .55f, 9, .6f, true)).At(1.9f, () => s.Sound("engine", Vector3.zero, leftBehind ? .25f : .4f, 9, .7f, true));
            if (leftBehind)
            {
                s.tailLeft = s.Glow(LightType.Point, new Color(1, .08f, .05f), 1.4f, 5); s.tailRight = s.Glow(LightType.Point, new Color(1, .08f, .05f), 1.4f, 5); s.bulbLeft = s.Bulb("led_red", .09f); s.bulbRight = s.Bulb("led_red", .09f);
                s.porch = s.Glow(LightType.Point, new Color(.75f, .84f, 1), .3f, 2.4f);
                s.reel.At(First + .2f, () => s.Sound("breath", Vector3.zero, .55f, 9, .8f, true)).At(First + 1.1f, () => s.Sound("sting", Vector3.zero, .7f, 9, .75f, true))
                    .At(First + 2, () => Loud("scream", Vector3.zero, .85f, 9, 1.05f))
                    .At(.5f, () => s.Line((GhostView.Seed & 1) == 0 ? "left" : "left2", 1));
            }
            else
            {
                // Someone says it for the truck; if there is room for it, someone answers.
                int pick = (GhostView.Seed >> 1 & 0xffff) % 3; int living = match.Mates.Values.Count(q => q.Alive);
                s.reel.At(.9f, () => s.Survivor(0, lost > 0 ? pick == 0 ? "leave" : "mourn1" : pick == 0 ? "leave" : pick == 1 ? "home1" : "home2"));
                if (living > 1) s.reel.At(First + .35f, () => s.Survivor(1, lost > 0 || pick != 1 ? "home2" : "leave"));
            }
            if (!leftBehind) s.reel.At(1.2f, () => s.Sound("sting", Vector3.zero, .35f, 9, .65f, true)).At(First + 1.55f, () => { s.Sound("cry", Vector3.zero, .6f, 9, .7f, true); s.Sound("slam", Vector3.zero, .35f, 9, .6f, true); });
        }

        protected override void Frame(Player p, float dt)
        {
            float u = reel.U, t = reel.Time, into = reel.Into; int shot = reel.Shot;
            HideTruck();
            Black = Mathf.Max(1 - Reel.Ramp(t, 0, .5f), Reel.Ramp(t, First + Second - .45f, First + Second));
            TitleAlpha = Mathf.Min(Reel.Ramp(t, .5f, 1.1f), 1 - Reel.Ramp(t, First - .5f, First));
            if ((crunch -= dt) <= 0 && t < First + 1.5f) { crunch = .3f; Sound("step_gravel" + Random.Range(0, 5), Vector3.zero, left ? .3f * (1 - Reel.Ramp(t, 0, 4)) : .34f, 9, Random.Range(.55f, .7f), true); }
            figure.gameObject.SetActive(false); door.enabled = false;
            if (left) Behind(shot, u, t, into); else Away(shot, u, t, into);
        }

        void Away(int shot, float u, float t, float into)
        {
            var rattle = new Vector3(0, (Mathf.PerlinNoise(t * 8, .3f) - .5f) * .05f * Prefs.S.Bob, 0);
            if (shot == 0)
            {
                var at = Vector3.Lerp(At(7.6f, 1.3f, -5.4f), At(7, 1.5f, -11.3f), u * u * .6f + u * .4f);
                LookFrom(at + rattle, At(7, 1.2f, 0), Mathf.Lerp(58, 52, u), .002f);
                if (t > 1.2f) { var feet = At(7, 0, .3f); Stand(figure, feet, Yaw(feet, at)); door.enabled = true; door.transform.position = At(7, 2.1f, -.35f); }
            }
            else
            {
                var at = Vector3.Lerp(At(6.9f, 1.55f, -15.8f), At(6.85f, 1.7f, -20.5f), u);
                LookFrom(at + rattle, At(7, 1.1f, -4), 54, .002f);
                // On the lane. Then, between one bump and the next, at the gate.
                bool near = into > 1.55f; var feet = At(7, Ground, near ? -12.2f : -5.8f);
                if (into < 1.45f || near) { Stand(figure, feet, 180); if (near) figure.Play("kill", .02f); door.enabled = true; door.transform.position = feet + new Vector3(.2f, 2.3f, -.7f); }
            }
        }

        void Behind(int shot, float u, float t, float into)
        {
            // the truck, going
            float gone = Mathf.Clamp01(t / (First + .8f)); gone = gone * gone * .5f + gone * .5f; var tail = At(7.1f, .35f, Mathf.Lerp(-6.5f, -26, gone));
            tailLeft.enabled = tailRight.enabled = true; bulbLeft.SetActive(true); bulbRight.SetActive(true);
            tailLeft.transform.position = bulbLeft.transform.position = tail - Vector3.right * .55f; tailRight.transform.position = bulbRight.transform.position = tail + Vector3.right * .55f;
            porch.enabled = false;
            var stood = At(6.15f, 1.55f, -1.55f);
            if (shot == 0) { LookFrom(Vector3.Lerp(At(6.1f, 1.55f, -.9f), stood, Reel.Ease(u)), Vector3.Lerp(At(7.3f, .9f, -12), At(7.2f, .7f, -22), u), 60); return; }
            // You turn round.
            var beside = At(6.9f, 0, -.45f); float turn = Reel.Ease(Reel.Ramp(into, .15f, 1.25f)), close = Reel.Ramp(into, 1.95f, 2.1f);
            float a = Yaw(stood, At(7.2f, .7f, -22)), b = Yaw(stood, beside + Vector3.up * 1.4f);
            var feet = Vector3.Lerp(beside, At(6.4f, 0, -1.15f), close);
            Place(stood, Quaternion.Euler(Mathf.Lerp(2, 6, turn), a + Mathf.DeltaAngle(a, b) * turn, 0), 60, .002f + close * .012f);
            Stand(figure, feet, Yaw(feet, stood)); if (into > 1.9f) figure.Play("kill", .05f);
            porch.enabled = true; porch.transform.position = Vector3.Lerp(stood, feet, .6f) + Vector3.up * .2f;
        }
    }

    /// <summary>
    /// Nobody is left to drive. The radio calling an empty truck, something walking up a dark hallway, and the house
    /// shutting its own door.
    /// </summary>
    public sealed class WipeScene : EndingScene
    {
        const float Truck = 2.6f, Hall = 3.1f, Outside = 2.4f;
        Puppet figure; Light lamp, glow; int hallLamp = -1; bool shut, dark; /* how far back the building's way in runs, against the farm's hall */ float deep = 1;

        internal static void Begin(Match match)
        {
            var s = Begin<WipeScene>(match, Truck, Hall, Outside);
            s.figure = s.Figure(GhostView.Model); s.lamp = s.Glow(LightType.Point, new Color(1, .87f, .68f), .8f, 4); s.glow = s.Glow(LightType.Point, new Color(.75f, .84f, 1), .3f, 3);
            var hall = string.IsNullOrEmpty(s.w.House.hallRoom) ? "Hallway" : s.w.House.hallRoom; if (s.w.House.hallCam > 0) s.deep = s.w.House.hallCam / 9.9f;
            for (int i = 0; i < s.w.Lights.Count; i++) if (s.w.Lights[i].Def.room == hall) s.hallLamp = i;
            var fuse = new Vector3(s.w.House.fuseX, 1.5f, s.w.House.fuseZ);
            s.reel.At(0, () => Music.Play("mus_end_lost", .35f))
                .At(0, () => s.Sound("static", Vector3.zero, .4f, 9, 1, true))
                .At(.7f, () =>
                {
                    var call = (GhostView.Seed & 1) == 0 ? "radio" : "radio2";
                    if (Prefs.S.HisVoice) s.Line(call); else Captions.Log.Add("Radio: \"" + Chatter.Text(call) + "\"", "", true, 2.2f);
                })
                .At(Truck, () => { s.Hallway(); s.Sound("ghoststep0", Vector3.zero, .7f, 9, .7f, true); })
                .At(Truck + 1.1f, () => { s.Sound("breaker", Vector3.zero, .8f, 9, 1, true); s.Sound("ghoststep1", Vector3.zero, .8f, 9, .7f, true); })
                .At(Truck + 2.05f, () => { s.Sound("breaker", Vector3.zero, .8f, 9, .85f, true); s.Sound("riser", Vector3.zero, .5f, 9, 1.3f, true); })
                .At(Truck + 2.4f, () => Loud("scream", Vector3.zero, .9f, 9, .75f))
                .At(Truck + Hall, () => s.FrontDoor(.95f, true))
                .At(Truck + Hall + .9f, () => { s.shut = true; s.FrontDoor(0, false); s.Sound("slam", s.At(7, 1.2f, 0), 1, 30, .8f); })
                .At(Truck + Hall + 1.35f, () => { s.dark = true; s.SetPower(false); s.Sound("breaker", fuse, 1, 40, .7f); });
        }

        void Hallway()
        {
            SetPower(true); FrontDoor(0, true);
            for (int i = 0; i < w.Lights.Count; i++) SetLamp(i, i == hallLamp);
        }

        protected override void Frame(Player p, float dt)
        {
            float u = reel.U, t = reel.Time, into = reel.Into; int shot = reel.Shot;
            figure.gameObject.SetActive(false); lamp.enabled = false; glow.enabled = false;
            Black = Mathf.Max(1 - Reel.Ramp(t, 0, .7f), Reel.Ramp(t, Truck + Hall + Outside - .6f, Truck + Hall + Outside));
            Title = "Nobody drove home."; TitleAlpha = Reel.Ramp(t, Truck + Hall + .7f, Truck + Hall + 1.3f);
            if (hallLamp >= 0) w.Lights[hallLamp].Flicker = 0;
            if (shot == 0)
            {
                ShowTruck(); var v = w.Van;
                LookFrom(v.TransformPoint(Vector3.Lerp(new Vector3(.25f, 2.15f, -1.7f), new Vector3(.1f, 2.05f, -.4f), Reel.Ease(u))), v.TransformPoint(new Vector3(-.35f, 1.87f, 2.2f)), Mathf.Lerp(58, 52, u));
                lamp.enabled = Mathf.PerlinNoise(t * 13, 2) > .42f; lamp.transform.position = v.TransformPoint(new Vector3(0, 2.6f, .6f));
            }
            else if (shot == 1)
            {
                var at = Vector3.Lerp(At(7, 1.55f, 9.9f * deep), At(7, 1.5f, 8.6f * deep), u);
                // Each time the lamp comes back it is closer.
                bool off = into > 1.1f && into < 1.35f || into > 2.05f && into < 2.3f;
                float z = (into < 1.2f ? 1.4f : into < 2.15f ? 4.6f : 7.4f) * deep;
                var feet = At(7, 0, z); LookFrom(at, At(7, into < 2.15f ? 1.3f : 1.45f, 0), 55, into > 2.3f ? .012f : 0);
                if (hallLamp >= 0) w.Lights[hallLamp].On = !off;
                if (!off) { Stand(figure, feet, 0); if (into > 2.15f) figure.Play("kill", .05f); glow.enabled = true; glow.transform.position = feet + new Vector3(.3f, 2.2f, .5f); }
                if (into > Hall - .25f) Black = 1;
            }
            else
            {
                LookFrom(Vector3.Lerp(At(6.6f, .9f, -8.8f), At(6.5f, 1.1f, -10.6f), Reel.Ease(u)), At(7, 1.4f, 0), 52);
                if (!shut) Stand(figure, At(7, 0, .45f), 180);
                lamp.enabled = !shut && !dark; lamp.transform.position = At(7, 2.1f, 1.2f);
            }
        }
    }
}
