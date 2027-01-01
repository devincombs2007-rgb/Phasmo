# What is under the ritual circle: a rock throat opening into a cavern with a lake of fire, spires, hanging chains,
# the damned on the ledges and far horned giants. All unlit in the game, so the light from the fire below is painted
# into it here. Also the broken lip of the hole, the flames, and the lava that creeps.
#   python3 hell.py            builds Models/hell.bytes, hellrim.bytes and Textures/hell_*.jpg, fx_flame.png
#   python3 hell.py shot DIR   also renders what you see looking down into it
# Origin: the middle of the circle, at the cellar floor. Blender z up; Unity (x, y, z) = Blender (x, z, y).
import sys, math, random; from kit import *; from PIL import Image

HOLE = 1.2
DEPTH = 18.0      # the lake lies this far down
R = random.Random(666)
TEX = RES + "/Textures"

def noise(a, z, seed=0):
    return sum(math.sin(a * k + seed * 1.7 * k + z * (.9 + .37 * k)) * math.sin(z * k * .83 + seed + a * (k % 3)) / k for k in range(1, 8)) * .55

def wall_radius(z):
    prof = [(0, 1.23), (-.5, 1.30), (-1.6, 1.55), (-3.0, 1.95), (-4.2, 2.7), (-5.5, 5.2), (-8, 8.6), (-11, 11.0), (-14, 12.0), (-DEPTH - .6, 12.8)]
    for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
        if z <= z0 and z >= z1: g = (z0 - z) / (z0 - z1); return r0 + (r1 - r0) * g
    return prof[-1][1]

def wall_point(a, z, extra=0.0):
    """On the cavern wall at angle a and depth z, ridged and broken, never closer than the hole near the top."""
    d = min(1.0, -z / 5)
    strata = .18 * math.sin(z * 5.3 + 2 * noise(a * 2, z * .3, 2)) * (.3 + d)
    r = wall_radius(z) + noise(a * 3, z * 1.3, 1) * (.07 + 1.15 * d) + noise(a * 11, z * 4, 3) * (.025 + .22 * d) + strata + extra
    if z > -1.2: r = max(r, HOLE + .02)
    return (r * math.cos(a), r * math.sin(a), z)

def grid(name, zs, n=112):
    me = bpy.data.meshes.new(name); V = []; F = []
    for z in zs:
        for i in range(n): V.append(wall_point(2 * math.pi * i / n, z))
    for j in range(len(zs) - 1):
        for i in range(n):
            a, b, c, d = j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i
            F.append((a, b, c, d))                      # wound to face into the cavern (rings go downward)
    me.from_pydata(V, [], F); me.update(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

def lump(name, centre, radius, squash=(1, 1, 1), rough=.3, sub=3, seed=0):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
    for v in bm.verts:
        p = v.co; k = 1 + rough * (noise(math.atan2(p.y, p.x) * 3, p.z * 3.1, seed) + .5 * noise(p.x * 7, p.y * 7, seed + 1))
        v.co = Vector((p.x * k * radius * squash[0], p.y * k * radius * squash[1], p.z * k * radius * squash[2])) + Vector(centre)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

def spire(name, base, height, r0, lean=(0, 0), seed=0, sides=11, rings=12):
    V = []; F = []
    for j in range(rings + 1):
        g = j / rings; r = r0 * (1 - g) ** 1.25 + .03; c = Vector(base) + Vector((lean[0] * g * g, lean[1] * g * g, height * g))
        for i in range(sides):
            a = 2 * math.pi * i / sides; k = 1 + .34 * noise(a * 2, g * 9, seed) + R.uniform(-.08, .08)
            V.append((c.x + math.cos(a) * r * k, c.y + math.sin(a) * r * k, c.z))
    for j in range(rings):
        for i in range(sides): F.append((j * sides + i, j * sides + (i + 1) % sides, (j + 1) * sides + (i + 1) % sides, (j + 1) * sides + i))
    F.append(tuple(range(rings * sides, (rings + 1) * sides)))
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); me.update(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    objs[0].name = name; return objs[0]

def unwrap(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.003); bpy.ops.object.mode_set(mode="OBJECT"); o.data.uv_layers[0].name = "UVMap"

# ---------- paint ----------
def rock_shader(flat_dark=0.0):
    """Black basalt, lit orange from below, with fire in its cracks and a red haze that thickens with depth."""
    m = bpy.data.materials.new("rockpaint"); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
    def val(v):
        n = N("ShaderNodeValue"); n.outputs[0].default_value = v; return n.outputs[0]
    def op(o, a, b=None):
        n = N("ShaderNodeMath"); n.operation = o
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L(v, n.inputs[i])
        return n.outputs[0]
    def rng(v, f0, f1, t0, t1):
        n = N("ShaderNodeMapRange"); n.clamp = True; L(v, n.inputs["Value"])
        for k, q in (("From Min", f0), ("From Max", f1), ("To Min", t0), ("To Max", t1)): n.inputs[k].default_value = q
        return n.outputs["Result"]
    def rgb(c):
        n = N("ShaderNodeRGB"); n.outputs[0].default_value = (*c, 1); return n.outputs[0]
    def scale(c, f):
        n = N("ShaderNodeVectorMath"); n.operation = "SCALE"; L(c, n.inputs[0])
        if isinstance(f, (int, float)): n.inputs["Scale"].default_value = f
        else: L(f, n.inputs["Scale"])
        return n.outputs[0]
    def add(a, b):
        n = N("ShaderNodeVectorMath"); n.operation = "ADD"; L(a, n.inputs[0]); L(b, n.inputs[1]); return n.outputs[0]
    def mix(a, b, f):
        return add(scale(a, op("SUBTRACT", 1, f)), scale(b, f))
    geo = N("ShaderNodeNewGeometry"); pos = N("ShaderNodeSeparateXYZ"); L(geo.outputs["Position"], pos.inputs[0]); nrm = N("ShaderNodeSeparateXYZ"); L(geo.outputs["Normal"], nrm.inputs[0])
    z = pos.outputs["Z"]
    def tex_noise(sc, detail=6):
        n = N("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = sc; n.inputs["Detail"].default_value = detail; L(geo.outputs["Position"], n.inputs["Vector"]); return n.outputs["Fac"]
    warp = N("ShaderNodeTexNoise"); warp.inputs["Scale"].default_value = 1.4; L(geo.outputs["Position"], warp.inputs["Vector"])
    wp = add(geo.outputs["Position"], scale(warp.outputs["Color"], .55))
    def cells(sc):
        vo = N("ShaderNodeTexVoronoi"); vo.feature = "DISTANCE_TO_EDGE"; vo.inputs["Scale"].default_value = sc; L(wp, vo.inputs["Vector"]); return vo.outputs["Distance"]
    albedo = rng(tex_noise(2.3, 9), .35, .68, .35, 1.35)
    ao = N("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = .7; ao.samples = 8
    # light from the lake: strong on faces that look down, stronger the nearer the fire
    depth = rng(z, -DEPTH, 0, 1, 0)
    under = rng(nrm.outputs["Z"], -1, .75, 1, .10)
    near = op("ADD", op("MULTIPLY", op("POWER", depth, 2.2), 1.5), op("ADD", op("MULTIPLY", rng(z, -4.5, 0, .25, .55), 1), 0))
    light = op("MULTIPLY", op("MULTIPLY", under, near), op("MULTIPLY", albedo, op("POWER", ao.outputs["AO"], 1.4)))
    col = scale(rgb((1.0, .30, .055)), op("MULTIPLY", light, 1.15 * (1 - flat_dark)))
    col = add(col, scale(rgb((.020, .010, .012)), albedo))
    # fire in the cracks, mostly deep down and near the lip
    seam = op("ADD", op("MULTIPLY", op("POWER", rng(cells(1.15), 0, .05, 1, 0), 2.0), rng(tex_noise(.7, 2), .44, .62, 0, 1)), op("MULTIPLY", op("POWER", rng(cells(3.4), 0, .04, 1, 0), 2.0), rng(tex_noise(1.9, 2), .52, .66, 0, .6)))
    seam = op("MULTIPLY", seam, op("ADD", op("MULTIPLY", depth, .8), rng(z, -2.2, 0, .25, 1.0)))
    col = add(col, scale(rgb((1.0, .36, .04)), op("MULTIPLY", seam, 1.6 * (1 - flat_dark))))
    # haze: everything far down swims in dull red
    haze = rng(z, -DEPTH, -4, .45, 0)
    col = mix(col, rgb((.17, .022, .008)), haze)
    em = N("ShaderNodeEmission"); L(col, em.inputs["Color"]); ou = N("ShaderNodeOutputMaterial"); L(em.outputs[0], ou.inputs["Surface"])
    return m

def bake(o, name, size, shader):
    me = o.data; me.materials.clear(); me.materials.append(shader)
    t = shader.node_tree; ti = t.nodes.new("ShaderNodeTexImage"); im = bpy.data.images.new(name, size, size, alpha=False); ti.image = im; t.nodes.active = ti
    S = bpy.context.scene; S.render.engine = "CYCLES"; S.cycles.samples = 6; S.render.bake.margin = 8
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type="EMIT")
    px = np.empty(size * size * 4, 'f4'); im.pixels.foreach_get(px); a = np.clip(px.reshape(size, size, 4)[::-1, :, :3], 0, 1)
    Image.fromarray((a * 255 + .5).astype('uint8')).save(f"{TEX}/{name}.jpg", quality=90)
    t.nodes.remove(ti); me.materials[0] = material(name)

# ---------- pictures made from numbers ----------
def tile_noise(n, freq, seed):
    """Smooth noise that repeats: a small random grid, sampled with wrap-around."""
    g = np.random.default_rng(seed).random((freq, freq)); x = np.arange(n) / n * freq; i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f)
    a = g[i % freq][:, i % freq]; b = g[i % freq][:, (i + 1) % freq]; c = g[(i + 1) % freq][:, i % freq]; d = g[(i + 1) % freq][:, (i + 1) % freq]
    return (a * (1 - f[None, :]) + b * f[None, :]) * (1 - f[:, None]) + (c * (1 - f[None, :]) + d * f[None, :]) * f[:, None]

def lava_picture(n=1024):
    y, x = np.mgrid[0:n, 0:n] / n
    wx = x + (tile_noise(n, 7, 1) - .5) * .09 + (tile_noise(n, 19, 2) - .5) * .03; wy = y + (tile_noise(n, 7, 3) - .5) * .09 + (tile_noise(n, 19, 4) - .5) * .03
    cells = 7; pts = np.random.default_rng(9).random((cells, cells, 2))
    d1 = np.full((n, n), 9.0); d2 = np.full((n, n), 9.0)
    cx = np.floor(wx * cells).astype(int); cy = np.floor(wy * cells).astype(int)
    for oy in (-1, 0, 1):
        for ox in (-1, 0, 1):
            ix, iy = cx + ox, cy + oy; p = pts[iy % cells, ix % cells]
            d = np.hypot(wx * cells - (ix + p[..., 0]), wy * cells - (iy + p[..., 1]))
            closer = d < d1; d2 = np.where(closer, d1, np.minimum(d2, d)); d1 = np.where(closer, d, d1)
    edge = d2 - d1; crack = np.clip(1 - edge / .22, 0, 1) ** 1.7
    pool = np.clip((tile_noise(n, 3, 5) - .56) * 6, 0, 1)            # open patches of bare melt
    heat = np.clip(crack + pool * (.55 + .45 * tile_noise(n, 23, 6)), 0, 1)
    crust = (.055 + .10 * tile_noise(n, 31, 7) * tile_noise(n, 11, 8))[..., None] * np.array([1.0, .42, .30])
    stops = np.array([0, .25, .55, .8, 1.0]); cols = np.array([[0, 0, 0], [.42, .02, 0], [.95, .22, .0], [1, .58, .05], [1, .92, .55]])
    fire = np.stack([np.interp(heat, stops, cols[:, k]) for k in range(3)], -1)
    img = np.clip(crust * (1 - heat[..., None]) + fire, 0, 1)
    Image.fromarray((img * 255 + .5).astype('uint8')).save(f"{TEX}/hell_lava.jpg", quality=92)

def flame_picture(cell=128, side=4):
    """Sixteen frames of one tongue of fire, looping, on black (it is added to what is behind)."""
    out = np.zeros((cell * side, cell * side, 3))
    base = [tile_noise(cell, f, 20 + f) for f in (4, 8, 16)]
    for k in range(side * side):
        t = k / (side * side)
        y, x = np.mgrid[0:cell, 0:cell] / cell; h = 1 - y            # 0 at the bottom
        n = sum(np.roll(b, -int(round(t * cell * (1 + i % 2))), 0) * w for i, (b, w) in enumerate(zip(base, (.55, .3, .15))))
        bend = (np.roll(base[0], -int(round(t * cell)), 0) - .5) * .35 * h
        dx = (x - .5 + bend) / (.30 * (1 - h) ** .6 + .02)
        v = np.clip(1 - dx * dx, 0, 1) * np.clip((n - .5) * 3.2 + 1.05 - h * 1.25, 0, 1) * np.clip(h * 9, 0, 1) * np.clip((1 - h) * 3, 0, 1)
        col = np.stack([np.interp(v, [0, .3, .65, 1], c) for c in ((0, .55, 1, 1), (0, .07, .36, .82), (0, .0, .02, .35))], -1)
        out[(k // side) * cell:(k // side + 1) * cell, (k % side) * cell:(k % side + 1) * cell] = col * np.clip(v * 2.2, 0, 1)[..., None]
    Image.fromarray((np.clip(out, 0, 1) * 255 + .5).astype('uint8')).save(f"{TEX}/fx_flame.png")

# ---------- the shapes ----------
def person(at, turn, scale, lie=0.0, seed=0):
    """One of the damned: a thin figure reaching up."""
    r = random.Random(seed); p = Part("person"); m = "hell_dark"; s = scale
    up = r.uniform(.6, 1.0)
    p.tube(m, [(0, 0, .9 * s), (0, .02 * s, 1.2 * s), (0, .06 * s, 1.48 * s)], .12 * s, 7, .09 * s)
    p.ball(m, (r.uniform(-.06, .06) * s, .09 * s, 1.66 * s), .12 * s, n=8)
    for q in (1, -1):
        p.tube(m, [(q * .10 * s, 0, .92 * s), (q * .17 * s, .06 * s, .48 * s), (q * .16 * s, -.02 * s, 0)], .065 * s, 6, .035 * s)
        e = (q * .34 * s, .14 * s, (1.35 + .3 * up + r.uniform(-.3, .2)) * s)
        p.tube(m, [(q * .12 * s, .04 * s, 1.42 * s), e, (q * r.uniform(.1, .5) * s, r.uniform(0, .35) * s, (1.7 + .5 * up + r.uniform(-.4, .2)) * s)], .045 * s, 6, .022 * s)
    o = p.obj(at, turn); o.rotation_euler[0] = lie; return o

def giant(at, turn, h, seed):
    """Something far too big, standing in the fire."""
    p = Part("giant"); m = "hell_dark"; r = random.Random(seed); s = h / 9
    p.tube(m, [(0, 0, -1), (0, .1 * s, 2.2 * s), (0, .3 * s, 4.4 * s), (0, .6 * s, 6.0 * s)], 1.5 * s, 12, 1.7 * s)
    p.ball(m, (0, .45 * s, 6.1 * s), 2.0 * s, (1.35, .8, .8), n=18); p.ball(m, (0, 1.4 * s, 7.4 * s), .95 * s, (.9, 1.1, 1.0), n=16)
    for q in (1, -1):
        p.tube(m, [(q * 2.2 * s, .5 * s, 6.5 * s), (q * 3.6 * s, 1.2 * s, 4.4 * s), (q * 3.2 * s, 2.6 * s, 2.4 * s)], .75 * s, 10, .32 * s)
        for i in range(3): p.tube(m, [(q * 3.2 * s, 2.6 * s, 2.4 * s), (q * (2.9 + .3 * i) * s, 3.3 * s, 2.0 * s), (q * (2.8 + .35 * i) * s, 3.6 * s, 1.1 * s)], .16 * s, 6, .03 * s)
        p.tube(m, [(q * .6 * s, 1.3 * s, 8.0 * s), (q * 1.9 * s, .9 * s, 9.0 * s), (q * 2.5 * s, 1.1 * s, 10.4 * s), (q * 2.0 * s, 1.7 * s, 11.2 * s)], .36 * s, 9, .02 * s)
        p.ball("demon_glow", (q * .36 * s, 2.36 * s, 7.55 * s), .13 * s, (1.4, .6, .7), n=8)
    return p.obj(at, turn)

def chain(p, top, bottom, link=.16):
    a, b = Vector(top), Vector(bottom); d = b - a; n = int(d.length / (link * .78))
    mid = lambda g: a + d * g + Vector((0, 0, -math.sin(math.pi * g) * .5))
    for i in range(n):
        c = mid((i + .5) / n); t = (mid((i + 1) / n) - mid(i / n)).normalized()
        u = t.orthogonal().normalized(); v = t.cross(u)
        side = u if i % 2 else v
        pts = [c + t * (math.cos(k / 10 * 2 * math.pi) * link * .55) + side * (math.sin(k / 10 * 2 * math.pi) * link * .27) for k in range(11)]
        p.tube("hell_iron", [tuple(q) for q in pts], link * .085, 5)

def build():
    # the throat, close to the eye, has its own picture
    zs = [-(i / 44) ** 1.15 * 5.0 for i in range(45)]
    shaft = grid("shaft", zs, 128)
    ledges_near = []
    for i in range(16):
        a = 2 * math.pi * (i / 16 + R.uniform(-.02, .02)); z = R.uniform(-3.6, -.35)
        q = wall_point(a, z, .02); ledges_near.append(lump("knob", q, R.uniform(.08, .2), (1, 1, R.uniform(.5, 1.5)), .45, 2, i))
    shaft = join([shaft] + ledges_near, "hell_shaft")

    zc = [-5.0 - (i / 48) * (DEPTH - 5.0 + .6) for i in range(49)]
    parts = [grid("cavern", zc, 144)]
    folk = []
    # ledges jutting out, with people on them
    for i in range(11):
        a = 2 * math.pi * (i * .618) ; z = -R.uniform(5.8, 13.5); q = wall_point(a, z); inward = R.uniform(1.0, 2.6)
        c = (q[0] * (1 - inward / (2 * math.hypot(q[0], q[1]))), q[1] * (1 - inward / (2 * math.hypot(q[0], q[1]))), z)
        s = lump("ledge", c, inward, (1, 1, .22), .3, 3, 40 + i); s.rotation_euler = (0, 0, 0); parts.append(s)
        for k in range(R.randint(1, 3)):
            at = (c[0] * .86 + R.uniform(-.4, .4), c[1] * .86 + R.uniform(-.4, .4), z + inward * .2)
            folk.append(person(at, R.uniform(0, 360), R.uniform(.9, 1.15), seed=100 + i * 5 + k))
    for i in range(22):
        a = R.uniform(0, 2 * math.pi); r = R.uniform(1.6, 11); h = R.uniform(1.5, 6.5) if r < 5 else R.uniform(3, 12)
        parts.append(spire("spire", (math.cos(a) * r, math.sin(a) * r, -DEPTH - .3), h, R.uniform(.35, 1.2), (R.uniform(-1, 1), R.uniform(-1, 1)), i))
    # one tall crag nearly under the hole, someone clinging near its top
    parts.append(spire("crag", (1.7, -1.1, -DEPTH - .3), 10.5, 1.5, (-.9, .5), 77, 14, 20))
    folk.append(person((1.05, -.62, -8.6), 150, 1.05, seed=7))
    for i in range(30):                                                              # stalactites round the mouth of the cavern
        a = R.uniform(0, 2 * math.pi); r = R.uniform(3.0, 7.5); z = -4.4 - (r - 3) * .55
        s = spire("drip", (math.cos(a) * r, math.sin(a) * r, z + .5), -R.uniform(.5, 2.4), R.uniform(.15, .45), seed=200 + i, sides=8, rings=6); parts.append(s)
        s.data.flip_normals()
    rocks = join(parts, "hell_rock")
    return shaft, rocks, folk

def far_things(folk):
    objs = list(folk)
    for at, turn, h, seed in (((-7.6, 5.4, -DEPTH), 235, 9.5, 1), ((6.8, 7.4, -DEPTH), 140, 7.5, 2), ((-2.0, -9.8, -DEPTH), 10, 11.0, 3)): objs.append(giant(at, turn, h, seed))
    p = Part("chains")
    for a, z0, r1, z1 in ((.5, -.35, 3.4, -9.5), (2.2, -.5, 2.2, -7.0), (3.8, -.3, 5.0, -12.0), (5.1, -.6, 1.6, -6.2), (1.4, -4.4, 7, -14)):
        top = wall_point(a, z0, -.05); chain(p, top, (math.cos(a + .6) * r1, math.sin(a + .6) * r1, z1))
    objs.append(p.obj())
    return objs

def lake_and_falls():
    p = Part("lake")
    n = 72; r = 13.6
    bm = bmesh.new(); rings = [[bm.verts.new((math.cos(2 * math.pi * i / n) * r * g, math.sin(2 * math.pi * i / n) * r * g, -DEPTH + .05 * math.sin(i * 3 + g * 20))) for i in range(n)] for g in (.02, .2, .4, .6, .8, 1.0)]
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
    bm.faces.new(rings[0])
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x / 9, l.vert.co.y / 9)
    me = bpy.data.meshes.new("lake"); bm.normal_update(); bm.to_mesh(me); bm.free(); lake = bpy.data.objects.new("lake", me); bpy.context.collection.objects.link(lake); me.materials.append(material("hell_lava"))
    # rivers of it pouring down the walls
    falls = []
    for i, a in enumerate((.9, 2.5, 3.5, 4.4, 5.8)):
        bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); w = R.uniform(.035, .09); top = -R.uniform(5.5, 9); rows = []
        for j in range(21):
            z = top + (-DEPTH - top) * j / 20; aa = a + .05 * math.sin(j * .7 + i)
            rows.append([bm.verts.new(wall_point(aa + s * w * (1 + .4 * j / 20), z, -.12)) for s in (-1, 0, 1)])
        for j in range(20):
            for k in range(2):
                f = bm.faces.new((rows[j][k], rows[j][k + 1], rows[j + 1][k + 1], rows[j + 1][k]))
                for l, (u, v) in zip(f.loops, ((k * .18, j * .22), ((k + 1) * .18, j * .22), ((k + 1) * .18, (j + 1) * .22), (k * .18, (j + 1) * .22))): l[uv].uv = (u, v)
        me = bpy.data.meshes.new("fall"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("fall", me); bpy.context.collection.objects.link(o); me.materials.append(material("hell_lava")); falls.append(o)
    return join([lake] + falls, "hell_lake")

def rim():
    """The floor broken open: slabs heaved up round the hole, their undersides still glowing."""
    p = Part("hellrim"); r = random.Random(13); n = 30
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n - r.uniform(0, .04); am = (a0 + a1) / 2
        inner = HOLE - r.uniform(0, .07); outer = HOLE + r.uniform(.14, .42); lift = r.uniform(.015, .11); th = r.uniform(.05, .1)
        def P(a, rr, z): return (math.cos(a) * rr, math.sin(a) * rr, z)
        top = [P(a0, inner, lift), P(am, inner - r.uniform(0, .08), lift * 1.2), P(a1, inner, lift * r.uniform(.6, 1.2)), P(a1, outer, .012), P(am, outer + r.uniform(-.05, .12), .012), P(a0, outer, .012)]
        bot = [(x, y, z - th) for x, y, z in top]
        bm = bmesh.new(); vt = [bm.verts.new(v) for v in top]; vb = [bm.verts.new(v) for v in bot]
        bm.faces.new(vt); bm.faces.new(vb[::-1])
        for k in range(6): bm.faces.new((vt[k], vb[k], vb[(k + 1) % 6], vt[(k + 1) % 6]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        p._add(bm, "cellar_earth" if i % 3 else "cellar_stone", Matrix(), 0, False)
        p.tube("demon_glow", [P(a0, inner - .012, lift - th * .8), P(am, inner - .05, lift - th * .85), P(a1, inner - .012, lift - th * .8)], .012, 5)
    for i in range(46):                                                              # rubble thrown out
        a = r.uniform(0, 2 * math.pi); d = HOLE + r.uniform(.2, 1.1) ** 1.4; s = r.uniform(.015, .06)
        p.box(r.choice(("cellar_stone", "cellar_earth")), (math.cos(a) * d, math.sin(a) * d, s * .4), (s * 1.6, s, s * .8), (r.uniform(-30, 30), r.uniform(-30, 30), r.uniform(0, 180)), bevel=0)
    for i in range(13):                                                              # cracks running out across the floor, still hot
        a = 2 * math.pi * i / 13 + r.uniform(-.2, .2); pts = []; d = HOLE + .15
        while d < HOLE + r.uniform(.45, 1.15):
            a += r.uniform(-.13, .13); d += .11; pts.append((math.cos(a) * d, math.sin(a) * d, .004))
        if len(pts) > 2: p.tube("demon_glow", pts, .006, 4, .0012)
    return p.obj()

def shot(out):
    """What you see from standing height beside it (materials shown as the game shows them: unlit)."""
    for m in bpy.data.materials:
        if not m.use_nodes or not (m.name.startswith("hell_") or m.name == "demon_glow"): continue
        t = m.node_tree; tex = next((n for n in t.nodes if n.type == "TEX_IMAGE"), None); em = t.nodes.new("ShaderNodeEmission")
        if tex: t.links.new(tex.outputs["Color"], em.inputs["Color"])
        else: em.inputs["Color"].default_value = [c ** 2.2 for c in MATS[m.name]["color"]] + [1]
        em.inputs["Strength"].default_value = MATS[m.name].get("bright", 1.0)
        if m.name == "demon_glow": em.inputs["Color"].default_value = (1, .3, .02, 1); em.inputs["Strength"].default_value = 4
        o = next(n for n in t.nodes if n.type == "OUTPUT_MATERIAL"); t.links.new(em.outputs[0], o.inputs["Surface"])
    # the cellar floor round the hole
    bm = bmesh.new(); N = 48
    inner = [bm.verts.new((1.25 * math.cos(2 * math.pi * i / N), 1.25 * math.sin(2 * math.pi * i / N), -.004)) for i in range(N)]
    outer = [bm.verts.new((6 * math.cos(2 * math.pi * i / N), 6 * math.sin(2 * math.pi * i / N), -.004)) for i in range(N)]
    for i in range(N): bm.faces.new((inner[i], outer[i], outer[(i + 1) % N], inner[(i + 1) % N]))
    me = bpy.data.meshes.new("fl"); bm.to_mesh(me); bm.free(); f = bpy.data.objects.new("fl", me); bpy.context.collection.objects.link(f); fm = bpy.data.materials.new("flm"); fm.use_nodes = True; fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.08, .06, .045, 1); me.materials.append(fm)
    S = bpy.context.scene; S.render.engine = "CYCLES"; S.cycles.samples = 24; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = 960, 720
    w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.01, .0, .0, 1)
    l = bpy.data.lights.new("l", "POINT"); l.energy = 160; l.color = (1, .33, .07); l.shadow_soft_size = .3; q = bpy.data.objects.new("l", l); q.location = (0, 0, -.5); S.collection.objects.link(q)
    cam = bpy.data.cameras.new("c"); cam.lens = 24; c = bpy.data.objects.new("c", cam); S.collection.objects.link(c); S.camera = c
    for name, pos, at in (("down", (0, -1.75, 1.55), (0, .25, -1.4)), ("over", (.15, -.55, 1.6), (0, .15, -6)), ("far", (2.6, -3.2, 1.6), (0, 0, -.4))):
        c.location = pos; c.rotation_euler = (Vector(at) - Vector(pos)).to_track_quat("-Z", "Y").to_euler(); S.render.filepath = os.path.join(out, "hell_" + name + ".png"); bpy.ops.render.render(write_still=True)

if __name__ == "__main__":
    reset(); flame_picture(); lava_picture()
    shaft, rocks, folk = build()
    for o, name, size in ((shaft, "hell_shaft", 2048), (rocks, "hell_rock", 2048)):
        unwrap(o); bake(o, name, size, rock_shader())
    far = far_things(folk); lake = lake_and_falls()
    hell = join([shaft, rocks, lake] + far, "hell")
    for uvl in hell.data.uv_layers[:]:
        if uvl.name != "UVMap": hell.data.uv_layers.remove(uvl)
    print("hell", export(RES + "/Models/hell.bytes", hell))
    import demon_root; demon_root.face_out(RES + "/Models/hell.bytes")
    lip = rim(); print("hellrim", export(RES + "/Models/hellrim.bytes", lip))
    if "shot" in sys.argv: shot(sys.argv[sys.argv.index("shot") + 1])
