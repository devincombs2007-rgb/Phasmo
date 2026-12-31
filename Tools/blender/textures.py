# Paints every surface from scratch: colour, bumps and shine. Tileable. Output: Assets/Resources/Textures + materials.json
import numpy as np, json, os, sys
from PIL import Image, ImageFilter
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"../../Assets/Resources/Textures"); os.makedirs(OUT,exist_ok=True); N=int(os.environ.get("PHASMO_TEX","2048")); U=1024  # U: design pixels, so details keep their size at any resolution
BIG={"wood_floor","dark_wood","old_wood","plaster","wallpaper_green","wallpaper_red","wallpaper_blue","wallpaper_yellow","tile","concrete","brick","siding","rug","white_paint","green_paint","blue_paint","gown","enamel"}
rng=np.random.default_rng(7); yy,xx=np.mgrid[0:N,0:N]/N
def noise(beta=1.8,lo=1,hi=512,ax=1,ay=1,seed=None):
    r=np.random.default_rng(seed) if seed is not None else rng; f=np.fft.fft2(r.standard_normal((N,N))); k=np.fft.fftfreq(N)*N; K=np.sqrt((k[None,:]*ax)**2+(k[:,None]*ay)**2); a=np.where((K>=lo)&(K<=hi),1/np.maximum(K,1)**beta,0); v=np.fft.ifft2(f*a).real; v-=v.mean(); return v/v.std()
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def col(*c): return np.array(c,float)[None,None,:]*np.ones((N,N,1))
def mix(a,b,t): return a+(b-a)*(t[...,None] if t.ndim==2 else t)
mats={}
def blur(h,r):
    k=np.fft.fftfreq(N); K=(k[None,:]**2+k[:,None]**2); return np.fft.ifft2(np.fft.fft2(h)*np.exp(-2*(np.pi*r*N/U)**2*K)).real
def save(name,rgb,h,smooth,bump=2.0,meters=2.0,metal=0.0,metalmap=None,**kw):
    rgb=np.clip(rgb,0,1); s=np.clip(smooth*np.ones((N,N)),0,1); k=bump*N/U; dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; dy=(np.roll(h,1,0)-np.roll(h,-1,0))*k; n=np.dstack([-dx,-dy,np.ones_like(h)]); n/=np.linalg.norm(n,axis=2,keepdims=True)
    ao=np.clip(1-.55*np.clip(blur(h,5)-h,0,2)*min(1.2,bump*.5)-.35*np.clip(blur(h,18)-h,0,2)*min(1.2,bump*.5),.25,1); mm=(metal if metalmap is None else metalmap)*np.ones((N,N)); size=N if name in BIG else min(N,1024)
    def out(a,suffix,mode): im=Image.fromarray((np.clip(a,0,1)*255).astype('uint8'),mode); (im if size==N else im.resize((size,size),Image.LANCZOS)).save(f"{OUT}/{name}{suffix}.png")
    out(np.dstack([rgb,s]),"","RGBA"); out(n*.5+.5,"_n","RGB"); out(np.dstack([mm,ao,np.zeros((N,N)),s]),"_m","RGBA"); mats[name]=dict(tex=name,meters=meters,metal=metal,color=[1,1,1],**kw)
big=noise(2.2,1,40,seed=1); mid=noise(1.5,4,200,seed=2); fine=noise(.6,60,512,seed=3); grime=st(.2,1.8,big+.4*mid)
def grain(cols,plank_n,base,dark,wear):
    # planks run along v
    u=xx*plank_n; pi=np.floor(u).astype(int); fu=u-pi; tone=np.random.default_rng(5).uniform(.72,1.12,plank_n)[pi]; off=np.random.default_rng(6).integers(0,N,plank_n)
    g=noise(1.4,2,512,.9,9,seed=8); rows=(np.arange(N)[:,None]+off[pi[0]][None,:])%N; g=g[rows,np.arange(N)[None,:]]
    rings=np.sin((g*1.1+fu*7+tone*30)*3)*.5+.5; joint=(((yy+off[pi]/N)*2)%1); gap=np.minimum(np.minimum(fu,1-fu)*U/plank_n,np.minimum(joint,1-joint)*U/2); gapm=1-st(.5,3,gap)
    c=mix(col(*base),col(*dark),.55*rings+.18*(g>1.1))*tone[...,None]; c=mix(c,c*.45,grime*wear); c=mix(c,col(.015,.01,.008),gapm); return c,g*.05+rings*.05-gapm*1.6,gapm
c,h,g=grain(3,8,(.36,.21,.12),(.17,.09,.05),.7); scr=st(1.6,2.6,noise(1,10,400,8,1,seed=11)); save("wood_floor",mix(c,c*1.5,scr*.4),h-scr*.1,.42-.25*grime-.35*g-.1*scr,2.2,1.15)
c,h,g=grain(3,3,(.16,.075,.04),(.06,.028,.017),.35); save("dark_wood",c,h*.5,.55-.2*grime,1.4,1.0)
c,h,g=grain(3,5,(.30,.24,.18),(.15,.11,.08),.8); save("old_wood",c,h,.15,2.6,1.2)
def paint(name,base,chip,meters=1.6,sm=.38):
    ch=st(1.25,1.4,mid*.8+big*.7); c=mix(col(*base),col(*base)*.62,grime*.75); c=mix(c,col(*chip),ch); save(name,c,-ch*.7+fine*.03,sm*(1-ch)*(1-.5*grime),2.2,meters)
paint("white_paint",(.62,.58,.49),(.2,.13,.08)); paint("blue_paint",(.30,.44,.46),(.24,.18,.12)); paint("green_paint",(.21,.30,.23),(.2,.14,.09))
cr=np.abs(noise(1.9,2,120,seed=21)); crack=1-st(.0,.03,cr); crack*=st(.3,1.2,noise(2,1,8,seed=22)); stain=st(.6,2,noise(2.4,1,16,seed=23)); ring=np.exp(-((stain-.35)/.07)**2)
c=mix(col(.52,.49,.42),col(.30,.23,.14),stain*.55+ring*.35); c=mix(c,c*.7,grime*.4); c=mix(c,col(.10,.08,.06),crack*.8); save("plaster",c,fine*.05+mid*.12-crack*1.0,.12,1.6,2.4)
def wallpaper(name,ground,ink,accent,style):
    U=(xx*4)%1-.5; V=(yy*4)%1-.5; U2=(xx*4+.5)%1-.5; V2=(yy*4+.5)%1-.5
    def damask(u,v): r=np.hypot(u,v*.72); a=np.arctan2(v*.72,u); return st(.015,-.015,r-(.21+.09*np.cos(4*a)+.045*np.cos(8*a)))*(1-st(.012,-.012,r-(.10+.035*np.cos(6*a)))) + st(.012,-.012,r-.045)
    def stripe(): return st(.02,-.02,np.abs(((xx*8)%1)-.5)-.17)*.55
    def rose(u,v): r=np.hypot(u,v); a=np.arctan2(v,u); return st(.01,-.01,r-(.10+.018*np.cos(5*a)))*(.6+.4*np.cos(r*120+a*2)) + st(.01,-.01,np.hypot((u-.13)*1.0,(v+.15)*2.2)-.06)+st(.01,-.01,np.hypot((u+.13),(v+.13)*2.2)-.05)
    p=np.clip(dict(damask=lambda:damask(U,V)+damask(U2,V2),stripe=lambda:stripe()+.7*rose(U*1.4,V*1.4),rose=lambda:rose(U,V)+rose(U2,V2),dots=lambda:st(.01,-.01,np.hypot(U,V)-.07)+st(.01,-.01,np.hypot(U2,V2)-.035))[style](),0,1)
    fade=.75+.12*np.clip(big,-1.5,1.5); c=mix(col(*ground),col(*ink),p*.8*np.clip(.8+mid*.15,0,1)); c=c*fade[...,None]; drip=st(.7,2.0,noise(1.7,1,60,.13,1,seed=len(name)+30)); c=mix(c,col(*accent),drip*.6)
    peel=st(1.55,1.62,noise(2.3,1,40,seed=len(name)+40)); edge=st(1.42,1.55,noise(2.3,1,40,seed=len(name)+40))-peel; c=mix(c,col(.40,.36,.29)*(.8+.1*mid[...,None]),peel); c=mix(c,c*1.5+.05,edge*.4); seam=st(3,0,np.abs(((xx*2)%1)*U/2-1)); c=mix(c,c*.6,seam*.6)
    save(name,c,p*.12-peel*.9+edge*.5+fine*.04-seam*.4,.16+.1*p-.1*peel,2.0,2.2)
wallpaper("wallpaper_green",(.25,.29,.20),(.13,.18,.12),(.12,.085,.04),"damask"); wallpaper("wallpaper_red",(.33,.13,.11),(.17,.05,.05),(.07,.03,.02),"damask")
wallpaper("wallpaper_blue",(.33,.36,.38),(.19,.23,.30),(.17,.13,.07),"stripe"); wallpaper("wallpaper_yellow",(.50,.43,.27),(.36,.20,.17),(.20,.13,.05),"rose")
t=6; fu,fv=(xx*t)%1,(yy*t)%1; e=np.minimum(np.minimum(fu,1-fu),np.minimum(fv,1-fv)); gr=1-st(.018,.035,e); idx=(np.floor(xx*t)+np.floor(yy*t)).astype(int)%2; rt=np.random.default_rng(9).uniform(.85,1.08,(t,t))[np.floor(yy*t).astype(int),np.floor(xx*t).astype(int)]
c=mix(col(.50,.50,.44),col(.11,.15,.14),idx.astype(float))*rt[...,None]; c=mix(c,col(.16,.12,.07),grime*.5); c=mix(c,col(.05,.04,.03),gr); ck=crack*(rt<.95); c=mix(c,col(.05,.04,.03),ck); save("tile",c,-gr*1.2-ck*.8+fine*.01,.72-.45*grime-.5*gr,1.8,1.5)
c=mix(col(.27,.265,.25),col(.13,.12,.105),grime); c=mix(c,col(.06,.055,.05),crack); save("concrete",c,mid*.12+fine*.09-crack,.2+.35*stain,1.6,2.5)
wv=(np.sin(xx*U*np.pi/4)*.5+.5)*(np.sin(yy*U*np.pi/4)*.5+.5)
for n,b in dict(fabric_red=(.24,.05,.045),fabric_green=(.12,.17,.11),fabric_cream=(.47,.42,.33),fabric_dark=(.05,.05,.06),canvas=(.20,.19,.13)).items():
    c=mix(col(*b),col(*b)*.45,grime*.8)*(.8+.35*wv[...,None]); save(n,c,wv*.35+mid*.1,.06,1.3,.55)
p=np.clip(np.abs(((np.hypot(xx-.5,(yy-.5))*9)%1)-.5)*2,0,1); a=np.arctan2(yy-.5,xx-.5); fl=st(.4,.6,np.sin(a*12+p*4)*.5+.5); bor=st(.36,.38,np.maximum(np.abs(xx-.5),np.abs(yy-.5)))
c=mix(col(.22,.05,.045),col(.42,.33,.20),st(.5,.75,p)*fl); c=mix(c,col(.06,.07,.11),bor*st(.4,.6,np.sin((xx+yy)*U*.06)*.5+.5)); c=mix(c,c*.4,grime*.8); save("rug",c*(.75+.4*wv[...,None]),wv*.5+mid*.15,.03,1.4,1.0,fit=True)
v=np.minimum(cr,np.abs(noise(1.2,20,140,seed=51))); lc=1-st(0,.12,v); c=mix(col(.13,.065,.035),col(.04,.02,.012),lc*.7+grime*.3); save("leather",c,-lc*.35,.45-.3*lc,1.5,.8)
for n,b,sm,rs in (("metal",(.38,.38,.37),.62,.25),("rust",(.22,.17,.14),.35,1.0),("brass",(.46,.33,.14),.66,.2),("black_metal",(.05,.05,.052),.5,.25)):
    ru=st(.5,1.4,big*.6+mid*.7)*rs; c=mix(col(*b)*(.94+.05*fine[...,None]*.5),mix(col(.24,.095,.035),col(.10,.045,.02),st(-1,1,mid)),ru); save(n,c,mid*.05+fine*.03*(1+3*ru)+ru*.3,sm*(1-.8*ru),1.6,1.0,.85,metalmap=.95*(1-ru))
for n,b,sm in (("enamel",(.66,.65,.59),.78),("black_plastic",(.022,.022,.024),.45),("yellow_plastic",(.50,.33,.04),.4),("red_plastic",(.36,.035,.03),.45)):
    ch=st(1.7,1.8,mid*.8+big*.7); c=mix(col(*b),col(*b)*.6,grime*.45); c=mix(c,col(.16,.075,.035),ch); save(n,c,-ch*.5+fine*.02,sm*(1-.7*ch)-.2*grime,1.3,1.0)
bw,bh=6,14; row=np.floor(yy*bh).astype(int); ux=xx*bw+(row%2)*.5; bi=np.floor(ux).astype(int)%bw; fu,fv=ux%1,(yy*bh)%1; e=np.minimum(np.minimum(fu,1-fu)/bw,np.minimum(fv,1-fv)/bh)*U; mo=1-st(3,7,e+mid*1.2); tn=np.random.default_rng(3).uniform(.6,1.15,(bh,bw))[row,bi]
c=mix(col(.27,.105,.07)*tn[...,None],col(.09,.05,.04),st(0,2,big)*.6); c=mix(c,col(.30,.28,.24),mo); save("brick",c*(.9+.08*fine[...,None]),-mo*1.3+fine*.15,.1,1.8,1.3)
sd=(yy*8)%1; c=mix(col(.46,.45,.41),col(.20,.18,.15),grime*.7+.3*st(.9,1,sd)); ch=st(.9,1.05,mid*.7+big*.7); c=mix(c,col(.19,.15,.11),ch); save("siding",c,sd*2.2-ch*.5+fine*.05,.14,2.0,1.4)
rw=np.floor(yy*10).astype(int); sh=(xx*8+(rw%2)*.5)%1; e=np.minimum(sh,1-sh); c=col(.075,.07,.072)*(.8+.25*fine[...,None]); save("roof",mix(c,c*.3,1-st(.02,.05,e)),((yy*10)%1)*1.6+fine*.2,.08,1.8,2.0)
bl=noise(.7,30,512,6,1.0,seed=61); gm=st(-.4,.9,big); c=mix(col(.055,.07,.026),col(.12,.11,.05),st(-1,2,bl)); c=mix(col(.075,.052,.034)*(.8+.2*mid[...,None]),c,gm); save("grass",c,bl*.3*gm+mid*.2,.05,2.0,3.0)
pe=np.abs(noise(.9,30,160,seed=71)); c=mix(col(.10,.085,.07),col(.25,.235,.21),st(.3,1.6,pe)); save("gravel",c,pe*.7,.12,2.0,2.0)
bark=noise(1.0,4,400,1.0,7,seed=81); save("bark",mix(col(.10,.08,.062),col(.022,.018,.015),st(-.5,1,bark)),-bark*.7,.05,2.4,1.2)
pc=mix(col(.62,.56,.43),col(.36,.27,.15),grime*.6); save("paper",pc,fine*.03+mid*.05,.1,1.0,.5); save("wax",col(.68,.62,.47)*(.93+.05*mid[...,None]),mid*.06,.5,1.0,.3)
hs=noise(.5,8,512,14,.5,seed=91); save("hair",mix(col(.012,.010,.009),col(.05,.042,.037),st(0,2,hs)),hs*.5,.34,1.4,.25)
save("gown",mix(mix(col(.45,.43,.37),col(.16,.115,.07),st(-.3,1.6,big+.5*mid)),col(.11,.022,.014),st(1.2,1.9,noise(2.1,1,50,seed=95)))*(.82+.25*wv[...,None]),wv*.3+mid*.35,.1,1.5,.9)
def flat(n,c,sm,metal=0,**k): mats[n]=dict(tex="",meters=1,metal=metal,color=c,smooth=sm,**k)
flat("glass",[.35,.42,.42],.95,alpha=.14); flat("mirror",[.62,.65,.65],.97,1.0); flat("screen",[.012,.016,.015],.93); flat("bulb",[1,.83,.55],.5,glow=[1,.72,.38]); flat("led_red",[.6,.02,.02],.6,glow=[2.2,.05,.03]); flat("led_green",[.02,.5,.08],.6,glow=[.05,1.8,.25]); flat("uv_glass",[.25,.08,.6],.7,glow=[.35,.12,1.6]); flat("lcd",[.10,.16,.10],.5,glow=[.14,.34,.18]); flat("lens",[.9,.95,1],.9,glow=[1.4,1.5,1.6])
flat("eye",[.55,.53,.47],.93); flat("mouth",[.018,.004,.004],.12); flat("teeth",[.34,.27,.15],.6); flat("blood",[.10,.006,.005],.82); flat("jacket",[.16,.20,.17],.18); flat("jeans",[.07,.09,.14],.12); flat("boots",[.05,.04,.035],.3); flat("skin_human",[.46,.29,.21],.42)
for n in ("ghost_skin",): mats[n]=dict(tex="ghost_skin",meters=0,metal=0,color=[1,1,1])
g=OUT+"/ghost_skin.png"
if os.path.exists(g):   # skin: wetter where it is dark (eyes, mouth, fingers)
    a=np.asarray(Image.open(g).convert("RGB"),float)/255; l=a.mean(2); wet=np.clip(.72-1.25*l,0,.5); z=np.zeros_like(l); Image.fromarray((np.dstack([z,np.clip(.55+l,0,1),z,np.clip(.36+wet,0,.86)])*255).astype("uint8"),"RGBA").save(OUT+"/ghost_skin_m.png")
json.dump(mats,open(f"{OUT}/../materials.json","w"),indent=1); print(len(mats),"materials")
if len(sys.argv)>1:
    suf=sys.argv[2] if len(sys.argv)>2 else ""
    names=[m for m in mats if mats[m]["tex"] and m!="ghost_skin"]; S=170; im=Image.new("RGB",(S*9,S*((len(names)+8)//9)))
    for i,m in enumerate(names): im.paste(Image.open(f"{OUT}/{m}{suf}.png").convert("RGB").resize((S,S)),((i%9)*S,(i//9)*S))
    im.save(sys.argv[1])
