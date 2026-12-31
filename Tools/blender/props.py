# Every piece of furniture and gear, built around the origin facing +y (Unity +z).
import math, random
from kit import *
def leg4(p,m,x,y,h,r=.028,turn=True):
    for sx in(-1,1):
        for sy in(-1,1):
            if turn: p.lathe(m,(sx*x,sy*y,0),[(r*.6,0),(r,.03),(r*.55,.07),(r*.8,h*.4),(r*1.25,h*.72),(r*.7,h*.8),(r*1.2,h*.86),(r*1.2,h)],14)
            else: p.box(m,(sx*x,sy*y,h/2),(r*2,r*2,h),taper=.25)
def rug(): 
    p=Part("rug"); return p.quad("rug",(-1.25,-.9,.012),(1.25,-.9,.012),(1.25,.9,.012),(-1.25,.9,.012),1)
def runner():
    p=Part("runner"); [p.quad("rug",(-.42,-4+i*1.6,.012),(.42,-4+i*1.6,.012),(.42,-2.4+i*1.6,.012),(-.42,-2.4+i*1.6,.012),1) for i in range(5)]; return p
def cushion(p,m,c,s,puff=.045):
    f=lambda u,v,k:(c[0]+(u-.5)*s[0],c[1]+(v-.5)*s[1],c[2]+k*(s[2]/2)*(.55+.45*(math.sin(math.pi*u)*math.sin(math.pi*v))**.35)-(.02*math.sin(u*9+v*5)))
    p.sheet(m,lambda u,v:f(u,v,1),14,14,two=False); p.sheet(m,lambda u,v:f(1-u,v,-1),14,14,two=False); p.box(m,c,(s[0]*.985,s[1]*.985,s[2]*.6),bevel=.03)
def sofa(w=2.05,m="fabric_green",n=3):
    p=Part("sofa"); p.box(m,(0,0,.26),(w,.86,.2),bevel=.03); p.box(m,(0,-.36,.62),(w-.1,.2,.62),(-8,0,0),bevel=.07)
    for s in(-1,1): p.box(m,(s*(w/2-.1),.02,.44),(.2,.84,.36),bevel=.04); p.cyl(m,(s*(w/2-.1),.02,.63),.125,.86,(90,0,0),bevel=.03); p.cyl("dark_wood",(s*(w/2-.1),.455,.63),.06,.012,(90,0,0))
    iw=(w-.42)/n
    for i in range(n): x=(i-(n-1)/2)*iw; cushion(p,m,(x,.07,.45),(iw*.98,.68,.17)); cushion_back(p,m,x,iw)
    leg4(p,"dark_wood",w/2-.1,.36,.16); return p
def cushion_back(p,m,x,iw): p.box(m,(x,-.21,.70),(iw*.96,.15,.42),(-12,0,0),bevel=.055)
def armchair(): p=sofa(.86,"fabric_red",1); p.name="armchair"; return p
def coffee_table():
    p=Part("coffee_table"); p.box("dark_wood",(0,0,.43),(1.1,.6,.035),bevel=.012); p.box("dark_wood",(0,0,.375),(.98,.48,.07)); leg4(p,"dark_wood",.47,.22,.41); p.box("dark_wood",(0,0,.13),(.92,.42,.02)); p.box("leather",(-.25,.05,.462),(.17,.24,.03),(0,0,14)); p.lathe("enamel",(.22,-.08,.448),[(.03,0),(.036,.01),(.04,.08),(.036,.08),(.03,.012),(0,.012)]); p.cyl("brass",(.05,.13,.455),.06,.012); p.cyl("wax",(.05,.13,.50),.022,.09); return p
def fireplace():
    p=Part("fireplace"); p.box("brick",(-.55,0,.55),(.3,.5,1.1),bevel=.004); p.box("brick",(.55,0,.55),(.3,.5,1.1),bevel=.004); p.box("brick",(0,0,.98),(1.4,.5,.3),bevel=.004); p.box("brick",(0,-.03,1.95),(1.1,.42,1.5),bevel=.004); p.box("brick",(0,-.2,.45),(.84,.08,.9),bevel=0); p.box("concrete",(0,.33,.03),(1.6,.5,.06)); p.box("dark_wood",(0,.05,1.19),(1.66,.62,.08),bevel=.015); p.box("dark_wood",(0,.27,1.12),(1.5,.05,.07))
    for i in range(3): p.cyl("bark",(-.02+.05*i,.0,.13+.07*(i%2)),.05,.55,(0,90,12*i-10),n=10)
    for i in range(6): p.cyl("black_metal",(-.25+.1*i,.1,.12),.008,.3,(90,0,0),n=6)
    p.box("brass",(-.45,.05,1.32),(.16,.07,.17),bevel=.02); p.cyl("paper",(-.45,.088,1.32),.055,.004,(90,0,0)); p.lathe("brass",(.5,.08,1.23),[(.05,0),(.05,.012),(.012,.03),(.012,.13),(.028,.15),(.028,.165)]); p.cyl("wax",(.5,.08,1.45),.013,.13); return p
def tv():
    p=Part("tv"); p.box("dark_wood",(0,0,.28),(.8,.5,.4),bevel=.015); leg4(p,"dark_wood",.34,.19,.1,.02,False); p.box("dark_wood",(0,0,.74),(.66,.46,.5),bevel=.03); p.box("black_plastic",(-.06,.225,.75),(.47,.03,.40),bevel=.02); p.ball("screen",(-.06,.225,.75),.22,(1,.13,.8)); p.box("metal",(.245,.232,.75),(.1,.012,.38)); [p.cyl("black_plastic",(.245,.245,.87-.1*i),.024,.03,(90,0,0)) for i in range(2)]
    for s in(-1,1): p.tube("metal",[(0,-.05,.99),(s*.28,-.08,1.36)],.004,6)
    return p
def books(p,x0,x1,y,z,h,seed):
    r=random.Random(seed); x=x0
    while x<x1-.05:
        w=r.uniform(.018,.05); hh=h*r.uniform(.62,.92); lean=r.choice((0,0,0,0,9)); p.box(r.choice(("leather","fabric_dark","fabric_red","fabric_green","leather","paper")),(x+w/2,y,z+hh/2),(w*.94,.17*r.uniform(.8,1),hh),(0,lean,0),bevel=.003); x+=w+(.03 if lean else 0)+(r.random()<.08)*.12
def bookshelf():
    p=Part("bookshelf"); 
    for s in(-1,1): p.box("dark_wood",(s*.63,0,1),(.035,.36,2))
    p.box("dark_wood",(0,-.17,1),(1.24,.015,1.98)); p.box("dark_wood",(0,.01,2.02),(1.36,.42,.05),bevel=.012)
    for i in range(6): p.box("dark_wood",(0,0,.05+i*.38),(1.24,.34,.028)); i<5 and books(p,-.6,.6,.02,.066+i*.38,.33,i)
    return p
def clock():
    p=Part("clock"); p.box("dark_wood",(0,0,.2),(.46,.32,.4),bevel=.015); p.box("dark_wood",(0,-.02,.95),(.34,.24,1.2)); p.box("glass",(0,.105,.95),(.2,.01,.95)); p.box("dark_wood",(0,0,1.78),(.46,.32,.46),bevel=.02); p.cyl("paper",(0,.163,1.78),.155,.01,(90,0,0),n=32); p.cyl("brass",(0,.16,1.78),.17,.012,(90,0,0),n=32); p.box("black_metal",(.03,.172,1.81),(.012,.004,.1),(0,28,0)); p.box("black_metal",(-.03,.172,1.75),(.01,.004,.13),(0,50,0)); p.cyl("brass",(0,.05,.62),.06,.015,(90,0,0)); p.box("brass",(0,.05,1.05),(.01,.006,.85)); p.box("dark_wood",(0,0,2.06),(.36,.28,.1),bevel=.03); p.ball("brass",(0,.05,2.15),.035); return p
def counter():
    p=Part("counter"); p.box("green_paint",(0,-.02,.47),(2.2,.58,.8)); p.box("black_metal",(0,-.02,.04),(2.1,.5,.08)); p.box("old_wood",(0,.01,.895),(2.24,.66,.045),bevel=.01)
    for i in range(4): x=-.82+.548*i; p.box("green_paint",(x,.275,.42),(.5,.025,.58),bevel=.008); p.box("green_paint",(x,.275,.79),(.5,.025,.13),bevel=.008); p.ball("brass",(x+.19*(1 if i%2 else -1),.305,.5),.015); p.ball("brass",(x,.305,.79),.015)
    p.box("enamel",(.45,.02,.92),(.62,.48,.012),bevel=.005); p.box("metal",(.45,.02,.915),(.5,.36,.03)); p.tube("metal",[(.45,-.22,.92),(.45,-.22,1.12),(.45,-.15,1.18),(.45,-.06,1.16),(.45,-.05,1.12)],.012); 
    for s in(-1,1): p.cyl("metal",(.45+s*.1,-.22,.95),.018,.06)
    for i in range(3): p.lathe("enamel",(-.7+.02*i,.05,.918+.014*i),[(0,0),(.07,.004),(.11,.018),(.105,.02),(0,.008)])
    p.lathe("rust",(-.25,-.08,.918),[(.05,0),(.085,.03),(.09,.12),(.03,.17),(.03,.2)]); p.box("green_paint",(-.55,-.12,1.75),(1.05,.34,.7)); [p.box("green_paint",(-.81+.52*i,.06,1.75),(.49,.025,.66),bevel=.008) for i in range(2)]; return p
def stove():
    p=Part("stove"); p.box("enamel",(0,0,.46),(.68,.62,.86),bevel=.03); p.box("enamel",(0,-.27,1.02),(.68,.07,.28),bevel=.02); p.box("black_metal",(0,.315,.42),(.54,.03,.42),bevel=.01); p.box("screen",(0,.333,.45),(.38,.006,.22)); p.tube("metal",[(-.24,.33,.67),(-.24,.37,.67),(.24,.37,.67),(.24,.33,.67)],.011)
    for x in(-.17,.17):
        for y in(-.12,.15): p.cyl("black_metal",(x,y,.9),.085,.018); p.cyl("rust",(x,y,.915),.06,.012)
    [p.cyl("black_plastic",(-.24+.12*i,.325,.8),.021,.03,(90,0,0)) for i in range(5)]; p.lathe("black_metal",(.17,.15,.925),[(.11,0),(.13,.012),(.14,.045),(.13,.045),(.12,.015),(0,.01)]); return p
def fridge(): p=Part("fridge"); p.box("enamel",(0,0,.78),(.74,.66,1.5),bevel=.07); p.box("enamel",(0,.34,.62),(.72,.06,1.08),bevel=.035); p.box("enamel",(0,.34,1.35),(.72,.06,.33),bevel=.035); p.tube("metal",[(-.29,.37,.85),(-.29,.42,.87),(-.29,.42,1.08),(-.29,.37,1.1)],.012); p.box("metal",(0,.372,1.42),(.2,.006,.035)); p.box("black_metal",(0,.02,.03),(.66,.6,.06)); return p
def table(): p=Part("table"); p.box("old_wood",(0,0,.745),(1.6,.92,.04),bevel=.012,uv="swap"); p.box("old_wood",(0,0,.68),(1.4,.74,.09)); leg4(p,"old_wood",.68,.35,.72,.038); p.lathe("enamel",(.35,.12,.766),[(0,0),(.08,.004),(.13,.02),(.125,.023),(0,.009)]); p.lathe("brass",(-.1,0,.766),[(.06,0),(.06,.015),(.015,.035),(.015,.16),(.03,.18),(.03,.2)]); p.cyl("wax",(-.1,0,1.02),.014,.12); return p
def chair():
    p=Part("chair"); p.box("old_wood",(0,0,.45),(.42,.42,.035),bevel=.01); [p.cyl("old_wood",(sx*.17,sy*.17,.22),.018,.44,(-sy*4,sx*4,0),n=10) for sx in(-1,1) for sy in(-1,1)]
    for s in(-1,1): p.cyl("old_wood",(s*.18,-.215,.72),.018,.56,(6,0,0),n=10)
    [p.box("old_wood",(0,-.2-.012*i,.62+.14*i),(.36,.018,.07),(6,0,0),bevel=.005) for i in range(3)]; p.cyl("old_wood",(0,.17,.2),.011,.34,(0,90,0),n=8); return p
def cupboard(name,m,w,d,h,shelf=False):
    p=Part(name); p.box(m,(0,-d/2+.012,h/2),(w,.024,h)); [p.box(m,(s*(w/2-.016),0,h/2),(.032,d,h)) for s in(-1,1)]; p.box(m,(0,0,h-.015),(w+.08,d+.06,.05),bevel=.014); p.box(m,(0,0,.05),(w,d,.1)); return p
def cupdoor(name,m,w,h):
    # hinge at x=0
    p=Part(name); p.box(m,(w/2,0,h/2),(w-.006,.026,h),bevel=.004); p.box(m,(w/2,.016,h*.28),(w*.72,.016,h*.42),bevel=.007); p.box(m,(w/2,.016,h*.75),(w*.72,.016,h*.36),bevel=.007); p.ball("brass",(w*.9,.034,h*.5),.017); [p.box("black_metal",(w*.5,.0145,h*.94+i*-.022),(w*.5,.003,.007),bevel=0) for i in range(3)]; return p
def pantry(): return cupboard("pantry","green_paint",1.1,.6,2.1)
def wardrobe(): p=cupboard("wardrobe","dark_wood",1.4,.65,2.15); p.box("dark_wood",(0,.0,2.2),(1.3,.6,.09),bevel=.03); [p.cyl("fabric_dark" if i%2 else "fabric_cream",(-.5+.2*i,-.12,1.35),.07,.95,n=9) for i in range(6)]; return p
def closet(): p=cupboard("closet","white_paint",1.3,.6,2.1); return p
def bed():
    p=Part("bed"); W,L=1.6,2.06
    for y,h in((-L/2,1.25),(L/2,.75)):
        for s in(-1,1): p.lathe("dark_wood",(s*(W/2+.02),y,0),[(.03,0),(.045,.05),(.035,.12),(.045,h*.5),(.035,h*.8),(.05,h*.88),(.03,h*.94),(.045,h*.98),(0,h*1.03)],14)
        p.box("dark_wood",(0,y,h*.62),(W,.045,h*.5),bevel=.015); p.cyl("dark_wood",(0,y,h*.88),.035,W,(0,90,0))
    p.box("dark_wood",(0,0,.32),(W,L,.14)); p.box("fabric_cream",(0,0,.5),(W-.04,L-.08,.24),bevel=.06)
    def cover(u,v):
        x=(u-.5)*2.15; y=-.55+v*1.62; e=max(0,abs(x)-W/2+.02); z=.66+.018*math.sin(x*7+y*4)+.012*math.sin(y*13-x*3)+.03*math.exp(-((x-.35)**2+(y-.1)**2)*7); z=z if e==0 else .655-e*1.3; return (math.copysign(min(abs(x),W/2+.03+.015*math.sin(y*17)),x),y,max(z,.2))
    p.sheet("fabric_red",cover,46,34); p.box("fabric_cream",(-.38,-.79,.69),(.66,.40,.15),(8,0,4),bevel=.07); p.box("fabric_cream",(.4,-.77,.67),(.66,.40,.13),(5,0,-9),bevel=.06); return p
def nightstand(): p=Part("nightstand"); p.box("dark_wood",(0,0,.36),(.44,.4,.44)); p.box("dark_wood",(0,0,.6),(.5,.46,.03),bevel=.01); leg4(p,"dark_wood",.18,.16,.14,.02,False); [p.box("dark_wood",(0,.205,.26+.19*i),(.38,.02,.16)) or p.ball("brass",(0,.225,.26+.19*i),.013) for i in range(2)]; lamp(p,(0,-.04,.615)); return p
def lamp(p,c): x,y,z=c; p.lathe("brass",c,[(.07,0),(.07,.015),(.02,.03),(.045,.1),(.05,.15),(.015,.22),(.012,.3)]); p.lathe("fabric_cream",(x,y,z+.26),[(.15,0),(.09,.2),(.088,.2),(.148,0)],24)
def dresser():
    p=Part("dresser"); p.box("dark_wood",(0,0,.44),(1.26,.46,.76)); p.box("dark_wood",(0,.01,.84),(1.34,.52,.035),bevel=.01); leg4(p,"dark_wood",.56,.18,.08,.025,False)
    for r in range(3):
        for c in(-1,1): p.box("dark_wood",(c*.31,.235,.19+.235*r),(.58,.022,.21),bevel=.008); [p.ball("brass",(c*.31+s*.14,.255,.19+.235*r),.014) for s in(-1,1)]
    p.box("dark_wood",(0,-.19,1.36),(.86,.04,1.0),bevel=.02); p.box("mirror",(0,-.165,1.36),(.74,.012,.88),bevel=.003); [p.cyl("dark_wood",(s*.47,-.19,1.3),.025,.9) for s in(-1,1)]; p.lathe("glass",(.4,.05,.86),[(.03,0),(.035,.05),(.012,.08),(.012,.1)]); p.box("leather",(-.35,.05,.885),(.24,.16,.06)); return p
def tub():
    p=Part("tub"); f=lambda a,k,z:((.36*k)*math.copysign(abs(math.cos(a))**.8,math.cos(a)),(.86*k)*math.copysign(abs(math.sin(a))**.8,math.sin(a)),z); rows=[(.62,.14),(.8,.18),(.95,.36),(1.0,.58),(1.06,.60),(1.05,.625),(.95,.62),(.9,.4),(.76,.24),(.4,.21),(.01,.205)]
    p.sheet("enamel",lambda u,v:f(2*math.pi*u,*[a+(b-a)*(v*10-min(9,int(v*10))) for a,b in zip(rows[min(9,int(v*10))],rows[min(9,int(v*10))+1])]),44,30,two=False); [p.ball("brass",(sx*.22,sy*.55,.07),.05,(1,1,1.4)) for sx in(-1,1) for sy in(-1,1)]; p.tube("metal",[(0,-.93,.0),(0,-.93,.82),(0,-.86,.88),(0,-.76,.84)],.016); [p.cyl("metal",(s*.08,-.93,.76),.02,.05,(90,0,0)) for s in(-1,1)]
    p.cyl("blood",(0,.02,.36),.30,.004,n=28).bm.faces.ensure_lookup_table(); 
    return p
def toilet(): p=Part("toilet"); p.lathe("enamel",(0,.06,0),[(.13,0),(.11,.06),(.1,.2),(.17,.36),(.19,.4),(.15,.4),(.1,.3),(0,.26)],24); p.lathe("white_paint",(0,.06,.40),[(.2,0),(.205,.02),(.13,.02),(.12,0)],24); p.box("enamel",(0,-.24,.58),(.44,.18,.36),bevel=.03); p.box("enamel",(0,-.24,.775),(.47,.2,.03),bevel=.012); p.box("metal",(-.15,-.14,.68),(.07,.015,.014)); return p
def sink(): p=Part("sink"); p.lathe("enamel",(0,0,0),[(.14,0),(.09,.06),(.07,.4),(.1,.7),(.15,.74)],20); p.box("enamel",(0,0,.81),(.58,.46,.13),bevel=.04); p.ball("metal",(0,.03,.875),.17,(1.15,.85,.12)); p.tube("metal",[(0,-.17,.87),(0,-.17,.98),(0,-.08,1.0),(0,-.05,.96)],.012); p.box("dark_wood",(0,-.17,1.62),(.52,.05,.7),bevel=.015); p.box("mirror",(0,-.14,1.62),(.44,.012,.62)); return p
def washer(): p=Part("washer"); p.box("enamel",(0,0,.46),(.66,.64,.9),bevel=.035); p.box("enamel",(0,-.28,.98),(.66,.08,.18),bevel=.02); p.box("rust",(0,.03,.915),(.44,.42,.018)); [p.cyl("black_plastic",(-.2+.2*i,-.235,1.0),.028,.03,(90,0,0)) for i in range(3)]; return p
def heater(): p=Part("heater"); p.cyl("rust",(0,0,.78),.26,1.4,n=28,bevel=.03); p.cyl("metal",(0,0,1.5),.05,.1); [p.tube("rust",[(s*.12,0,1.45),(s*.12,0,1.9),(s*.12,-.2,2.0),(s*.12,-.2,2.7)],.018) for s in(-1,1)]; p.box("metal",(0,.255,.35),(.18,.05,.2)); p.cyl("led_red",(.05,.285,.4),.007,.01,(90,0,0)); return p
def fusebox(): p=Part("fusebox"); p.box("metal",(0,0,1.5),(.38,.1,.55),bevel=.01); p.box("black_metal",(0,.052,1.5),(.3,.01,.46)); [p.box("black_plastic",(sx*.06,.062,1.36+.07*i),(.08,.018,.045),bevel=.004) for sx in(-1,1) for i in range(5)]; p.tube("metal",[(0,-.01,1.77),(0,-.01,2.7)],.02); return p
def crib():
    p=Part("crib"); [p.lathe("white_paint",(sx*.62,sy*.33,0),[(.02,0),(.03,.05),(.02,.1),(.028,.6),(.02,.95),(.032,.98),(0,1.02)],10) for sx in(-1,1) for sy in(-1,1)]
    for y in(-.33,.33): p.box("white_paint",(0,y,.9),(1.24,.03,.04)); p.box("white_paint",(0,y,.32),(1.24,.03,.05)); [p.cyl("white_paint",(-.55+.1*i,y,.61),.008,.56,n=6,bevel=0) for i in range(12) if not(y>0 and i in(4,5))]
    for x in(-.62,.62): p.box("white_paint",(x,0,.65),(.022,.63,.6),bevel=.01)
    p.box("fabric_cream",(0,0,.41),(1.18,.6,.12),bevel=.03); p.sheet("fabric_cream",lambda u,v:(-.1+u*.62,-.26+v*.5,.485+.05*math.exp(-((u-.5)**2+(v-.5)**2)*9)+.01*math.sin(u*20+v*9)),16,14); p.tube("metal",[(.6,-.33,.95),(.6,-.33,1.7),(.4,-.2,1.8),(0,0,1.78)],.008); [p.ball("wax",(.14*math.cos(a),.14*math.sin(a),1.56),.03) and p.cyl("paper",(.14*math.cos(a),.14*math.sin(a),1.67),.0015,.2,n=4,bevel=0) for a in(0,2.1,4.2)]; return p
def rocking_chair():
    p=Part("rocking_chair"); [p.tube("dark_wood",[(s*.24,-.5+i*.1,.04+((i-5)/5)**2*.1) for i in range(11)],.018) for s in(-1,1)]; [p.cyl("dark_wood",(sx*.24,sy*.2,.24),.018,.4,n=10) for sx in(-1,1) for sy in(-1,1)]; p.box("dark_wood",(0,0,.45),(.54,.5,.035),bevel=.012); [p.cyl("dark_wood",(s*.24,-.27,.85),.018,.85,(9,0,0),n=10) for s in(-1,1)]; [p.cyl("dark_wood",(-.16+.08*i,-.26,.82),.009,.7,(9,0,0),n=8) for i in range(5)]; p.box("dark_wood",(0,-.325,1.22),(.52,.03,.15),(9,0,0),bevel=.012); [p.box("dark_wood",(s*.27,.0,.68),(.05,.48,.022),bevel=.008) or p.cyl("dark_wood",(s*.27,.18,.56),.012,.22,n=8) for s in(-1,1)]; doll(p,(0,.02,.47)); return p
def doll(p,c):
    x,y,z=c; p.lathe("fabric_cream",(x,y,z),[(.10,0),(.085,.05),(.05,.15),(.035,.18)],14); p.ball("enamel",(x,y,z+.235),.055,(1,1,1.12)); p.ball("hair",(x,y-.012,z+.25),.059,(1,1,1.02)); [p.ball("screen",(x+s*.02,y+.05,z+.245),.009) for s in(-1,1)]; [p.tube("enamel",[(x+s*.045,y,z+.15),(x+s*.1,y+.05,z+.08)],.012) for s in(-1,1)]; [p.tube("enamel",[(x+s*.035,y+.06,z+.02),(x+s*.045,y+.2,z+.02)],.015) for s in(-1,1)]
def toy_chest(): p=Part("toy_chest"); p.box("blue_paint",(0,0,.22),(.86,.44,.42),bevel=.012); p.box("blue_paint",(0,-.1,.55),(.9,.03,.48),(-24,0,0)); [p.box(m,(x,y,.45+.03*i),(.08,.08,.08),(9*i,5,23*i)) for i,(m,x,y) in enumerate((("red_plastic",-.25,.05),("yellow_plastic",.1,.1),("blue_paint",.27,-.03),("wax",-.05,-.05)))]; p.ball("red_plastic",(.14,-.07,.48),.09); return p
def dollhouse(): p=Part("dollhouse"); p.box("wallpaper_yellow",(0,0,.42),(.56,.3,.54)); [p.box("roof",(s*.16,0,.79),(.42,.36,.02),(0,s*38,0)) for s in(-1,1)]; [p.box("screen",(x,.152,z),(.09,.006,.12)) for x in(-.17,.17) for z in(.32,.55)]; p.box("dark_wood",(0,.152,.27),(.1,.01,.2)); p.box("dark_wood",(0,0,.07),(.6,.42,.14)); return p
def hall_table(): p=Part("hall_table"); p.box("dark_wood",(0,0,.78),(1.0,.32,.03),bevel=.01); p.box("dark_wood",(0,0,.71),(.9,.27,.1)); leg4(p,"dark_wood",.42,.11,.76,.02); lamp(p,(.33,0,.795)); p.box("black_plastic",(-.1,0,.83),(.2,.17,.07),bevel=.02); p.tube("black_plastic",[(-.22,0,.9),(-.18,0,.92),(-.02,0,.92),(.02,0,.9)],.02); p.cyl("brass",(-.1,.05,.872),.045,.01,(28,0,0)); return p
def coat_rack(): p=Part("coat_rack"); p.cyl("dark_wood",(0,0,.9),.02,1.75,n=12); [p.tube("dark_wood",[(0,0,.2),(.22*math.cos(a),.22*math.sin(a),.02)],.016) or p.tube("dark_wood",[(0,0,1.65),(.13*math.cos(a),.13*math.sin(a),1.62),(.16*math.cos(a),.16*math.sin(a),1.75)],.01) for a in(.4,2.5,4.6)]; p.sheet("fabric_dark",lambda u,v:((.10+.10*v+.018*math.sin(u*44))*math.cos(2*math.pi*u),(.07+.07*v+.018*math.sin(u*44))*math.sin(2*math.pi*u),1.62-1.02*v),40,16); p.lathe("fabric_dark",(0,0,1.74),[(.15,0),(.15,.006),(.075,.012),(.07,.09),(0,.1)],24); return p
def covered():
    # a dust sheet over... a chair, probably
    p=Part("covered"); r=random.Random(3)
    prof=[(1.36,.02,.02),(1.345,.075,.085),(1.27,.105,.115),(1.17,.095,.10),(1.09,.17,.12),(1.02,.235,.15),(.86,.26,.19),(.64,.27,.27),(.47,.29,.37),(.25,.33,.41),(.02,.39,.46)]
    def f(u,v):
        a=2*math.pi*u; z=1.36-1.345*v; i=next((k for k in range(len(prof)-1) if prof[k+1][0]<=z),len(prof)-2); g=max(0,min(1,(prof[i][0]-z)/(prof[i][0]-prof[i+1][0]))); g=g*g*(3-2*g); w=prof[i][1]+(prof[i+1][1]-prof[i][1])*g; d=prof[i][2]+(prof[i+1][2]-prof[i][2])*g; k=max(0,(1.12-z)/1.12); fo=k**.8*(.030*math.sin(a*9+2.2*math.sin(z*3))+.016*math.sin(a*17+z*7+1))
        return ((w+fo)*math.cos(a),.05*k+(d+fo)*math.sin(a)+.03*math.exp(-((z-1.22)/.1)**2),max(.004,z+.012*math.sin(a*5)*k))
    return p.sheet("sheet_cloth",f,120,70)
def fphand():
    import figure as F; J=None; s=F.Sculpt((-.075,-.17,-.10),(.125,.10,.085),.0036); c=s.cap
    s.d=c((.047,-.045,-.012),(.044,.040,-.006),.021,.019,(.72,1,1.25))
    for i in range(4):
        y=.043-.0235*i; o=.002*(i in(1,2)); pts=[(.044,y,-.018),(.022,y+.003,-.046-o),(-.016,y+.004,-.045-o),(-.037-o,y+.003,-.020),(-.033,y+.001,.004)]; rad=(.0125,.0115,.0108,.0095,.0085)
        for a,b,ra,rb in zip(pts,pts[1:],rad,rad[1:]): s.add(c(a,b,ra,rb),.006)
        s.add(s.ell(pts[1],(.0135,)*3),.005)
    for a,b,ra,rb in (((.047,-.035,.004),(.036,-.008,.033),.016,.0135),((.036,-.008,.033),(.012,.026,.040),.0128,.0098)): s.add(c(a,b,ra,rb),.008)
    s.add(c((.047,-.05,-.012),(.062,-.115,-.030),.024,.026),.02); s.add(c((.058,-.098,-.025),(.061,-.112,-.029),.031),.008); s.d=s.d+.0009*F.np.sin(s.Y*420)*F.np.sin(s.X*300+s.Z*260)
    h=s.mesh(5200); h.data.materials.append(material("glove")); t=F.Sculpt((-.02,-.52,-.26),(.20,-.08,.07),.006); t.d=t.cap((.060,-.120,-.030),(.098,-.46,-.150),.039,.058); t.d=t.d+.0042*F.np.sin(t.Y*92+2*F.np.sin(t.X*31+t.Z*27))+.002*F.np.sin(t.Y*210+t.X*60); t.cut(t.cap((.058,-.07,-.022),(.060,-.128,-.031),.031),.004); j=t.mesh(4200); j.data.materials.append(material("canvas"))
    for o in (h,j):
        d=MATS[o.data.materials[0].name]["meters"]; l=o.data.uv_layers.new(name="UVMap").data
        for po in o.data.polygons:
            nn=po.normal; a=max(range(3),key=lambda i:abs(nn[i]))
            for li in po.loop_indices: q=o.data.vertices[o.data.loops[li].vertex_index].co; l[li].uv=[(q.y/d,q.z/d),(q.x/d,q.z/d),(q.x/d,q.y/d)][a]
    return F.join([h,j])
def motes():
    p=Part("motes"); r=random.Random(8); t=bmesh.new()
    for _ in range(420):
        c=Vector((r.uniform(0,5),r.uniform(0,5),r.uniform(0,5))); q=r.uniform(.0007,.0021); vs=[t.verts.new(c+Vector((r.uniform(-1,1),r.uniform(-1,1),r.uniform(-1,1))).normalized()*q) for _ in range(4)]
        for f in((0,1,2),(0,3,1),(1,3,2),(2,3,0)): t.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(t,faces=t.faces); return p._add(t,"mote",Matrix())
# ---- things you carry ----
def flashlight(): p=Part("flashlight"); p.lathe("black_metal",(0,0,0),[(.015,-.1),(.017,-.095),(.017,.04),(.026,.075),(.027,.1),(.024,.1)],20,(-90,0,0)); p.cyl("lens",(0,.096,0),.0235,.004,(90,0,0)); [p.cyl("black_metal",(0,-.08+.014*i,0),.0182,.005,(90,0,0),bevel=.001) for i in range(8)]; p.box("red_plastic",(0,.02,.018),(.01,.02,.006)); return p
def emf(): 
    p=Part("emf"); p.box("black_plastic",(0,0,0),(.07,.15,.026),bevel=.008); p.box("metal",(0,.02,.0135),(.056,.07,.003)); p.lathe("black_plastic",(0,.075,0),[(.012,0),(.012,.02),(.006,.03),(.006,.05)],12,(-90,0,0)); p.box("lcd",(0,-.03,.0138),(.045,.028,.002),bevel=0); return p
def thermometer(): p=Part("thermometer"); p.box("yellow_plastic",(0,.01,.03),(.045,.13,.05),bevel=.012); p.box("black_plastic",(0,-.035,-.03),(.036,.04,.11),(-14,0,0),bevel=.01); p.box("black_plastic",(0,-.056,.03),(.04,.006,.042)); p.cyl("led_red",(0,.077,.035),.006,.006,(90,0,0)); p.tube("black_plastic",[(0,.02,.0),(0,.012,-.02),(0,-.005,-.022)],.005,6); return p
def radio(): p=Part("radio"); p.box("black_plastic",(0,0,0),(.12,.2,.05),bevel=.014); p.box("lcd",(0,.055,.0258),(.09,.045,.002),bevel=0); [p.box("black_metal",(0,-.03-.011*i,.0262),(.085,.004,.003),bevel=0) for i in range(6)]; p.tube("metal",[(.05,.095,0),(.05,.33,.02)],.0025,6); [p.cyl("metal",(-.035+.025*i,.018,.028),.008,.008) for i in range(4)]; return p
def uvlight(): p=Part("uvlight"); p.box("black_plastic",(0,0,0),(.045,.2,.045),bevel=.012); p.cyl("uv_glass",(0,.02,.026),.011,.13,(90,0,0)); p.box("metal",(0,.03,.02),(.038,.15,.006)); return p
def camcorder(): p=Part("camcorder"); p.box("black_plastic",(0,0,0),(.075,.2,.085),bevel=.012); p.cyl("black_plastic",(0,.125,.008),.034,.06,(90,0,0)); p.ball("screen",(0,.15,.008),.027,(1,.35,1)); p.box("black_plastic",(-.055,-.02,.012),(.01,.09,.065),bevel=.004); p.box("lcd",(-.061,-.02,.012),(.002,.078,.052),bevel=0); p.cyl("led_red",(.025,.101,.035),.004,.004,(90,0,0)); p.tube("black_plastic",[(0,-.07,.045),(0,-.06,.075),(0,.05,.075),(0,.06,.045)],.008); return p
def book(): p=Part("book"); p.box("leather",(0,0,.006),(.34,.24,.008),bevel=.003); [p.sheet("paper",lambda u,v,s=s:(s*(.004+u*.158),(v-.5)*.225*s,.012+.016*math.sin(u*2.6+.2)*(1-u*.7)),10,3,two=False) for s in(-1,1)]; return p
def candle(): p=Part("candle"); p.lathe("brass",(0,0,0),[(.05,0),(.055,.012),(.05,.015),(.02,.012),(.02,.03)],18); p.lathe("wax",(0,0,.015),[(.021,0),(.02,.1),(.022,.115),(.015,.112),(0,.105)],16); p.cyl("screen",(0,0,.127),.0015,.02,n=5,bevel=0); return p
def salt(): p=Part("salt"); p.cyl("enamel",(0,0,.05),.032,.1); p.cyl("metal",(0,0,.104),.033,.012); return p
def smoke(): p=Part("smoke"); [p.cyl("bark",(.009*math.cos(i),.009*math.sin(i),0),.005,.19+.01*(i%3),(3*math.cos(i*2),3*math.sin(i),0),n=6,bevel=0) for i in range(7)]; [p.cyl("fabric_red",(0,0,-.05+.045*i),.0185,.008) for i in range(3)]; return p
def ward(): p=Part("ward"); [p.box("old_wood",(0,0,0),(.016,.014,.26),(0,a,0)) for a in(0,60,120)]; [p.cyl("fabric_red",(0,0,0),.021,.02,(90,0,0))]; p.cyl("black_metal",(0,.02,0),.013,.006,(90,0,0)); p.tube("canvas",[(0,0,.12),(0,0,.24)],.002,5); return p
def saltpile(): p=Part("saltpile"); r=random.Random(1); p.sheet("enamel",lambda u,v:((u-.5)*.6,(v-.5)*.13*(1+.3*math.sin(u*23)),.002+.012*max(0,math.sin(math.pi*v))*max(0,math.sin(math.pi*u))**.5),24,8,two=False); return p
def walkie(): p=Part("walkie"); p.box("black_plastic",(0,0,0),(.055,.03,.12),bevel=.008); p.cyl("black_plastic",(.017,0,.11),.006,.11); p.cyl("led_green",(-.015,.0,.062),.004,.004); return p
FURN=dict(rug=rug,runner=runner,sofa=sofa,armchair=armchair,coffee_table=coffee_table,fireplace=fireplace,tv=tv,bookshelf=bookshelf,clock=clock,counter=counter,stove=stove,fridge=fridge,table=table,chair=chair,pantry=pantry,bed=bed,nightstand=nightstand,wardrobe=wardrobe,dresser=dresser,tub=tub,toilet=toilet,sink=sink,washer=washer,heater=heater,fusebox=fusebox,crib=crib,rocking_chair=rocking_chair,toy_chest=toy_chest,closet=closet,dollhouse=dollhouse,hall_table=hall_table,coat_rack=coat_rack,covered=covered)
GEAR=dict(flashlight=flashlight,emf=emf,thermometer=thermometer,radio=radio,uvlight=uvlight,camcorder=camcorder,book=book,candle=candle,salt=salt,smoke=smoke,ward=ward,saltpile=saltpile,walkie=walkie,motes=motes)
CUPS=dict(pantry_door=lambda:cupdoor("pantry_door","green_paint",.53,1.96),wardrobe_door=lambda:cupdoor("wardrobe_door","dark_wood",.68,2.0),closet_door=lambda:cupdoor("closet_door","white_paint",.63,1.96))
