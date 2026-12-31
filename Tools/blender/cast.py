# Renders the people so they can be checked. usage: cast.py out who clip:t[,clip:t] [face]
import sys; from people import *
def scene(cam,at,fl,key=900,w=420,h=640,amb=.02,spp=48):
    sc=bpy.context.scene; wd=bpy.data.worlds.new("w"); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes["Background"].inputs[0].default_value=(amb,amb*1.1,amb*1.4,1); L=[]
    for loc,e,c,sz in(((1.4,2.6,2.6),key*.16,(1,.93,.82),.5),((-2.2,-1.6,2.4),key*.13,(.55,.7,1),.6),((-1.6,2.2,.9),key*.018,(.7,.8,1),1)): l=bpy.data.lights.new("l","AREA"); l.energy=e; l.color=c; l.size=sz; q=bpy.data.objects.new("l",l); q.location=loc; q.rotation_euler=(Vector((0,0,1.2))-Vector(loc)).to_track_quat("-Z","Y").to_euler(); sc.collection.objects.link(q)
    p=Part("bg"); p.box("wallpaper_green",(0,-1.6,1.5),(8,.1,5),bevel=0); p.box("wood_floor",(0,0,-.05),(8,6,.1),bevel=0); p.obj()
    c=bpy.data.cameras.new("c"); c.lens=fl; co=bpy.data.objects.new("c",c); co.location=cam; co.rotation_euler=(Vector(at)-Vector(cam)).to_track_quat("-Z","Y").to_euler(); sc.collection.objects.link(co); sc.camera=co; r=sc.render; r.engine="CYCLES"; sc.cycles.samples=spp; sc.cycles.use_denoising=True; r.resolution_x,r.resolution_y=w,h; sc.view_settings.view_transform="AgX"; sc.view_settings.look="AgX - Medium High Contrast"; sc.view_settings.exposure=.6
def shoot(out): bpy.context.scene.render.filepath=out; bpy.ops.render.render(write_still=True); return Image.open(out).convert("RGB").copy()
if __name__=="__main__":
    out,who,cl=sys.argv[1:4]; reset(); mod=__import__("spirit" if who!="hunter" else "people"); B=getattr(mod,"investigator" if who=="hunter" else who)(); C=mod.CLIPS; ims=[]; scene((.9,3.4,1.35),(0,0,1.0),52)
    for q in cl.split(","): k,t=q.split(":"); C[k][2](float(t)); bpy.context.view_layer.update(); ims.append(shoot("/tmp/c.png"))
    if "face" in sys.argv:
        k,t=cl.split(",")[0].split(":"); C[k][2](float(t)); bpy.context.view_layer.update(); hd=B[2].P["head"]; c=bpy.context.scene.camera; at=hd+Vector((0,.05,.07)); c.location=at+Vector((.12,.95,.0)); c.rotation_euler=(at-c.location).to_track_quat("-Z","Y").to_euler(); c.data.lens=62; ims.append(shoot("/tmp/c.png"))
    im=Image.new("RGB",(sum(i.width for i in ims),ims[0].height)); x=0
    for i in ims: im.paste(i,(x,0)); x+=i.width
    im.save(out)
