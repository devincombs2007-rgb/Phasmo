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
def grain(cols,plank_n,base,dark,wear,joints=True):
    # planks run along v
    u=xx*plank_n; pi=np.floor(u).astype(int); fu=u-pi; tone=np.random.default_rng(5).uniform(.72,1.12,plank_n)[pi]; off=np.random.default_rng(6).integers(0,N,plank_n)
    g=noise(1.4,2,512,.9,9,seed=8); rows=(np.arange(N)[:,None]+off[pi[0]][None,:])%N; g=g[rows,np.arange(N)[None,:]]
    rings=np.sin((g*1.1+fu*7+tone*30)*3)*.5+.5; joint=(((yy+off[pi]/N)*2)%1); gap=np.minimum(np.minimum(fu,1-fu)*U/plank_n,np.minimum(joint,1-joint)*U/2); gapm=(1-st(.5,3,gap))*joints
    c=mix(col(*base),col(*dark),.55*rings+.18*(g>1.1))*tone[...,None]; c=mix(c,c*.45,grime*wear); c=mix(c,col(.015,.01,.008),gapm); return c,g*.05+rings*.05-gapm*1.6,gapm
c,h,g=grain(3,8,(.36,.21,.12),(.17,.09,.05),.7); scr=st(1.6,2.6,noise(1,10,400,8,1,seed=11)); save("wood_floor",mix(c,c*1.5,scr*.4),h-scr*.1,.42-.25*grime-.35*g-.1*scr,2.2,1.15)
c,h,g=grain(3,1,(.17,.080,.043),(.062,.029,.017),.45,False); save("dark_wood",c,h*.5,.55-.2*grime,1.4,1.0)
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
c=mix(col(.42,.30,.18),col(.17,.10,.055),lc*.6+grime*.6); save("glove",c,-lc*.3+mid*.05,.22-.1*lc,1.5,.5)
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
flat("glass",[.35,.42,.42],.95,alpha=.14); flat("mirror",[.62,.65,.65],.97,1.0); flat("screen",[.012,.016,.015],.93); flat("bulb",[1,.83,.55],.5,glow=[1,.72,.38]); flat("led_red",[.6,.02,.02],.6,glow=[2.2,.05,.03]); flat("led_green",[.02,.5,.08],.6,glow=[.05,1.8,.25]); flat("uv_glass",[.25,.08,.6],.7,glow=[.35,.12,1.6]); flat("lcd",[.05,.09,.055],.5,glow=[.022,.060,.030]); flat("lens",[.9,.95,1],.9,glow=[1.4,1.5,1.6])
flat("grass_blade",[.16,.17,.075],.18); flat("grass_dry",[.30,.25,.13],.15); flat("sheet_cloth",[.60,.58,.52],.08); flat("mote",[.85,.82,.76],.1); flat("eye",[.55,.53,.47],.93); flat("mouth",[.018,.004,.004],.12); flat("teeth",[.34,.27,.15],.6); flat("blood",[.10,.006,.005],.82); flat("jacket",[.16,.20,.17],.18); flat("jeans",[.07,.09,.14],.12); flat("boots",[.05,.04,.035],.3); flat("skin_human",[.46,.29,.21],.42)
# ---- dirt, damage and pictures laid over the clean surfaces (alpha = how solid) ----
from PIL import ImageDraw
M=1024; my,mx=np.mgrid[0:M,0:M]/M; q=lambda a:np.asarray(Image.fromarray(a.astype('f4')).resize((M,M),Image.BILINEAR)); nb,nm,nf=q(big),q(mid),q(fine)
def layer(name,rgb,al,smooth=.1,**k): Image.fromarray((np.dstack([np.clip(rgb,0,1)*np.ones((M,M,3)),np.clip(al,0,1)])*255).astype('uint8'),'RGBA').save(f"{OUT}/{name}.png"); mats[name]=dict(tex=name,meters=1,metal=0,color=[1,1,1],smooth=smooth,cut="clip" if name in("dc_leaf","dc_hole") else "solid" if name[:8] in("dc_photo","dc_drawi","dc_paper") else "blend",**k)
C=lambda *c:np.array(c,float)[None,None,:]
R0=np.hypot(mx-.5,my-.5); up=1-my   # up: 0 at the bottom of the picture
layer("dc_grime",C(.035,.026,.018),np.clip((1-up*1.0)**2.6*(1.05+.30*nm)+st(.55,1.8,nb+.5*nm)*(1-up)*.55,0,.93)*st(1.0,.72,up),.12)
layer("dc_damp",C(.075,.052,.026)*(1+.15*nm[...,None]),np.clip(st(.47,.36,R0+.045*nb+.018*nm)*.52+np.exp(-((R0+.045*nb+.018*nm-.40)/.016)**2)*.62,0,.85)*(.85+.15*nm),.22)
vl=q(noise(1.5,1,90,.10,1,seed=131)); layer("dc_drip",C(.045,.030,.014),np.clip(st(.35,1.7,vl)*st(0,.5,up)*st(1,.93,up)*st(0,.12,mx)*st(1,.88,mx),0,.85),.3)
cr2=np.abs(q(noise(2.0,2,90,seed=141))); layer("dc_crack",C(.018,.014,.011),np.clip(st(.034,.004,cr2)*st(.5,.30,R0+.03*nb)+st(.012,.0,np.abs(q(noise(1.8,5,140,seed=142))))*st(.36,.12,R0)*.8,0,.95),.05)
ho=R0+.055*nb+.022*nm; lath=((my*13)%1); lt=C(.17,.115,.066)*(.8+.35*q(noise(1.3,2,300,9,.8,seed=151))[...,None]*.3+.2)*(st(.0,.1,lath)*st(.82,.72,lath))[...,None]; edge=np.exp(-((ho-.335)/.012)**2); layer("dc_hole",mix(lt*(.35+.65*st(.34,.1,ho))[...,None],C(.62,.58,.50)*np.ones((M,M,3)),edge),st(.350,.338,ho),.06)
bx=np.abs(mx-.5-.03*np.sin(my*9)-.018*nb); sm=st(.17,.08,bx+.03*nm); layer("dc_drag",C(.105,.010,.007)*(1-.35*st(-.5,1,nm))[...,None],np.clip(sm*(.42+.35*st(-.4,.9,q(noise(1.2,2,300,.7,14,seed=161)))+.25*nm)*st(0,.05,my)*st(1,.72,my)+st(.10,.04,np.hypot(mx-.5,(my-.12)*1.2)+.018*nm),0,.93),.55)
sp=Image.new("L",(M,M)); dd=ImageDraw.Draw(sp); rr=np.random.default_rng(171)
for _ in range(260):
    a,rad=rr.uniform(0,6.28),abs(rr.normal(0,.20)); x,y=(.5+rad*np.cos(a))*M,(.42+rad*np.sin(a))*M; w=rr.pareto(2.4)*5+1.5; w=min(w,34); dd.ellipse((x-w,y-w,x+w,y+w),fill=255)
    if w>9 and rr.random()<.6: dd.line((x,y,x+rr.normal(0,3),y+rr.uniform(40,300)),fill=235,width=int(max(2,w*.45)))
layer("dc_spatter",C(.11,.009,.006),np.asarray(sp.filter(ImageFilter.GaussianBlur(1.6)),float)/255*.95,.62)
def ink(draw,blur=1.0): im=Image.new("L",(M,M)); draw(ImageDraw.Draw(im)); return np.asarray(im.filter(ImageFilter.GaussianBlur(blur)),float)/255
def web(d):
    r=np.random.default_rng(181); an=np.sort(np.r_[0,r.uniform(.05,1.52,9),1.57]); L=[r.uniform(.72,1.0) for _ in an]
    for a,l in zip(an,L): d.line((0,0,np.cos(a)*l*M,np.sin(a)*l*M),fill=200,width=2)
    for k in np.linspace(.12,.88,13):
        for (a,la),(b,lb) in zip(zip(an,L),list(zip(an,L))[1:]):
            if r.random()<.12: continue
            p,qq=k*la*M,k*lb*M; m=(p+qq)/2*.90; pts=[(np.cos(a)*p,np.sin(a)*p),(np.cos((a+b)/2)*m,np.sin((a+b)/2)*m),(np.cos(b)*qq,np.sin(b)*qq)]; d.line(pts,fill=150,width=2)
w=ink(web,.8); layer("dc_web",C(.42,.42,.40),np.clip(w*.75+st(.95,.0,np.hypot(mx,my))*.10*(1+nm*.5),0,.8),.2)
def scr2(d):
    r=np.random.default_rng(191)
    for g in range(5):
        x,y=r.uniform(.2,.75)*M,r.uniform(.08,.45)*M; sl=r.uniform(-.3,.3)
        for i in range(4): pts=[(x+i*34+sl*t*330+r.normal(0,3),y+abs(i-1.5)*18+t*330*r.uniform(.92,1.06)) for t in np.linspace(0,1,14)]; d.line(pts,fill=255,width=int(r.uniform(5,11)))
s1=ink(scr2,1.2); layer("dc_scratch",mix(C(.36,.26,.16)*np.ones((M,M,3)),C(.05,.02,.012)*np.ones((M,M,3)),st(.4,1,s1)*(nm>.2)),np.clip(s1*1.1,0,1)*(.8+.15*nf),.05)
def tally(d):
    r=np.random.default_rng(201)
    for row in range(5):
        for c in range(6):
            x,y=90+c*150,110+row*170
            for i in range(4): d.line((x+i*22+r.normal(0,3),y+r.normal(0,6),x+i*22+r.normal(0,4),y+95+r.normal(0,8)),fill=230,width=5)
            if r.random()<.9: d.line((x-16,y+78,x+84,y+16),fill=230,width=5)
layer("dc_tally",C(.045,.03,.02),ink(tally,1)*(.7+.25*np.clip(nf,-1,1)),.05)
# crayon pictures for the nursery: the family, and somebody taller
def crayon(seed,extra):
    r=np.random.default_rng(seed); im=Image.new("RGB",(M,M),(196,184,152)); d=ImageDraw.Draw(im)
    def l(p,c,w=9):
        for _ in range(3): d.line([(x+r.normal(0,2.4),y+r.normal(0,2.4)) for x,y in p],fill=c,width=int(w*r.uniform(.5,1)))
    def ring(x,y,a,c): l([(x+a*np.cos(t),y+a*np.sin(t)) for t in np.linspace(0,6.6,26)],c)
    def man(x,g,h,c): ring(x,g-h,h*.17,c); l([(x,g-h*.83),(x,g-h*.35)],c); l([(x,g-h*.35),(x-h*.16,g)],c); l([(x,g-h*.35),(x+h*.16,g)],c); l([(x-h*.24,g-h*.52),(x,g-h*.72),(x+h*.24,g-h*.52)],c); [ring(x+s*h*.06,g-h*1.02,4,(40,34,30)) for s in(-1,1)]; l([(x-h*.07,g-h*.93),(x,g-h*.89),(x+h*.07,g-h*.93)],c,6)
    l([(40,870),(980,860)],(70,110,50),16); l([(90,870),(90,560),(230,420),(380,560),(380,870)],(150,50,40)); l([(90,560),(380,560)],(150,50,40)); ring(850,150,60,(205,160,40)); 
    man(470,868,230,(40,70,140)); man(590,868,215,(160,50,90)); man(690,868,130,(60,120,60))
    if extra:
        x,g=838,872; k=(22,18,18)
        for _ in range(130): a,b=r.uniform(-1,1),r.uniform(0,1); d.line((x+a*34,g-560*b,x+a*30+r.normal(0,16),g-560*b-60),fill=k,width=5)
        ring(x,g-640,58,k); [d.ellipse((x+s*24-11,g-660,x+s*24+11,g-636),fill=(150,20,16)) for s in(-1,1)]; [l([(x+s*20,g-520),(x+s*96,g-330),(x+s*70,g-110)],k,14) for s in(-1,1)]; [l([(x+s*70,g-110),(x+s*70+t*16,g-60)],k,6) for s in(-1,1) for t in(-1,0,1)]
    a=np.asarray(im.filter(ImageFilter.GaussianBlur(.8)),float)/255; a=a*(.9+.05*nf[...,None])*(1-.45*st(.2,1.8,nb+.4*nm))[...,None]; return a
for i,e in enumerate((0,1)): layer(f"dc_drawing{i}",crayon(210+i,e),np.ones((M,M)),.12)
def photo(seed,n):
    r=np.random.default_rng(seed); im=Image.new("L",(M,M),92); d=ImageDraw.Draw(im); d.rectangle((0,0,M,640),fill=112)
    for i in range(n):
        x=M*(i+1)/(n+1)+r.normal(0,18); h=r.uniform(.86,1.08)*(1 if n<3 else .82); top=300+(1-h)*320; w=215*h; d.polygon([(x-w*.30,top+170*h),(x+w*.30,top+170*h),(x+w*.80,top+290*h),(x+w*.95,M),(x-w*.95,M),(x-w*.80,top+290*h)],fill=30); d.polygon([(x-34*h,top+175*h),(x+34*h,top+175*h),(x,top+330*h)],fill=165); d.rectangle((x-32*h,top+110*h,x+32*h,top+200*h),fill=128); d.ellipse((x-78*h,top-92*h,x+78*h,top+130*h),fill=172); d.pieslice((x-88*h,top-108*h,x+88*h,top+90*h),180,360,fill=34)
        for s in(-1,1): d.ellipse((x+s*31*h-21*h,top-6*h,x+s*31*h+21*h,top+32*h),fill=22)
        d.ellipse((x-19*h,top+66*h,x+19*h,top+78*h),fill=58)
    im=im.filter(ImageFilter.GaussianBlur(5)); a=np.asarray(im,float)/255
    if n>1: x=(int(r.integers(0,n))+1)/(n+1); s=np.exp(-(((mx-x)/.085)**2+((my-.31)/.12)**2)*2); sm=np.asarray(im.filter(ImageFilter.GaussianBlur(42)),float)/255; a=a*(1-s)+s*np.roll(sm,28,1)*.8     # one face rubbed out
    v=st(.80,.36,np.hypot((mx-.5)*1.05,(my-.5)*.95)); a=a*(.25+.75*v)+.03*nf*.6; a=a[...,None]*C(1.0,.80,.56)*.95; a=mix(a,C(.42,.32,.20)*np.ones((M,M,3)),st(1.2,1.9,nm*.8+nb*.7)*.7); return a
for i,n in enumerate((1,2,3,1)): layer(f"dc_photo{i}",photo(220+i*3,n),np.ones((M,M)),.62)
def news(d):
    d.rectangle((60,60,964,964),outline=60); d.rectangle((90,90,934,190),fill=150); r=np.random.default_rng(231)
    for c in range(3):
        for i in range(44): y=235+i*16; d.line((95+c*290,y,95+c*290+r.uniform(180,255),y),fill=140,width=6)
    d.rectangle((388,240,640,470),fill=120)
layer("dc_paper",(C(.60,.54,.41)*(1-.35*st(0,1.6,nb+.4*nm))[...,None])*(1-.75*ink(news,1.2))[...,None],np.ones((M,M)),.1)
lf=R0*0+1; a=np.arctan2(my-.5,mx-.5); lr=.40*(.55+.45*np.abs(np.cos(a*2.5)))*(1-.25*np.abs(np.sin(a*11))); layer("dc_leaf",(C(.17,.085,.028)*(1+.35*nm)[...,None])*(1-.45*np.exp(-((my-.5)/.012)**2)*(mx<.92))[...,None],st(lr+.004,lr-.004,R0),.2)
g=OUT+"/ghost_skin.png"
if os.path.exists(g):   # skin: wetter where it is dark (eyes, mouth, fingers)
    a=np.asarray(Image.open(g).convert("RGB"),float)/255; l=a.mean(2); wet=np.clip(.72-1.25*l,0,.5); z=np.zeros_like(l); Image.fromarray((np.dstack([z,np.clip(.55+l,0,1),z,np.clip(.36+wet,0,.86)])*255).astype("uint8"),"RGBA").save(OUT+"/ghost_skin_m.png")
# Keep what other model scripts added to the list (the pill bottle's amber and so on).
_p=f"{OUT}/../materials.json"; _old=json.load(open(_p)) if os.path.exists(_p) else {}; _own={k:v for k,v in _old.items() if v.get("own")}; mats.update({k:v for k,v in _old.items() if k not in mats}); mats.update(_own); json.dump(mats,open(_p,"w"),separators=(",",":")); print(len(mats),"materials")
if len(sys.argv)>1:
    suf=sys.argv[2] if len(sys.argv)>2 else ""
    names=[m for m in mats if mats[m]["tex"] and m!="ghost_skin" and (suf=="" or not mats[m].get("cut"))]; S=170; im=Image.new("RGB",(S*9,S*((len(names)+8)//9)))
    for i,m in enumerate(names): im.paste(Image.open(f"{OUT}/{m}{suf}.png").convert("RGB").resize((S,S)),((i%9)*S,(i//9)*S))
    im.save(sys.argv[1])

for k,v in _own.items():     # a scanned surface replaces the painted one of the same name
    if not v.get("leaf"):
        for e in ("","_n","_m"):
            f=f"{OUT}/{v['tex']}{e}.png"
            if os.path.exists(f) and os.path.exists(f"{OUT}/{v['tex']}.jpg"): os.remove(f)
