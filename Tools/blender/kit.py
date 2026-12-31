# Modelling kit: builds parts with bevels, box-maps textures in metres, exports PHASMO's own .dam mesh files.
import bpy, bmesh, json, os, math, struct, numpy as np
from mathutils import Vector, Matrix, Euler
HERE=os.path.dirname(os.path.abspath(__file__)); RES=os.path.join(HERE,"../../Assets/Resources"); MATS=json.load(open(RES+"/materials.json")); HOUSE=json.load(open(RES+"/house.json"))
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def material(n):
    m=bpy.data.materials.get(n)
    if m: return m
    d=MATS[n]; m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; b=next(x for x in t.nodes if x.type=="BSDF_PRINCIPLED"); L=t.links.new
    b.inputs["Metallic"].default_value=d["metal"]
    if d["tex"] and d.get("own"):
        pre=f"{RES}/Textures/{d['tex']}"; I=lambda f,data=False:(lambda i:(setattr(i,"image",bpy.data.images.load(f,check_existing=True)),data and setattr(i.image.colorspace_settings,"name","Non-Color"),i)[2])(t.nodes.new("ShaderNodeTexImage")); c=I(pre+(".png" if d.get("leaf") else ".jpg")); mx=t.nodes.new("ShaderNodeVectorMath"); mx.operation="MULTIPLY"; mx.inputs[1].default_value=[q**2.2 for q in d["color"]]; L(c.outputs["Color"],mx.inputs[0]); L(mx.outputs[0],b.inputs["Base Color"])
        if d.get("leaf"): L(c.outputs["Alpha"],b.inputs["Alpha"])
        if os.path.exists(pre+"_arm.jpg"): a=I(pre+"_arm.jpg",True); sp=t.nodes.new("ShaderNodeSeparateColor"); L(a.outputs["Color"],sp.inputs[0]); L(sp.outputs[1],b.inputs["Roughness"]); L(sp.outputs[2],b.inputs["Metallic"])
        if os.path.exists(pre+"_n.jpg"): k=I(pre+"_n.jpg",True); q=t.nodes.new("ShaderNodeNormalMap"); L(k.outputs["Color"],q.inputs["Color"]); L(q.outputs["Normal"],b.inputs["Normal"])
        return m
    if d["tex"]:
        i=t.nodes.new("ShaderNodeTexImage"); i.image=bpy.data.images.load(f"{RES}/Textures/{d['tex']}.png",check_existing=True); i.image.alpha_mode="CHANNEL_PACKED"; L(i.outputs["Color"],b.inputs["Base Color"]); 
        if d.get("cut"): L(i.outputs["Alpha"],b.inputs["Alpha"]); b.inputs["Roughness"].default_value=1-d["smooth"]; i.extension="REPEAT" if n=="dc_grime" else "CLIP"; return m
        r=t.nodes.new("ShaderNodeMath"); r.operation="SUBTRACT"; r.inputs[0].default_value=1; L(i.outputs["Alpha"],r.inputs[1]); L(r.outputs[0],b.inputs["Roughness"])
        k=t.nodes.new("ShaderNodeTexImage"); k.image=bpy.data.images.load(f"{RES}/Textures/{d['tex']}_n.png",check_existing=True); k.image.colorspace_settings.name="Non-Color"; q=t.nodes.new("ShaderNodeNormalMap"); L(k.outputs["Color"],q.inputs["Color"]); L(q.outputs["Normal"],b.inputs["Normal"])
    else:
        b.inputs["Base Color"].default_value=[c**2.2 for c in d["color"]]+[1]; b.inputs["Roughness"].default_value=1-d["smooth"]
    if "glow" in d: b.inputs["Emission Color"].default_value=d["glow"]+[1]; b.inputs["Emission Strength"].default_value=2
    if "alpha" in d: b.inputs["Alpha"].default_value=d["alpha"]
    return m
class Part:
    """Collects shapes, then becomes one mesh object with one slot per material."""
    def __init__(s,name): s.name=name; s.bm=bmesh.new(); s.uv=s.bm.loops.layers.uv.new("UVMap"); s.slots=[]; s.done=s.bm.faces.layers.int.new("uvdone")
    def _slot(s,m): 
        if m not in s.slots: s.slots.append(m)
        return s.slots.index(m)
    def _add(s,tmp,mat,M,bevel=0,smooth=False,seg=2,uv=None):
        if bevel>0: bmesh.ops.bevel(tmp,geom=[e for e in tmp.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>.6],offset=bevel,segments=seg,profile=.6,affect="EDGES",clamp_overlap=True)
        tmp.transform(M); me=bpy.data.meshes.new("t"); tmp.to_mesh(me); n=len(s.bm.faces); s.bm.from_mesh(me); bpy.data.meshes.remove(me); tmp.free(); s.bm.faces.ensure_lookup_table(); k=s._slot(mat); d=MATS[mat]["meters"] or 1
        for f in s.bm.faces[n:]:
            f.material_index=k; f.smooth=smooth or bevel>0
            if uv=="keep": continue
            nn=f.normal; a=max(range(3),key=lambda i:abs(nn[i])); f.normal_update(); nn=f.normal; a=max(range(3),key=lambda i:abs(nn[i]))
            for l in f.loops:
                c=l.vert.co; u,v=((c.y,c.z),(c.x,c.z),(c.x,c.y))[a]; l[s.uv].uv=(v/d,u/d) if uv=="swap" or mat=="hair" else (u/d,v/d)
        return s
    def box(s,mat,c,size,rot=(0,0,0),bevel=.006,uv=None,taper=0):
        t=bmesh.new(); bmesh.ops.create_cube(t,size=1)
        if taper:
            for v in t.verts:
                if v.co.z<0: v.co.x*=1-taper; v.co.y*=1-taper
        for v in t.verts: v.co=Vector((v.co.x*size[0],v.co.y*size[1],v.co.z*size[2]))
        return s._add(t,mat,Matrix.Translation(c)@Euler([math.radians(r) for r in rot]).to_matrix().to_4x4(),min(bevel,min(size)*.3),uv=uv)
    def cyl(s,mat,c,r,h,rot=(0,0,0),r2=None,n=20,bevel=.004,uv=None):
        t=bmesh.new(); bmesh.ops.create_cone(t,cap_ends=True,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=h); return s._add(t,mat,Matrix.Translation(c)@Euler([math.radians(q) for q in rot]).to_matrix().to_4x4(),min(bevel,r*.3,h*.3),True,uv=uv)
    def ball(s,mat,c,r,scale=(1,1,1),rot=(0,0,0),n=16):
        t=bmesh.new(); bmesh.ops.create_uvsphere(t,u_segments=n,v_segments=n//2+2,radius=r); return s._add(t,mat,Matrix.Translation(c)@Euler([math.radians(q) for q in rot]).to_matrix().to_4x4()@Matrix.Diagonal((*scale,1)),0,True)
    def lathe(s,mat,c,prof,n=20,rot=(0,0,0)):
        t=bmesh.new(); rings=[[t.verts.new((r*math.cos(a),r*math.sin(a),z)) for a in [2*math.pi*i/n for i in range(n)]] for r,z in prof]
        for a,b in zip(rings,rings[1:]):
            for i in range(n): t.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]))
        for g,rev in ((rings[0],True),(rings[-1],False)):
            if (g[0].co.xy).length>.001: t.faces.new(g[::-1] if rev else g)
        bmesh.ops.remove_doubles(t,verts=t.verts,dist=.0004); return s._add(t,mat,Matrix.Translation(c)@Euler([math.radians(q) for q in rot]).to_matrix().to_4x4(),0,True)
    def tube(s,mat,pts,r,n=8,r2=None):
        pts=[Vector(p) for p in pts]; t=bmesh.new(); rings=[]; up=Vector((0,0,1))
        for i,p in enumerate(pts):
            d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); x=d.cross(up if abs(d.z)<.95 else Vector((1,0,0))).normalized(); y=d.cross(x); q=r+(r2-r)*i/(len(pts)-1) if r2 is not None else r; rings.append([t.verts.new(p+x*math.cos(a)*q+y*math.sin(a)*q) for a in [2*math.pi*k/n for k in range(n)]])
        for a,b in zip(rings,rings[1:]):
            for k in range(n): t.faces.new((a[k],b[k],b[(k+1)%n],a[(k+1)%n]))
        t.faces.new(rings[0]); t.faces.new(rings[-1][::-1]); bmesh.ops.recalc_face_normals(t,faces=t.faces); return s._add(t,mat,Matrix(),0,True)
    def sheet(s,mat,fn,nu,nv,thick=0,two=True):
        t=bmesh.new(); g=[[t.verts.new(fn(i/nu,j/nv)) for i in range(nu+1)] for j in range(nv+1)]
        for j in range(nv):
            for i in range(nu): t.faces.new((g[j][i],g[j][i+1],g[j+1][i+1],g[j+1][i]))
        if two:
            ge=bmesh.ops.duplicate(t,geom=t.verts[:]+t.edges[:]+t.faces[:]); fs=[f for f in ge["geom"] if isinstance(f,bmesh.types.BMFace)]; bmesh.ops.reverse_faces(t,faces=fs); 
            for v in [v for v in ge["geom"] if isinstance(v,bmesh.types.BMVert)]: v.co+=v.normal*0-Vector((0,0,0))
        return s._add(t,mat,Matrix(),0,True)
    def quad(s,mat,a,b,c,d,uv=None):
        t=bmesh.new(); t.faces.new([t.verts.new(p) for p in (a,b,c,d)]); s._add(t,mat,Matrix())
        if uv:
            f=s.bm.faces[-1]
            for l,q in zip(f.loops,((0,0),(1,0),(1,1),(0,1))): l[s.uv].uv=q
        return s
    def obj(s,loc=(0,0,0),rz=0):
        me=bpy.data.meshes.new(s.name); s.bm.normal_update(); s.bm.to_mesh(me); o=bpy.data.objects.new(s.name,me); bpy.context.collection.objects.link(o)
        for m in s.slots: me.materials.append(material(m))
        o.location=loc; o.rotation_euler[2]=math.radians(rz); s.bm.free(); return o
def sharp(o,deg=38):
    for m in ("a",):
        me=o.data; me.set_sharp_from_angle(angle=math.radians(deg))
def export(path,obj,arm=None,clips=None):
    """.dam: 'DAM1', submeshes, vertices (Unity axes: x,z,y), optional bones, weights and baked animation at 30 fps."""
    me=obj.data; me.calc_loop_triangles(); nl=len(me.loops); co=np.empty(len(me.vertices)*3,'f4'); me.vertices.foreach_get("co",co); co=co.reshape(-1,3); vi=np.empty(nl,'i4'); me.loops.foreach_get("vertex_index",vi); no=np.empty(nl*3,'f4'); me.corner_normals.foreach_get("vector",no); no=no.reshape(-1,3); uv=np.empty(nl*2,'f4'); me.uv_layers.active.data.foreach_get("uv",uv); uv=uv.reshape(-1,2)
    key=np.hstack([vi[:,None].astype('f8'),np.round(no,3),np.round(uv,4)]); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1); V=vi[first]; P=co[V][:,[0,2,1]]; Nn=no[first][:,[0,2,1]]; UV=uv[first]
    nt=len(me.loop_triangles); T=np.empty(nt*3,'i4'); me.loop_triangles.foreach_get("loops",T); T=inv[T].reshape(-1,3)[:,[0,2,1]]; mi=np.empty(nt,'i4'); me.loop_triangles.foreach_get("material_index",mi)
    out=bytearray(b"DAM1"); S=lambda t:struct.pack("<H",len(t.encode()))+t.encode(); used=[i for i in range(len(me.materials)) if (mi==i).any()]; out+=struct.pack("<ii",len(P),len(used)); out+=P.astype('<f4').tobytes()+Nn.astype('<f4').tobytes()+UV.astype('<f4').tobytes()
    for i in used: t=T[mi==i].astype('<i4'); out+=S(me.materials[i].name)+struct.pack("<i",t.size)+t.tobytes()
    if arm:
        bones=list(arm.data.bones); ix={b.name:i for i,b in enumerate(bones)}; C=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1))); conv=lambda M:C@M@C
        out+=struct.pack("<i",len(bones))
        for b in bones: out+=S(b.name)+struct.pack("<i",ix[b.parent.name] if b.parent else -1)+struct.pack("<16f",*[v for r in conv(b.matrix_local.inverted()) for v in r])
        g={x.index:ix.get(x.name,-1) for x in obj.vertex_groups}; WI=np.zeros((len(me.vertices),4),'<i4'); WW=np.zeros((len(me.vertices),4),'<f4')
        for v in me.vertices:
            w=sorted(((e.weight,g[e.group]) for e in v.groups if g[e.group]>=0),reverse=True)[:4]; t=sum(a for a,_ in w) or 1
            for k,(a,b) in enumerate(w): WI[v.index,k]=b; WW[v.index,k]=a/t
        out+=WI[V].tobytes()+WW[V].tobytes(); out+=struct.pack("<i",len(clips)); sc=bpy.context.scene
        for name,(n,loop,pose) in clips.items():
            out+=S(name)+struct.pack("<ii",n,int(loop))
            for f in range(n):
                pose(f/(n-1) if not loop else f/n); bpy.context.view_layer.update()
                for b in bones:
                    pb=arm.pose.bones[b.name]; M=(pb.parent.matrix.inverted()@pb.matrix) if pb.parent else pb.matrix; M=conv(M); q=M.to_quaternion(); p=M.to_translation(); out+=struct.pack("<7f",p.x,p.y,p.z,q.x,q.y,q.z,q.w)
    else: out+=struct.pack("<i",0)
    open(path,"wb").write(out); return len(P),nt
