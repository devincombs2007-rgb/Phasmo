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

def geartable():
    """A folding field table: .74 wide, 2.25 long, top at .76. Gear is laid straight onto it."""
    p=Part("geartable"); W,L,T=.74,2.25,.76
    for i in range(4): p.box("old_wood",(-W/2+W/8+i*W/4,0,T-.014),(W/4-.004,L-.03,.028),bevel=.004)
    for s in(-1,1):
        p.box("metal",(s*(W/2-.004),0,T-.018),(.012,L-.01,.034),bevel=.003); p.box("metal",(0,s*(L/2-.008),T-.018),(W,.016,.034),bevel=.003)
        for y in(-L/2+.02,L/2-.02): p.box("black_metal",(s*(W/2-.012),y,T-.018),(.036,.05,.04),bevel=.006)        # corner guards
        p.box("black_metal",(s*(W/2-.07),0,T-.048),(.03,L-.2,.04),bevel=.004)
    for y,s in((-.93,-1),(.93,1)):                                               # folding leg frames, splayed
        for x in(-.29,.29):
            p.tube("black_metal",[(x,y,T-.05),(x*1.08,y+s*.11,.012)],.016,10); p.cyl("black_plastic",(x*1.08,y+s*.11,.012),.021,.024,n=14); p.cyl("metal",(x,y,T-.052),.011,.05,(0,90,0),n=12)
        p.tube("black_metal",[(-.305,y+s*.07,.3),(.305,y+s*.07,.3)],.011,8)
        for x in(-.29,.29): p.tube("black_metal",[(x*1.06,y+s*.075,.26),(x,y-s*.33,T-.06)],.008,6)
    for i in range(3): p.box("old_wood",(-.2+i*.2,0,.318),(.17,1.9,.02),bevel=.003)          # a shelf slung across the frames
    T2=[p,A("plastic_crate_01",loc=(0,-.48,.328),scale=.8,rot=92,tris=3500,size=512),A("vintage_suitcase",parts=["01_"],loc=(.0,.45,.328),scale=.55,rot=84,tris=3500,size=512),A("metal_jerrycan",loc=(.05,.02,.328),scale=.75,rot=8,tris=2500,size=512)]
    return Done(merge("geartable",*T2))

def vanrig():
    """What hangs across the back of the van, in the van's own coordinates: rail, monitor case and status board.
    The screens and writing are added by the game at y -2.139 to -2.145, so nothing here may cross in front of them."""
    p=Part("vanrig")
    p.box("black_metal",(-.27,-2.128,1.15),(1.07,.046,.03),bevel=.006)
    for x in(-.8,.25): p.box("black_metal",(x,-2.108,.9),(.032,.032,.52),bevel=.005); p.box("black_metal",(x,-2.1,.646),(.09,.07,.012),bevel=.003)
    def case(x0,x1,z0,z1,skin,depth):
        """A box behind the glass with a raised lip round it; the glass runs x0..x1, z0..z1."""
        cx,cz=(x0+x1)/2,(z0+z1)/2; w,h=x1-x0,z1-z0; b=.026
        p.box(skin,(cx,-2.137+depth/2,cz),(w+b*2,depth,h+b*2),bevel=.012)
        for z in(z0-b/2,z1+b/2): p.box(skin,(cx,-2.146,z),(w+b*2,.018,b),bevel=.005)
        for x in(x0-b/2,x1+b/2): p.box(skin,(x,-2.146,cz),(b,.018,h),bevel=.005)
        for x in(x0-b/2,x1+b/2):
            for z in(z0-b/2,z1+b/2): p.cyl("metal",(x,-2.156,z),.0055,.003,(90,0,0),n=10)
    case(-.762,-.258,1.204,1.487,"black_plastic",.085)
    case(-.186,.206,1.19,1.57,"black_metal",.04)
    # monitor: hood, knobs, power lamp, carry handle
    p.box("black_plastic",(-.51,-2.158,1.518),(.54,.046,.008),(8,0,0),bevel=.002)
    for x in(-.34,-.3): p.cyl("metal",(x,-2.158,1.191),.0085,.012,(90,0,0),n=16)
    p.ball("led_red",(-.73,-2.1555,1.191),.0045)
    for i in range(7): p.box("screen",(-.232+.0004,-2.11,1.27+i*.022),(.004,.04,.008),bevel=.001)
    p.tube("black_metal",[(-.62,-2.09,1.51),(-.6,-2.085,1.555),(-.42,-2.085,1.555),(-.4,-2.09,1.51)],.008,8)
    # the board's name strip and clip
    p.box("paper",(.01,-2.157,1.583),(.17,.002,.022),(0,0,0),bevel=.0004); p.box("metal",(.01,-2.16,1.6),(.07,.012,.018),bevel=.004)
    # cables down to a battery on the floor
    def wire(pts,r=.006): p.tube("black_plastic",pts,r,7)
    wire([(-.56,-2.09,1.18),(-.57,-2.07,1.0),(-.5,-2.0,.8),(-.36,-1.93,.69),(-.2,-1.9,.74)])
    wire([(.05,-2.09,1.17),(.07,-2.04,.98),(.0,-1.96,.8),(-.08,-1.91,.76)])
    p.box("black_plastic",(-.14,-1.89,.70),(.28,.19,.12),bevel=.014)
    for x,m in((-.22,"led_red"),(-.06,"black_metal")): p.cyl(m,(x,-1.89,.768),.012,.018,n=10)
    p.box("yellow_plastic",(-.14,-1.987,.71),(.15,.004,.045),bevel=.001)
    return p

ALL=dict(photocam=photocam,lighter=lighter,pills=pills,motion=motion,listener=listener,tripodcam=tripodcam,geartable=geartable,vanrig=vanrig)
