using Phasmo.Core;
using UnityEngine;
using S = Phasmo.Kit;
namespace Phasmo
{
    /// <summary>The crew's own place between jobs: a converted barn with the job board, the trophies, the gear, a hoop and a dartboard.</summary>
    public sealed class HideoutRoom
    {
        static readonly Color Ink = new Color(.10f, .08f, .06f), Chalk = new Color(.88f, .86f, .78f), Gold = new Color(.95f, .72f, .24f), Dull = new Color(.20f, .19f, .18f), Orange = new Color(.95f, .34f, .06f);
        public static readonly Color[] Players = { new Color(.86f, .14f, .08f), new Color(.10f, .42f, .85f), new Color(.14f, .66f, .26f), new Color(.95f, .76f, .12f) };

        public readonly Transform Root, RimHinge, Picked, Reticle, DartRoot;
        public readonly Transform[] Balls = new Transform[HideoutCourt.Balls];
        public readonly TextMesh[] Sheets = new TextMesh[3];
        public readonly TextMesh Crew, Hoops, HoopsTitle, DartScores, Records, Bank;
        readonly GameObject[] marks = new GameObject[3];
        public readonly TextMesh[] Plaques, Frames = new TextMesh[TrophyBook.Frames];
        public readonly Renderer[] Cups = new Renderer[8];

        public HideoutRoom(Vector3 origin, Font type, Font hand)
        {
            Root = new GameObject("Hideout").transform; Root.position = origin;
            const float x = HideoutLayout.HalfX, z = HideoutLayout.HalfZ, h = HideoutLayout.Height;
            Walls(x, z, h); Court(); Lamps(h, origin);
            RimHinge = Hoop(); Rack();
            for (int i = 0; i < Balls.Length; i++) Balls[i] = Ball(i);
            Furniture(); Shelf(type);

            // ---- the job board, north wall
            var board = S.Empty(Root, "job board", S.V(HideoutLayout.JobBoard)).transform;
            S.Box(board, Vector3.zero, new Vector3(3.1f, 1.9f, .05f), S.Tint("leather", new Color(.72f, .52f, .30f)), .6f);
            foreach (var side in new[] { -1, 1 }) { S.Box(board, new Vector3(0, side * .98f, -.01f), new Vector3(3.24f, .09f, .09f), "dark_wood"); S.Box(board, new Vector3(side * 1.58f, 0, -.01f), new Vector3(.09f, 1.9f, .09f), "dark_wood"); }
            S.Words(board, new Vector3(0, 1.16f, -.03f), 0, "JOB BOARD", .2f, Chalk, type);
            var red = S.Tint("red_plastic", new Color(.85f, .08f, .05f));
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3((i - 1) * .98f, -.04f, -.035f); S.Box(board, at, new Vector3(.86f, 1.34f, .012f), S.Tint("paper", new Color(1.35f, 1.35f, 1.28f)), 5);
                S.Sphere(board, at + new Vector3(0, .62f, -.02f), .028f, red);
                Sheets[i] = S.Words(board, at + new Vector3(-.40f, .55f, -.012f), 0, "", .066f, Ink, hand, TextAnchor.UpperLeft);
            }
            Picked = S.Empty(board, "picked").transform;
            foreach (var side in new[] { -1, 1 }) { S.Box(Picked, new Vector3(0, -.04f + side * .70f, -.05f), new Vector3(.94f, .03f, .012f), red); S.Box(Picked, new Vector3(side * .46f, -.04f, -.05f), new Vector3(.03f, 1.4f, .012f), red); }
            // who's coming
            var slate = new Vector3(1.35f, 1.75f, z - .06f);
            S.Box(Root, slate, new Vector3(1.9f, 1.5f, .04f), S.Tint("black_plastic", new Color(.05f, .07f, .06f)));
            S.Words(Root, slate + new Vector3(0, .58f, -.03f), 0, "TONIGHT'S CREW", .12f, Chalk, type);
            Crew = S.Words(Root, slate + new Vector3(-.82f, .36f, -.03f), 0, "", .1f, Chalk, hand, TextAnchor.UpperLeft);
            S.Words(Root, new Vector3(-.2f, 3.35f, z - .02f), 0, "THE HIDEOUT", .42f, Chalk, type);

            // ---- darts, north wall
            var dart = S.V(HideoutLayout.Dart);
            Dartboard(dart, type);
            DartRoot = S.Empty(Root, "darts").transform;
            Reticle = S.Torus(Root, dart + new Vector3(0, 0, -.06f), .022f, .004f, S.Tint("led_green", new Color(.3f, 1, .4f)), Quaternion.Euler(90, 0, 0)).transform; Reticle.gameObject.SetActive(false);
            S.Box(Root, new Vector3(dart.x, .004f, HideoutLayout.DartLine), new Vector3(1.5f, .004f, .06f), S.Tint("white_paint", new Color(.95f, .8f, .2f)));
            DartScores = S.Words(Root, new Vector3(dart.x, dart.y + .8f, z - .02f), 0, "DARTS", .09f, Chalk, type);

            // ---- hoop records, east wall
            var score = S.V(HideoutLayout.Scoreboard);
            S.Box(Root, score + new Vector3(.02f, 0, 0), new Vector3(.04f, 1.9f, 2.7f), S.Tint("black_plastic", new Color(.05f, .07f, .06f)));
            foreach (var side in new[] { -1, 1 }) { S.Box(Root, score + new Vector3(0, side * .98f, 0), new Vector3(.08f, .08f, 2.86f), "dark_wood"); S.Box(Root, score + new Vector3(0, 0, side * 1.39f), new Vector3(.08f, 1.9f, .08f), "dark_wood"); }
            HoopsTitle = S.Words(Root, score + new Vector3(-.02f, .72f, 0), 90, "HOOPS", .2f, Gold, type);
            Hoops = S.Words(Root, score + new Vector3(-.02f, .46f, 1.2f), 90, "", .12f, Chalk, hand, TextAnchor.UpperLeft);
            var paints = new[] { new Color(.9f, .62f, .08f), new Color(.75f, .1f, .06f), new Color(.85f, .85f, .8f) };
            for (int i = 0; i < marks.Length; i++) { marks[i] = S.Torus(Root, Vector3.zero, .55f, .025f, S.Tint("white_paint", paints[i]), Quaternion.identity); marks[i].SetActive(false); }

            // ---- trophies, west wall (left as the viewer sees it is -Z here)
            var w = HideoutLayout.TrophyWall;
            S.Box(Root, new Vector3(-x + .22f, .45f, w.Z), new Vector3(.44f, .9f, 5.6f), "dark_wood");
            S.Words(Root, new Vector3(-x + .02f, 3.5f, w.Z), -90, "TROPHIES", .24f, Chalk, type);
            for (int i = 0; i < Frames.Length; i++)
            {
                var at = new Vector3(-x + .03f, 2.78f, w.Z + (i - 2) * 1.08f);
                S.Box(Root, at, new Vector3(.05f, .72f, .96f), "dark_wood"); S.Box(Root, at + new Vector3(.03f, 0, 0), new Vector3(.012f, .6f, .84f), "paper");
                Frames[i] = S.Words(Root, at + new Vector3(.045f, 0, 0), -90, "", .075f, Ink, hand);
            }
            Plaques = new TextMesh[GhostBook.All.Length];
            for (int i = 0; i < Plaques.Length; i++)
            {
                int top = (Plaques.Length + 1) / 2, row = i < top ? 0 : 1, n = row == 0 ? top : Plaques.Length - top, k = row == 0 ? i : i - top;
                float apart = Mathf.Min(.9f, 5.44f / top), small = Mathf.Min(1, apart / .8f);   // two rows along the same stretch of wall, however many kinds there are
                var at = new Vector3(-x + .03f, 2.05f - row * .46f, w.Z + (k - (n - 1) / 2f) * apart);
                S.Box(Root, at, new Vector3(.04f, .38f, apart - .08f), "dark_wood");
                Plaques[i] = S.Words(Root, at + new Vector3(.025f, 0, 0), -90, "", .085f * small, Chalk, type);
            }
            for (int i = 0; i < Cups.Length; i++)
            {
                var at = new Vector3(-x + .26f, .9f, w.Z + (i - 3.5f) * .66f);
                var cup = S.Lathe(Root, "cup", at, S.Tint("brass", Gold), new Vector2(.075f, 0), new Vector2(.07f, .02f), new Vector2(.018f, .04f), new Vector2(.016f, .1f), new Vector2(.05f, .13f), new Vector2(.078f, .2f), new Vector2(.085f, .26f));
                Cups[i] = cup.GetComponent<Renderer>();
            }
            Records = S.Words(Root, new Vector3(-x + .02f, 1.75f, w.Z + 3.35f), -90, "", .075f, Chalk, type);
            Bank = S.Words(Root, new Vector3(HideoutLayout.GearShelf.X, 2.6f, -z + .02f), 180, "", .1f, Chalk, type);
        }

        /// <summary>The ring to shoot from, lying on the floor: gold in a shootout, red in HORSE, white otherwise.</summary>
        public void Mark(bool on, Vector3 at, HoopMode mode, float time)
        {
            int which = mode == HoopMode.Shootout ? 0 : mode == HoopMode.Horse ? 1 : 2;
            for (int i = 0; i < marks.Length; i++) marks[i].SetActive(on && i == which);
            if (!on) return;
            marks[which].transform.localPosition = new Vector3(at.x, .015f, at.z); float beat = 1 + Mathf.Sin(time * 4) * .04f; marks[which].transform.localScale = new Vector3(beat, .2f, beat);
        }

        public static Material CupLit(bool done) => done ? S.Tint("brass", Gold) : S.Tint("black_metal", Dull);

        void Walls(float x, float z, float h)
        {
            S.Box(Root, new Vector3(0, -.1f, 0), new Vector3(2 * x, .2f, 2 * z), "wood_floor"); S.Solid(Root, new Vector3(0, -.25f, 0), new Vector3(2 * x + 1, .5f, 2 * z + 1));
            S.Box(Root, new Vector3(0, h + .1f, 0), new Vector3(2 * x + .4f, .2f, 2 * z + .4f), "tin_roof");
            foreach (var side in new[] { -1, 1 })
            {
                S.Box(Root, new Vector3(side * (x + .1f), h / 2, 0), new Vector3(.2f, h, 2 * z + .4f), "barn_wood"); S.Solid(Root, new Vector3(side * (x + .25f), h / 2, 0), new Vector3(.5f, h, 2 * z + 1));
                S.Box(Root, new Vector3(0, h / 2, side * (z + .1f)), new Vector3(2 * x, h, .2f), "barn_wood"); S.Solid(Root, new Vector3(0, h / 2, side * (z + .25f)), new Vector3(2 * x + 1, h, .5f));
            }
            // posts, and the rafters overhead
            for (int i = -2; i <= 2; i++)
            {
                float px = i * 3.9f;
                S.Box(Root, new Vector3(px, h - .25f, 0), new Vector3(.18f, .28f, 2 * z), "dark_wood");
                if (i == -2 || i == 2) foreach (var side in new[] { -1, 1 }) S.Box(Root, new Vector3(px, h / 2, side * (z - .05f)), new Vector3(.16f, h, .1f), "dark_wood");
            }
            // the big doors the van backs up to
            var trim = S.Tint("white_paint", new Color(.8f, .76f, .66f));
            foreach (var side in new[] { -1, 1 })
            {
                float cx = 1.1f + side * .86f; S.Box(Root, new Vector3(cx, 1.6f, -z + .04f), new Vector3(1.66f, 3.2f, .08f), "old_wood");
                foreach (var y in new[] { .12f, 1.6f, 3.08f }) S.Box(Root, new Vector3(cx, y, -z + .09f), new Vector3(1.66f, .12f, .03f), trim, 1.5f);
                S.Bar(Root, new Vector3(cx - .76f, .14f, -z + .09f), new Vector3(cx + .76f, 1.56f, -z + .09f), .09f, trim); S.Bar(Root, new Vector3(cx + .76f, 1.64f, -z + .09f), new Vector3(cx - .76f, 3.04f, -z + .09f), .09f, trim);
                S.Box(Root, new Vector3(cx - side * .66f, 1.3f, -z + .12f), new Vector3(.05f, .3f, .05f), "black_metal");
            }
        }

        void Court()
        {
            var paint = S.Tint("white_paint", new Color(.9f, .88f, .8f)); float rz = HideoutLayout.HoopZ, rx = HideoutLayout.Rim.X, ft = HideoutLayout.FreeThrowX, end = HideoutLayout.HalfX;
            void Line(float ax, float az, float bx, float bz) => S.Box(Root, new Vector3((ax + bx) / 2, .003f, (az + bz) / 2), new Vector3(.05f, .003f, new Vector2(bx - ax, bz - az).magnitude + .02f), paint, 1.5f, Quaternion.LookRotation(new Vector3(bx - ax, 0, bz - az)));
            Line(ft, rz - 1.8f, ft, rz + 1.8f); Line(ft, rz - 1.8f, end, rz - 1.8f); Line(ft, rz + 1.8f, end, rz + 1.8f);
            for (int i = 0; i < 40; i++)
            {
                // the three point arc, and the half circle at the free throw line
                float a = Mathf.PI * (i / 40f - .5f), b = Mathf.PI * ((i + 1) / 40f - .5f), R = HideoutLayout.ThreeRadius;
                if (Mathf.Abs(rz + Mathf.Sin(a) * R) < 5.9f && Mathf.Abs(rz + Mathf.Sin(b) * R) < 5.9f) Line(rx - Mathf.Cos(a) * R, rz + Mathf.Sin(a) * R, rx - Mathf.Cos(b) * R, rz + Mathf.Sin(b) * R);
                Line(ft - Mathf.Cos(a) * 1.8f, rz + Mathf.Sin(a) * 1.8f, ft - Mathf.Cos(b) * 1.8f, rz + Mathf.Sin(b) * 1.8f);
            }
        }

        void Lamps(float h, Vector3 origin)
        {
            var shade = S.Tint("black_metal", new Color(.3f, .34f, .3f));
            var spots = new[] { new Vector2(-4.6f, 2.6f), new Vector2(0, 2.6f), new Vector2(4.8f, 1.4f), new Vector2(-4.6f, -2.6f), new Vector2(0, -2.4f), new Vector2(4.6f, -3.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var at = new Vector3(spots[i].x, 4.5f, spots[i].y);
                S.Bar(Root, at + Vector3.up * .2f, new Vector3(at.x, h, at.z), .015f, shade);
                S.Lathe(Root, "shade", at, shade, new Vector2(.30f, 0), new Vector2(.22f, .1f), new Vector2(.08f, .17f), new Vector2(.04f, .24f));
                S.Sphere(Root, at + Vector3.up * .04f, .07f, Art.Mat("bulb"));
                var lamp = S.Empty(Root, "lamp", at - Vector3.up * .08f);
                Gfx.Lamp(lamp, LightType.Point, i == 5 ? new Color(1, .66f, .38f) : new Color(1, .86f, .64f), i == 5 ? 3.4f : i == 2 ? 4.8f : 6.4f, 11, i == 1 || i == 2, .12f, .25f);
            }
            Gfx.Mirror(Root, origin + new Vector3(0, h / 2, 0), new Vector3(2 * HideoutLayout.HalfX, h + .2f, 2 * HideoutLayout.HalfZ));
        }

        /// <summary>The goal and breakaway rim from Tools/blender/hoop.py, and a net that is redrawn from HoopSim as it moves.</summary>
        Transform Hoop()
        {
            var rim = S.V(HideoutLayout.Rim);
            Art.Make("hoop", Root, rim);
            var hinge = S.Empty(Root, "rim", rim + new Vector3(HoopSim.Hinge, 0, 0)).transform;
            Art.Make("hoop_rim", hinge, new Vector3(-HoopSim.Hinge, 0, 0)).GetComponent<MeshRenderer>().sharedMaterial = S.Tint("red_plastic", new Color(.62f, .62f, .62f));
            var net = S.Empty(Root, "net");
            netMesh = new Mesh { name = "net" };
            net.AddComponent<MeshFilter>().sharedMesh = netMesh;
            net.AddComponent<MeshRenderer>().sharedMaterial = S.Tint("white_paint", new Color(.74f, .74f, .71f));
            return hinge;
        }

        Mesh netMesh; Vector3[] netPoints, netNormals;
        /// <summary>The net is the one mesh that belongs to this room alone; the rest are shared and kept.</summary>
        public void Free() { if (netMesh) Object.Destroy(netMesh); }

        /// <summary>Each strand of the net is a thin square cord between two knots.</summary>
        public void DrawNet(HoopSim hoop)
        {
            RimHinge.localRotation = Quaternion.Euler(0, 0, hoop.Bend);
            int strands = hoop.Links.Length / 2; bool first = netPoints == null;
            if (first) { netPoints = new Vector3[strands * 16]; netNormals = new Vector3[strands * 16]; }
            var tris = first ? new int[strands * 24] : null;
            for (int l = 0; l < strands; l++)
            {
                Vector3 a = S.V(hoop.Pos[hoop.Links[l * 2]]), b = S.V(hoop.Pos[hoop.Links[l * 2 + 1]]), along = (b - a).normalized;
                var side = Vector3.Cross(along, Mathf.Abs(along.y) < .9f ? Vector3.up : Vector3.right).normalized; var up = Vector3.Cross(along, side);
                for (int face = 0; face < 4; face++)
                {
                    Vector3 n = face == 0 ? side : face == 1 ? up : face == 2 ? -side : -up, t = face == 0 ? up : face == 1 ? -side : face == 2 ? -up : side;
                    int v = l * 16 + face * 4;
                    netPoints[v] = a + (n - t) * HoopSim.StrandRadius; netPoints[v + 1] = a + (n + t) * HoopSim.StrandRadius;
                    netPoints[v + 2] = b + (n + t) * HoopSim.StrandRadius; netPoints[v + 3] = b + (n - t) * HoopSim.StrandRadius;
                    for (int k = 0; k < 4; k++) netNormals[v + k] = n;
                    if (!first) continue;
                    int i = l * 24 + face * 6;
                    tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
                }
            }
            netMesh.vertices = netPoints; netMesh.normals = netNormals;
            if (first) netMesh.SetTriangles(tris, 0, false);
            netMesh.RecalculateBounds();
        }

        Transform Ball(int i)
        {
            var g = S.Empty(Root, "ball " + i, S.V(HideoutLayout.Rack(i))).transform;
            Art.Make("basketball", g);                              // Tools/blender/basketball.py
            return g;
        }

        void Rack()
        {
            var steel = S.Tint("black_metal", new Color(.45f, .45f, .48f)); float a = HideoutLayout.Rack(0).X - .2f, b = HideoutLayout.Rack(HideoutCourt.Balls - 1).X + .2f, z = HideoutLayout.Rack(0).Z, y = HideoutLayout.Rack(0).Y - .11f;
            foreach (var side in new[] { -1, 1 })
            {
                S.Bar(Root, new Vector3(a, y, z + side * .08f), new Vector3(b, y, z + side * .08f), .03f, steel);
                S.Bar(Root, new Vector3(a, 0, z + side * .15f), new Vector3(a, y, z + side * .08f), .035f, steel); S.Bar(Root, new Vector3(b, 0, z + side * .15f), new Vector3(b, y, z + side * .08f), .035f, steel);
            }
        }

        void Furniture()
        {
            void Put(string model, float x, float z, float yaw) => Art.Make(model, Root, new Vector3(x, 0, z), yaw);
            Put("sofa", 4.2f, -4.4f, 90); Put("coffee_table", 5.45f, -4.4f, 90); Put("armchair", 5.4f, -5.55f, 0); Put("tv", 7.45f, -4.4f, -90);
            Put("table", -3.9f, -.2f, 0); Put("bookshelf", -7.76f, 4.3f, 90); Put("clock", -7.65f, -5.55f, 45);
            S.Box(Root, new Vector3(5.2f, .006f, -4.4f), new Vector3(2.8f, .012f, 2.6f), "rug");
            // the plan of the county on the table
            S.Box(Root, new Vector3(-3.9f, .79f, -.2f), new Vector3(1.1f, .006f, .7f), "paper");
            foreach (var s in HideoutLayout.Solids)
            {
                if (s.Min.X >= HideoutLayout.BoardFace - .01f && s.Min.Y > 2) continue;       // the hoop is out of anyone's way
                S.Solid(Root, S.V((s.Min + s.Max) * .5f), S.V(s.Max - s.Min));
            }
        }

        void Shelf(Font type)
        {
            var steel = S.Tint("black_metal", new Color(.4f, .4f, .42f)); var at = HideoutLayout.GearShelf; float z = -HideoutLayout.HalfZ + .28f;
            for (int i = 0; i < 4; i++) S.Box(Root, new Vector3(at.X - 2.05f + i * 1.366f, 1.05f, z), new Vector3(.05f, 2.1f, .48f), steel);
            string[] models = { "emf", "thermometer", "radio", "uvlight", "camcorder", "book", "candle", "salt", "smoke", "ward" };
            foreach (var y in new[] { .35f, .95f, 1.55f }) S.Box(Root, new Vector3(at.X, y, z), new Vector3(4.15f, .04f, .48f), "old_wood");
            for (int i = 0; i < models.Length; i++)
            {
                var p = new Vector3(at.X - 1.62f + (i % 5) * .81f, i < 5 ? 1.57f : .97f, z + .04f);
                var g = Art.Make(models[i], Root, p, 0); g.transform.localScale = Vector3.one * 1.5f;
            }
            for (int i = 0; i < 6; i++) Art.Make("salt", Root, new Vector3(at.X - 1.7f + i * .3f, .37f, z), i * 50);
            S.Words(Root, new Vector3(at.X, 2.3f, -HideoutLayout.HalfZ + .03f), 180, "GEAR", .2f, Chalk, type);
        }

        void Dartboard(Vector3 at, Font type)
        {
            float k = HideoutLayout.DartScale; var black = S.Tint("black_plastic", new Color(.06f, .05f, .05f)); var cream = S.Tint("paper", new Color(1, .92f, .72f));
            var red = S.Tint("red_plastic", new Color(.75f, .06f, .04f)); var green = S.Tint("green_paint", new Color(.12f, .55f, .22f));
            S.Box(Root, at + new Vector3(0, 0, .07f), new Vector3(1.1f, 1.1f, .05f), "old_wood");
            S.Sector(Root, at + new Vector3(0, 0, .03f), 0, .23f * k, 0, 1, black);
            for (int i = 0; i < 20; i++)
            {
                float a = (i - .5f) / 20, b = (i + .5f) / 20; var face = at + new Vector3(0, 0, .02f);
                var field = i % 2 == 0 ? black : cream; var ring = i % 2 == 0 ? red : green;
                S.Sector(Root, face, Darts.OuterBull * k, Darts.TripleIn * k, a, b, field); S.Sector(Root, face, Darts.TripleIn * k, Darts.TripleOut * k, a, b, ring);
                S.Sector(Root, face, Darts.TripleOut * k, Darts.DoubleIn * k, a, b, field); S.Sector(Root, face, Darts.DoubleIn * k, Darts.DoubleOut * k, a, b, ring);
                float t = i * 2 * Mathf.PI / 20;
                S.Words(Root, at + new Vector3(Mathf.Sin(t) * .2f * k, Mathf.Cos(t) * .2f * k, .012f), 0, Darts.Order[i].ToString(), .036f, new Color(.9f, .9f, .85f), type);
            }
            S.Sector(Root, at + new Vector3(0, 0, .015f), 0, Darts.OuterBull * k, 0, 1, green); S.Sector(Root, at + new Vector3(0, 0, .01f), 0, Darts.Bull * k, 0, 1, red);
        }

        /// <summary>One dart standing in the board, its flight in the thrower's colour.</summary>
        public void Dart(Stuck d)
        {
            var tip = new Vector3(HideoutLayout.Dart.X + d.X, HideoutLayout.Dart.Y + d.Y, HideoutLayout.Dart.Z + .01f);
            var g = S.Empty(DartRoot, "dart", tip).transform; var colour = S.Tint("red_plastic", Players[d.Player & 3]);
            S.Bar(g, new Vector3(0, 0, -.07f), Vector3.zero, .009f, Art.Mat("brass")); S.Bar(g, new Vector3(0, .012f, -.13f), new Vector3(0, 0, -.07f), .006f, Art.Mat("black_plastic"));
            S.Box(g, new Vector3(0, .012f, -.13f), new Vector3(.05f, .002f, .05f), colour); S.Box(g, new Vector3(0, .012f, -.13f), new Vector3(.002f, .05f, .05f), colour);
        }
    }
}
