# Real bodies and real motion capture from Microsoft Rocketbox (MIT). PHASMO_PEOPLE=<Microsoft-Rocketbox checkout>. Converted files are already in the project.
import glob; from kit import *; from PIL import Image, ImageFilter; from scipy import ndimage as ndi
RB=os.environ.get("PHASMO_PEOPLE","/home/claude/src/rb")+"/Assets"; TEX=RES+"/Textures"; ADD={}
FLIP=Matrix.Rotation(math.pi,4,"Z"); RENAME={"Bip01 Head":"head","Bip01 R Hand":"handR","Bip01 L Hand":"handL","Bip01 MJaw":"jaw","Bip01 Pelvis":"hips"}; nm=lambda n:RENAME.get(n,n.replace("Bip01 ",""))
def body(who):
    """Returns the mesh in metres facing +y and the skeleton as name -> (parent, matrix)."""
    d=glob.glob(f"{RB}/Avatars/*/{who}")[0]; was=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{d}/Export/{who}.fbx"); new=[o for o in bpy.data.objects if o not in was]; arm=next(o for o in new if o.type=="ARMATURE"); ms=[o for o in new if o.type=="MESH"]; out=[]
    J={}
    for b in arm.data.bones: M=FLIP@arm.matrix_world@b.matrix_local; J[nm(b.name)]=(nm(b.parent.name) if b.parent else None,Matrix.LocRotScale(M.to_translation(),M.to_quaternion(),None))
    for o in ms:
        me=o.data.copy(); me.transform(FLIP@o.matrix_world); q=bpy.data.objects.new(who,me); bpy.context.collection.objects.link(q); [setattr(g,"name",nm(g.name)) for g in list(q.vertex_groups)] if len(q.vertex_groups) else [q.vertex_groups.new(name=nm(g.name)) for g in o.vertex_groups]
        while len(me.uv_layers)>1: me.uv_layers.remove(me.uv_layers[-1])
        me.uv_layers[0].name="UVMap"; me.free_normals_split() if hasattr(me,"free_normals_split") else None; [setattr(p,"use_smooth",True) for p in me.polygons]; out.append(q)
    for o in new: bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in out]; bpy.context.view_layer.objects.active=out[0]; len(out)>1 and bpy.ops.object.join(); return bpy.context.view_layer.objects.active,J,d
def subdivide(o,n=1):
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.00002); bm.to_mesh(o.data); bm.free(); m=o.modifiers.new("s","SUBSURF"); m.levels=n; m.uv_smooth="PRESERVE_BOUNDARIES"; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier="s"); o.data.normals_split_custom_set_from_vertices([(0,0,0)]*len(o.data.vertices)) if False else None
def reshape(o,J,S):
    """Stretches and thins bone by bone. S: name -> (length, thickness)."""
    N={}; R={}
    for b,(p,M) in J.items():
        h=M.to_translation(); q=M.to_3x3(); R[b]=q
        if p is None: N[b]=h.copy()
        else: l,t=S.get(p,(1,1)); off=R[p].inverted()@(h-J[p][1].to_translation()); N[b]=N[p]+R[p]@Vector((off.x*l,off.y*t,off.z*t))
    me=o.data; n=len(me.vertices); P=np.empty(n*3,'f4'); me.vertices.foreach_get("co",P); P=P.reshape(-1,3); out=np.zeros_like(P); tot=np.zeros(n); ix={g.index:g.name for g in o.vertex_groups}; W={}
    for v in me.vertices:
        for g in v.groups: W.setdefault(ix[g.group],[]).append((v.index,g.weight))
    for b,l in W.items():
        if b not in J: continue
        i=np.array([a for a,_ in l]); w=np.array([c for _,c in l]); q=np.array(R[b]); L,t=S.get(b,(1,1)); loc=(P[i]-np.array(J[b][1].to_translation()))@q; out[i]+=w[:,None]*(np.array(N[b])+(loc*np.array([L,t,t]))@q.T); tot[i]+=w
    out[tot>0]/=tot[tot>0][:,None]; out[tot==0]=P[tot==0]; dz=-float(out[:,2].min()); out[:,2]+=dz; N={b:v+Vector((0,0,dz)) for b,v in N.items()}
    if "jaw" in o.vertex_groups and "Neck" in o.vertex_groups:   # an open mouth must not drag the throat with it
        jw=o.vertex_groups["jaw"]; nk=o.vertex_groups["Neck"]; floor=N["jaw"].z-.045
        for v in me.vertices:
            for g in v.groups:
                if g.group==jw.index and g.weight>0:
                    k=max(0.,min(1.,(floor+.02-out[v.index,2])/.02))
                    if k>0: w=g.weight; jw.add([v.index],w*(1-k),"REPLACE"); nk.add([v.index],w*k,"ADD")
    me.vertices.foreach_set("co",out.astype('f4').ravel()); me.update()
    return {b:(p,Matrix.LocRotScale(N[b],M.to_quaternion(),None)) for b,(p,M) in J.items()}
def skeleton(J):
    a=bpy.data.armatures.new("rig"); o=bpy.data.objects.new("rig",a); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode="EDIT")
    for n,(p,M) in J.items(): b=a.edit_bones.new(n); b.head=(0,0,0); b.tail=(0,.05,0); b.matrix=M; b.parent=a.edit_bones[p] if p else None
    bpy.ops.object.mode_set(mode="OBJECT"); return o
_cache={}
def mocap(clip):
    """name -> per-frame rotations in body space, plus the hips path."""
    if clip in _cache: return _cache[clip]
    old=set(bpy.data.objects); fps=bpy.context.scene.render.fps; bpy.ops.import_scene.fbx(filepath=glob.glob(f"{RB}/Animations/*/{clip}.max.fbx")[0]); new=[o for o in bpy.data.objects if o not in old]; a=next(o for o in new if o.type=="ARMATURE"); f0,f1=[int(x) for x in a.animation_data.action.frame_range]; fr=[]
    for f in range(f0,f1+1): bpy.context.scene.frame_set(f); W=FLIP@a.matrix_world; fr.append(({nm(b.name):(W@b.matrix).to_quaternion() for b in a.pose.bones},(W@a.pose.bones["Bip01 Pelvis"].matrix).to_translation()))
    for o in new: bpy.data.objects.remove(o)
    _cache[clip]=fr; return fr
class Pose:
    """A pose as body-space rotations. Turning a bone turns everything below it."""
    def __init__(s,J,arm): s.J=J; s.arm=arm; s.kids={}; [s.kids.setdefault(p,[]).append(b) for b,(p,_) in J.items()]; s.rest={b:M.to_quaternion() for b,(p,M) in J.items()}; s.hip=J["hips"][1].to_translation()
    def start(s): s.R={b:q.copy() for b,q in s.rest.items()}; s.at=s.hip.copy(); return s
    def take(s,clip,t,loop=True,amt=1,hip=1):
        s.start(); fr=mocap(clip); n=len(fr)-(1 if loop else 0); x=t*n; i=int(x)%len(fr); j=(i+1)%len(fr) if loop else min(len(fr)-1,i+1); g=x-int(x); A,B=fr[i],fr[j]; h0=sum((q[1] for q in fr),Vector())/len(fr); k=s.hip.z/h0.z
        for b in s.R:
            if b in A[0]:
                q=A[0][b].slerp(B[0][b],g); s.R[b]=s.rest[b].slerp(q,amt) if amt<1 else q
        p=A[1].lerp(B[1],g); s.at=Vector(((p.x-h0.x)*k*hip,(p.y-h0.y)*k*hip*0,p.z*k)); return s
    def turn(s,b,x=0,y=0,z=0,q=None):
        q=q or Euler([math.radians(v) for v in(x,y,z)]).to_quaternion()
        def go(n): s.R[n]=q@s.R[n]; [go(c) for c in s.kids.get(n,())]
        go(b); return s
    def aim(s,b,d,k=1):
        """Points a bone (its own length axis) at a direction; k blends."""
        cur=s.R[b]@Vector((1,0,0)); q=cur.rotation_difference(Vector(d).normalized()); q=Quaternion().slerp(q,k); return s.turn(b,q=q)
    def curl(s,side,a,thumb=None):
        for f in "1234":
            for e,m in(("",.8),("1",1.1),("2",.8)): ax=s.R[f"{side} Finger{f}{e}"]@Vector((0,0,1)); s.turn(f"{side} Finger{f}{e}",q=Quaternion(ax,math.radians(a*m*s.sgn)))
        return s
    sgn=1
    def put(s):
        P={}
        for b,(p,M) in s.J.items(): P[b]=s.at if p is None else P[p]+s.R[p]@(s.rest[p].inverted()@(M.to_translation()-s.J[p][1].to_translation()))
        s.P=P
        for b,(p,M) in s.J.items():
            W=Matrix.LocRotScale(P[b],s.R[b],None); L=(Matrix.LocRotScale(P[p],s.R[p],None).inverted()@W) if p else W; r=(s.J[p][1].inverted()@M) if p else M; pb=s.arm.pose.bones[b]; pb.rotation_mode="QUATERNION"; pb.matrix_basis=r.inverted()@L
        return s
    def ground(s,key=None):
        """Feet on the floor: every frame, or once for a whole clip when key is given."""
        rest=min(s.J[b][1].to_translation().z for b in("L Toe0","R Toe0")); low=min(s._z(b) for b in("L Toe0","R Toe0")+(("L Foot","R Foot") if key=="crouch" else ()))
        if key is None: s.at.z+=rest-low; return s
        s.at.z+=s.lift.get(key,0); return s
    def level(s,clips):
        """Measures each looping clip so its lowest step just touches the floor."""
        s.lift={}; rest=min(s.J[b][1].to_translation().z for b in("L Toe0","R Toe0"))
        for k,c in clips.items():
            low=9
            for i in range(24): s.take(c,i/24); low=min(low,min(s._z(b) for b in("L Toe0","R Toe0")))
            s.lift[k]=rest-low
    def _z(s,b):
        z=s.at.z; ch=[]
        while b: ch.append(b); b=s.J[b][0]
        for c,p in zip(ch,ch[1:]): z+=(s.R[p]@(s.rest[p].inverted()@(s.J[c][1].to_translation()-s.J[p][1].to_translation()))).z
        return z
from mathutils import Quaternion
def attach(o,J): a=skeleton(J); o.parent=a; m=o.modifiers.new("arm","ARMATURE"); m.object=a; return a
def tex(name,col,nor=None,rough=None,q=90):
    """colour/normal arrays 0..1; rough is an array of roughness."""
    Image.fromarray((np.clip(col[...,:3],0,1)*255).astype('uint8')).save(f"{TEX}/{name}.jpg",quality=q)
    if nor is not None: (nor if isinstance(nor,Image.Image) else Image.fromarray((np.clip(nor,0,1)*255).astype('uint8'))).convert("RGB").save(f"{TEX}/{name}_n.jpg",quality=q)
    if rough is not None: h=rough.shape; Image.fromarray((np.dstack([np.ones(h),np.clip(rough,.04,1),np.zeros(h)])*255).astype('uint8')).save(f"{TEX}/{name}_arm.jpg",quality=q)
    MATS[name]=ADD[name]=dict(tex=name,meters=0,metal=0,color=[1,1,1],own=1)
img=lambda p,m="RGB":np.asarray(Image.open(p).convert(m),float)/255
def commit(): p=RES+"/materials.json"; j=json.load(open(p)); j.update(ADD); json.dump(j,open(p,"w"),separators=(",",":"))
# ---------------------------------------------------------------- the investigator
CLIPS={}
# The four you can play. The first is the investigator the game started with; Core/Cast.cs lists them in this order.
CAST=dict(hunter="Male_Adult_05", hunter2="Female_Adult_04", hunter3="Male_Adult_04", hunter4="Female_Adult_12")
def investigator(name="hunter"):
    who=CAST[name]; CLIPS.clear()
    o,J,d=body(who); subdivide(o,1); pre=os.path.basename(glob.glob(d+"/Textures/*_body_color.tga")[0])[:-15]
    for part in("body","head"):
        f=lambda k:f"{d}/Textures/{pre}_{part}_{k}.tga"; c=img(f("color")); s=img(f("specular")).mean(2); tex(name+"_"+part,c,Image.open(f("normal")),.88-.45*s)
    op=glob.glob(f"{d}/Textures/{pre}_opacity_color.tga")
    if op: im=Image.open(op[0]).convert("RGBA").resize((1024,1024)); im.save(f"{TEX}/{name}_hair.png"); MATS[name+"_hair"]=ADD[name+"_hair"]=dict(tex=name+"_hair",meters=0,metal=0,color=[1,1,1],own=1,leaf=1)
    for i,m in enumerate(o.data.materials): o.data.materials[i]=material(name+("_hair" if "opacity" in m.name else "_head" if "head" in m.name else "_body"))
    o.name=name; a=attach(o,J); X=Pose(J,a); X.level(dict(walk="m_walk_neutral_01",run="m_run_neutral_01",crouch="m_crouch_idle")); s=lambda t,k=1,q=0:math.sin(2*math.pi*(t*k+q))
    def hold(k=1,low=0):   # right hand carries the gear in front of the chest, left hand steadies the light
        X.aim("R UpperArm",(.30,.28,-.92),k).aim("R Forearm",(-.10,.93,.02+low),k).aim("handR",(-.16,.95,.02),k); X.curl("R",30)
    def idle(t): X.take("m_idle_breathe_01",t,amt=1); hold(.92); X.ground().put()
    def walk(t): X.take("m_walk_neutral_01",t); hold(.85); X.ground("walk").put()
    def run(t): X.take("m_run_neutral_01",t); hold(.45,.2); X.ground("run").put()
    def crouch(t): X.take("m_crouch_idle",t); hold(.8,.1); X.ground().put()
    def look(t): X.take("m_idle_look_around_02",t); hold(.9); X.ground().put()
    def dead(t):
        X.take("m_idle_breathe_01",0); X.at=Vector((0,0,.13)); X.turn("hips",x=88); X.aim("R UpperArm",(.85,.30,-.05)).aim("R Forearm",(.55,-.80,.0)).aim("L UpperArm",(-.80,.45,-.05)).aim("L Forearm",(-.55,.60,-.02)).aim("R Thigh",(.30,.95,.02)).aim("R Calf",(-.35,.93,-.02)).aim("L Thigh",(-.16,.98,.06)).aim("L Calf",(-.05,.99,-.06)); X.turn("head",z=38,y=-14); X.put()
    n=lambda c:len(mocap(c))-1
    CLIPS.update(idle=(min(240,n("m_idle_breathe_01")),True,idle),walk=(n("m_walk_neutral_01"),True,walk),run=(n("m_run_neutral_01"),True,run),crouch=(min(150,n("m_crouch_idle")),True,crouch),look=(min(240,n("m_idle_look_around_02")),True,look),dead=(2,True,dead)); return o,a,X
if __name__=="__main__":
    import sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../anim")); import bake
    for name in [a for a in sys.argv[1:] if a in CAST] or list(CAST):
        reset(); o,a,X=investigator(name); commit(); print("OUT",name,export(f"{RES}/Models/{name}.bytes",o,a,CLIPS),len(a.data.bones),{k:v[0] for k,v in CLIPS.items()})
        bake.bake(name)   # the clips the game plays come from Tools/anim/bake.py, which replaces the ones exported above
