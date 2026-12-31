"""The motion capture clips (Microsoft Rocketbox, MIT) as plain arrays. Reading FBX needs Blender's Python (bpy);
the result is cached, so baking again is quick. PHASMO_PEOPLE=<Microsoft-Rocketbox checkout>."""
import glob, os, sys, numpy as np
RB = os.environ.get("PHASMO_PEOPLE", "/home/claude/src/rb") + "/Assets"; CACHE = "/tmp/phasmo_mocap"
RENAME = {"Bip01 Head": "head", "Bip01 R Hand": "handR", "Bip01 L Hand": "handL", "Bip01 MJaw": "jaw", "Bip01 Pelvis": "hips"}

def load(clip):
    """(bone names, [frames, bones, 3, 3] body-space rotations, [frames, 3] hips). Body space: +x right, +y forward, +z up."""
    f = f"{CACHE}/{clip}.npz"
    if not os.path.exists(f): extract(clip, f)
    z = np.load(f, allow_pickle=False); return [str(n) for n in z["names"]], z["rot"], z["hips"]

def extract(clip, out):
    import bpy, math
    from mathutils import Matrix
    FLIP = Matrix.Rotation(math.pi, 4, "Z"); nm = lambda n: RENAME.get(n, n.replace("Bip01 ", ""))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    found = glob.glob(f"{RB}/Animations/*/{clip}.max.fbx")
    if not found: sys.exit(f"no motion capture {clip} under {RB}")
    bpy.ops.import_scene.fbx(filepath=found[0]); a = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    f0, f1 = [int(x) for x in a.animation_data.action.frame_range]; names = [nm(b.name) for b in a.pose.bones]; rot = []; hips = []
    for fr in range(f0, f1+1):
        bpy.context.scene.frame_set(fr); W = FLIP @ a.matrix_world
        rot.append([np.array((W @ b.matrix).to_quaternion().to_matrix()) for b in a.pose.bones]); hips.append(np.array((W @ a.pose.bones["Bip01 Pelvis"].matrix).to_translation()))
    os.makedirs(os.path.dirname(out), exist_ok=True); np.savez_compressed(out, names=names, rot=np.array(rot, "f4"), hips=np.array(hips, "f4"))
