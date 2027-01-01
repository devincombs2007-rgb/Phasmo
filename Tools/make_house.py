# Single source of truth for the farmhouse. Blender builds from it, Unity plays from it.
import json, os, math
R=lambda n,x0,z0,x1,z1,wall,floor:dict(name=n,x0=x0,z0=z0,x1=x1,z1=z1,wall=wall,floor=floor)
rooms=[R("Hallway",6,0,8,11,"wallpaper_green","wood_floor"),R("Living Room",0,0,6,5,"wallpaper_red","wood_floor"),
R("Kitchen",0,5,6,11,"plaster","tile_floor"),R("Bedroom",8,0,14,4.5,"wallpaper_blue","wood_floor"),
R("Bathroom",8,4.5,11,7,"tile","tile_floor"),R("Utility",11,4.5,14,7,"plaster","concrete"),R("Nursery",8,7,14,11,"wallpaper_yellow","wood_floor")]
D=lambda n,x,z,axis,a,b,open_=False,w=0.95:dict(name=n,x=x,z=z,axis=axis,a=a,b=b,width=w,arch=open_)
doors=[D("Front Door",7,0,"x","Hallway","Outside",w=1.0),D("Living Door",6,2.5,"z","Living Room","Hallway"),D("Kitchen Door",6,8,"z","Kitchen","Hallway"),
D("Bedroom Door",8,2.2,"z","Hallway","Bedroom"),D("Bathroom Door",8,5.7,"z","Hallway","Bathroom"),D("Nursery Door",8,9,"z","Hallway","Nursery"),
D("Utility Door",12.5,4.5,"x","Bedroom","Utility"),D("Archway",3,5,"x","Living Room","Kitchen",True,1.5)]
W=lambda x,z,axis,w=1.2:dict(x=x,z=z,axis=axis,width=w)
windows=[W(2.9,0,"x",1.6),W(0,2.5,"z"),W(0,8.6,"z"),W(3,11,"x"),W(11,0,"x",1.5),W(14,2.2,"z"),W(14,9,"z"),W(11.2,11,"x")]
# x,z = centre, r = yaw degrees (0 faces +z), sx/sz = footprint for walking around it (0 = walk over it)
F=lambda k,x,z,r=0,sx=0.,sz=0.,hide=False:dict(kind=k,x=x,z=z,rot=r,sx=sx,sz=sz,hide=hide)
furniture=[F("rug",3,2.5),F("sofa",3,1.0,0,2.1,.9),F("armchair",4.9,3.9,225,.8,.8),F("coffee_table",3,2.4,0,1.1,.6),F("fireplace",.35,4.05,90,.6,1.5),
F("tv",4.9,.6,-25,.8,.6),F("bookshelf",1.35,4.75,180,1.3,.4),F("clock",.35,.4,45,.5,.5),
F("counter",.35,6.9,90,.7,2.2),F("stove",.35,9.7,90,.7,.7),F("fridge",.4,10.55,90,.8,.75),F("table",3.7,8.2,0,1.6,.95),F("chair",3.2,7.45,0,.45,.45),F("chair",4.3,7.45,8,.45,.45),F("chair",3.3,8.95,178,.45,.45),F("chair",4.9,9.3,140,.45,.45),F("pantry",5.3,10.65,180,1.1,.6,True),
F("bed",12.9,1.6,270,2.1,1.7),F("nightstand",13.7,.45,270,.5,.5),F("wardrobe",9.3,4.15,180,1.4,.65,True),F("dresser",9.4,.35,0,1.3,.5),F("rug",11,2.3,90),
F("tub",10.55,5.75,270,.8,1.8),F("toilet",9.7,6.65,180,.5,.7),F("sink",9.0,4.8,0,.6,.5),
F("washer",13.6,5.0,270,.7,.7),F("heater",13.6,6.6,270,.6,.6),F("fusebox",11.12,5.8,90),
F("crib",13.1,10.3,180,1.3,.75),F("rocking_chair",13.1,8.0,300,.8,.9),F("toy_chest",9.0,10.65,180,.9,.5),F("closet",10.9,7.35,0,1.3,.6,True),F("dollhouse",9.9,10.6,180,.6,.45),
F("hall_table",6.25,5.3,90,.35,1.0),F("coat_rack",7.7,.45,0,.4,.4),F("runner",7,5.5),F("shelves",12.2,6.74,180,.95,.45),F("spinwheel",13.5,4.05,215,.55,.55),F("radiostand",.36,1.4,90,.45,.45)]
lights=[dict(room=n,x=x,z=z,sx=sx,sz=sz,sr=sr) for n,x,z,sx,sz,sr in [("Hallway",7,3.2,6.1,.9,90),("Living Room",3,2.5,5.9,3.3,270),("Kitchen",3.4,8.1,5.9,7.2,270),("Bedroom",11,2.4,8.1,1.4,90),("Bathroom",9.5,5.7,8.1,6.5,90),("Utility",12.5,5.8,13.2,4.6,0),("Nursery",11,9,8.1,8.2,90)]]
# ---- outside the house: things with no part in the ghost's map. y is up. Models built in world coordinates sit at 0,0,0.
def ground(x,z): return -.42 if (-4<x<18 and -12<z<14) else -.42+.35*math.sin(x*.21)*math.cos(z*.17)+.012*max(0,abs(x-7)-14)**1.6
BF=ground(-15.5,3.5)+.02   # the barn floor
def P(k,x=0,y=0,z=0,rot=0): return dict(kind=k,x=round(x,3),y=round(y,3),z=round(z,3),rot=rot)
props=[P("barnstuff"),P("yard"),P("clutter"),
P("tyreswing",-2.6,ground(-2.6,-8.2)+4.15,-8.25),P("linen",18.75,ground(18.8,2.6)+1.87,2.6),P("barndoor",-13.9,BF-.32,-3.08,-50),P("porchswing",9.3,2.68,-1.2),P("porchlamp",7.85,2.05,-.08),
P("barnlantern",-15.5,BF+3.24,1.5),P("hookchain",-18.6,BF+3.24,-.5),P("hookchain",-12.3,BF+3.24,3.5),P("hookchain",-12.7,BF+3.24,7.5),P("rotor",-7.4,ground(-7.4,14.6)+6.6,14.25),P("mobile",13.1,1.85,10.3)]
# invisible boxes that stop the player walking through the bigger things: centre and size
def B(x,y,z,sx,sy,sz): return dict(x=round(x,3),y=round(y,3),z=round(z,3),sx=sx,sy=sy,sz=sz)
def On(x,z,sx,sy,sz,base=None): return B(x,(ground(x,z) if base is None else base)+sy/2,z,sx,sy,sz)
blocks=[On(-18.85,z,2.2,1.4,.12,BF) for z in(.8,3.5,6.2)]+[On(x,z,.18,3.3,.18,BF) for x in(-17.75,-13.25) for z in(-.5,3.5,7.5)]+[
On(-18.35,7.95,3.0,1.3,.5,BF),On(-14.85,7.95,2.0,1.3,.5,BF),On(-11.45,1.5,.75,.9,2.3,BF),On(-11.6,6.28,.55,.85,1.5,BF),On(-19.15,-2.5,1.4,.9,.75,BF),On(-19.45,5.0,.45,.4,.85,BF),
On(-11.5,8.6,.45,.65,1.0,BF),On(-11.9,9.5,1.3,.7,.6,BF),On(-12.35,7.05,.6,.5,1.2,BF),
On(-7.4,14.6,1.9,2.0,1.9),On(-5.9,14.2,1.35,.5,1.35),On(18.4,-2.3,1.65,1.1,1.65),On(12.7,-1.9,1.0,.9,1.05),On(14.55,5.6,.7,.75,2.6),On(15.6,8.2,.55,.5,.55),
On(-.65,9.6,.65,1.0,.6),B(9.3,.5,-1.15,1.45,1.0,.6),B(4.55,.2,-.42,.6,.45,.5)]
# ---- the cellar, reached from the north end of the hall. It lies beyond the house's own footprint, so every spot on the map
# still has exactly one floor: y/y1 is that floor, ramped between z=ra and z=rb on the stairs. below = under the ground.
LOW,DEEP=-3.2,2.35
def U(n,x0,z0,x1,z1,floor="cellar_earth",y=LOW,y1=LOW,**k): return dict(R(n,x0,z0,x1,z1,"cellar_stone",floor),y=y,y1=y1,height=DEEP,below=True,**k)
rooms+=[U("Cellar Stairs",6.15,11,7.85,15.8,"cellar_planks",y=0,y1=LOW,ra=11.3,rb=15.5,passage=True),
U("Cellar",3.4,15.8,11.4,23.2),U("Coal Room",11.4,15.8,14.6,19.6),U("Root Cellar",11.4,19.6,14.6,23.2)]
doors+=[D("Cellar Door",7,11,"x","Hallway","Cellar Stairs"),D("Stair Arch",7,15.8,"x","Cellar Stairs","Cellar",True,1.2),
D("Coal Room Door",11.4,17.3,"z","Cellar","Coal Room"),D("Root Cellar Door",11.4,21.0,"z","Cellar","Root Cellar"),D("Crawlway",13.0,19.6,"x","Coal Room","Root Cellar",True,1.1)]
furniture+=[F("altar",7.2,22.68,180,1.9,.8),F("cellar_rack",4.9,19.3,90,.55,2.2),F("closet",3.79,17.0,90,.6,1.3,True),F("crates",10.8,16.28,0,.9,.75),
F("cellar_bench",11.0,19.15,270,.6,1.5),F("covered",4.0,21.35,75,.6,.55),F("barrels",4.0,22.55,0,.95,.95),
F("pantry",13.75,16.2,0,1.1,.6,True),F("coalheap",12.15,16.25,0,1.1,.75),F("furnace",14.02,18.2,270,.95,1.0),
F("jarshelf",12.5,22.9,180,1.8,.45),F("jarshelf",14.3,21.35,270,.45,1.8),F("rootbin",14.1,19.95,270,.8,.6)]
lights+=[dict(room=n,x=x,z=z,sx=sx,sz=sz,sr=sr) for n,x,z,sx,sz,sr in [("Cellar Stairs",7,11.5,7.68,10.905,180),("Cellar",7,17.0,8.0,15.895,0)]]
# The ritual: where the chalk circle lies, and every candle still burning (x, flame height, z). Blender makes the wax, the game the fire.
RX,RZ=7.2,19.7
def C(x,z,h,base=0.,kind="candle"): return dict(kind=kind,x=round(x,3),y=round(LOW+base+h+.012,3),z=round(z,3),rot=0)
flames=[C(RX+1.40*math.cos(math.radians(a)),RZ+1.40*math.sin(math.radians(a)),h) for a,h in((-90,.24),(-18,.11),(54,.19),(126,.28),(198,.07))]
flames+=[C(RX+1.66*math.cos(math.radians(a)),RZ+1.66*math.sin(math.radians(a)),h) for a,h in((-52,.06),(91,.14),(160,.09),(236,.17))]
flames+=[C(x,z,h,.93) for x,z,h in((6.42,22.55,.22),(6.55,22.78,.13),(6.38,22.86,.08),(7.93,22.62,.17),(8.06,22.84,.26))]
json.dump(dict(flames=flames,ritualX=RX,ritualZ=RZ,ceiling=2.7,wall=.16,doorHeight=2.08,windowSill=.85,windowTop=2.1,spawnX=7,spawnZ=-7.2,truckX=11.2,truckZ=-7.6,bounds=dict(x0=-21.8,z0=-25.85,x1=34.4,z1=27.5,surface=""),fuseX=11.2,fuseZ=5.8,rooms=rooms,doors=doors,windows=windows,furniture=furniture,lights=lights,props=props,blocks=blocks),open(os.path.join(os.path.dirname(__file__),"../Assets/Resources/house.json"),"w"),indent=1)
