# Single source of truth for the farmhouse. Blender builds from it, Unity plays from it.
import json, os
R=lambda n,x0,z0,x1,z1,wall,floor:dict(name=n,x0=x0,z0=z0,x1=x1,z1=z1,wall=wall,floor=floor)
rooms=[R("Hallway",6,0,8,11,"wallpaper_green","wood_floor"),R("Living Room",0,0,6,5,"wallpaper_red","wood_floor"),
R("Kitchen",0,5,6,11,"plaster","tile_floor"),R("Bedroom",8,0,14,4.5,"wallpaper_blue","wood_floor"),
R("Bathroom",8,4.5,11,7,"tile","tile_floor"),R("Utility",11,4.5,14,7,"plaster","concrete"),R("Nursery",8,7,14,11,"wallpaper_yellow","wood_floor")]
D=lambda n,x,z,axis,a,b,open_=False,w=0.95:dict(name=n,x=x,z=z,axis=axis,a=a,b=b,width=w,arch=open_)
doors=[D("Front Door",7,0,"x","Hallway","Outside",w=1.0),D("Living Door",6,2.5,"z","Living Room","Hallway"),D("Kitchen Door",6,8,"z","Kitchen","Hallway"),
D("Bedroom Door",8,2.2,"z","Hallway","Bedroom"),D("Bathroom Door",8,5.7,"z","Hallway","Bathroom"),D("Nursery Door",8,9,"z","Hallway","Nursery"),
D("Utility Door",12.5,4.5,"x","Bedroom","Utility"),D("Archway",3,5,"x","Living Room","Kitchen",True,1.5)]
W=lambda x,z,axis,w=1.2:dict(x=x,z=z,axis=axis,width=w)
windows=[W(2.9,0,"x",1.6),W(0,2.5,"z"),W(0,8.6,"z"),W(3,11,"x"),W(11,0,"x",1.5),W(14,2.2,"z"),W(14,9,"z"),W(11.2,11,"x"),W(7,11,"x",0.9)]
# x,z = centre, r = yaw degrees (0 faces +z), sx/sz = footprint for walking around it (0 = walk over it)
F=lambda k,x,z,r=0,sx=0.,sz=0.,hide=False:dict(kind=k,x=x,z=z,rot=r,sx=sx,sz=sz,hide=hide)
furniture=[F("rug",3,2.5),F("sofa",3,1.0,0,2.1,.9),F("armchair",4.9,3.9,225,.8,.8),F("coffee_table",3,2.4,0,1.1,.6),F("fireplace",.35,4.05,90,.6,1.5),
F("tv",4.9,.6,-25,.8,.6),F("bookshelf",1.35,4.75,180,1.3,.4),F("clock",.35,.4,45,.5,.5),
F("counter",.35,6.9,90,.7,2.2),F("stove",.35,9.7,90,.7,.7),F("fridge",.4,10.55,90,.8,.75),F("table",3.7,8.2,0,1.6,.95),F("chair",3.2,7.45,0,.45,.45),F("chair",4.3,7.45,8,.45,.45),F("chair",3.3,8.95,178,.45,.45),F("chair",4.9,9.3,140,.45,.45),F("pantry",5.3,10.65,180,1.1,.6,True),
F("bed",12.9,1.6,270,2.1,1.7),F("nightstand",13.7,.45,270,.5,.5),F("wardrobe",9.3,4.15,180,1.4,.65,True),F("dresser",9.4,.35,0,1.3,.5),F("rug",11,2.3,90),
F("tub",10.55,5.75,270,.8,1.8),F("toilet",9.7,6.65,180,.5,.7),F("sink",9.0,4.8,0,.6,.5),
F("washer",13.6,5.0,270,.7,.7),F("heater",13.6,6.6,270,.6,.6),F("fusebox",11.12,5.8,90),
F("crib",13.1,10.3,180,1.3,.75),F("rocking_chair",13.1,8.0,300,.8,.9),F("toy_chest",9.0,10.65,180,.9,.5),F("closet",10.9,7.35,0,1.3,.6,True),F("dollhouse",9.9,10.6,180,.6,.45),
F("hall_table",6.25,5.3,90,.35,1.0),F("coat_rack",7.7,.45,0,.4,.4),F("runner",7,5.5),F("covered",7.0,10.35,180,.6,.55)]
lights=[dict(room=n,x=x,z=z,sx=sx,sz=sz,sr=sr) for n,x,z,sx,sz,sr in [("Hallway",7,3.2,6.1,.9,90),("Living Room",3,2.5,5.9,3.3,270),("Kitchen",3.4,8.1,5.9,7.2,270),("Bedroom",11,2.4,8.1,1.4,90),("Bathroom",9.5,5.7,8.1,6.5,90),("Utility",12.5,5.8,13.2,4.6,0),("Nursery",11,9,8.1,8.2,90)]]
json.dump(dict(ceiling=2.7,wall=.16,doorHeight=2.08,windowSill=.85,windowTop=2.1,spawnX=7,spawnZ=-7.2,truckX=11.2,truckZ=-7.6,fuseX=11.2,fuseZ=5.8,rooms=rooms,doors=doors,windows=windows,furniture=furniture,lights=lights),open(os.path.join(os.path.dirname(__file__),"../Assets/Resources/house.json"),"w"),indent=1)
