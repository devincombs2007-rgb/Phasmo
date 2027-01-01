# The things for dealing with what is under the floor: the iron cross, the flask of holy water, and the spirit board with
# its planchette. Our own models and our own board picture.
#   python3 holy.py            builds Models/cross.bytes, flask.bytes, spiritboard.bytes, planchette.bytes and Textures/spiritboard.jpg
#   python3 holy.py shot DIR   also renders them
import math, os, random, sys; from kit import *; from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

TEX = RES + "/Textures"
R = random.Random(31)
BW, BD = .56, .38                     # the board, metres
MX, MY = .28, .19                     # Ouija.Mark's -1..1 in metres (the game places the planchette with the same numbers)


def mark(m):
    """The same layout as Core Ouija.Mark."""
    if m == "YES": return (-.62, .68)
    if m == "NO": return (.62, .68)
    if m == "GOODBYE": return (0, -.78)
    if "A" <= m <= "Z":
        i = ord(m) - 65; row, col = i // 13, i % 13; u = (col - 6) / 6
        return (u * .82, (.36 if row == 0 else .02) - u * u * .24)
    n = 9 if m == "0" else int(m) - 1
    return ((n - 4.5) / 4.5 * .62, -.48)


def board_picture(w=1536, h=1024):
    wood = Image.open(TEX + "/dark_wood.jpg").convert("RGB").resize((w, w))
    wood = wood.crop((0, (w - h) // 2, w, (w - h) // 2 + h))
    base = Image.blend(wood, Image.new("RGB", (w, h), (150, 108, 62)), .55)
    ink = Image.new("L", (w, h), 0); d = ImageDraw.Draw(ink)
    font = lambda s: ImageFont.truetype(RES + "/Fonts/type.ttf", s)
    px = lambda x, y: ((x * MX / BW + .5) * w, (.5 - y * MY / BD) * h)

    def text(s, x, y, size, turn=0):
        f = font(size); box = f.getbbox(s); tw, th = box[2] - box[0], box[3] - box[1]
        tile = Image.new("L", (tw + 40, th + 40), 0); ImageDraw.Draw(tile).text((20 - box[0], 20 - box[1]), s, font=f, fill=255)
        tile = tile.rotate(turn, resample=Image.BICUBIC, expand=True)
        cx, cy = px(x, y); ink.paste(ImageChops.lighter(ink.crop((int(cx - tile.width / 2), int(cy - tile.height / 2), int(cx - tile.width / 2) + tile.width, int(cy - tile.height / 2) + tile.height)), tile), (int(cx - tile.width / 2), int(cy - tile.height / 2)))

    for c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ":
        x, y = mark(c); u = x / .82
        text(c, x + R.uniform(-.004, .004), y + R.uniform(-.008, .008), 96, -u * 16 + R.uniform(-3, 3))
    for c in "1234567890": text(c, *mark(c), 74, R.uniform(-4, 4))
    text("YES", *mark("YES"), 100, 4); text("NO", *mark("NO"), 100, -5); text("GOODBYE", *mark("GOODBYE"), 88)
    # a sun behind YES's corner, a closed eye behind NO's, and a ring round the middle top
    def ring(x, y, r, wd=5): cx, cy = px(x, y); d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=255, width=wd)
    cx, cy = px(-.9, .74); ring(-.9, .74, 38)
    for i in range(12):
        a = math.pi * i / 6; d.line((cx + 50 * math.cos(a), cy + 50 * math.sin(a), cx + (74 + 12 * (i % 2)) * math.cos(a), cy + (74 + 12 * (i % 2)) * math.sin(a)), fill=255, width=5)
    cx, cy = px(.9, .74); d.arc((cx - 60, cy - 70, cx + 60, cy + 30), 25, 155, fill=255, width=7)
    for i in range(7):
        a = math.radians(35 + i * 18.5); d.line((cx + 62 * math.cos(a), cy - 20 + 52 * math.sin(a), cx + 88 * math.cos(a), cy - 20 + 76 * math.sin(a)), fill=255, width=5)
    ring(0, .74, 60); ring(0, .74, 44, 3)
    cx, cy = px(0, .74)
    pts = [(cx + 44 * math.cos(math.radians(90 + i * 144)), cy + 44 * math.sin(math.radians(90 + i * 144))) for i in range(6)]
    d.line(pts, fill=255, width=4)                                                  # a star, point down
    d.rectangle((22, 22, w - 23, h - 23), outline=255, width=7); d.rectangle((40, 40, w - 41, h - 41), outline=255, width=3)

    # burnt in: a soft scorch round every stroke, then the charred stroke itself
    halo = ink.filter(ImageFilter.GaussianBlur(9)).point(lambda v: min(255, int(v * 1.5)))
    base = Image.composite(Image.new("RGB", (w, h), (74, 36, 14)), base, halo.point(lambda v: v * 3 // 4))
    base = Image.composite(Image.new("RGB", (w, h), (17, 8, 4)), base, ink.filter(ImageFilter.GaussianBlur(.8)))

    # age: stains, dirt toward the edges, scratches, and four long gouges made from above
    n = np.random.default_rng(9)
    def cloud(cells):
        a = Image.fromarray((n.random((cells * h // w + 1, cells)) * 255).astype("u1")).resize((w, h), Image.BICUBIC); return np.asarray(a, "f4") / 255
    img = np.asarray(base, "f4")
    img *= (.72 + .42 * cloud(7) + .2 * cloud(30) - .1)[..., None]
    yy, xx = np.mgrid[0:h, 0:w]; edge = np.minimum(np.minimum(xx, w - xx), np.minimum(yy, h - yy)) / 150
    img *= (.45 + .55 * np.clip(edge, 0, 1))[..., None]
    img = Image.fromarray(np.clip(img, 0, 255).astype("u1")); d = ImageDraw.Draw(img, "RGBA")
    for _ in range(140):
        x, y = R.uniform(0, w), R.uniform(0, h); a = R.uniform(-.3, .3) + (0 if R.random() < .7 else 1.4); L = R.uniform(15, 150)
        d.line((x, y, x + L * math.cos(a), y + L * math.sin(a)), fill=(215, 180, 130, R.randint(20, 70)), width=1)
    for k in range(4):
        pts = [(w * .60 + k * 46 + t * 250 + R.uniform(-4, 4), h * .30 + k * 9 + t * 520 + R.uniform(-4, 4)) for t in [i / 14 for i in range(15)]]
        for i in range(14):
            wd = max(1, int(9 * math.sin(math.pi * (i + .6) / 15)))
            d.line((pts[i], pts[i + 1]), fill=(26, 10, 5, 215), width=wd); d.line(((pts[i][0] + wd * .6, pts[i][1]), (pts[i + 1][0] + wd * .6, pts[i + 1][1])), fill=(205, 160, 108, 120), width=2)
    img.save(TEX + "/spiritboard.jpg", quality=92)


def add_materials():
    path = RES + "/materials.json"; raw = open(path).read().rstrip()
    new = {"spiritboard": '{"tex":"spiritboard","meters":1,"metal":0,"color":[1,1,1],"own":1}'}
    add = "".join(',"%s":%s' % (k, v) for k, v in new.items() if '"%s":' % k not in raw)
    if add:
        open(path, "w").write(raw[:-1] + add + "}"); MATS.update(json.loads(open(path).read()))


def board():
    p = Part("spiritboard")
    p.box("dark_wood", (0, 0, .009), (BW + .012, BD + .012, .018), bevel=.006)
    w, d, z = BW / 2, BD / 2, .0186
    p.quad("spiritboard", (-w, -d, z), (w, -d, z), (w, d, z), (-w, d, z), uv=True)
    for sx in (-1, 1):                                   # brass corners
        for sy in (-1, 1):
            p.box("brass", (sx * (w - .004), sy * (d - .016), .0192), (.012, .036, .002), bevel=.001)
            p.box("brass", (sx * (w - .016), sy * (d - .004), .0192), (.036, .012, .002), bevel=.001)
            p.ball("brass", (sx * (w - .005), sy * (d - .005), .02), .005, (1, 1, .6), n=8)
    return p.obj()


def planchette():
    """A pale heart of bone-white wood with a round window, its point toward +y. The window's middle is the origin."""
    n = 64; inner = .017; top = .013
    outline = [(0, .066), (.020, .040), (.040, .010), (.047, -.018), (.038, -.040), (.018, -.047), (0, -.036), (-.018, -.047), (-.038, -.040), (-.047, -.018), (-.040, .010), (-.020, .040)]
    def reach(a):
        dx, dy = math.cos(a), math.sin(a); best = 0
        for i, (ax, ay) in enumerate(outline):
            bx, by = outline[(i + 1) % len(outline)]; ex, ey = bx - ax, by - ay; den = dx * ey - dy * ex
            if abs(den) < 1e-9: continue
            t = (ax * ey - ay * ex) / den; u = (ax * dy - ay * dx) / den
            if t > 0 and -1e-6 <= u <= 1 + 1e-6: best = max(best, t)
        return best
    angles = sorted([2 * math.pi * i / n for i in range(n)] + [math.atan2(y, x) % (2 * math.pi) for x, y in outline])
    bm = bmesh.new()
    rings = []
    for z, shrink in ((.007, 1.0), (top - .002, 1.0), (top, .94)):
        rings.append([bm.verts.new((math.cos(a) * reach(a) * shrink, math.sin(a) * reach(a) * shrink, z)) for a in angles])
    hole = [[bm.verts.new((math.cos(a) * inner, math.sin(a) * inner, z)) for a in angles] for z in (.007, top)]
    m = len(angles)
    for i in range(m):
        j = (i + 1) % m
        for a, b in ((rings[0], rings[1]), (rings[1], rings[2])): bm.faces.new((a[i], a[j], b[j], b[i]))
        bm.faces.new((rings[2][i], rings[2][j], hole[1][j], hole[1][i]))
        bm.faces.new((hole[1][i], hole[1][j], hole[0][j], hole[0][i]))
        bm.faces.new((hole[0][i], hole[0][j], rings[0][j], rings[0][i]))
    p = Part("planchette"); p._add(bm, "old_wood", Matrix(), 0, False)
    p.tube("brass", [(math.cos(2 * math.pi * i / 32) * (inner + .002), math.sin(2 * math.pi * i / 32) * (inner + .002), top + .001) for i in range(33)], .0028, 8)
    p.cyl("glass", (0, 0, top - .001), inner, .0015, bevel=0)
    for x, y in ((0, .044), (-.03, -.028), (.03, -.028)):       # three little feet and their brass caps
        p.cyl("black_metal", (x, y, .0038), .0045, .0064, bevel=0); p.ball("brass", (x, y, top), .0038, (1, 1, .55), n=10)
    return p.obj()


def cross():
    """Hand-forged iron, hand high: the grip is at the origin, the arms above it."""
    p = Part("cross")
    p.box("black_metal", (0, 0, .085), (.026, .016, .35), bevel=.003)
    p.box("black_metal", (0, 0, .175), (.205, .0158, .027), bevel=.003)
    for x, z, sx, sz, turn in ((0, .266, .046, .03, 180), (-.108, .175, .046, .03, 90), (.108, .175, .046, .03, -90)):   # flared ends
        p.box("black_metal", (x, 0, z), (sx, .019, sz), (0, turn, 0), bevel=.004, taper=.48)
    p.box("black_metal", (0, 0, -.092), (.036, .022, .018), bevel=.005)
    p.cyl("rust", (0, 0, .175), .031, .021, (90, 0, 0), n=24, bevel=.003)
    p.tube("black_metal", [(math.cos(2 * math.pi * i / 36) * .048, 0, .175 + math.sin(2 * math.pi * i / 36) * .048) for i in range(37)], .0045, 8)
    for x, z in ((0, .175), (0, .245), (0, .115), (-.075, .175), (.075, .175)):
        for y in (-.0105, .0105): p.ball("metal", (x, y if z != .175 or x else y * 1.15, z), .0062, (1, .55, 1), n=10)
    wrap = []
    for i in range(241):                                  # the leather grip, wound tight
        a = i / 240 * 2 * math.pi * 12; z = -.08 + i / 240 * .125
        wrap.append((math.cos(a) * .0155, math.sin(a) * .0115, z))
    p.tube("leather", wrap, .0056, 6)
    p.tube("sacking", [(.012, .012, -.078), (.03, .016, -.11), (.022, .02, -.155), (.036, .016, -.19)], .0026, 5)
    return p.obj()


def flask():
    p = Part("flask")
    p.lathe("glass", (0, 0, 0), [(0, 0), (.031, 0), (.036, .008), (.036, .085), (.03, .103), (.014, .118), (.012, .137), (.016, .141), (.016, .147), (0, .147)], 24)
    p.lathe("true_water", (0, 0, 0), [(0, .005), (.031, .005), (.0315, .078), (0, .078)], 24)
    p.cyl("leather", (0, 0, .156), .0105, .022, r2=.0122, bevel=.002)
    for z, r in ((.012, .0372), (.082, .0372), (.142, .017)):
        p.tube("true_silver", [(math.cos(2 * math.pi * i / 32) * r, math.sin(2 * math.pi * i / 32) * r, z) for i in range(33)], .0028, 6)
    p.box("true_silver", (0, -.0372, .047), (.008, .003, .046), bevel=.001); p.box("true_silver", (0, -.0374, .056), (.028, .003, .008), bevel=.001)
    p.tube("sacking", [(.012, 0, .15), (.03, 0, .138), (.04, -.004, .11), (.038, -.008, .085)], .0016, 5)
    return p.obj()


def shot(out, things):
    S = bpy.context.scene; S.render.engine = "CYCLES"; S.cycles.samples = 40; S.cycles.use_denoising = True
    w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.06, .055, .055, 1)
    for loc, e, col in (((-.6, -.7, 1.1), 18, (1, .85, .65)), ((.8, .4, .6), 7, (.6, .7, 1))):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.color = col; l.size = .5; q = bpy.data.objects.new("l", l); q.location = loc; q.rotation_euler = (-Vector(loc)).to_track_quat("-Z", "Y").to_euler(); S.collection.objects.link(q)
    cam = bpy.data.cameras.new("c"); cam.lens = 70; c = bpy.data.objects.new("c", cam); S.collection.objects.link(c); S.camera = c
    def view(name, pos, at, w_, h_):
        c.location = pos; c.rotation_euler = (Vector(at) - Vector(pos)).to_track_quat("-Z", "Y").to_euler(); S.render.resolution_x, S.render.resolution_y = w_, h_
        S.render.filepath = os.path.join(out, name + ".png"); bpy.ops.render.render(write_still=True)
    b, pl, cr, fl = things
    cr.location = (2, 0, 0); fl.location = (2.24, 0, 0); pl.location = (-.06, .03, .019)
    view("board", (0, -.52, .95), (0, -.01, 0), 1200, 860)
    view("holy", (2.14, -1.02, .22), (2.11, 0, .07), 900, 720)


if __name__ == "__main__":
    reset(); board_picture(); add_materials()
    things = []
    for name, make in (("spiritboard", board), ("planchette", planchette), ("cross", cross), ("flask", flask)):
        o = make(); print(name, export(RES + "/Models/" + name + ".bytes", o)); things.append(o)
    if len(sys.argv) > 2 and sys.argv[1] == "shot": shot(sys.argv[2], things)
