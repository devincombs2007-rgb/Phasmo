using System;

namespace Phasmo.Core
{
    /// <summary>A point in the hideout, in metres from the middle of its floor. Y is up, +Z is the job board wall.</summary>
    public struct H3
    {
        public float X, Y, Z;
        public H3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static H3 operator +(H3 a, H3 b) => new H3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static H3 operator -(H3 a, H3 b) => new H3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static H3 operator *(H3 a, float k) => new H3(a.X * k, a.Y * k, a.Z * k);
        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);
        public float Flat => MathF.Sqrt(X * X + Z * Z);
        public static float Dot(H3 a, H3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public bool Finite => float.IsFinite(X) && float.IsFinite(Y) && float.IsFinite(Z);
    }

    /// <summary>A solid box: something a ball bounces off and a person walks around.</summary>
    public struct Solid
    {
        public H3 Min, Max; public float Bounce;
        public Solid(float x, float z, float w, float d, float height, float bounce = .5f, float bottom = 0)
        {
            Min = new H3(x - w / 2, bottom, z - d / 2); Max = new H3(x + w / 2, height, z + d / 2); Bounce = bounce;
        }
    }

    /// <summary>Where everything in the hideout is, so the room you see and the room the balls feel are the same room.</summary>
    public static class HideoutLayout
    {
        public const float HalfX = 8, HalfZ = 6, Height = 6;

        // The hoop hangs on the east wall and faces west.
        public const float BoardFace = 7.55f, BoardLow = 2.9f, BoardHigh = 3.95f, BoardHalfWidth = .9f;
        public const float RimRadius = .24f, RimTube = .016f, RimHeight = 3.05f, HoopZ = 1.5f;
        public static readonly H3 Rim = new H3(BoardFace - .40f, RimHeight, HoopZ);
        public const float FreeThrowX = 2.95f, ThreeRadius = 6f;

        // The dartboard is on the job board wall, further west. Bigger than a pub board, for a thumbstick.
        public const float DartScale = 1.6f, DartLine = 3.5f;
        public static readonly H3 Dart = new H3(-6, 1.73f, 5.9f);

        /// <summary>The scoreboard on the hoop's wall; games are started from it.</summary>
        public static readonly H3 Scoreboard = new H3(HalfX - .05f, 2.3f, 4.15f);
        public static readonly H3 JobBoard = new H3(-1.5f, 1.75f, 5.94f);
        public static readonly H3 GearShelf = new H3(-4.4f, 1.4f, -5.7f);
        public static readonly H3 TrophyWall = new H3(-7.9f, 1.9f, -.4f);

        /// <summary>Four places on the ball rack.</summary>
        public static H3 Rack(int i) => new H3(2.2f + i * .34f, .62f, -2.9f);
        public static H3 Spawn(int id) => new H3(-2.4f + (id & 3) * .9f, 0, -2.6f);

        /// <summary>The furniture and fittings.</summary>
        public static readonly Solid[] Solids =
        {
            // backboard
            new Solid(BoardFace + .03f, HoopZ, .06f, BoardHalfWidth * 2, BoardHigh, .66f, BoardLow),
            // arm that holds it to the wall
            new Solid((BoardFace + .06f + HalfX) / 2, HoopZ, HalfX - BoardFace - .06f, .16f, 3.6f, .5f, 3.44f),
            // its padded pole
            new Solid(BoardFace - .40f + .68f, HoopZ, .21f, .21f, 1.92f, .5f),
            // lounge: sofa, coffee table, armchair, television
            new Solid(4.2f, -4.4f, .76f, 1.96f, .85f, .35f),
            new Solid(5.45f, -4.4f, .64f, 1.14f, .5f, .6f),
            new Solid(5.4f, -5.55f, .8f, .72f, .9f, .35f),
            new Solid(7.45f, -4.4f, .48f, .82f, .96f, .5f),
            // planning table
            new Solid(-3.9f, -.2f, 1.6f, .9f, .78f, .6f),
            // ball rack
            new Solid(2.71f, -2.9f, 1.5f, .34f, .46f, .5f),
            // gear shelving
            new Solid(-4.4f, -5.74f, 4.2f, .5f, 2.1f, .55f),
            // trophy cabinet along the west wall
            new Solid(-7.78f, -.4f, .44f, 5.6f, .9f, .55f),
            // bookshelf and clock
            new Solid(-7.76f, 4.3f, .42f, 1.32f, 2.4f, .55f),
            new Solid(-7.65f, -5.55f, .5f, .5f, 2.1f, .55f),
        };
    }
}
