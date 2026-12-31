import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from kit import *; import importlib
mod,out=sys.argv[1:3]; reset(); G=importlib.import_module(mod); sc=bpy.context.scene; shots=[a.split(":") for a in sys.argv[3:]]; res=[]
o,A=G.build(); w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.02,.025,.04,1)
def L(loc,e,c,s): l=bpy.data.lights.new("a","AREA"); l.energy=e; l.color=c; l.size=s; q=bpy.data.objects.new("a",l); q.location=loc; q.rotation_euler=(Vector((0,0,1.2))-Vector(loc)).to_track_quat("-Z","Y").to_euler(); bpy.context.collection.objects.link(q)
L((1.6,2.6,2.4),60,(1,.93,.82),.5); L((-2,-1.6,2.4),50,(.5,.65,1),1); L((-1.6,2.2,.6),9,(.8,.9,1),1)
c=bpy.data.cameras.new("c"); co=bpy.data.objects.new("c",c); bpy.context.collection.objects.link(co); sc.camera=co; r=sc.render; r.engine="CYCLES"; sc.cycles.samples=32; sc.cycles.use_denoising=True; r.resolution_x,r.resolution_y=560,760
from PIL import Image
for i,(clip,t,view) in enumerate(shots):
    G.CLIPS[clip][2](float(t)); loc,at,fl={"full":((1.1,4.3,1.5),(0,0,1.05),42),"face":((.22,1.0,1.92),(0,.03,1.90),60),"side":((4.2,1.2,1.3),(0,.1,1.0),42),"hand":((1.3,1.1,1.0),(.5,.05,.72),70),"back":((-1.4,-4.0,1.6),(0,0,1.0),42)}[view]; c.lens=fl; co.location=loc; co.rotation_euler=(Vector(at)-Vector(loc)).to_track_quat("-Z","Y").to_euler(); r.filepath=f"/tmp/p{i}.png"; bpy.ops.render.render(write_still=True); res.append(Image.open(r.filepath).convert("RGB"))
im=Image.new("RGB",(560*len(res),760)); [im.paste(q,(560*i,0)) for i,q in enumerate(res)]; im.save(out)
