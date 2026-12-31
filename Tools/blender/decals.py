# The stains, leaks, cracks, holes and dead leaves, cut from real CC0 scans (ambientCG and Poly Haven). Run once after changing
# one; the pictures are committed, so the build never needs the sources.
# PHASMO_SRC=<folder with the ambientcg-* and polyhaven-* repos> python3 decals.py
import json, os, glob, numpy as np
from PIL import Image, ImageFilter
HERE=os.path.dirname(os.path.abspath(__file__)); RES=os.path.join(HERE,"../../Assets/Resources"); TEX=RES+"/Textures"; SRC=os.environ.get("PHASMO_SRC","/home/claude/src/z"); ADDED={}
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def img(path,mode="RGB",size=None):
    im=Image.open(path).convert(mode)
    if size: im=im.resize(size,Image.LANCZOS)
    return np.asarray(im,float)/255
def scan(pack,name,kind,**k): return img(f"{SRC}/{pack}/{name}/1K-JPG/{name}_1K-JPG_{kind}.jpg",**k)
def noise(n,beta,seed,hi=None):
    r=np.random.default_rng(seed); f=np.fft.fft2(r.standard_normal((n,n))); k=np.fft.fftfreq(n)*n; K=np.hypot(k[None,:],k[:,None]); a=np.where((K>=1)&(K<=(hi or n)),1/np.maximum(K,1)**beta,0); v=np.fft.ifft2(f*a).real; v-=v.mean(); return v/v.std()
def put(name,rgb,al,cut="blend",smooth=.1):
    a=np.clip(al,0,1); rgb=np.clip(rgb*np.ones(a.shape+(3,)),0,1); Image.fromarray((np.dstack([rgb,a])*255+.5).astype("uint8"),"RGBA").save(f"{TEX}/{name}.png",optimize=True)
    ADDED[name]=dict(tex=name,meters=1,metal=0,color=[1,1,1],smooth=smooth,cut=cut)
def fit(c,a,low=.04,size=(1024,512)):
    """Crops to where the mark really is, so it fills the quad it is put on."""
    ys=np.where(a.max(1)>low)[0]; xs=np.where(a.max(0)>low)[0]; box=(xs[0],ys[0],xs[-1]+1,ys[-1]+1)
    R=lambda v,m: np.asarray(Image.fromarray((v*255).astype("uint8"),m).crop(box).resize(size,Image.LANCZOS),float)/255
    return R(c,"RGB"),R(a,"L")
def feather(a,sides=.06,top=0,bottom=0):
    h,w=a.shape; y,x=np.mgrid[0:h,0:w]; x=(x+.5)/w; y=(y+.5)/h; f=st(0,sides,x)*st(0,sides,1-x)
    if top: f=f*st(0,top,y)
    if bottom: f=f*st(0,bottom,1-y)
    return a*f
D="ambientcg-decals"; tint=lambda c,t: c*np.array(t)[None,None,:]
# damp creeping up from the floor
for n,(src,seed) in enumerate((("Leaking007",1),("Leaking008",2),("Leaking009",3))):
    c,a=fit(scan(D,src,"Color"),scan(D,src,"Opacity",mode="L")); grain=noise(1024,1.1,seed)[:512]
    put("dc_grime"+("" if n==0 else str(n+1)),tint(c,(.30,.24,.16))*(1+.14*grain[...,None]),feather(np.clip(a*1.5,0,.94),.07))
# water that has run down from the ceiling
for n,src in enumerate(("Leaking001","Leaking003","Leaking004")):
    c,a=fit(scan(D,src,"Color"),scan(D,src,"Opacity",mode="L"),size=(768,768))
    put("dc_drip"+("" if n==0 else str(n+1)),tint(c,(.36,.27,.15)),feather(np.clip(a*1.15,0,.86),.14,bottom=.1),smooth=.28)
c,a=fit(scan(D,"Leaking006","Color"),scan(D,"Leaking006","Opacity",mode="L"),size=(256,1024)); put("dc_rust",tint(c,(.62,.42,.28)),np.clip(a*1.4,0,.92))
# water stains: an uneven pool that dried in rings, grain from a scanned plaster wall
M=768; y,x=np.mgrid[0:M,0:M]/M
plaster=img(glob.glob(f"{SRC}/polyhaven-textures-*/worn_plaster_wall/2k/*_diff_2k.jpg")[0],"L",(M,M)); plaster=(plaster-plaster.mean())/plaster.std()
for k,(name,seed) in enumerate((("dc_damp",11),("dc_damp2",23))):
    r=np.random.default_rng(seed); wx=noise(M,1.9,seed+1)*.045+noise(M,1.3,seed+2)*.012; wy=noise(M,1.9,seed+3)*.045+noise(M,1.3,seed+4)*.012; d=np.full((M,M),9.0)
    for i in range(5):
        cx,cy,rad=.5+r.uniform(-.17,.17),.5+r.uniform(-.17,.17),r.uniform(.09,.2); q=np.hypot(x+wx-cx,(y+wy-cy)*r.uniform(.8,1.3))-rad; d=np.minimum(d,q)
    edge=st(.45,.30,np.hypot(x-.5,y-.5)); inside=st(.008,-.02,d)
    ring=np.exp(-((d+.004)/.006)**2)*.55+np.exp(-((d+.045+.012*noise(M,2,seed+5))/.008)**2)*.22+np.exp(-((d-.02)/.012)**2)*.10
    mottle=np.clip(.75+.2*noise(M,1.6,seed+6)+.1*plaster,0,1.3)
    al=np.clip((inside*.34*mottle+ring)*edge,0,.8); col=np.array((.30,.21,.10))[None,None,:]*(1-.45*np.clip(ring,0,1))[...,None]*(1+.08*plaster)[...,None]
    put(name,col,al,smooth=.18)
# cracks: only the lines, lifted out of a scanned wall whose paint has split
P=img(glob.glob(f"{SRC}/polyhaven-textures-*/peeling_painted_wall/2k/*_diff_2k.jpg")[0],"L")
for name,(px,py),ang,seed in (("dc_crack",(120,180),38,31),("dc_crack2",(900,700),-55,32)):
    g=P[py:py+1024,px:px+1024]; hp=np.asarray(Image.fromarray((g*255).astype("uint8")).filter(ImageFilter.GaussianBlur(7)),float)/255-g
    lines=st(.028,.085,hp); y,x=np.mgrid[0:1024,0:1024]/1024-.5; c_,s_=np.cos(np.radians(ang)),np.sin(np.radians(ang)); u,v=x*c_+y*s_,-x*s_+y*c_; w=noise(1024,1.8,seed)*.035
    spine=np.exp(-((v+w)/.004)**2)*st(.48,.3,np.abs(u))*np.clip(1.1-np.abs(u)*1.6,0,1); region=st(.22,.04,np.abs(v+w*2)+np.abs(u)*.22)
    put(name,np.array((.035,.028,.022))[None,None,:],np.clip(lines*region*.85+spine,0,.92),smooth=.04)
# holes: the plaster has come away, showing the wooden lath (or brick) behind it, with a broken pale edge
scanned=lambda n: img(glob.glob(f"{SRC}/polyhaven-textures-*/{n}/2k/*_diff_2k.jpg")[0])
plank=scanned("weathered_planks"); brick_=scanned("red_brick"); chalk=scanned("damaged_plaster")
for name,behind,seed in (("dc_hole","lath",41),("dc_hole2","brick",47)):
    M=768; y,x=np.mgrid[0:M,0:M]/M; sm=lambda v: np.asarray(Image.fromarray((v*255).astype("uint8")).resize((M,M),Image.LANCZOS),float)/255
    wx=noise(M,1.7,seed)*.035+noise(M,1.0,seed+1)*.008; wy=noise(M,1.7,seed+2)*.035+noise(M,1.0,seed+3)*.008
    d=np.hypot((x-.5+wx)*.95,(y-.5+wy)*1.15)-.31; hole=st(.003,-.003,d)
    if behind=="lath":
        f=(y*14)%1; slat=st(.02,.12,f)*st(.82,.72,f); inner=sm(plank[300:1068,200:968])*(slat*(.8+.35*np.sin(np.floor(y*14)*7.3)**2))[...,None]*1.25
        keys=st(1.0,1.8,noise(M,1.3,seed+6))*(1-slat)*.6; inner=inner+np.array((.34,.31,.26))[None,None,:]*keys[...,None]        # plaster squeezed through the gaps
    else: inner=sm(brick_[:700,:700])*np.array((.85,.75,.68))[None,None,:]
    fall=st(-.004,.07,-np.roll(d,int(M*.045),0)); inner=inner*((.35+.65*fall)*(.7+.3*st(-.24,.0,d)))[...,None]      # the edge above throws a shadow into it
    rim=np.clip(np.exp(-((d-.006)/.011)**2)*(1+.3*noise(M,.9,seed+4))+st(.06,.0,d)*st(1.3,2.0,noise(M,1.2,seed+5)),0,1)*(1-hole)
    pale=sm(chalk[1290:1530,260:500])*1.18
    al=np.clip(hole+rim,0,1); col=(inner*hole[...,None]+pale*rim[...,None])/np.maximum(al,.001)[...,None]
    put(name,col,st(.3,.6,al),cut="clip",smooth=.05)
# plaster left bare where the paper came away
M=512; y,x=np.mgrid[0:M,0:M]/M
wx=noise(M,1.6,51)*.03+noise(M,1.0,52)*.01; wy=noise(M,1.6,53)*.03+noise(M,1.0,54)*.01
d=np.maximum(np.abs(x-.5+wx)-.36,np.abs(y-.5+wy)-.38); bare=np.asarray(Image.fromarray((chalk[600:1112,1100:1612]*255).astype("uint8")).resize((M,M),Image.LANCZOS),float)/255
tear=np.exp(-(d/.008)**2); put("dc_bare",bare*np.array((.78,.70,.55))[None,None,:]*(1-.45*np.exp(-((d+.03)/.03)**2))[...,None]+tear[...,None]*.10,st(.004,-.004,d),cut="clip",smooth=.06)
# wet bare footprints, toes toward the top of the picture
M=512; y,x=np.mgrid[0:M,0:M]; x=x/M-.5; y=y/M
def pool(cx,cy,rx,ry): return 1-np.hypot((x-cx)/rx,(y-cy)/ry)
foot=np.maximum.reduce([pool(.02,.82,.17,.12),pool(0,.45,.27,.14),pool(.14,.64,.10,.17),pool(.10,.55,.15,.15)]+[pool(*t) for t in((-.19,.205,.095,.07),(-.02,.19,.055,.045),(.09,.215,.05,.042),(.18,.25,.045,.038),(.255,.295,.04,.034))])
ragged=foot+noise(M,1.3,61)*.06; a=st(-.02,.14,ragged)*(.62+.2*np.clip(noise(M,1.8,62),-1,1)); drops=st(2.1,2.6,noise(M,.8,63,hi=60))*st(.5,.2,np.hypot(x,y-.5))*.6
for n,al in(("dc_wet",np.clip(a+drops,0,.85)),("dc_wet2",np.clip(a+drops,0,.85)[:,::-1])): put(n,np.array((.020,.022,.024))[None,None,:],al,smooth=.93)
# scorching, licking up the wall from where something stood
c,a=fit(scan(D,"Leaking008","Color"),scan(D,"Leaking008","Opacity",mode="L"),size=(768,1024)); blot=noise(1024,1.8,71)[:,:768]
y,x=np.mgrid[0:1024,0:768]; x=x/768-.5; y=y/1024
put("dc_scorch",np.array((.012,.009,.007))[None,None,:]+st(.6,1.8,blot)[...,None]*np.array((.07,.03,.008)),np.clip((a*1.7+.35*st(.55,1,y))*st(.5,.18,np.abs(x)+.05*blot)*st(0,.3,y),0,.95),smooth=.05)
# dead oak leaves
L="ambientcg-atlases"; lc=scan(L,"LeafSet030","Color"); la=scan(L,"LeafSet030","Opacity",mode="L")
def leaf(cx,cy):
    box=(cx-118,cy-118,cx+118,cy+118); R=lambda v,m: np.asarray(Image.fromarray((v*255).astype("uint8"),m).crop(box).resize((256,256),Image.LANCZOS),float)/255
    return R(lc,"RGB"),R(la,"L")
for name,(cx,cy),k in (("dc_leaf",(118,358),.55),("dc_leaf2",(870,110),.6),("dc_leaf3",(620,610),.5)):
    c,a=leaf(cx,cy); c[a<.5]=c[a>.5].mean(0); put(name,c*k,a,cut="clip",smooth=.2)
p=RES+"/materials.json"; j=json.load(open(p)); j.update(ADDED); json.dump(j,open(p,"w"),separators=(",",":"))
print(len(ADDED),"decals")
