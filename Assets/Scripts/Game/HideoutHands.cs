using UnityEngine;
namespace Phasmo
{
    /// <summary>
    /// Your own arms, as the camera sees them. Friends see the shot exactly as it was captured; seen from inside your own head
    /// it would be out of sight at the waist and then fill the screen, so while you hold or shoot the arms are carried
    /// where the ball can be watched up past the right of the rim to the release. A dribble at your hip would be out of
    /// sight too, so it is carried up into the bottom of the view, and settles onto the real floor as you look down at it.
    /// </summary>
    public sealed partial class Hideout
    {
        float armsView, armsGone, armsAside, dribbleView, lift;
        string dribbled = "dribble";
        /// <summary>The shoulders seen from the ball through the shot (seconds, right, up, forward), from shot.py's poses.</summary>
        static readonly float[,] Shoulders = { { 0, -.05f, .31f, -.2f }, { .133f, -.07f, .33f, -.24f }, { .267f, -.08f, .3f, -.26f }, { .367f, -.11f, .05f, -.29f }, { .433f, -.12f, -.04f, -.3f }, { .5f, -.15f, -.22f, -.28f }, { .567f, -.16f, -.34f, -.26f }, { .667f, -.17f, -.52f, -.34f } };
        /// <summary>Where the ball rides in view: seconds, then right, up and forward of the camera.</summary>
        static readonly float[,] InView = { { 0, .24f, -.29f, .62f }, { .2f, .24f, -.31f, .6f }, { .37f, .26f, -.22f, .6f }, { .5f, .25f, -.05f, .6f }, { .6f, .23f, .13f, .62f }, { .667f, .23f, .21f, .68f } };
        /// <summary>How far the eyes drop and rise with the legs.</summary>
        static readonly float[,] Eyes = { { 0, -.04f }, { .2f, -.07f }, { .37f, -.14f }, { .46f, -.12f }, { .58f, -.01f }, { .74f, .06f }, { .98f, 0 } };

        static float At(float[,] keys, float t, int column)
        {
            int n = keys.GetLength(0); if (t <= keys[0, 0]) return keys[0, column];
            for (int i = 1; i < n; i++) if (t <= keys[i, 0]) return Mathf.Lerp(keys[i - 1, column], keys[i, column], (t - keys[i - 1, 0]) / (keys[i, 0] - keys[i - 1, 0]));
            return keys[n - 1, column];
        }
        static Vector3 Along(float[,] keys, float t) => new Vector3(At(keys, t, 1), At(keys, t, 2), At(keys, t, 3));

        float EyeLift(float dt)
        {
            float want = mine.gameObject.activeSelf && mine.Gun ? At(Eyes, mine.Clock, 1) : 0;
            return lift = Mathf.MoveTowards(lift, want, dt * 1.2f);
        }

        /// <summary>Called after the camera has moved for the frame.</summary>
        void PlaceArms(float dt)
        {
            var player = Player.I; var cam = player.Cam.transform; var yaw = Quaternion.Euler(0, player.Yaw, 0);
            bool shot = mine.Gun; var name = mine.ClipName;
            armsView = Mathf.MoveTowards(armsView, shot || name == "hold" ? 1 : 0, dt * 5);
            // on the floor where you stand
            var world = player.transform.position - yaw * Vector3.forward * .1f; var stance = yaw;
            bool dribbling = name == "dribble" || name == "walkball"; if (dribbling) dribbled = name;
            dribbleView = Mathf.MoveTowards(dribbleView, dribbling ? 1 : 0, dt * 5);
            // gathering out of the dribble (and back) goes straight from one view to the other, not by way of the floor
            float w = Mathf.SmoothStep(0, 1, armsView), d = w < .999f ? Mathf.Clamp01(Mathf.SmoothStep(0, 1, dribbleView) / (1 - w)) : 0;
            if (dribbleView > 0)
            {
                // eyes on the rim: the arms tip back about the top of the bounce, low and right. Eyes down: the real floor.
                float down = Mathf.DeltaAngle(0, cam.eulerAngles.x), k = Mathf.SmoothStep(0, 1, (50 - down) / 30);
                var tipped = Quaternion.AngleAxis(-Mathf.Lerp(down, 50, k), cam.right) * cam.rotation;
                var top = BallerRig.BallTop(dribbled);
                var real = cam.InverseTransformDirection(world + yaw * top - cam.position);
                var carried = cam.TransformPoint(Vector3.Lerp(real, new Vector3(.25f, -.24f, .66f), k)) - tipped * top;
                world = Vector3.Lerp(world, carried, d); stance = Quaternion.Slerp(yaw, tipped, d);
            }
            float release = shot ? mine.ReleaseAt : 0, t = shot ? Mathf.Min(mine.Clock, release) : 0;
            var anchor = BallerRig.BallIn(shot ? name : "hold", t);
            // swing the arms about the ball until the shoulders are below and behind it
            var seen = cam.InverseTransformDirection(yaw * Along(Shoulders, t));
            float swing = Mathf.Clamp(Mathf.DeltaAngle(Mathf.Atan2(seen.y, seen.z) * Mathf.Rad2Deg, Mathf.Atan2(-.42f, -.26f) * Mathf.Rad2Deg), 0, 78);
            var turn = Quaternion.AngleAxis(-swing, cam.right) * yaw;
            var to = cam.TransformPoint(Along(InView, t)) - turn * anchor;
            // after the release the hands move aside and drop out of the way of the flight
            armsAside = Mathf.MoveTowards(armsAside, shot ? Mathf.Clamp01((mine.Clock - release) / .15f) : 0, dt * 7);
            armsGone = Mathf.MoveTowards(armsGone, shot && !Charging ? Mathf.Clamp01((mine.Clock - release - .15f) / .4f) : 0, dt * 4);
            to += cam.right * (.12f * armsAside) - cam.up * (.6f * Mathf.SmoothStep(0, 1, armsGone));
            mine.transform.SetPositionAndRotation(Vector3.Lerp(world, to, w), Quaternion.Slerp(stance, turn, w));
        }
    }
}
