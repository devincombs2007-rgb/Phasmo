# The ghost: too tall, too thin, arms too long, jaw hanging open. Rigged and animated.
import sys; from figure import *; import random
HD=V(0,.035,1.93)
def joints():
    J={"hips":(None,(0,0,1.08),(0,0,1.2)),"spine":("hips",(0,0,1.2),(0,-.015,1.42)),"chest":("spine",(0,-.015,1.42),(0,-.02,1.65)),"neck":("chest",(0,-.02,1.65),(0,.015,1.80)),"head":("neck",(0,.015,1.80),(0,.02,2.06)),"jaw":("head",(0,.03,1.875),(0,.10,1.80))}
    for s,n in((1,"R"),(-1,"L")):
        sh,el,wr=(s*.175,-.02,1.60),(s*.36,-.04,1.21),(s*.50,.02,.82); J["arm"+n]=("chest",sh,el); J["fore"+n]=("arm"+n,el,wr); J["hand"+n]=("fore"+n,wr,(s*.535,.045,.73))
        for i in range(4):
            y=.085-.027*i; b=(s*(.538+.002*i),y,.725+.004*i-.006*(i in(0,3))); k=(s*(.566),y+.006,.625+.006*abs(i-1)); e=(s*.578,y+.012,.525+.012*abs(i-1)); J[f"f{i}a{n}"]=("hand"+n,b,k); J[f"f{i}b{n}"]=(f"f{i}a{n}",k,e)
        J["tha"+n]=("hand"+n,(s*.508,.06,.79),(s*.520,.125,.72)); J["thb"+n]=("tha"+n,(s*.520,.125,.72),(s*.532,.155,.645))
        J["thigh"+n]=("hips",(s*.085,0,1.06),(s*.10,.015,.58)); J["shin"+n]=("thigh"+n,(s*.10,.015,.58),(s*.105,-.02,.09)); J["foot"+n]=("shin"+n,(s*.105,-.02,.09),(s*.125,.15,.02))
    return J
def body(J):
    s=Sculpt((-.68,-.2,-.03),(.68,.24,1.86),.0075); c=s.cap; P=lambda b,i:J[b][i]
    s.d=c((0,0,1.08),(0,0,1.12),.095,sq=(1.35,.85,1)); s.add(c((0,0,1.14),(0,-.01,1.34),.062,.075,(1.25,.85,1)),.06); s.add(c((0,-.01,1.42),(0,-.015,1.58),.105,.11,(1.25,.8,1)),.07); s.add(c((-.15,-.02,1.605),(.15,-.02,1.605),.042),.05)
    for q in(1,-1):
        s.add(c((q*.012,.055,1.635),(q*.155,.02,1.625),.011),.013)                                                   # collarbones
        for i in range(6): z=1.565-.042*i; s.add(c((q*.018,.082-.004*i,z),(q*(.115-.006*i),.03,z-.022),.008),.011)    # ribs
        s.add(c((q*.03,-.10,1.5),(q*.10,-.085,1.6),.02),.03)
    for i in range(12): s.add(s.ell((0,-.085-.012*math.sin(i*.3),1.12+i*.045),(.014,.016,.014)),.014)
    s.add(c((0,-.02,1.62),(0,.0,1.80),.036),.03); [s.add(c((q*.03,.045,1.64),(q*.035,-.005,1.8),.008),.012) for q in(1,-1)]
    for q,n in((1,"R"),(-1,"L")):
        for b,r0,r1,k in(("arm",.036,.024,.03),("fore",.028,.017,.018),("thigh",.062,.040,.05),("shin",.043,.022,.02)): s.add(c(P(b+n,1),P(b+n,2),r0,r1),k)
        s.add(s.ell(J["fore"+n][1],(.029,.033,.03)),.012); s.add(s.ell((q*.10,.035,.58),(.044,.044,.05)),.02); s.add(c((q*.105,-.045,.05),(q*.125,.14,.016),.026,.02,(1,1,.8)),.03); [s.add(c((q*(.10+.016*i),.13,.016),(q*(.108+.018*i),.185-.012*i,.01),.009),.008) for i in range(4)]
    s.cut(s.Z*-1+0.0 if False else (s.Z-(-.02))*-1*0+9,.01); return s.mesh(17000)
def hand(J,n):
    q=1 if n=="R" else -1; lo,hi=sorted((q*.44,q*.62)); s=Sculpt((lo,-.05,.49),(hi,.19,.87),.0042); c=s.cap; w=J["hand"+n][1]; s.d=c(J["fore"+n][1],w,.028,.0165); s.add(c(w,(q*.522,.045,.755),.017,.024,(.6,1.35,1)),.02)
    for i in range(4):
        a,b=J[f"f{i}a{n}"],J[f"f{i}b{n}"]; s.add(c((q*.515,.05-.012*i,.79),a[1],.008),.008); s.add(c(a[1],a[2],.0085,.0068),.007); s.add(s.ell(a[1],(.0115,)*3),.006); s.add(s.ell(a[2],(.0095,)*3),.005); m=(V(*b[1])+V(*b[2]))/2; s.add(c(b[1],m,.0068,.006),.005); s.add(s.ell(m,(.0078,)*3),.004); s.add(c(m,b[2],.006,.0028),.004)
    a,b=J["tha"+n],J["thb"+n]; s.add(c(a[1],a[2],.012,.0085),.014); s.add(c(b[1],b[2],.0085,.0035),.006); return s.mesh(6500)
def head(J):
    s=Sculpt((-.125,-.14,1.70),(.125,.165,2.09),.0036); c=s.cap; e=s.ell; s.d=e((0,-.005,1.965),(.078,.098,.098)); s.add(e((0,.045,1.90),(.056,.060,.085)),.03); s.add(e((0,.055,1.80),(.037,.042,.045)),.035)          # skull, face, dropped chin
    s.add(c((0,-.02,1.70),(0,.0,1.85),.034),.03)
    for q in(1,-1): s.add(c((q*.030,.087,1.922),(q*.066,.045,1.925),.012,.010),.014); s.add(c((q*.010,.088,1.975),(q*.044,.070,1.984),.0085,.006),.020); s.add(c((q*.058,.028,1.90),(q*.034,.062,1.785),.010),.014); s.add(e((q*.077,-.008,1.925),(.007,.018,.030)),.006)
    s.add(c((0,.090,1.965),(0,.108,1.915),.0075,.0105),.010); s.cut(e((.007,.117,1.908),(.0045,.009,.006)),.003); s.cut(e((-.007,.117,1.908),(.0045,.009,.006)),.003)
    for q in(1,-1): s.cut(e((q*.032,.094,1.948),(.0215,.030,.0175)),.011); s.cut(e((q*.062,.062,1.87),(.013,.03,.04)),.022)
    s.cut(e((0,.098,1.843),(.027,.068,.045)),.007); s.add(c((-.024,.090,1.893),(.024,.090,1.893),.0055),.007)                                                                        # the mouth
    for i in range(5): s.cut(c((-.012+.006*i,.13,1.905+.002*i),(-.016+.008*i,.095,1.885),.0014),.002)
    return s.mesh(17000)
def extras():
    p=Part("extra"); r=random.Random(5); 
    for q in(1,-1): p.ball("eye",(q*.0315,.0655,1.947),.0122,n=16); p.ball("screen",(q*.0318,.0768,1.9468),.0029,n=8)
    p.ball("mouth",(0,.034,1.845),.03,(.95,.75,1.35),n=16)
    for up in(1,0):
        for i in range(9): u=(i-4)/4; p.cyl("teeth",(u*(.0205 if up else .0165),(.0915 if up else .0835)-.013*u*u,1.881 if up else 1.812+.003*abs(u)),.0024,.012*r.uniform(.6,1.35),(r.uniform(-9,9)+(180 if up else 0),r.uniform(-10,10),0),r2=.0011,n=6,bevel=0)
    return p.obj()
def hair():
    p=Part("hair"); r=random.Random(9)
    def strand(a,L,w,cross=0.):
        ca,sa=math.cos(a),math.sin(a); part=V(.006*(1 if ca>0 else -1),-.02+.05*r.uniform(-1,.7),2.068); R=lambda k,lift=0:V((.080+lift)*ca*k,-.008+(.101+lift)*sa*k,0)
        pts=[part,V(0,0,2.057)+R(.45),V(0,0,2.028)+R(.80,.004),V(0,0,1.975)+R(1,.006),V(0,0,1.90)+R(1.03,.007)]
        if cross: pts=[part,V(0,.02,2.056)+R(.4),V(.0,.088,2.018)+V(ca*.05,0,0),V(cross,.113,1.955),V(cross*1.25,.112,1.885)]
        x0,y0=pts[-1][0],pts[-1][1]; out=1 if x0>0 else -1
        for k in range(1,6): g=k/5; z=pts[4][2]-L*g; pts.append(V(x0+out*(.018*g+.03*g*g)+.010*math.sin(a*9+k*1.2),y0+(.030*g if sa>-.2 else -.045*g)+.009*math.cos(a*7+k),z))
        t=V(-sa,ca,0) if not cross else V(1,0,0); no=V(ca,sa,0) if not cross else V(0,1,0); n=len(pts)-1
        def f(u,v):
            q=v*n; j=min(n-1,int(q)); g=q-j; c0,c1,c2,c3=pts[max(0,j-1)],pts[j],pts[j+1],pts[min(n,j+2)]; c=.5*(2*c1+(c2-c0)*g+(2*c0-5*c1+4*c2-c3)*g*g+(3*c1-c0-3*c2+c3)*g**3); ww=w*(1-.85*v**3); o=(u-.5)*2; return tuple(c+t*ww*o+no*.003*(1-o*o))
        p.sheet("hair",f,2,20)
    n=0
    while n<250:
        a=r.uniform(0,2*math.pi); ca,sa=math.cos(a),math.sin(a)
        if sa>0 and abs(ca)<.66: continue                                     # leave the face open
        n+=1; strand(a,r.uniform(.40,.78),r.uniform(.004,.0095))
    for i in range(15): c=r.choice((-1,1))*r.uniform(.012,.060); strand(math.pi/2-c*4,r.uniform(.16,.5),r.uniform(.0012,.0035),c)   # stray strands over it
    p.ball("hair",(0,-.026,1.978),.081,(1,1.06,1.07),n=26); return p.obj()
def gown():
    p=Part("gown"); r=np.random.default_rng(3); ph=r.uniform(0,6.28,8); nz=lambda a,z:sum(math.sin(a*k+ph[k]+z*(3+k))/k for k in range(1,7))*.4
    prof=[(1.585,.155,.088),(1.52,.158,.106),(1.42,.138,.098),(1.27,.112,.085),(1.14,.142,.108),(1.0,.165,.125),(.75,.20,.16),(.5,.235,.195),(.28,.265,.225)]
    def f(u,v):
        a=2*math.pi*u; bot=.30+.13*nz(a*3,1.0)+.05*math.sin(a*17); z=1.585-(1.585-bot)*v; i=next((k for k in range(len(prof)-1) if prof[k+1][0]<=z),len(prof)-2); g=min(1.3,(prof[i][0]-z)/(prof[i][0]-prof[i+1][0])); w=prof[i][1]+(prof[i+1][1]-prof[i][1])*g; d=prof[i][2]+(prof[i+1][2]-prof[i][2])*g; fo=max(0,1.2-z)*.022*math.sin(a*11+nz(a,z)*1.2)+.004*math.sin(a*23+z*20)
        if z>1.5: z+=(.03*abs(math.cos(a))-.055*max(0,math.sin(a)))*(z-1.5)/.085
        return ((w+fo)*math.cos(a),-.008+(d+fo)*math.sin(a),z)
    p.sheet("gown",f,150,60); o=p.obj(); bm=bmesh.new(); bm.from_mesh(o.data); kill=[]                                   # tears
    for q in bm.faces: c=q.calc_center_median(); a=math.atan2(c.y,c.x); t=nz(a*2,c.z*2.2)+.35*nz(a*5,c.z*7); (t>(1.22 if c.z<.8 else 1.48) and c.z<1.45) and kill.append(q)
    bmesh.ops.delete(bm,geom=kill,context="FACES"); bm.to_mesh(o.data); bm.free(); return o
CLIPS={}; _p=[None]
def clips(A):
    P=Pose(A); s=lambda t,k=1,o=0:math.sin(2*math.pi*(t*k+o))
    def base():
        P.begin()
        for n in "RL":
            for i in range(4): P.r(f"f{i}a{n}",y=(8+4*i)*(1 if n=="R" else -1)); P.r(f"f{i}b{n}",y=(22+3*i)*(1 if n=="R" else -1))
        return P
    tw=lambda t,at,w=.012:math.exp(-((t-at)/w)**2)
    def stand(t): base().r("spine",x=-5+1.2*s(t),y=2.5*s(t,1,.2)); P.r("chest",x=-7+1.5*s(t,2)).r("neck",x=-6,y=9).r("head",x=-9+2*s(t),y=20+4*s(t,1,.4)+26*tw(t,.62)-34*tw(t,.67),z=10*tw(t,.3)).r("jaw",x=-7-5*s(t,2)); [P.r("arm"+n,x=5+2*s(t,1,o),y=q*13).r("fore"+n,x=11+3*s(t,2,o)).r("hand"+n,x=5+18*tw(t,.4+o)) for n,q,o in(("R",1,.1),("L",-1,.55))]
    def walk(t):
        base().m("hips",.02*s(t),0,-.035+.022*s(t,2)).r("hips",z=7*s(t),y=3*s(t)).r("spine",x=-11,z=-8*s(t)).r("chest",x=-9,z=-6*s(t),y=5).r("neck",x=6).r("head",x=6,y=24-7*s(t,2)+20*tw(t,.8)).r("jaw",x=-8)
        for n,o in(("R",0),("L",.5)): P.r("thigh"+n,x=24*s(t,1,o)+6).r("shin"+n,x=-10-34*max(0,s(t,1,o+.22))).r("foot"+n,x=8*s(t,1,o+.6)); P.r("arm"+n,x=-14*s(t,1,o)+12,y=13*(1 if n=="R" else -1)).r("fore"+n,x=22)
    def run(t):
        base().m("hips",0,0,-.09+.05*s(t,2)).r("hips",x=-10,z=11*s(t)).r("spine",x=-17,z=-9*s(t)).r("chest",x=-15,z=-8*s(t)).r("neck",x=20).r("head",x=20,y=15*s(t,3),z=11*s(t,5)).r("jaw",x=-26-5*s(t,3))
        for n,o,q in(("R",0,1),("L",.5,-1)):
            P.r("thigh"+n,x=43*s(t,1,o)+20).r("shin"+n,x=-22-58*max(0,s(t,1,o+.2))).r("foot"+n,x=14*s(t,1,o+.6)); P.r("arm"+n,y=q*20).r("arm"+n,x=98+17*s(t,1,o+.5)).r("fore"+n,x=20+12*s(t,2,o)).r("hand"+n,x=22)
            for i in range(4): P.r(f"f{i}a{n}",y=-q*20)
    def crawl(t):
        base().m("hips",0,-.1,-.27+.02*s(t,2)).r("hips",x=-66,z=9*s(t)).r("spine",x=-10,z=-9*s(t)).r("chest",x=-6,z=-8*s(t)).r("neck",x=38).r("head",x=42,y=38+14*s(t,2)).r("jaw",x=-24)
        for n,o,q in(("R",0,1),("L",.5,-1)): P.r("arm"+n,y=q*16).r("arm"+n,x=98+24*s(t,1,o)).r("fore"+n,x=-10+16*max(0,s(t,1,o+.25))).r("hand"+n,x=62); P.r("thigh"+n,y=q*24).r("thigh"+n,x=112-22*s(t,1,o)).r("shin"+n,x=-92+12*s(t,1,o)).r("foot"+n,x=-30)
    def kill(t):
        e=min(1,t*3.4); e=e*e*(3-2*e); sh=s(t,13)*max(0,t-.25)*4; base().m("hips",0,.12*e,0).r("spine",x=-20*e).r("chest",x=-14*e+sh).r("neck",x=20*e).r("head",x=14*e,y=30*e+sh*2.2,z=sh*2).r("jaw",x=-12-26*e)
        for n,q in(("R",1),("L",-1)):
            P.r("arm"+n,y=q*(14-26*e)).r("arm"+n,x=112*e).r("fore"+n,x=10+16*e).r("hand"+n,x=28*e)
            for i in range(4): P.r(f"f{i}a{n}",y=-q*24*e)
    def point(t): e=min(1,t*1.5); e=e*e*(3-2*e); stand(t*.5); P.r("armR",x=78*e).r("foreR",x=-9*e).r("handR",x=4*e); [P.r(f"f{i}aR",y=36*e) for i in(1,2,3)]; P.r("jaw",x=-18*e)
    CLIPS.update(stand=(150,True,stand),walk=(48,True,walk),run=(20,True,run),crawl=(30,True,crawl),kill=(42,False,kill),point=(75,False,point))
def build(bake=False):
    J=joints(); parts=[]; B=body(J); hs=[hand(J,n) for n in "RL"]; H=head(J); fing=lambda b:b[0]=="f" and b[1].isdigit() or b[:2]=="th" and b[2] in "ab"
    skin=[B]+hs+[H]; weigh(B,J,lambda b:not fing(b) and b!="jaw"); [weigh(h,J,lambda b,n=n:b.endswith(n) and (fing(b) or b[:4] in("hand","fore")),6) for h,n in zip(hs,"RL")]
    def jaw(p):
        if p[2]>1.95: return {"head":1.}
        low=max(0,min(1,(1.856-p[2])/.018))*max(0,min(1,(p[1]-.012)/.03)); nk=max(0,min(1,(1.80-p[2])/.05))*(1-low) if p[1]<.03 else 0; return {"jaw":low*(1-nk),"neck":nk,"head":max(0,(1-low)*(1-nk))}
    weigh(H,J,lambda b:b in("head","neck","jaw"),override=jaw)
    for o in skin: o.data.materials.append(material("eye"))
    S=join(skin); S.name="ghost"; bpy.context.view_layer.objects.active=S; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.004); bpy.ops.object.mode_set(mode="OBJECT"); S.data.uv_layers[0].name="UVMap"
    if bake:
        S.data.materials[0]=bpy.data.materials.new("tmp"); S.data.materials[0].use_nodes=True
        def colour(P):
            x,y,z=P.T; g=np.random.default_rng(2); n=sum(np.sin(P@(g.normal(size=3)*f)+g.uniform(0,6))/k for k,f in enumerate((6,9,14,22,35,55),1)); base=np.array([.49,.50,.46])*(1+.10*n[:,None]); bl=lambda c,r:np.exp(-(((P-np.array(c))/np.array(r))**2).sum(1)); dark=np.clip(bl((.032,.095,1.945),(.036,.05,.032))*1.35+bl((-.032,.095,1.945),(.036,.05,.032))*1.35+bl((0,.10,1.845),(.04,.045,.068))*1.1,0,.97); base=base*(1-dark[:,None])+np.array([.045,.018,.022])*dark[:,None]
            hand_=np.clip((np.abs(x)-.44)/.12,0,1)*np.clip((.95-z)/.25,0,1); base=base*(1-.80*hand_[:,None])+np.array([.055,.045,.05])*.80*hand_[:,None]; feet=np.clip((.3-z)/.3,0,1); base=base*(1-.7*feet[:,None])+np.array([.10,.07,.045])*.7*feet[:,None]; br=np.clip(n*.45-.35,0,.6); base=base*(1-br[:,None])+np.array([.25,.17,.24])*br[:,None]
            drip=np.clip(1.83-z,0,.20)/.20*np.exp(-(x/.022)**2)*(y>.03)*(z<1.835); return np.clip(base*(1-.8*drip[:,None])+np.array([.10,.012,.010])*.8*drip[:,None],0,1)
        bake_skin(S,0,"ghost_skin",colour,.8)
    else: S.data.materials[0]=material("ghost_skin")
    E=extras(); weigh(E,J,lambda b:b in("head","jaw"),override=lambda p:{"jaw":1.} if p[2]<1.822 and p[1]>.07 else {"head":1.}); R=hair(); weigh(R,J,lambda b:b in("head","chest"),override=lambda p:(lambda k:{"head":1-k,"neck":k*.45,"chest":k*.55})(max(0,min(1,(1.90-p[2])/.42))))
    G=gown(); weigh(G,J,lambda b:b in("hips","spine","chest","thighR","thighL","shinR","shinL"),3.2)
    o=join([S,E,R,G]); o.name="ghost"; A=rig(J); bind(o,A); clips(A); return o,A
if __name__=="__main__":
    reset(); o,A=build(True); print("ghost",export(RES+"/Models/ghost.bytes",o,A,CLIPS),len(A.data.bones),"bones")
