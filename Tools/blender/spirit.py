# The dead. A real body, pulled out of proportion, starved, repainted from real skin and driven by injured-walk motion capture.
import sys, random; from people import *; import scipy.ndimage as ndi
CLIPS={}; g=lambda x,y,cx,cy,rx,ry:np.exp(-(((x-cx)/rx)**2+((y-cy)/ry)**2)); st=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def noise(n,s,seed): r=np.random.default_rng(seed); a=ndi.zoom(r.random((s+3,s+3)),(n/(s+1),)*2,order=3)[:n,:n]; return (a-a.mean())/a.std()
def fbm(n,s,seed,o=5): return sum(noise(n,s*2**i,seed+i)/1.8**i for i in range(o))/1.9
def veins(n,s,seed):
    r=np.random.default_rng(seed); wx,wy=fbm(n,5,seed+50)*n*.012,fbm(n,5,seed+60)*n*.012; a=noise(n,s,seed); b=noise(n,s*2,seed+9); yy,xx=np.mgrid[0:n,0:n]; f=ndi.map_coordinates(a+.5*b,[np.clip(yy+wy,0,n-1),np.clip(xx+wx,0,n-1)],order=1); return ndi.gaussian_filter(np.exp(-(np.abs(f)/.045)**2)*st(-.2,.9,noise(n,4,seed+3)),1.1)
def scan(name,n): return np.asarray(Image.open(f"{TEX}/{name}.jpg").convert("L").resize((n,n)),float)/255
def dead_skin(c,seed,tone,warm=.18,contrast=1.35):
    """Drains a photographed skin: keeps every pore, loses the life."""
    n=c.shape[0]; l=c@np.array([.3,.55,.15]); hue=c/np.maximum(l,.02)[...,None]; base=ndi.gaussian_filter(l,n*.02); det=l-base; l=np.clip(base*.82+det*2.1,0,1); l=np.clip((l-.45)*contrast+.40,0,1); out=l[...,None]*(tone*(1-warm)+hue*warm)
    m=fbm(n,5,seed); bruise=st(.25,1.5,m)[...,None]; out=out*(1-bruise*.55)+out*np.array([.62,.42,.66])*bruise*.55; liv=st(.4,1.6,fbm(n,9,seed+20))[...,None]*.5; out=out*(1-liv)+l[...,None]*np.array([.52,.58,.40])*liv
    v=veins(n,9,seed+30)[...,None]*.55; out=out*(1-v)+l[...,None]*np.array([.22,.26,.36])*v; dirt=scan("plaster",n); dirt=st(.42,.12,dirt)*st(-.1,1.1,fbm(n,4,seed+40)); out*=1-.55*dirt[...,None]; return out,l
def cracks(nor,strength,name="plaster"):
    n=nor.shape[0]; h=scan(name,n); gx=ndi.sobel(h,1); gy=ndi.sobel(h,0); o=nor.copy(); o[...,0]-=gx*strength; o[...,1]+=gy*strength; return o
def head_paint(d,pre,seed,tone,hairdark=.045,blood=1.,tail=True):
    c=img(f"{d}/{pre}_head_color.tga"); n=c.shape[0]; Y,X=np.mgrid[0:n,0:n]/n; o,l=dead_skin(c,seed,tone)
    for x in(.435,.565): k=(np.clip(g(X,Y,x,.281,.045,.036)*1.35,0,1)*.93)[...,None]; o=o*(1-k)+np.array([.030,.008,.010])*k; k=(g(X,Y,x,.292,.085,.075)*.72)[...,None]; o=o*(1-k)+o*np.array([.33,.20,.27])*k
    k=(np.clip(g(X,Y,.5,.405,.062,.030)*1.3,0,1)*.9)[...,None]; o=o*(1-k)+np.array([.045,.006,.006])*k
    for x in(.385,.615): k=(g(X,Y,x,.375,.035,.06)*.6)[...,None]; o*=1-k*np.array([.7,.8,.75])                                  # hollow cheeks
    r=np.random.default_rng(seed); wob=fbm(n,7,seed+70)*.004; run=np.zeros((n,n))
    for x0,y0,L,w in [(.435+dx,.292,r.uniform(.05,.17),r.uniform(.0014,.0045)) for dx in(-.018,-.006,.008,.02)]+[(.565+dx,.292,r.uniform(.05,.17),r.uniform(.0014,.0045)) for dx in(-.02,-.006,.007,.018)]+[(.5+dx,.408,r.uniform(.05,.17),r.uniform(.002,.008)) for dx in np.linspace(-.042,.042,11)]:
        t=np.clip((Y-y0)/L,0,1); run=np.maximum(run,np.exp(-((X-x0-wob*t*3)/(w*(1.15-.5*t)))**2)*(Y>y0-.004)*st(1,.8,(Y-y0)/L))
    run=ndi.gaussian_filter(run,.9)*blood; o=o*(1-.93*run[...,None])+np.array([.052,.007,.006])*.93*run[...,None]
    hair=st(.03,.10,np.abs(X-.5)-.13)*st(.40,.30,Y)+st(.135,.085,Y); hair=np.clip(hair+(st(.62,.67,Y)*st(.52,.56,X) if tail else 0),0,1); lum=c@np.array([.3,.55,.15]); o=o*(1-hair[...,None])+(lum[...,None]*hairdark*np.array([1.05,.95,.9]))*hair[...,None]
    e=np.hypot(X-.263,(Y-.931)); iris=st(.026,.018,e)[...,None]; milk=np.array([.50,.51,.46])*(1-.25*st(.018,.052,e))[...,None]; vv=veins(n,26,seed+5)[...,None]*st(.024,.05,e)[...,None]; ball=st(.056,.050,e)[...,None]; q=milk*(1-iris*.42)+np.array([.30,.33,.33])*iris*.42; q=q*(1-st(.0075,.0045,e)[...,None]*.93); q=q*(1-.8*vv)+np.array([.36,.03,.03])*.8*vv; o=o*(1-ball)+q*ball
    nor=img(f"{d}/{pre}_head_normal.tga"); skin=(1-hair)*(1-ball[...,0]); nor=nor*(1-skin[...,None])+cracks(nor,.22)*skin[...,None]; wet=.62-.40*run-.42*ball[...,0]-.18*st(.5,1.5,fbm(n,6,seed+80)); return o,nor,np.where(hair>.5,.42,wet)
def body_paint(d,pre,seed,tone):
    c=img(f"{d}/{pre}_body_color.tga"); n=c.shape[0]; Y,X=np.mgrid[0:n,0:n]/n; lum=c@np.array([.3,.55,.15]); c=np.where((lum<.05)[...,None],np.array([.55,.42,.34]),c); pink=(c[...,0]>.45)&(c[...,1]<.32); pink=ndi.binary_dilation(pink,iterations=14); fill=ndi.gaussian_filter(np.where(pink[...,None],0,c),(24,24,0))/np.maximum(ndi.gaussian_filter((~pink).astype(float),24),.02)[...,None]; c=np.where(pink[...,None],np.where(fill.max(2,keepdims=True)>.1,fill,np.array([.6,.46,.37])),c); o,l=dead_skin(c,seed+100,tone)
    ext=np.clip(st(.31,.12,Y)*(st(.17,.12,np.abs(X-.09))+st(.17,.12,np.abs(X-.91))+st(.12,.08,np.abs(X-.28))+st(.12,.08,np.abs(X-.72))),0,1)[...,None]; o=o*(1-.82*ext)+np.array([.040,.028,.030])*.82*ext      # black hands and feet
    return o,cracks(img(f"{d}/{pre}_body_normal.tga"),.25),.60-.16*st(.4,1.4,fbm(n,6,seed+90))
def hair_atlas():
    """Real photographed strands, darkened and packed in a row."""
    s=np.asarray(Image.open(glob.glob(f"{RB}/Avatars/Adults/Female_Adult_09/Textures/*opacity_color.tga")[0]).convert("RGBA"),float)/255; n=s.shape[0]; s=s[:int(n*.43),int(n*.28):int(n*.97)]; lab,k=ndi.label(ndi.binary_dilation(s[...,3]>.25,iterations=3)); bx=[(b,(lab[b]==i+1).sum()) for i,b in enumerate(ndi.find_objects(lab))]; bx=[b for b,a in sorted(bx,key=lambda q:-q[1])[:5] if b[0].stop-b[0].start>b[1].stop-b[1].start]; out=np.zeros((1024,1024,4)); w=1024//len(bx)
    for i,b in enumerate(bx):
        q=Image.fromarray((np.clip(s[b],0,1)*255).astype('uint8'),"RGBA").resize((w-8,1016),Image.LANCZOS); a=np.asarray(q,float)/255; l=(a[...,:3]@np.array([.3,.55,.15])); out[4:1020,i*w+4:i*w+w-4,:3]=(l*.34+.008)[...,None]*np.array([1.0,.86,.78]); out[4:1020,i*w+4:i*w+w-4,3]=a[...,3]
    Image.fromarray((np.clip(out,0,1)*255).astype('uint8'),"RGBA").save(f"{TEX}/ghost_hair.png"); MATS["ghost_hair"]=ADD["ghost_hair"]=dict(tex="ghost_hair",meters=0,metal=0,color=[1,1,1],own=1,leaf=1,smooth=.5); return len(bx)
def shell_of(o):
    from mathutils.bvhtree import BVHTree
    me=o.data; return BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[tuple(p.vertices) for p in me.polygons])
def outside(bvh,p,gap):
    """Keeps a point at least gap above the skin."""
    c,n,_,d=bvh.find_nearest(p)
    if c is None or d>.12: return p
    side=(p-c).dot(n); return c+n*gap if side<gap else p
def strands(top,rad,n,seed,length,curtain=.3,ncol=4,skin=None):
    """Long wet hair from the crown, falling down the back, the shoulders and across the face. top = crown point, rad = half width/depth/height of the skull."""
    r=random.Random(seed); bm=bmesh.new(); uv=bm.loops.layers.uv.new("UVMap"); cx,cy,cz=top; rx,ry,rz=rad
    for i in range(n):
        kind="front" if i<curtain else "side" if i<curtain+n*.28 else "back"; a=r.choice((1,1,1,-1))*r.uniform(.12,1.0)+math.pi/2 if kind=="front" else r.choice((0,math.pi))+r.uniform(-.16,.10) if kind=="side" else r.uniform(math.pi*1.03,math.pi*1.97); front=math.sin(a)
        if kind=="side" and math.cos(a)<0: a=math.pi-(a-math.pi) if a>math.pi else a+2*(math.pi-a)*0+.0
        ca,sa=math.cos(a),math.sin(a); lift=r.uniform(.002,.014); L=length*r.uniform(.6,1.1)*(.8 if front>.35 else 1); w=r.uniform(.010,.026)*(.30 if kind=='front' else 1); pts=[]
        for k in range(8): t=k/7*math.pi*.56; pts.append(Vector((cx+(rx+lift)*math.sin(t)*ca,cy+(ry+lift)*math.sin(t)*sa,cz-rz+(rz+lift)*math.cos(t))))
        x0,y0=pts[-1].x,pts[-1].y; ph=r.uniform(0,6); x0*=1.10 if kind=='side' else 1; 
        for k in range(1,9): q=k/8; pts.append(Vector((cx+(x0-cx)*(1+.10*q+(.35*q if abs(ca)>.5 else 0))+.012*math.sin(q*5+ph)*q,y0+(.030*q if front>0 else -.02*q)+.010*math.sin(q*4+ph)*q,pts[7].z-L*q)))
        pts=[outside(skin,p,lift*.6+.002) for p in pts] if skin else pts; t=Vector((-sa,ca,0)); col=r.randrange(ncol); flip=r.random()<.5; prev=None
        for k,p in enumerate(pts):
            v=k/(len(pts)-1); ww=w*(.55+.9*min(1,v*2.5))*(1-.55*max(0,v-.6)/.4); A,B=bm.verts.new(p-t*ww),bm.verts.new(p+t*ww); 
            if prev:
                f=bm.faces.new((prev[0],prev[1],B,A)); f.smooth=True; f.normal_update(); out=Vector((ca,sa,.3)); rev=f.normal.dot(out)<0
                if rev: f.normal_flip()
                for l in f.loops: vv=v if l.vert in(A,B) else prev[2]; uu=1 if l.vert in(B,prev[1]) else 0; l[uv].uv=((col+(1-uu if flip else uu)*.96+.02)/ncol,1-vv)
            prev=(A,B,v)
    ge=bmesh.ops.duplicate(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:]); bmesh.ops.reverse_faces(bm,faces=[f for f in ge["geom"] if isinstance(f,bmesh.types.BMFace)]); me=bpy.data.meshes.new("hair"); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new("hair",me); bpy.context.collection.objects.link(o); me.materials.append(material("ghost_hair")); return o
def sculpt(o,J,fn):
    """Pushes the head's surface around. fn gets positions relative to the head bone."""
    me=o.data; n=len(me.vertices); P=np.empty(n*3,'f4'); me.vertices.foreach_get("co",P); P=P.reshape(-1,3); h=np.array(J["head"][1].to_translation()); Q=P-h; m=Q[:,2]>-.08; D=fn(Q[m]); P[m]+=D; me.vertices.foreach_set("co",P.ravel()); me.update()
def shroud(o,J,seed,length,cols=128,rows=84,flare=.16,mat="gown",tear=.9,settle=46):
    """A burial gown, really draped: cloth simulated over her body, then torn."""
    r=np.random.default_rng(seed); top=J["L UpperArm"][1].to_translation().z+.045; ph=r.uniform(0,6.28,8)
    c=Vector((0,(J["Spine2"][1].to_translation().y)*.6,0)); sh=abs(J["L UpperArm"][1].to_translation().x); bm=bmesh.new(); uv=bm.loops.layers.uv.new("UVMap"); grid=[]
    for j in range(rows+1):
        v=j/rows; z=top-(top-length)*v; w=sh*(.95+.20*st(0,.14,v))+flare*st(.2,1,v)*1.7; d=.126+.040*st(0,.2,v)+flare*st(.2,1,v)*1.5
        grid.append([bm.verts.new((c.x+math.cos(a)*w*(1+.05*math.sin(a*13+ph[0])*v),c.y+math.sin(a)*d*(1+.08*math.sin(a*11+ph[1])*v),z+(.030*abs(math.cos(a))**2+.012*max(0,math.sin(a)))*(1-st(0,.12,v)))) for a in [2*math.pi*i/cols for i in range(cols)]])
    for j in range(rows):
        for i in range(cols):
            f=bm.faces.new((grid[j][i],grid[j][(i+1)%cols],grid[j+1][(i+1)%cols],grid[j+1][i])[::-1]); f.smooth=True
            for l in f.loops: jj=j if l.vert in(grid[j][i],grid[j][(i+1)%cols]) else j+1; ii=i if l.vert in(grid[j][i],grid[j+1][i]) else i+1; l[uv].uv=(ii/cols*2,-jj/rows)
    me=bpy.data.meshes.new("gown"); bm.to_mesh(me); pin=[v.index for v in grid[0]+grid[1]]; bm.free(); q=bpy.data.objects.new("gown",me); bpy.context.collection.objects.link(q); vg=q.vertex_groups.new(name="pin"); vg.add(pin,1,"REPLACE"); bpy.context.view_layer.objects.active=q; cm=q.modifiers.new("cloth","CLOTH"); s=cm.settings; s.quality=8; s.mass=.25; s.tension_stiffness=22; s.compression_stiffness=18; s.shear_stiffness=6; s.bending_stiffness=.12; s.vertex_group_mass="pin"; s.shrink_min=-.06; cm.collision_settings.use_self_collision=False; cm.collision_settings.distance_min=.006; col=o.modifiers.new("col","COLLISION"); o.collision.thickness_outer=.008
    for f in range(1,settle): bpy.context.scene.frame_set(f)
    e=q.evaluated_get(bpy.context.evaluated_depsgraph_get()); me2=bpy.data.meshes.new_from_object(e); q.modifiers.clear(); q.data=me2; o.modifiers.remove(col); q.vertex_groups.clear(); bpy.context.scene.frame_set(1)
    n=1024; T=fbm(n,8,seed)+.6*fbm(n,30,seed+3); bm=bmesh.new(); bm.from_mesh(me2); u=bm.loops.layers.uv.active; kill=[]
    for f in bm.faces: x,y=f.loops[0][u].uv; v=-y; t=T[int(v*(n-1)),int((x/2%1)*(n-1))]; (t>2.4-tear*v or v>.80+.13*T[7,int((x/2%1)*(n-1))]) and kill.append(f)
    bmesh.ops.delete(bm,geom=kill,context="FACES"); [setattr(f,"smooth",True) for f in bm.faces]; ge=bmesh.ops.duplicate(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:]); bmesh.ops.reverse_faces(bm,faces=[f for f in ge["geom"] if isinstance(f,bmesh.types.BMFace)]); bm.to_mesh(me2); bm.free(); me2.materials.clear(); me2.materials.append(material(mat)); return q
def cloth_paint(name,base,tint,seed,stain=1.):
    n=2048; f=np.asarray(Image.open(f"{TEX}/{base}.jpg").convert("L").resize((512,512)),float)/255; f=np.tile(f,(4,4)); f=f/f.mean(); Y,X=np.mgrid[0:n,0:n]/n; v=np.clip((1-Y)*1.0,0,1); w=fbm(n,5,seed); d=st(.2,1.4,w)*.55+st(.35,1,1-Y+.10*fbm(n,9,seed+2))*0; low=st(.45,1.0,Y+.09*w); c=np.array(tint)*f[...,None]*(1-.45*d)[...,None]; mud=np.array([.10,.075,.05]); c=c*(1-.8*low)[...,None]+mud*(low*.8*f)[...,None]; b=np.clip(st(.55,1.5,fbm(n,6,seed+11))*stain*g(X%.5,Y,.375,.18,.13,.22)*1.6,0,1)[...,None]; c=c*(1-b*.9)+np.array([.11,.014,.010])*f[...,None]*b*.9
    nb=Image.open(f"{TEX}/{base}_n.jpg").convert("RGB").resize((512,512)); nn=Image.new("RGB",(n,n)); [nn.paste(nb,(i*512,j*512)) for i in range(4) for j in range(4)]; tex(name,c,nn,.86-.35*b[...,0]-.2*low)
def rig_extras(parts,o,J):
    """Hair and cloth follow the nearest bits of the body."""
    from scipy.spatial import cKDTree
    me=o.data; n=len(me.vertices); P=np.empty(n*3,'f4'); me.vertices.foreach_get("co",P); P=P.reshape(-1,3); names=[x.name for x in o.vertex_groups]; keep=[b for b in names if b in J and "Finger" not in b and "Hand" not in b and not b.startswith("hand") and "Forearm" not in b and "UpperArm" not in b]
    W=np.zeros((n,len(names)),'f4')
    for v in me.vertices:
        for x in v.groups: W[v.index,x.group]=x.weight
    ki=[names.index(b) for b in keep]; good=W[:,ki].sum(1)>.7; tr=cKDTree(P[good]); WG=W[good][:,ki]
    for q,hairy in parts:
        m=len(q.data.vertices); Q=np.empty(m*3,'f4'); q.data.vertices.foreach_get("co",Q); Q=Q.reshape(-1,3); d,i=tr.query(Q,k=24); k=1/(d+.03)**2; w=(WG[i]*k[...,None]).sum(1)/k.sum(1)[:,None]
        if hairy:
            hz=J["head"][1].to_translation().z; t=np.clip((hz+.02-Q[:,2])/.35,0,1)[:,None]; H=np.zeros_like(w); H[:,keep.index("head")]=1; N=np.zeros_like(w); N[:,keep.index("Neck")]=.4; N[:,keep.index("Spine2")]=.6; w=H*(1-t)+N*t
        gs=[q.vertex_groups.new(name=b) for b in keep]
        for a in range(m):
            for b in np.argsort(-w[a])[:4]:
                if w[a,b]>.02: gs[b].add([a],float(w[a,b]),"REPLACE")
def moves(J,a,tall):
    X=Pose(J,a); X.level(dict(walk="f_walk_injured",run="f_run_injured",drunk="f_walk_drunk")); s=lambda t,k=1,q=0:math.sin(2*math.pi*(t*k+q)); tw=lambda t,at,w=.010:math.exp(-((t-at)/w)**2); n=lambda c:len(mocap(c))-1
    def claw(a=26): X.curl("R",a); X.curl("L",a)
    def stand(t):   # hanging there, breathing wrong, head snapping
        X.take("f_idle_drunk_01",t,amt=.75); X.turn("Spine1",x=-9).turn("Spine2",x=-10+1.5*s(t,3)); [X.aim(q+" UpperArm",(k*.17,.05+.02*s(t,2,.2*k),-1),.85).aim(q+" Forearm",(k*.05,.16,-1),.8) for q,k in(("R",1),("L",-1))]; X.turn("Neck",x=-14,z=0,y=9); X.turn("head",x=6+2*s(t),y=24+5*s(t,1,.4)+30*tw(t,.62)-44*tw(t,.655)+20*tw(t,.69),z=14*tw(t,.3)-16*tw(t,.33)); X.turn("jaw",x=-9-6*s(t,3)); claw(20+9*s(t,2)); X.ground().put()
    def walk(t): X.take("f_walk_injured",t); X.turn("Spine1",x=-8).turn("Spine2",x=-9); [X.aim(q+" UpperArm",(k*.2,.10,-1),.6) for q,k in(("R",1),("L",-1))]; X.turn("Neck",x=-8).turn("head",x=8,y=22+8*s(t,2)+26*tw(t,.7,.03),z=-8); X.turn("jaw",x=-12); claw(24); X.ground("walk").put()
    def run(t):     # a broken sprint with the arms already reaching
        X.take("f_run_injured",t); X.turn("hips",x=-9).turn("Spine1",x=-9).turn("Spine2",x=-9); [X.aim(q+" UpperArm",(k*.28,.93,-.12+.16*s(t,1,o)),.82).aim(q+" Forearm",(k*-.10,.98,.10+.22*s(t,1,o+.2)),.8).aim("hand"+q,(k*-.05,.86,-.42),.7) for q,k,o in(("R",1,0),("L",-1,.5))]; X.turn("Neck",x=20).turn("head",x=14,y=16*s(t,3),z=12*s(t,2)); X.turn("jaw",x=-34-6*s(t,4)); claw(14); X.ground("run").put()
    def crawl(t):
        X.take("m_crouch_idle",.1); X.at=Vector((.03*s(t),0,.52*tall+.03*s(t,2))); X.turn("hips",x=-74,z=8*s(t),y=7*s(t,1,.25)); X.turn("Spine1",x=-6,z=-9*s(t)).turn("Spine2",x=-4,z=-8*s(t))
        for q,k,o in(("R",1,0),("L",-1,.5)): f=s(t,1,o); u=max(0,s(t,1,o+.25)); X.aim(q+" UpperArm",(k*(.72-.2*u),.34+.42*f,-.55+.30*u)).aim(q+" Forearm",(k*-.10,.10+.25*f,-1+.5*u)).aim("hand"+q,(k*.10,.95,-.30)); X.aim(q+" Thigh",(k*.72,.42-.34*f,-.10+.30*u)).aim(q+" Calf",(k*.10,-.52-.10*f,-.85)).aim(q+" Foot",(k*.2,.80,-.42))
        X.turn("Neck",x=46).turn("head",x=44,y=36+20*s(t,2),z=16*tw(t,.5,.05)); X.turn("jaw",x=-30); claw(10); X.at.z-=min(X._z(b)-r for b,r in(("L Finger2",.03),("R Finger2",.03),("L Toe0",.03),("R Toe0",.03))); X.put()
    def kill(t):
        e=min(1,t*3.6); e=e*e*(3-2*e); sh=s(t,15)*max(0,t-.22)*5; X.take("f_idle_angry_01" if False else "f_idle_nervous_02",t*.2,amt=.6); X.turn("Spine1",x=-15*e).turn("Spine2",x=-13*e+sh); [X.aim(q+" UpperArm",(k*(.42-.14*e),.90,.20),e).aim(q+" Forearm",(k*-.20,.95,.24),e).aim("hand"+q,(k*-.22,.88,.30),e) for q,k in(("R",1),("L",-1))]; X.turn("Neck",x=16*e).turn("head",x=10*e,y=26*e+sh*2.6,z=sh*2.4); X.turn("jaw",x=-14-34*e); claw(12-14*e); X.ground(); X.at.y+=.10*e; X.put()
    def point(t):
        e=min(1,t*1.5); e=e*e*(3-2*e); X.take("f_idle_drunk_01",t*.3,amt=.7); X.turn("Spine2",x=-10); X.aim("L UpperArm",(-.17,.05,-1),.85).aim("L Forearm",(-.05,.16,-1),.8).aim("R UpperArm",(.16,.05+.95*e,-1+.98*e),.9).aim("R Forearm",(.02,.2+.8*e,-1+1.03*e),.9).aim("handR",(0,1,.02),e); [X.turn(f"R Finger{f}{k}",q=Quaternion(X.R[f"R Finger{f}{k}"]@Vector((0,0,1)),math.radians(58*e))) for f in "234" for k in("","1")]; X.turn("Neck",x=-6).turn("head",y=20,x=4); X.turn("jaw",x=-8-34*e); X.ground().put()
    CLIPS.update(stand=(150,True,stand),walk=(n("f_walk_injured"),True,walk),run=(n("f_run_injured"),True,run),crawl=(30,True,crawl),kill=(42,False,kill),point=(75,False,point)); return X
THIN={"L UpperArm":(1.16,.70),"R UpperArm":(1.16,.70),"L Forearm":(1.24,.66),"R Forearm":(1.24,.66),"handL":(1.12,.88),"handR":(1.12,.88),"L Thigh":(1.09,.70),"R Thigh":(1.09,.70),"L Calf":(1.10,.66),"R Calf":(1.10,.66),"L Foot":(1.02,.88),"R Foot":(1.02,.88),"Spine":(1.02,.78),"Spine1":(1.03,.76),"Spine2":(1.03,.82),"Neck":(1.34,.72),"hips":(1,.84),"L Clavicle":(1,.8),"R Clavicle":(1,.8)}
for q in "LR":
    for f in "01234":
        for e in("","1","2"): THIN[f"{q} Finger{f}{e}"]=(1.38 if f!="0" else 1.2,.74)
def gaunt(eye=1.,cheek=1.):
    def f(Q):   # x across, y forward, z up from the head bone
        x,y,z=Q.T; D=np.zeros_like(Q); a=np.abs(x); fr=st(.03,.09,y); k=g(a,z,.040,.022,.020,.030)*fr*cheek; D[:,1]-=k*.012; D[:,0]-=np.sign(x)*k*.010; k=g(a,z,.031,.082,.020,.014)*fr*eye; D[:,1]-=k*.007; k=g(a,z,.052,.052,.018,.012)*fr; D[:,0]+=np.sign(x)*k*.004; D[:,1]+=k*.003; k=g(x,z,0,.103,.05,.012)*fr; D[:,1]+=k*.004; k=g(a,z,.075,.09,.03,.03); D[:,0]-=np.sign(x)*k*.006; return D
    return f
def woman():
    o,J,d=body("Sports_Female_01"); d+="/Textures"; subdivide(o,1); J=reshape(o,J,THIN); sculpt(o,J,gaunt()); tone=np.array([.98,1.0,.90])
    if "paint" in sys.argv or not os.path.exists(f"{TEX}/ghost_head.jpg"):
        tex("ghost_head",*head_paint(d,"f021",3,tone)); tex("ghost_body",*body_paint(d,"f021",3,tone)); cloth_paint("gown","fabric_cream",(.46,.46,.42),5,1.5)
    else: [MATS.__setitem__(k,dict(tex=k,meters=0,metal=0,color=[1,1,1],own=1)) or ADD.__setitem__(k,MATS[k]) for k in("ghost_head","ghost_body","gown")]
    nc=hair_atlas()
    for i,m in enumerate(o.data.materials): o.data.materials[i]=material("ghost_head" if "head" in m.name else "ghost_body")
    h=J["head"][1].to_translation(); H=strands((0,h.y+.015,h.z+.198),(.078,.098,.115),190,9,.62,16,nc,shell_of(o)); G=shroud(o,J,4,.16); rig_extras([(H,1),(G,0)],o,J); bpy.ops.object.select_all(action="DESELECT"); [q.select_set(True) for q in(o,H,G)]; bpy.context.view_layer.objects.active=o; bpy.ops.object.join(); o.name="ghost"; a=attach(o,J); return o,a,moves(J,a,1.08)
def bare(who,pre,name,seed,tone,thin,face,blood=1.,paint=None,tall=1.1):
    o,J,d=body(who); d+="/Textures"; subdivide(o,1); J=reshape(o,J,thin); sculpt(o,J,face); H,B=name+"_head",name+"_body"
    if "paint" in sys.argv or not os.path.exists(f"{TEX}/{H}.jpg"):
        for k,q in((H,head_paint(d,pre,seed,tone,.05,blood,False)),(B,body_paint(d,pre,seed,tone))): tex(k,*(paint(k,*q) if paint else q))
    else: [MATS.__setitem__(k,dict(tex=k,meters=0,metal=0,color=[1,1,1],own=1)) or ADD.__setitem__(k,MATS[k]) for k in(H,B)]
    for i,m in enumerate(o.data.materials): o.data.materials[i]=material(H if "head" in m.name else B)
    o.name=name; a=attach(o,J); return o,a,moves(J,a,tall)
def man(): return bare("Sports_Male_01",PRE,"ghostm",11,np.array([.93,1.0,.94]),THIN|{"Spine1":(1.05,.70),"Spine2":(1.04,.78)},gaunt(1.2,1.25))
def char(k,c,nor,rough):
    """Burnt: cracked black crust with raw red underneath."""
    n=c.shape[0]; h=scan("bark",n//4); h=np.tile(h,(4,4)); h2=scan("plaster",n); l=c@np.array([.3,.55,.15]); crack=st(.30,.10,h)*st(-.6,.9,fbm(n,6,44)); o=(np.array([.060,.052,.048])*(.5+1.3*h)[...,None])*(1-.35*st(.3,1.5,fbm(n,5,41)))[...,None]+l[...,None]*np.array([.10,.075,.06]); raw=(crack*.85)[...,None]; o=o*(1-raw)+np.array([.24,.030,.014])*(.5+h2)[...,None]*raw
    e=0
    if k.endswith("head"): Y,X=np.mgrid[0:n,0:n]/n; e=st(.056,.050,np.hypot(X-.263,Y-.931))[...,None]; o=o*(1-e)+np.array([.62,.60,.50])*(1-.96*st(.012,.007,np.hypot(X-.263,Y-.931)))[...,None]*e; e=e[...,0]
    gx,gy=ndi.sobel(h,1),ndi.sobel(h,0); nor=nor.copy(); nor[...,0]-=gx*.55*(1-e); nor[...,1]+=gy*.55*(1-e); return o,nor,(.70-.42*crack)*(1-e)+.15*e
LONG=THIN|{"L UpperArm":(1.34,.62),"R UpperArm":(1.34,.62),"L Forearm":(1.52,.56),"R Forearm":(1.52,.56),"Neck":(1.75,.62),"L Thigh":(1.24,.62),"R Thigh":(1.24,.62),"L Calf":(1.26,.58),"R Calf":(1.26,.58),"Spine1":(1.08,.62),"Spine2":(1.05,.74),"Spine":(1.05,.68)}
def thing(): return bare("Sports_Male_01",PRE,"ghostt",23,np.array([.5,.45,.42]),LONG,gaunt(1.7,1.7),0.,char,1.25)
PRE=os.path.basename((glob.glob(f"{RB}/Avatars/Professions/Sports_Male_01/Textures/*_body_color.tga")+["x_body_color.tga"])[0])[:-15]
if __name__=="__main__":
    for who,out in(("woman","ghost"),("man","ghostm"),("thing","ghostt")):
        if [a for a in sys.argv[1:] if a!="paint"] and who not in sys.argv: continue
        reset(); CLIPS.clear(); MATS.update(ADD); o,a,X=globals()[who](); commit(); print("OUT",out,export(f"{RES}/Models/{out}.bytes",o,a,CLIPS),len(a.data.bones),flush=True)
        # the clips the game plays come from Tools/anim/bake.py, which replaces the ones exported above
        import os; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../anim")); import bake; bake.bake(out)
