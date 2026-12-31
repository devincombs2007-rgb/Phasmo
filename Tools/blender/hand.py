# Your own right hand in first person: cut from the same body everyone wears, closed around whatever you hold.
import sys; from people import *
def fphand():
    o,J,d=body("Male_Adult_05"); keep=[b for b in J if b.startswith("R Finger") or b in("handR","R Forearm")]; ix={g.index:g.name for g in o.vertex_groups}; bm=bmesh.new(); bm.from_mesh(o.data); dl=bm.verts.layers.deform.active
    kill=[v for v in bm.verts if sum(w for g,w in v[dl].items() if ix.get(g) in keep)<.5]; bmesh.ops.delete(bm,geom=kill,context="VERTS"); bm.to_mesh(o.data); bm.free(); subdivide(o,2); a=attach(o,J); X=Pose(J,a); X.start(); X.sgn=1
    X.aim("R UpperArm",(.1,-.35,-1)).aim("R Forearm",(-.10,.94,.33)).aim("handR",(-.16,.97,.16)); 
    def roll(b,over,want):
        X.put(); k=(X.P["R Finger1"]-X.P["R Finger4"]); ax=(X.R["handR"]@Vector((1,0,0))).normalized(); f=lambda v:(v-ax*v.dot(ax)).normalized(); p,q=f(k),f(Vector(want)); X.turn(b,q=Quaternion(ax,math.atan2(ax.dot(p.cross(q)),p.dot(q))*over))
    roll("R Forearm",.55,(.12,0,1)); roll("handR",1,(.12,0,1)); X.aim("handR",(-.16,.97,.16)); roll("handR",1,(.12,0,1)); X.put(); ax=(X.P["R Finger1"]-X.P["R Finger4"]).normalized()
    tip=lambda:X.P["R Finger22"].x
    best=None
    for s in(1,-1):
        for f in "1234": [X.turn(f"R Finger{f}{e}",q=Quaternion(ax,math.radians(s*m))) for e,m in(("",64),("1",72),("2",38))]
        X.put(); best=(tip(),s) if best is None or tip()<best[0] else best
        for f in "1234": [X.turn(f"R Finger{f}{e}",q=Quaternion(ax,math.radians(-s*m))) for e,m in(("2",38),("1",72),("",64))]
    s=best[1]
    for i,f in enumerate("1234"): [X.turn(f"R Finger{f}{e}",q=Quaternion(ax,math.radians(s*m*(1-.04*i)))) for e,m in(("",64),("1",72),("2",38))]
    X.aim("R Finger0",(-.52,.72,.42),.8).aim("R Finger01",(-.78,.60,.05),.85).aim("R Finger02",(-.86,.48,-.12),.85); X.put(); bpy.context.view_layer.update()
    c=(X.P["handR"]+X.P["R Finger2"]*1.4)/2.4+Vector((-.040,0,-.010)); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(Matrix.Translation(-c)); bpy.data.objects.remove(o); bpy.data.objects.remove(a); q=bpy.data.objects.new("fphand",me); bpy.context.collection.objects.link(q)
    for k in("hunter_body","hunter_head"): MATS.setdefault(k,dict(tex=k,meters=0,metal=0,color=[1,1,1],own=1))
    for i in range(len(me.materials)): me.materials[i]=material("hunter_head" if "head" in me.materials[i].name else "hunter_body")
    return q
if __name__=="__main__":
    import real; from cast import *; reset(); scene((-.05,-.42,.16),(.0,.10,.0),26,key=60,w=700,h=440,amb=.25,spp=32); q=fphand(); g=real.ALL_[sys.argv[2]]().obj() if False else real.GEAR[sys.argv[2]]().obj(); g.rotation_euler=(math.radians(float(sys.argv[3])),0,0); g.location=(0,.035,.02); q.data.calc_loop_triangles(); print("OUT",len(q.data.loop_triangles)); shoot(sys.argv[1])
