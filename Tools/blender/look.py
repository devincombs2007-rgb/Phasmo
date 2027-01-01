# Renders a shipped .dam in one of its animation frames, lit like a torch in a dark room, to check it by eye.
# usage: python3 look.py out.png model [clip:t] [--views full,face,side,back] [--bright] [--spp 24]
import sys, os, math, argparse; here = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [here, os.path.join(here, "../anim")]
from kit import *
from dam import Dam, fk
from PIL import Image, ImageDraw
ap = argparse.ArgumentParser(); ap.add_argument("out"); ap.add_argument("models", nargs="+"); ap.add_argument("--clip", default="stand:0"); ap.add_argument("--views", default="full,face,side"); ap.add_argument("--bright", action="store_true"); ap.add_argument("--spp", type=int, default=24); ap.add_argument("--height", type=int, default=820)
A = ap.parse_args()

def posed(name, clip, t):
    d = Dam(f"{RES}/Models/{name}.bytes"); n, loop, keys = d.clips[clip]; G = fk(d, keys[int(t * (n - 1)) % n]); M = G @ d.bind
    P = np.c_[d.pos, np.ones(len(d.pos))]; out = np.zeros((len(P), 3))
    for k in range(4): out += d.W[:, k:k + 1] * np.einsum("nij,nj->ni", M[d.J[:, k]][:, :3], P)
    # where the face is and which way it looks, whatever the neck is doing
    hb = d.ix["head"]; rest = np.linalg.inv(d.bind[hb]); T_ = M[hb]; f = (T_ @ np.r_[rest[:3, 3] + (0, .065, .085), 1])[:3]; fwd = T_[:3, :3] @ np.array((0, 0, 1.0)); up = T_[:3, :3] @ np.array((0, 1.0, 0))
    return d, out[:, [0, 2, 1]], (f[[0, 2, 1]], fwd[[0, 2, 1]], up[[0, 2, 1]])

def scene(name):
    reset(); sc = bpy.context.scene; clip, t = A.clip.split(":"); d, P, headat = posed(name, clip, float(t))
    T = np.vstack([t for _, t in d.subs])[:, [0, 2, 1]]; me = bpy.data.meshes.new(name); me.from_pydata(P.tolist(), [], T.tolist())
    me.polygons.foreach_set("material_index", np.repeat(np.arange(len(d.subs)), [len(t) for _, t in d.subs]).astype("i4")); uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", d.uv[T.reshape(-1)].astype("f4").reshape(-1))
    for m, _ in d.subs:
        mat = material(m); me.materials.append(mat)
        if MATS[m].get("own"):   # as Build.cs does it: a mask map's alpha is the smoothness, else the material's one number
            b = next(x for x in mat.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); mk = f"{RES}/Textures/{MATS[m]['tex']}_m.png"; t_ = mat.node_tree
            if os.path.exists(mk):
                i = t_.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(mk, check_existing=True); i.image.colorspace_settings.name = "Non-Color"; inv = t_.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1; t_.links.new(i.outputs["Alpha"], inv.inputs[1]); t_.links.new(inv.outputs[0], b.inputs["Roughness"])
            elif not b.inputs["Roughness"].links: b.inputs["Roughness"].default_value = 1 - (MATS[m].get("smooth") or .3)
    me.polygons.foreach_set("use_smooth", np.ones(len(T), bool)); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = A.spp; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.cycles.transparent_max_bounces = 24
    sc.view_settings.view_transform = "AgX"; sc.view_settings.exposure = 0
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.03, .035, .045, 1) if not A.bright else (.25, .26, .28, 1); bg.inputs[1].default_value = 1
    fl = bpy.data.meshes.new("floor"); fl.from_pydata([(-6, -6, 0), (6, -6, 0), (6, 6, 0), (-6, 6, 0)], [], [(0, 1, 2, 3)]); m = bpy.data.materials.new("f"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.035, .03, .028, 1); m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .8; fl.materials.append(m); sc.collection.objects.link(bpy.data.objects.new("floor", fl))
    wl = bpy.data.meshes.new("wall"); wl.from_pydata([(-6, -1.7, 0), (6, -1.7, 0), (6, -1.7, 4), (-6, -1.7, 4)], [], [(0, 3, 2, 1)]); wm = bpy.data.materials.new("wm"); wm.use_nodes = True; wm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.05, .052, .05, 1); wl.materials.append(wm); sc.collection.objects.link(bpy.data.objects.new("wall", wl))
    return sc, P, headat

def light(sc, kind, loc, energy, color, target, size=.15, spot=None):
    L = bpy.data.lights.new("l", "SPOT" if spot else kind); L.energy = energy; L.color = color
    if spot: L.spot_size = math.radians(spot); L.spot_blend = .6; L.shadow_soft_size = size
    elif kind == "AREA": L.size = size
    else: L.shadow_soft_size = size
    o = bpy.data.objects.new("l", L); o.location = loc; o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); return o

def shoot(sc, cam_at, look, lens, w, h, path):
    for o in [o for o in sc.collection.objects if o.type in ("CAMERA", "LIGHT")]: bpy.data.objects.remove(o)
    cam = bpy.data.cameras.new("c"); cam.lens = lens; o = bpy.data.objects.new("c", cam); o.location = cam_at; o.rotation_euler = (Vector(look) - Vector(cam_at)).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); sc.camera = o
    c = Vector(cam_at); l = Vector(look); fwd = (l - c).normalized(); right = fwd.cross(Vector((0, 0, 1))).normalized(); k = (l - c).length
    light(sc, "SPOT", c + right * .25 * k + Vector((0, 0, .22 * k)), 26 * k * k, (1, .93, .83), l, .03, 55)          # the torch
    light(sc, "AREA", l + Vector((-1.6, -.9, .9)), 28, (.45, .58, .85), l, .6)                                      # cold rim from a window
    light(sc, "AREA", l + Vector((1.5, 1.0, -.2)), 5 if not A.bright else 40, (.8, .82, .9), l, 1.2)
    sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.filepath = path; bpy.ops.render.render(write_still=True)

tiles = []
for name in A.models:
    sc, P, hd = scene(name); top = float(P[:, 2].max()); mid = Vector((float(np.median(P[:, 0])), float(np.median(P[:, 1])), top * .52)); H = A.height
    face = Vector(hd[0].tolist()); fwd = Vector(hd[1].tolist()).normalized(); side = fwd.cross(Vector((0, 0, 1))).normalized(); d = max(top, 1.5) / 1.95
    for v in A.views.split(","):
        path = f"/tmp/look_{name}_{v}.png"
        if v == "full": shoot(sc, mid + Vector((.9 * d, 3.5 * d, .2)), mid, 58, int(H * .56), H, path)
        elif v == "side": shoot(sc, mid + Vector((3.6 * d, .35, .1)), mid, 58, int(H * .56), H, path)
        elif v == "back": shoot(sc, mid + Vector((-.8, -1.55, .3)) * 2.0 * d, mid, 58, int(H * .56), H, path)
        elif v == "face": shoot(sc, face + (fwd * .74 - side * .22 + Vector((0, 0, .02))), face, 75, int(H * .82), H, path)
        elif v == "front": shoot(sc, face + fwd * .8 + Vector((0, 0, .02)), face, 75, int(H * .82), H, path)
        tiles.append((name, Image.open(path).convert("RGB")))
W = sum(t.width for _, t in tiles); H = tiles[0][1].height; im = Image.new("RGB", (W, H)); x = 0; dr = ImageDraw.Draw(im); last = None
for n, t in tiles:
    im.paste(t, (x, 0))
    if n != last: dr.text((x + 8, 8), n, fill=(190, 190, 190)); last = n
    x += t.width
im.save(A.out); print("saved", A.out)
