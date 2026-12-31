# Brings in free CC0 models from Poly Haven (see Assets/Resources/LICENSES.txt) and turns them into PHASMO's own format.
# Needs the source files: PHASMO_SRC=<folder with the polyhaven-models-* repos>. The converted files are already in the project, so the build never needs this.
import glob; from kit import *; from PIL import Image
SRC=os.environ.get("PHASMO_SRC","/home/claude/src/z"); TEX=RES+"/Textures"; ADDED={}
def _find(a): f=glob.glob(f"{SRC}/polyhaven-models-*/{a}/2k/{a}_2k.gltf"); assert f,"no asset "+a; return f[0]
def _save(src,dst,size,mode="RGB"):
    if os.path.exists(dst): return
    im=Image.open(src).convert(mode); im.thumbnail((size,size),Image.LANCZOS); im.save(dst,quality=88) if dst.endswith("jpg") else im.save(dst)
def _mats(path,size,tint):
    """Writes each material's textures once and adds it to materials.json."""
    g=json.load(open(path)); d=os.path.dirname(path); im=[os.path.join(d,i["uri"].replace("%20"," ")) for i in g.get("images",[])]; tx=[t.get("source") for t in g.get("textures",[])]; out={}
    for m in g.get("materials",[]):
        n="ph_"+"".join(c if c.isalnum() else "_" for c in m["name"]).lower(); p=m.get("pbrMetallicRoughness",{}); f=lambda q:im[tx[q["index"]]] if q else None; c,a,k=f(p.get("baseColorTexture")),f(p.get("metallicRoughnessTexture")),f(m.get("normalTexture")); cut=m.get("alphaMode","OPAQUE")
        if not c: out[m["name"]]="glass" if cut=="BLEND" or "glass" in n else "black_plastic"; continue
        if "glass" in n and cut=="BLEND": out[m["name"]]="glass"; continue
        t=n+(f"_{tint[0]}" if tint else ""); e=dict(tex=n,meters=0,metal=0,color=list(tint[1]) if tint else [1,1,1],own=1)
        if cut!="OPAQUE" and Image.open(c).mode in("RGBA","LA","P"): _save(c,f"{TEX}/{n}.png",size,"RGBA"); e["leaf"]=1
        else: _save(c,f"{TEX}/{n}.jpg",size)
        if k: _save(k,f"{TEX}/{n}_n.jpg",size)
        if a: _save(a,f"{TEX}/{n}_arm.jpg",size)
        MATS[t]=ADDED[t]=e; out[m["name"]]=t
    return out
def load(a,parts=None,drop=(),tris=None,size=1024,tint=None,scale=1,loc=(0,0,0),rot=0,tilt=(0,0),at=None,swap=None,feet=True):
    """One asset, facing +y, standing on z=0 at loc. parts/drop pick pieces by name; at = part names whose centre becomes the origin."""
    f=_find(a); old=set(bpy.data.objects); mt=_mats(f,size,tint); bpy.ops.import_scene.gltf(filepath=f); new=[o for o in bpy.data.objects if o not in old]; bpy.context.view_layer.update(); ms=[]
    for o in new:
        if o.type!="MESH": continue
        if parts and not any(p in o.name for p in parts) or any(p in o.name for p in drop): continue
        if not o.data.materials: continue                                    # rigging helpers that some files carry
        me=o.data.copy(); q=bpy.data.objects.new(a,me); me.shape_keys and q.shape_key_clear(); me.transform(o.matrix_world); bpy.context.collection.objects.link(q); ms.append(q)
        for i,m in enumerate(me.materials): b=m.name.split(".0")[0] if m.name not in mt else m.name; w=mt.get(b,mt.get(m.name)) or next(iter(mt.values())); me.materials[i]=material((swap or {}).get(w,w))
        while len(me.uv_layers)>1: me.uv_layers.remove(me.uv_layers[-1])
        me.uv_layers[0].name="UVMap"
    for o in new: bpy.data.objects.remove(o)
    o=join(ms); me=o.data; s=scale if isinstance(scale,(tuple,list)) else (scale,)*3
    n=len(me.vertices); P=np.empty(n*3,'f4'); me.vertices.foreach_get("co",P); P=P.reshape(-1,3); lo,hi=P.min(0),P.max(0); c=((lo+hi)/2); base=lo[2] if feet else 0
    if feet=="top": base=hi[2]
    me.transform(Matrix.Translation(loc)@Matrix.Rotation(math.radians(rot+180),4,"Z")@Euler([math.radians(tilt[0]),math.radians(tilt[1]),0]).to_matrix().to_4x4()@Matrix.Diagonal((*s,1))@Matrix.Translation((-c[0],-c[1],-base)))
    me.calc_loop_triangles(); t=len(me.loop_triangles)
    if tris and t>tris: m=o.modifiers.new("d","DECIMATE"); m.ratio=tris/t; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier="d")
    return o
def join(ms):
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in ms]; bpy.context.view_layer.objects.active=ms[0]; len(ms)>1 and bpy.ops.object.join(); return bpy.context.view_layer.objects.active
def merge(name,*things):
    """Joins imported assets and home-made Parts into one model."""
    o=join([t.obj() if isinstance(t,Part) else t for t in things]); o.name=name; return o
def surface(name,src,meters,size=2048,color=(1,1,1),pat="polyhaven-textures-*"):
    f=glob.glob(f"{SRC}/{pat}/{src}/2k/{src}_diff_2k.jpg"); assert f,src; d=f[0][:-len("diff_2k.jpg")]; _save(f[0],f"{TEX}/{name}.jpg",size); _save(d+"nor_gl_2k.jpg",f"{TEX}/{name}_n.jpg",size); _save(d+"arm_2k.jpg",f"{TEX}/{name}_arm.jpg",size); MATS[name]=ADDED[name]=dict(tex=name,meters=meters,metal=0,color=list(color),own=1)
def commit():
    p=RES+"/materials.json"; j=json.load(open(p)); j.update(ADDED); json.dump(j,open(p,"w"),separators=(",",":"),indent=None)
