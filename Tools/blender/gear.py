# The newer gear and the van fittings. Scanned CC0 pieces where one exists, built parts for the rest.
# Offsets matter: the game hangs lights, flames, LEDs and a counter on these at fixed places (Game/Player.cs, VanStation.cs).
# Blender x is Unity x, Blender y is Unity z (forward, where lenses look), Blender z is up.
import math, numpy as np
from kit import *
from assets import load as A, merge, ADDED
from real import Done

def mat(n,color,smooth,**more):
    MATS[n]=ADDED[n]=dict(tex="",meters=1,metal=0,color=list(color),smooth=smooth,**more)
mat("amber",(.46,.19,.03),.86)

def verts(o):
    n=len(o.data.vertices); P=np.empty(n*3,'f4'); o.data.vertices.foreach_get("co",P); return P.reshape(-1,3)
def move(o,x=0,y=0,z=0): o.data.transform(Matrix.Translation((float(x),float(y),float(z)))); return o

def photocam():
    """A 35mm rangefinder, centred, lens forward. The frame counter sits on a little window on its back."""
    o=A("Camera_01",drop=("strap",),size=1024,tris=12000); P=verts(o); lo,hi=P.min(0),P.max(0)
    move(o,z=-(lo[2]+hi[2])/2); P=verts(o)
    back=P[(np.abs(P[:,0]+.018)<.032)&(np.abs(P[:,2]+.002)<.022)][:,1].min(); move(o,y=-.0232-back)
    p=Part("back"); p.box("black_metal",(-.018,-.0236,-.002),(.066,.0022,.042),bevel=.001); p.box("screen",(-.018,-.0248,-.002),(.056,.0014,.032),bevel=.0004)
    return Done(merge("photocam",o,p))

def lighter():
    """A petrol lighter with its lid flipped back. The body is centred on the origin; the wick is straight above it."""
    o=A("vintage_lighter",scale=1.47,rot=180,size=1024,tris=5000); P=verts(o)
    body=P[P[:,2]<.02]; move(o,-(body[:,0].min()+body[:,0].max())/2,-(body[:,1].min()+body[:,1].max())/2,-.028)
    return Done(merge("lighter",o))

def pills():
    """An amber prescription bottle of nerve pills, standing on the origin, 8.5 cm tall."""
    p=Part("pills")
    p.lathe("amber",(0,0,0),[(0,0),(.022,0),(.026,.004),(.026,.057),(.0225,.063),(.0205,.066)],24)
    p.lathe("enamel",(0,0,0),[(.0228,.0645),(.023,.082),(.021,.085),(0,.085)],24)
    for i in range(36): a=i/36*6.2832; p.box("enamel",(math.cos(a)*.0231,math.sin(a)*.0231,.0735),(.0012,.0018,.0145),(0,0,math.degrees(a)),bevel=.0003)     # grip ridges
    p.lathe("paper",(0,0,0),[(.0263,.012),(.0263,.050)],24)
    def band(mname,z0,z1,a0,a1,r=.0265):
        n=10
        for i in range(n):
            u,v=a0+(a1-a0)*i/n,a0+(a1-a0)*(i+1)/n; p.quad(mname,(math.cos(u)*r,math.sin(u)*r,z0),(math.cos(v)*r,math.sin(v)*r,z0),(math.cos(v)*r,math.sin(v)*r,z1),(math.cos(u)*r,math.sin(u)*r,z1))
    band("red_plastic",.042,.048,0,6.2832)                                      # the pharmacy's stripe
    for i,(z,w) in enumerate(((.034,.95),(.029,.72),(.0245,.86),(.018,.5))): band("black_plastic",z,z+.0018,1.5708-w,1.5708-w+w*1.7,.0266)   # typed lines
    return p

def motion():
    """A wall-mount movement detector: base 2.8 cm below the origin, its lens facing forward."""
    p=Part("motion")
    p.box("black_plastic",(0,0,-.024),(.092,.072,.008),bevel=.003); p.box("black_metal",(0,-.008,-.012),(.026,.022,.018),bevel=.004)
    p.cyl("metal",(.0,-.008,-.004),.008,.04,(0,90,0),n=16)                       # the swivel
    p.box("enamel",(0,.002,.018),(.066,.038,.044),bevel=.012); p.box("enamel",(0,-.019,.018),(.056,.006,.036),bevel=.002)
    # the faceted white lens
    for i in range(5):
        for j in range(3):
            a=(i-2)*.36; z=.006+j*.010
            p.box("sheet_cloth",(math.sin(a)*.026,.0165+math.cos(a)*.0105,z),(.0096,.0022,.0092),(0,0,-math.degrees(a)),bevel=.0006)
    for x in(-.037,.037):
        for y in(-.027,.027): p.cyl("metal",(x,y,-.0195),.0034,.0016,n=10)
    p.box("black_plastic",(0,-.0225,.028),(.03,.002,.006),bevel=.0006)
    return p

def listener():
    """A pocket cassette recorder stood on end with an aerial: the listening post. Stands on the origin."""
    o=A("portable_cassette_player",drop=("casette",),scale=.955,size=1024,tris=9000); P=verts(o); top=P[:,2].max(); move(o,z=0)
    p=Part("aerial"); p.cyl("black_metal",(.024,0,top+.004),.0055,.012,n=14); p.tube("metal",[(.024,0,top),(.024,0,top+.055)],.0022,8); p.tube("metal",[(.024,0,top+.05),(.024,0,.219)],.0015,8); p.ball("metal",(.024,0,.221),.0034)
    for x in(-.012,): p.cyl("black_plastic",(x,0,(top+.1235)/2),.0075,max(.003,.1235-top),n=14)          # the lamp's socket
    p.box("black_metal",(0,0,.004),(.096,.046,.008),bevel=.002)                  # a foot, so it stands
    return Done(merge("listener",o,p))

def tripodcam():
    """Only the head: an 8mm cine camera on a pan plate, lens forward. The game adds the legs."""
    o=A("vintage_video_camera",scale=1.0,size=1024,tris=12000); P=verts(o); lo,hi=P.min(0),P.max(0)
    # put the body under the recording lamp at (y .04) and its top just below it
    body=P[P[:,2]>hi[2]-.02]; move(o,-(lo[0]+hi[0])/2,.052-body[:,1].max(),.0875-hi[2]); P=verts(o); bot=P[:,2].min(); y=(P[P[:,2]<bot+.02][:,1].min()+P[P[:,2]<bot+.02][:,1].max())/2
    p=Part("pan")
    p.box("black_metal",(0,y,bot-.004),(.062,.07,.008),bevel=.002); p.cyl("black_metal",(0,y,(bot-.008-.074)/2),.014,max(.004,(bot-.008)+.074),n=18)
    p.cyl("metal",(0,y,-.081),.03,.014,n=24,bevel=.003); p.tube("black_metal",[(.02,y,-.078),(.055,y-.085,-.072)],.005,8); p.tube("black_plastic",[(.047,y-.064,-.0735),(.058,y-.094,-.0712)],.009,10)
    p.cyl("metal",(.033,y,bot-.004),.006,.012,(0,90,0),n=12)
    return Done(merge("tripodcam",o,p))

def vanrig():
    """Everything fitted inside the truck: gear wall, desk, screen frames, bench, boards. The screens and writing are
    added by the game at y 2.165 to 2.17, so nothing here may cross in front of them."""
    p=Part("vanrig")
    # gear wall: three shelves down the left side
    for top in(1.0,1.45,1.9):
        p.box("old_wood",(-1.08,-.75,top-.015),(.34,3.0,.03),bevel=.004); p.box("metal",(-.908,-.75,top-.008),(.012,3.0,.035),bevel=.003)
        for y in(-2.2,-1.25,-.3,.66): p.box("black_metal",(-1.09,y,top-.04),(.30,.03,.02),bevel=.003)
    for y in(-2.26,-.75,.76): p.box("black_metal",(-1.225,y,1.45),(.03,.04,1.8),bevel=.004)
    # desk across the front
    T=1.31
    p.box("old_wood",(0,1.92,T-.02),(2.4,.55,.04),bevel=.008); p.box("black_metal",(0,1.648,T-.022),(2.42,.016,.048),bevel=.004)
    for x in(-1.14,0,1.14): p.box("black_metal",(x,1.7,.92),(.04,.04,.72),bevel=.006)
    p.box("black_plastic",(-.05,1.79,T+.012),(.44,.16,.022),(0,0,3),bevel=.006)
    for r in range(4):
        for k in range(12): p.box("black_metal",(-.245+k*.036,1.735+r*.035,T+.026),(.028,.026,.008),(0,0,3),bevel=.002)
    p.lathe("enamel",(.55,1.8,T),[(.0,0),(.042,0),(.046,.1),(.04,.1),(.037,.012),(0,.012)],n=18)
    p.box("paper",(-.62,1.8,T+.004),(.22,.29,.005),(0,0,-11),bevel=.001); p.box("paper",(-.55,1.86,T+.008),(.19,.25,.003),(0,0,17),bevel=.001)
    p.box("black_plastic",(.9,1.9,T+.06),(.22,.14,.12),bevel=.016); p.ball("led_red",(.84,1.828,T+.09),.006); p.cyl("metal",(.98,1.9,T+.22),.004,.2,n=8)
    def case(cx,cz,w,h,skin):
        """A frame on the front wall with a lip round the glass."""
        b=.028; p.box(skin,(cx,2.19,cz),(w+b*2,.026,h+b*2),bevel=.008)
        for z in(cz-h/2-b/2,cz+h/2+b/2): p.box(skin,(cx,2.165,z),(w+b*2,.04,b),bevel=.005)
        for x in(cx-w/2-b/2,cx+w/2+b/2):
            p.box(skin,(x,2.165,cz),(b,.04,h),bevel=.005)
            for z in(cz-h/2-b/2,cz+h/2+b/2): p.cyl("metal",(x,2.143,z),.0055,.004,(90,0,0),n=10)
    case(0,1.98,.9,.506,"black_plastic"); case(-.86,1.98,.6,.5,"black_metal"); case(.86,1.98,.52,.58,"black_metal")
    for x,w,m in((-.86,.3,"paper"),(0,.34,"paper"),(.86,.26,"paper")): p.box(m,(x,2.2,2.39),(w,.006,.05),bevel=.001)
    for x in(-.5,.5):
        case(x,2.6,.34,.2,"black_plastic"); p.ball("led_green",(x+.15,2.142,2.49),.006)
    def wire(pts,r=.007): p.tube("black_plastic",pts,r,7)
    wire([(-.3,2.17,1.68),(-.34,2.14,1.4),(-.4,2.1,1.1),(-.2,2.0,.72)]); wire([(.3,2.17,1.68),(.36,2.14,1.36),(.3,2.06,.9),(.05,2.0,.72)])
    wire([(-.9,2.17,1.7),(-1.0,2.12,1.2),(-.7,2.05,.66),(-.2,2.0,.68)]); wire([(-1.23,1.6,2.78),(-1.21,.2,2.72),(-1.22,-1.3,2.77),(-1.23,-2.3,2.72)],.011)
    p.box("black_plastic",(-.08,1.98,.70),(.42,.26,.26),bevel=.02); p.box("yellow_plastic",(-.08,1.845,.72),(.22,.006,.06),bevel=.001)
    for x,m in((-.2,"led_red"),(0,"led_green")): p.ball(m,(x,1.845,.80),.009)
    # right wall: bench, corkboard, notes, the button that shuts the doors
    p.box("fabric_dark",(1.07,.55,.99),(.34,1.5,.09),bevel=.03); p.box("old_wood",(1.08,.55,.925),(.34,1.5,.04),bevel=.006)
    for y in(-.15,1.25): p.box("black_metal",(1.08,y,.73),(.3,.04,.36),bevel=.006)
    p.box("old_wood",(1.238,.15,1.98),(.012,1.4,.74),bevel=.003); p.box("canvas",(1.229,.15,1.98),(.008,1.32,.66),bevel=.001)
    p.box("black_metal",(1.235,-.98,1.85),(.014,.56,.72),bevel=.004); p.box("paper",(1.224,-.98,1.83),(.004,.48,.62),bevel=.001); p.box("metal",(1.218,-.98,2.17),(.02,.14,.04),bevel=.005)
    p.box("black_metal",(1.21,-1.9,1.70),(.07,.24,.34),bevel=.012); p.box("black_plastic",(1.17,-1.9,1.66),(.012,.18,.18),bevel=.004)
    for r in range(3):
        for k in range(3): p.box("metal",(1.162,-1.955+k*.055,1.60+r*.052),(.008,.038,.036),bevel=.003)
    p.ball("led_green",(1.17,-1.95,1.81),.012); p.ball("led_red",(1.17,-1.85,1.81),.012)
    for y in(1.45,1.62,1.79): p.cyl("metal",(1.215,y,1.9),.01,.06,(0,90,0),n=8)
    p.sheet("jacket",lambda u,v:(1.205-.05*math.sin(v*3.1),1.45+.34*u*(1-.2*(1-v))+.05*(1-v),1.9-.78*v+.03*math.sin(u*9)*v),8,10,two=True)
    T2=[p,A("plastic_crate_01",loc=(-1.05,-1.75,.556),scale=.8,rot=90,tris=3500,size=512),A("vintage_suitcase",parts=["01_"],loc=(-1.06,-.9,.556),scale=.55,rot=90,tris=3500,size=512),
        A("metal_jerrycan",loc=(-1.08,.35,.556),scale=.75,rot=8,tris=2500,size=512),A("metal_toolbox",loc=(1.05,.8,.556),rot=90,tris=5000,size=512),A("cardboard_box_01",loc=(1.03,.15,.556),scale=.7,rot=6,tris=2000,size=512),
        A("rubber_boots",parts=["dirt"],loc=(1.04,-.45,.556),scale=.9,tris=5000,size=512),A("classic_laptop",drop=["stand"],loc=(-.95,1.9,1.31),rot=28,scale=.5,tris=6000),A("plastic_thermos",loc=(1.05,.95,1.04),scale=.8,tris=2000,size=512)]
    return Done(merge("vanrig",*T2))

ALL=dict(photocam=photocam,lighter=lighter,pills=pills,motion=motion,listener=listener,tripodcam=tripodcam,vanrig=vanrig)
