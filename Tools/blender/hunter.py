# The investigator your friends see: jacket, jeans, boots, cap, headlamp strap and backpack.
from figure import *
def joints():
    J={"hips":(None,(0,0,.95),(0,0,1.06)),"spine":("hips",(0,0,1.06),(0,-.01,1.24)),"chest":("spine",(0,-.01,1.24),(0,-.015,1.46)),"neck":("chest",(0,-.015,1.46),(0,.01,1.57)),"head":("neck",(0,.01,1.57),(0,.015,1.80))}
    for q,n in((1,"R"),(-1,"L")):
        a,b,c=(q*.19,-.015,1.42),(q*.30,-.03,1.14),(q*.39,.02,.89); J["arm"+n]=("chest",a,b); J["fore"+n]=("arm"+n,b,c); J["hand"+n]=("fore"+n,c,(q*.425,.035,.79)); J["thigh"+n]=("hips",(q*.095,0,.93),(q*.105,.01,.51)); J["shin"+n]=("thigh"+n,(q*.105,.01,.51),(q*.11,-.015,.09)); J["foot"+n]=("shin"+n,(q*.11,-.015,.09),(q*.125,.15,.03))
    return J
def piece(mat,lo,hi,res,tris,fn): s=Sculpt(lo,hi,res); fn(s); o=s.mesh(tris); o.data.materials.append(material(mat)); uv=o.data.uv_layers.new(name="UVMap"); return o
CLIPS={}
def build(bake=False):
    J=joints(); P=lambda b,i:J[b][i]
    def jacket(s):
        c=s.cap; s.d=c((0,0,.98),(0,-.005,1.12),.125,sq=(1.3,.95,1)); s.add(c((0,-.005,1.2),(0,-.01,1.36),.135,.14,(1.3,.9,1)),.06); s.add(c((-.15,-.012,1.415),(.15,-.012,1.415),.07),.05); s.add(c((0,-.03,1.47),(0,-.01,1.52),.068,.075),.02); s.cut(c((0,.0,1.52),(0,.03,1.66),.06),.01); s.add(c((0,-.095,1.45),(0,-.13,1.40),.07,.05,(1.3,1,1)),.03)
        for n in "RL": s.add(c(P("arm"+n,1),P("arm"+n,2),.064,.052),.035); s.add(c(P("fore"+n,1),P("fore"+n,2),.052,.042),.02)
        s.d=s.d+.0035*np.sin(s.Z*75+s.X*21)*np.sin(s.Y*33+s.X*17)
    def jeans(s):
        s.d=s.cap((0,0,.93),(0,0,.99),.118,sq=(1.3,.95,1))
        for n in "RL": s.add(s.cap(P("thigh"+n,1),P("thigh"+n,2),.085,.062),.03); s.add(s.cap(P("shin"+n,1),P("shin"+n,2),.060,.055),.02)
        s.d=s.d+.003*np.sin(s.Z*80+s.X*30)
    def boots(s):
        for q in(1,-1): s.add(s.cap((q*.11,-.015,.17),(q*.112,-.02,.06),.058,.055),.01); s.add(s.cap((q*.112,-.02,.045),(q*.125,.15,.040),.046,.044),.03); 
        s.d=smax(s.d,-(s.Z-.004),.004)
    def skin(s):
        e=s.ell; s.d=e((0,0,1.685),(.077,.096,.105)); s.add(e((0,.042,1.625),(.055,.055,.068)),.03); s.add(s.cap((0,-.01,1.47),(0,.0,1.60),.052),.02); s.add(s.cap((0,.088,1.67),(0,.106,1.635),.009,.013),.012); [s.cut(e((q*.031,.098,1.672),(.018,.014,.010)),.012) or s.add(e((q*.079,-.004,1.655),(.009,.018,.030)),.008) for q in(1,-1)]; s.cut(e((0,.106,1.594),(.022,.010,.0025)),.005); s.add(s.cap((-.018,.093,1.586),(.018,.093,1.586),.006),.006)
    def cap(s): e=s.ell; s.d=smax(e((0,-.008,1.715),(.088,.108,.092)),-(s.Z-1.70),.008); s.add(smax(smax(e((0,.13,1.70),(.075,.085,.04)),np.abs(s.Z-(1.705-.25*np.abs(s.X)**1.6))-.004,.003),-(s.Y-.05),.004),.006)
    def pack(s): c=s.cap; s.d=c((0,-.20,1.12),(0,-.20,1.36),.10,.085,(1.35,.85,1)); s.add(c((0,-.27,1.10),(0,-.27,1.2),.06,sq=(1.3,.8,1)),.02); [s.add(c((q*.10,-.13,1.45),(q*.115,.10,1.40),.018),.01) or s.add(c((q*.115,.105,1.40),(q*.13,.09,1.16),.017),.01) for q in(1,-1)]
    out=[piece("jacket",(-.5,-.3,.80),(.5,.2,1.62),.009,9000,jacket),piece("jeans",(-.25,-.18,.06),(.25,.2,1.12),.009,4500,jeans),piece("boots",(-.22,-.1,-.01),(.22,.24,.26),.007,2600,boots),piece("skin_human",(-.11,-.13,1.44),(.11,.14,1.82),.0055,6000,skin),piece("fabric_dark",(-.12,-.14,1.67),(.12,.24,1.83),.005,3000,cap),piece("canvas",(-.2,-.36,.95),(.2,.16,1.52),.009,3000,pack)]
    for n in "RL":
        q=1 if n=="R" else -1; b=lambda s,q=q,n=n:[setattr(s,"d",s.cap(P("hand"+n,1),(q*.415,.04,.815),.034,.036,(.6,1.2,1))),[s.add(s.cap((q*.42,.072-.02*i,.80),(q*.42,.078-.02*i,.735),.0105,.009),.008) for i in range(4)],s.add(s.cap((q*.405,.07,.85),(q*.40,.11,.80),.012,.010),.012)]; out.append(piece("leather",(min(q*.35,q*.48),-.04,.70),(max(q*.35,q*.48),.14,.93),.005,1600,b))
    for o in out: weigh(o,J,None,4.5)
    p=Part("bits"); p.cyl("black_plastic",(0,.112,1.755),.018,.02,(80,0,0)); p.cyl("lens",(0,.124,1.757),.014,.003,(80,0,0)); [p.ball("eye",(q*.031,.079,1.672),.0125,n=12) and p.ball("screen",(q*.031,.0895,1.672),.0048,n=8) for q in(1,-1)]; p.box("black_plastic",(.13,.13,1.30),(.05,.03,.1),bevel=.008); e=p.obj(); weigh(e,J,override=lambda p:{"head":1.} if p[2]>1.5 else {"chest":1.}); out.append(e)
    for o in out:
        l=o.data.uv_layers.active.data
        if o is not e:
            for po in o.data.polygons:
                nn=po.normal; a=max(range(3),key=lambda i:abs(nn[i])); d=MATS[o.data.materials[0].name]["meters"] or 1
                for li in po.loop_indices: c=o.data.vertices[o.data.loops[li].vertex_index].co; l[li].uv=[(c.y/d,c.z/d),(c.x/d,c.z/d),(c.x/d,c.y/d)][a]
    o=join(out); o.name="hunter"; A=rig(J); bind(o,A); X=Pose(A); s=lambda t,k=1,q=0:math.sin(2*math.pi*(t*k+q))
    def arms(right=62): X.r("armR",x=right-30).r("foreR",x=62).r("armL",x=6,y=6).r("foreL",x=16)
    def idle(t): X.begin().r("spine",x=-2+.8*s(t)).r("chest",x=-2+.8*s(t)).r("head",y=2*s(t),z=6*s(t)); arms()
    def gait(t,a,lean,k): 
        X.begin().m("hips",0,0,-.02+.018*s(t,2,.1)*k).r("hips",z=5*s(t)*k).r("spine",x=-lean).r("chest",z=-7*s(t)*k)
        for n,q in(("R",0),("L",.5)): X.r("thigh"+n,x=a*s(t,1,q)+a*.18).r("shin"+n,x=-8-a*1.3*max(0,s(t,1,q+.22))).r("foot"+n,x=8*s(t,1,q+.6))
        X.r("armR",x=34+5*s(t,2)).r("foreR",x=62).r("armL",x=-a*.8*s(t,1,.5),y=5).r("foreL",x=18+a*.5)
    def crouch(t): X.begin().m("hips",0,-.08,-.36).r("spine",x=-20).r("chest",x=-8).r("head",x=22+s(t)); [X.r("thigh"+n,x=78).r("shin"+n,x=-108).r("foot"+n,x=30) for n in "RL"]; arms()
    def dead(t): X.begin().m("hips",0,0,-.70).r("hips",x=88).r("spine",x=4,z=7).r("head",y=30,z=20).r("armR",y=-40,x=12).r("armL",y=52,x=-6).r("thighR",y=-12,x=8).r("shinR",x=-34).r("thighL",y=9).r("foreL",x=30)
    CLIPS.update(idle=(90,True,idle),walk=(32,True,lambda t:gait(t,26,4,1)),run=(20,True,lambda t:gait(t,42,12,1.7)),crouch=(60,True,crouch),dead=(2,True,dead)); return o,A
if __name__=="__main__": reset(); o,A=build(); print("hunter",export(RES+"/Models/hunter.bytes",o,A,CLIPS),len(A.data.bones),"bones")
