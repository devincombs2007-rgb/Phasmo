# Sculpts bodies from blended shapes (distance fields), skins them to a skeleton and poses them.
from kit import *; from skimage import measure
V=lambda *a:np.array(a,float)
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def smax(a,b,k): return -smin(-a,-b,k)
class Sculpt:
    def __init__(s,lo,hi,res):
        s.lo=V(*lo); s.res=res; ax=[np.arange(l,h,res,dtype='f4') for l,h in zip(lo,hi)]; s.X,s.Y,s.Z=np.meshgrid(*ax,indexing="ij"); s.d=np.full(s.X.shape,9.,'f4')
    def cap(s,a,b,r0,r1=None,sq=None):
        a,b=V(*a),V(*b); r1=r0 if r1 is None else r1; ba=b-a; px,py,pz=s.X-a[0],s.Y-a[1],s.Z-a[2]; h=np.clip((px*ba[0]+py*ba[1]+pz*ba[2])/(ba@ba+1e-9),0,1); q=sq or (1,1,1); return np.sqrt(((px-ba[0]*h)/q[0])**2+((py-ba[1]*h)/q[1])**2+((pz-ba[2]*h)/q[2])**2)-(r0+(r1-r0)*h)
    def ell(s,c,r): r=V(*r); k=np.sqrt(((s.X-c[0])/r[0])**2+((s.Y-c[1])/r[1])**2+((s.Z-c[2])/r[2])**2); return (k-1)*r.min()
    def add(s,f,k=.02): s.d=smin(s.d,f,k); return s
    def cut(s,f,k=.01): s.d=smax(s.d,-f,k); return s
    def mesh(s,tris):
        v,f,_,_=measure.marching_cubes(s.d,0,spacing=(s.res,)*3); v=v+s.lo; me=bpy.data.meshes.new("s"); me.from_pydata(v.tolist(),[],f[:,::-1].tolist()); o=bpy.data.objects.new("s",me); bpy.context.collection.objects.link(o)
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); 
        for _ in range(2): bmesh.ops.smooth_vert(bm,verts=bm.verts,factor=.4,use_axis_x=True,use_axis_y=True,use_axis_z=True)
        bm.to_mesh(me); bm.free()
        if len(f)>tris: m=o.modifiers.new("d","DECIMATE"); m.ratio=tris/len(f); bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier="d")
        for p in o.data.polygons: p.use_smooth=True
        return o
def rig(J):
    """J: name -> (parent, head, tail)."""
    a=bpy.data.armatures.new("rig"); o=bpy.data.objects.new("rig",a); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode="EDIT")
    for n,(p,h,t) in J.items(): b=a.edit_bones.new(n); b.head,b.tail=h,t; b.parent=a.edit_bones[p] if p else None
    bpy.ops.object.mode_set(mode="OBJECT"); return o
def weigh(o,J,only=None,power=5,override=None):
    me=o.data; n=len(me.vertices); P=np.empty(n*3,'f4'); me.vertices.foreach_get("co",P); P=P.reshape(-1,3); names=[b for b in J if (only is None or only(b))]; D=[]
    for b in names: a,t=V(*J[b][1]),V(*J[b][2]); ba=t-a; h=np.clip(((P-a)@ba)/(ba@ba+1e-9),0,1); D.append(np.linalg.norm(P-a-h[:,None]*ba,axis=1))
    D=np.array(D).T; w=1/np.maximum(D,.004)**power; w/=w.max(1,keepdims=True); w[w<.12]=0; w/=w.sum(1,keepdims=True); G={b:o.vertex_groups.new(name=b) for b in names}
    for i in range(n):
        ov=override and override(P[i]); 
        if ov:
            for b,x in ov.items(): (G.get(b) or G.setdefault(b,o.vertex_groups.new(name=b))).add([i],x,"REPLACE")
        else:
            for k in np.nonzero(w[i])[0]: G[names[k]].add([i],float(w[i,k]),"REPLACE")
def join(objs):
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join(); return objs[0]
def bind(o,a): o.parent=a; m=o.modifiers.new("arm","ARMATURE"); m.object=a
class Pose:
    def __init__(s,arm): s.a=arm; s.begin()
    def begin(s):
        for b in s.a.pose.bones: b.rotation_mode="QUATERNION"; b.matrix_basis=Matrix()
        return s
    def r(s,b,x=0,y=0,z=0):
        B=s.a.pose.bones.get(b)
        if B: L=B.bone.matrix_local.to_3x3(); R=Euler([math.radians(q) for q in (x,y,z)]).to_matrix(); B.rotation_quaternion=(L.inverted()@R@L).to_quaternion()@B.rotation_quaternion
        return s
    def m(s,b,x,y,z): B=s.a.pose.bones[b]; B.location=B.bone.matrix_local.to_3x3().inverted()@Vector((x,y,z)); return s
def bake_skin(o,slot,out,colour,bump,size=2048,smooth=.38):
    """Paints one material's surface: per-vertex colour plus fine shader detail, baked to a texture."""
    me=o.data; m=me.materials[slot]; m.node_tree.nodes.clear(); t=m.node_tree; L=t.links.new; N=t.nodes.new; at=me.color_attributes.new("c","FLOAT_COLOR","POINT"); P=np.empty(len(me.vertices)*3,'f4'); me.vertices.foreach_get("co",P); at.data.foreach_set("color",np.hstack([colour(P.reshape(-1,3)),np.ones((len(me.vertices),1))]).astype('f4').ravel())
    a=N("ShaderNodeVertexColor"); a.layer_name="c"; tc=N("ShaderNodeTexCoord"); no=N("ShaderNodeTexNoise"); no.inputs["Scale"].default_value=70; no.inputs["Detail"].default_value=8; L(tc.outputs["Object"],no.inputs["Vector"]); vo=N("ShaderNodeTexVoronoi"); vo.feature="DISTANCE_TO_EDGE"; vo.inputs["Scale"].default_value=17; wn=N("ShaderNodeTexNoise"); wn.inputs["Scale"].default_value=9; mx=N("ShaderNodeVectorMath"); mx.operation="ADD"; L(tc.outputs["Object"],wn.inputs["Vector"]); sc=N("ShaderNodeVectorMath"); sc.operation="SCALE"; sc.inputs["Scale"].default_value=.13; L(wn.outputs["Color"],sc.inputs[0]); L(tc.outputs["Object"],mx.inputs[0]); L(sc.outputs[0],mx.inputs[1]); L(mx.outputs[0],vo.inputs["Vector"])
    ve=N("ShaderNodeMapRange"); ve.inputs["From Max"].default_value=.035; ve.inputs["To Min"].default_value=.80 if bump>.5 else 1; L(vo.outputs[0],ve.inputs["Value"]); mo=N("ShaderNodeMapRange"); mo.inputs["From Min"].default_value=.3; mo.inputs["From Max"].default_value=.7; mo.inputs["To Min"].default_value=.72; mo.inputs["To Max"].default_value=1.18; L(no.outputs[0],mo.inputs["Value"]); mu=N("ShaderNodeMath"); mu.operation="MULTIPLY"; L(ve.outputs[0],mu.inputs[0]); L(mo.outputs[0],mu.inputs[1]); cs=N("ShaderNodeVectorMath"); cs.operation="SCALE"; L(a.outputs["Color"],cs.inputs[0]); L(mu.outputs[0],cs.inputs["Scale"])
    em=N("ShaderNodeEmission"); L(cs.outputs[0],em.inputs["Color"]); ou=N("ShaderNodeOutputMaterial"); L(em.outputs[0],ou.inputs["Surface"]); im=bpy.data.images.new("bk",size,size,alpha=False,float_buffer=False); ti=N("ShaderNodeTexImage"); ti.image=im; t.nodes.active=ti
    others=[]
    for i,q in enumerate(me.materials):
        if i!=slot: w=bpy.data.materials.new("x"); w.use_nodes=True; z=w.node_tree.nodes.new("ShaderNodeTexImage"); z.image=bpy.data.images.new("junk",8,8); w.node_tree.nodes.active=z; others.append((i,q)); me.materials[i]=w
    S=bpy.context.scene; S.render.engine="CYCLES"; S.cycles.samples=1; S.render.bake.margin=12; bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.bake(type="EMIT"); px=np.empty(size*size*4,'f4'); im.pixels.foreach_get(px); c=px.reshape(size,size,4)[::-1,:,:3].copy()
    pb=N("ShaderNodeBsdfPrincipled"); bu=N("ShaderNodeBump"); bu.inputs["Strength"].default_value=bump; bu.inputs["Distance"].default_value=.004; L(mo.outputs[0],bu.inputs["Height"]); L(bu.outputs[0],pb.inputs["Normal"]); L(pb.outputs[0],ou.inputs["Surface"]); im.colorspace_settings.name="Non-Color"; bpy.ops.object.bake(type="NORMAL"); im.pixels.foreach_get(px); nn=px.reshape(size,size,4)[::-1,:,:3].copy()
    from PIL import Image
    Image.fromarray((np.dstack([np.clip(c,0,1),np.full((size,size),smooth)])*255).astype('uint8'),"RGBA").save(f"{RES}/Textures/{out}.png"); Image.fromarray((np.clip(nn,0,1)*255).astype('uint8')).save(f"{RES}/Textures/{out}_n.png")
    for i,q in others: me.materials[i]=q
    bpy.data.materials.remove(m); me.materials[slot]=material(out)
