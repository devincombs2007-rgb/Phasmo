# Single source of truth for the East Ward, a closed county infirmary. Blender builds from it (blender/ward.py), Unity plays from it.
# Metres. x runs east, z runs north; the front door faces south at z=0. Nothing indoors may have a negative coordinate.
import json, os
R=lambda n,x0,z0,x1,z1,wall,floor:dict(name=n,x0=x0,z0=z0,x1=x1,z1=z1,wall=wall,floor=floor)
PAINT,TILED,PAD="ward_paint","ward_white_tile","ward_padding"
rooms=[R("Corridor",0,6.2,24,8.8,PAINT,"ward_tile"),
R("Day Room",0,0,6.5,6.2,PAINT,"wood_floor"),R("Records",6.5,0,9.5,6.2,PAINT,"wood_floor"),R("Admissions",9.5,0,14.5,6.2,PAINT,"ward_tile"),
R("Treatment",14.5,0,19,6.2,TILED,"ward_tile"),R("Morgue",19,0,24,6.2,TILED,"concrete"),
R("Long Ward",0,8.8,9,15,PAINT,"wood_floor"),R("Washroom",9,8.8,12.5,15,TILED,"ward_tile"),R("Linen Room",12.5,8.8,14.5,15,PAINT,"wood_floor"),
R("Seclusion One",14.5,8.8,16.75,15,PAD,"concrete"),R("Seclusion Two",16.75,8.8,19,15,PAD,"concrete"),R("Hydrotherapy",19,8.8,24,15,TILED,"ward_tile")]
def D(n,x,z,axis,a,b,w=1.0,arch=False): return dict(name=n,x=x,z=z,axis=axis,a=a,b=b,width=w,arch=arch)
doors=[D("Front Door",12,0,"x","Admissions","Outside",1.1),D("Admissions Arch",12,6.2,"x","Admissions","Corridor",2.4,True),
D("Day Room Door",4.6,6.2,"x","Day Room","Corridor"),D("Records Door",8.0,6.2,"x","Records","Corridor",.95),D("Records Side Door",9.5,2.0,"z","Records","Admissions",.95),
D("Treatment Door",16.0,6.2,"x","Treatment","Corridor",1.1),D("Cold Room Door",19,2.4,"z","Treatment","Morgue",.95),D("Morgue Door",21.5,6.2,"x","Morgue","Corridor",1.1),
D("Far Ward Door",2.0,8.8,"x","Corridor","Long Ward"),D("Ward Door",7.0,8.8,"x","Corridor","Long Ward"),D("Washroom Door",10.75,8.8,"x","Corridor","Washroom",.95),
D("Ward Washroom Arch",9,12.0,"z","Long Ward","Washroom",1.2,True),D("Linen Door",13.5,8.8,"x","Corridor","Linen Room",.95),
D("First Seclusion Door",15.6,8.8,"x","Corridor","Seclusion One",.95),D("Second Seclusion Door",17.9,8.8,"x","Corridor","Seclusion Two",.95),D("Bath Door",21.5,8.8,"x","Corridor","Hydrotherapy",1.1)]
def W(x,z,axis,w=1.2,bare=True): return dict(x=x,z=z,axis=axis,width=w,bare=bare)
windows=[W(1.8,0,"x",1.4,False),W(4.8,0,"x",1.4,False),W(8.0,0,"x",1.0,False),W(10.3,0,"x",.8),W(13.7,0,"x",.8),W(16.75,0,"x",1.4),
W(0,3.0,"z",1.2,False),W(0,7.5,"z"),W(24,7.5,"z"),W(24,11.9,"z",1.0),
W(1.9,15,"x"),W(4.5,15,"x"),W(7.15,15,"x"),W(10.75,15,"x",.8),W(20.75,15,"x",1.0),W(22.45,15,"x",1.0)]
# x,z = centre, r = yaw degrees (0 faces +z), sx/sz = footprint for walking around it (0 = walk over it), tall = how high it stands
def F(k,x,z,r=0,sx=0.,sz=0.,tall=0.,hide=False): return dict(kind=k,x=x,z=z,rot=r,sx=sx,sz=sz,tall=tall,hide=hide)
furniture=[
# day room
F("sofa",.58,1.75,90,.9,2.1),F("armchair",2.5,.62,8,.8,.8),F("armchair",2.9,5.0,195,.8,.8),F("coffee_table",2.0,1.9,90,.6,1.1,.44),F("tv",5.85,.65,-35,.8,.6),F("radiostand",.36,4.7,90,.45,.45),
F("bookshelf",1.5,5.93,180,1.3,.4),F("table",4.1,3.1,0,1.6,.95,.75),F("chair",3.55,2.35,10,.45,.45),F("chair",4.7,2.3,-20,.45,.45),F("chair",3.7,3.9,185,.45,.45),F("chair",5.25,3.3,265,.45,.45),F("rocking_chair",.95,3.65,110,.9,.8),
F("closet",6.12,3.7,270,.6,1.3,hide=True),F("clock",6.2,5.55,250,.5,.5),
# records
F("filing",6.86,3.75,90,.55,.5,1.35),F("filing",6.86,4.35,90,.55,.5,1.35),F("filing",6.86,4.95,90,.55,.5,1.35),F("wardrobe",6.93,1.4,90,.65,1.4,hide=True),
F("desk",8.1,2.9,180,1.4,.75,.78),F("chair",8.1,2.25,0,.45,.45),F("bookshelf",9.2,4.4,270,.4,1.3),F("coat_rack",9.1,5.7,0,.4,.4),
# admissions
F("reception",9.92,4.0,90,.75,2.25,.92),F("bench",14.12,1.9,270,.55,1.8,.46),F("bench",14.12,4.4,270,.55,1.8,.46),F("coat_rack",10.0,.45,0,.4,.4),
# treatment
F("gurney",16.7,2.9,0,.75,2.0,.9),F("medcab",14.82,2.5,90,.45,1.0,1.85),F("medcab",14.82,3.75,90,.45,1.0,1.85),F("desk",15.2,.52,0,1.4,.75,.78),F("shelves",18.68,5.0,270,.45,.95),
F("sink",18.6,.8,270,.5,.6),F("screenfold",15.6,5.0,12,1.3,.3,1.7),F("chair",17.9,3.6,250,.45,.45),
# morgue
F("morguedrawers",21.5,.52,0,2.4,.85,1.9),F("slab",21.4,3.4,90,2.1,.8,.88),F("sink",19.4,3.9,90,.5,.6),F("locker",19.39,5.2,90,.6,1.0,hide=True),F("covered",23.45,.6,320,.6,.55),F("fusebox",23.87,3.0,270),F("gurney",23.4,4.7,0,.75,2.0,.9),
# long ward: two rows of beds and an aisle
F("ironbed",.75,13.9,180,.95,2.05,.58),F("ironbed",3.05,13.9,180,.95,2.05,.58),F("ironbed",5.95,13.9,180,.95,2.05,.58),F("ironbed",8.35,13.9,180,.95,2.05,.58),
F("ironbed",.75,9.9,0,.95,2.05,.58),F("ironbed",3.6,9.9,0,.95,2.05,.58),F("ironbed",5.35,9.9,0,.95,2.05,.58),F("ironbed",8.4,9.9,0,.95,2.05,.58),
F("nightstand",1.9,14.65,180,.5,.5),F("nightstand",7.15,14.65,180,.5,.5),F("nightstand",4.45,9.15,0,.5,.5),F("locker",.39,11.9,90,.6,1.0,hide=True),F("screenfold",4.5,13.3,90,.3,1.3,1.7),F("chair",6.7,12.6,140,.45,.45),
# washroom
F("sink",12.15,10.0,270,.5,.6),F("sink",12.15,11.2,270,.5,.6),F("sink",12.15,12.4,270,.5,.6),F("toilet",9.6,14.55,180,.5,.7),F("toilet",10.75,14.55,180,.5,.7),F("toilet",11.9,14.55,180,.5,.7),
# linen
F("linenshelf",12.82,10.6,90,.46,.95,1.86),F("linenshelf",12.82,11.8,90,.46,.95,1.86),F("linenshelf",14.18,10.6,270,.46,.95,1.86),F("linenshelf",14.18,11.8,270,.46,.95,1.86),F("washer",14.1,13.2,270,.7,.7,.93),F("pantry",13.5,14.62,180,1.1,.6,hide=True),
# seclusion
F("chair",15.6,13.9,180,.45,.45),F("ironbed",18.38,13.9,180,.95,2.05,.58),
# hydrotherapy
F("tub",19.9,13.95,0,.8,1.8),F("tub",21.6,13.95,0,.8,1.8),F("tub",23.25,13.95,0,.8,1.8),F("bench",23.62,10.4,270,.55,1.8,.46),F("heater",19.42,9.35,90,.6,.6),F("gurney",19.6,11.4,0,.75,2.0,.9),
# corridor: little enough that something can run the length of it
F("gurney",4.4,8.34,90,2.0,.75,.9),F("bench",19.5,6.54,0,1.8,.5,.46),F("covered",23.45,8.3,210,.6,.55),F("clock",.36,6.72,90,.5,.5)]
def L(room,x,z,sx,sz,sr=0): return dict(room=room,x=x,z=z,sx=sx,sz=sz,sr=sr)
lights=[L("Corridor",4,7.5,5.7,8.7),L("Corridor",12,7.5,10.4,6.3),L("Corridor",20,7.5,19.4,8.7),
L("Day Room",3.2,3.1,3.75,6.1),L("Records",8.0,3.1,8.8,6.1),L("Admissions",12,3.1,12.9,.1),L("Treatment",16.75,3.1,16.9,6.1),L("Morgue",21.5,3.1,20.65,6.1),
L("Long Ward",2.4,11.9,3.0,8.9),L("Long Ward",6.6,11.9,6.2,8.9),L("Washroom",10.75,11.9,11.55,8.9),L("Linen Room",13.5,11.4,14.2,8.9),
L("Seclusion One",15.6,11.9,16.35,8.9),L("Seclusion Two",17.9,11.9,18.65,8.9),L("Hydrotherapy",21.5,11.9,22.4,8.9)]
S=lambda x,y,z,rot=0:dict(x=x,y=y,z=z,rot=rot)
# four scraps of paper, eight places a keepsake can wait, and where the wheelchair gets to when nobody is looking
notes=[S(7.75,.787,2.9,20),S(3.75,.76,2.95,-35),S(3.05,.603,14.26,75),S(21.0,.892,3.45,150)]
keeps=[S(9.88,.935,4.5),S(2.0,.456,1.75),S(8.5,.79,2.9),S(15.15,.79,.52),S(21.95,.892,3.4),S(5.95,.603,14.26),S(14.1,.935,13.2),S(19.2,.47,6.56)]
creep=[S(22.4,0,8.15,270),S(18.6,0,8.2,258),S(15.0,0,6.75,284),S(12.4,0,8.05,196)]
def A(x0,z0,x1,z1,surface): return dict(x0=x0,z0=z0,x1=x1,z1=z1,surface=surface)
ground=[A(8.5,-2.58,15.5,0,"Concrete"),A(11.2,-3.52,12.8,-2.58,"Concrete"),A(10.2,-31.5,18.6,-3.52,"Gravel"),A(-7,-31.5,31,-27.2,"Gravel")]
roofs=[A(-.6,-1,24.6,16,""),A(9.4,-2.7,14.6,-1,"")]
H=lambda clip,x,y,z,volume,rng,mains=False:dict(clip=clip,x=x,y=y,z=z,volume=volume,range=rng,mains=mains)
hums=[H("amb_drip",12.1,.95,11.2,.75,6),H("amb_drip",23.2,.8,13.4,.6,7),H("amb_buzz",23.8,1.5,3.0,.35,4,True),H("amb_fridge",21.5,1.0,.7,.55,7,True),H("amb_buzz",12,2.6,7.5,.1,4,True)]
def T(x,y,z,lo,hi,volume,rng,reach,*clips): return dict(x=x,y=y,z=z,min=lo,max=hi,volume=volume,range=rng,reach=reach,clips=list(clips))
stirs=[T(3,2.8,7.5,80,200,.4,9,12,"amb_settle0","amb_settle1"),T(19,2.9,7.5,86,210,.4,9,12,"amb_settle1","amb_settle0"),T(4,2.9,12,95,230,.35,9,10,"amb_settle0","amb_settle1"),
T(.6,.1,6.5,70,180,.3,6,8,"amb_rat0","amb_rat1"),T(23.5,.1,8.5,82,200,.3,6,8,"amb_rat1","amb_rat0"),
T(22.5,1.9,12.2,40,110,.3,7,10,"amb_chain0","amb_chain1"),T(21.5,1.0,.7,55,150,.35,7,9,"amb_rattle0","amb_rattle1"),T(1.0,.8,3.6,50,140,.25,7,9,"amb_creak0","amb_creak1"),
T(13.8,2.2,14.5,62,160,.22,6,7,"amb_creak1","amb_creak0"),
T(-6,4,-16,66,180,.55,24,40,"amb_crow","amb_crow","amb_crows"),T(30,6,18,114,285,.45,24,40,"amb_crows","amb_crow"),T(55,1,-40,133,380,.8,60,100,"amb_dog"),
T(27,5,10,23,60,.4,12,22,"amb_rattle1","amb_chain1","amb_creak1")]
rats=[dict(x0=.5,y0=.02,z0=6.36,x1=5.2,y1=.02,z1=6.36),dict(x0=23.4,y0=.02,z0=8.64,x1=19.4,y1=.02,z1=8.64),dict(x0=14.32,y0=.02,z0=9.2,x1=14.32,y1=.02,z1=13.0)]
def G(x,y,z,r,g,b,power,rng,waver=0,haze=.4,mains=False,bulb=True): return dict(x=x,y=y,z=z,r=r,g=g,b=b,power=power,range=rng,waver=waver,haze=haze,mains=mains,bulb=bulb)
glows=[G(12,2.42,-.4,1,.72,.42,1.7,8,.2,.9,True),G(23.6,2.5,5.6,1,.06,.03,.16,3.6,.35,.6),G(.3,2.45,7.5,.25,1,.4,.07,3.2,.05,.5)]
def B(x,y,z,sx,sy,sz): return dict(x=x,y=y,z=z,sx=sx,sy=sy,sz=sz)
# the railings: the yard's sides, its back, and either side of the open gate. Beyond the gate, "bounds" stops you at the road
blocks=[B(-7,.6,4.75,.2,2.4,34.5),B(31,.6,4.75,.2,2.4,34.5),B(12,.6,22,38.4,2.4,.2),B(1.35,.6,-12.5,16.7,2.4,.2),B(22.9,.6,-12.5,16.4,2.4,.2)]
props=[]
out=dict(ceiling=3.0,wall=.16,doorHeight=2.08,windowSill=.9,windowTop=2.2,spawnX=12,spawnZ=-7.2,truckX=16.2,truckZ=-7.6,fuseX=23.8,fuseZ=3.0,
 rooms=rooms,doors=doors,windows=windows,furniture=furniture,lights=lights,props=props,blocks=blocks,
 bounds=A(-7,-26.4,31,22,""),
 shell=["ward_shell","ward_outside"],scenery=["ward_dressing","ward_grass","ward_horizon","ward_fence"],passages=["Corridor","Admissions"],notes=notes,keeps=keeps,creep=creep,ground=ground,roofs=roofs,
 hums=hums,stirs=stirs,rats=rats,glows=glows,hallRoom="Admissions",hallCam=8.4,fuseRoom="morgue")
def write():
    p=os.path.join(os.path.dirname(os.path.abspath(__file__)),"../Assets/Resources/Maps"); os.makedirs(p,exist_ok=True); json.dump(out,open(p+"/ward.json","w"),indent=1)
if __name__=="__main__": write()
