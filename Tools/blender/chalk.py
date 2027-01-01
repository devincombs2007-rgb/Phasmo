# The chalk in the cellar: the circle on the floor and the marks on the walls. The letters are our own, made of a few
# strokes, so they belong to no real alphabet or order. Pores and dropouts come from a CC0 plaster scan (Poly Haven).
# The pictures are committed, so the build never needs the sources. Run once after changing one:
# PHASMO_SRC=<folder with the polyhaven-textures-* repos> python3 chalk.py
import json, os, glob, math, random, numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE=os.path.dirname(os.path.abspath(__file__)); RES=os.path.join(HERE,"../../Assets/Resources"); TEX=RES+"/Textures"; SRC=os.environ.get("PHASMO_SRC","/home/claude/src/z")
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def noise(n,beta,seed,lo=1,hi=None):
    r=np.random.default_rng(seed); f=np.fft.fft2(r.standard_normal((n,n))); k=np.fft.fftfreq(n)*n; K=np.hypot(k[None,:],k[:,None]); a=np.where((K>=lo)&(K<=(hi or n)),1/np.maximum(K,1)**beta,0); v=np.fft.ifft2(f*a).real; v-=v.mean(); return v/v.std()
pore=np.asarray(Image.open(glob.glob(f"{SRC}/polyhaven-textures-*/worn_plaster_wall/2k/*_diff_2k.jpg")[0]).convert("L"),float)/255
S=2048
class Stick:
    """One piece of chalk: lines wander, thicken and skip as a hand does on rough ground."""
    def __init__(s,seed): s.r=random.Random(seed); s.im=Image.new("L",(S,S)); s.d=ImageDraw.Draw(s.im)
    def line(s,pts,w=13,passes=2):
        r=s.r; path=[]
        for (ax,ay),(bx,by) in zip(pts,pts[1:]):
            n=max(2,int(math.hypot(bx-ax,by-ay)/22)); path+=[(ax+(bx-ax)*i/n,ay+(by-ay)*i/n) for i in range(n)]
        path.append(pts[-1])
        for k in range(passes):
            j=w*.18; off=(r.gauss(0,j),r.gauss(0,j)); q=[(x+off[0]+r.gauss(0,w*.09),y+off[1]+r.gauss(0,w*.09)) for x,y in path]
            ww=w*r.uniform(.75,1.15)*(1 if k==0 else .55)
            for a,b in zip(q,q[1:]):
                v=int(r.uniform(170,255)) if k==0 else int(r.uniform(90,170)); t=max(2,int(ww*r.uniform(.8,1.15))); s.d.line([a,b],fill=v,width=t); s.d.ellipse((b[0]-t/2,b[1]-t/2,b[0]+t/2,b[1]+t/2),fill=v)
    def arc(s,cx,cy,rad,a0,a1,w=13,wob=5,passes=2):
        ph=s.r.uniform(0,6); n=max(6,int(abs(a1-a0)/360*rad/12)); s.line([(cx+(rad+wob*math.sin(ph+i/n*9))*math.cos(math.radians(a0+(a1-a0)*i/n)),cy-(rad+wob*math.sin(ph+i/n*9))*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)],w,passes)
    def glyph(s,cx,cy,h,rot,w=9):
        """A letter of the invented alphabet: a stem and a few things hung on it."""
        r=s.r; c,sn=math.cos(math.radians(rot)),math.sin(math.radians(rot)); P=lambda x,y:(cx+(x*c-y*sn)*h,cy+(x*sn+y*c)*h)
        lean=r.uniform(-.12,.12); s.line([P(-lean,-.5),P(lean,.5)],w)
        for part in r.sample(("bar","hook","fork","ring","chevron","tick","dots","loop"),r.choice((1,2,2,3))):
            y=r.uniform(-.38,.38); side=r.choice((-1,1))
            if part=="bar": s.line([P(-.28,y+r.uniform(-.06,.06)),P(.28,y+r.uniform(-.06,.06))],w)
            if part=="hook": s.line([P(0,y),P(side*.22,y-.04),P(side*.30,y+.10),P(side*.18,y+.19),P(side*.10,y+.12)],w)
            if part=="fork": s.line([P(-.24,-.52),P(0,-.28),P(.24,-.52)],w)
            if part=="ring": s.line([P(.12*math.cos(t/9*6.5),.58+.12*math.sin(t/9*6.5)) for t in range(10)],w,1)
            if part=="chevron": s.line([P(-side*.04,y-.16),P(side*.27,y),P(-side*.04,y+.16)],w)
            if part=="tick": s.line([P(0,y),P(side*.26,y-side*.16)],w)
            if part=="dots": [s.line([P(side*.2,y+d),P(side*.2+.02,y+d+.02)],int(w*1.6),1) for d in(-.07,.09)]
            if part=="loop": s.line([P(0,y),P(side*.2,y-.14),P(side*.28,y+.02),P(side*.16,y+.1),P(-side*.05,y)],w)
    def mask(s,seed,dust=.16,wear=1.0):
        a=np.asarray(s.im.filter(ImageFilter.GaussianBlur(1.1)),float)/255
        rough=np.asarray(Image.fromarray((pore*255).astype("uint8")).resize((S,S),Image.LANCZOS),float)/255; rough=(rough-rough.mean())/rough.std()
        grain=noise(S,.35,seed+1,lo=200); soft=noise(S,1.7,seed+2,hi=60)
        a=a*np.clip(.86+.28*rough+.24*grain,0,1.15)*(1-st(1.1,2.3,-rough*.8+grain*.7)*.8)
        a*=1-st(.5,1.9,soft)*.5*wear                                   # scuffed patches where feet have been
        halo=np.asarray(Image.fromarray((np.clip(a,0,1)*255).astype("uint8")).filter(ImageFilter.GaussianBlur(11)),float)/255
        return np.clip(a*.96+halo*dust*np.clip(1+.5*grain,0,2),0,.97)
ADDED={}
def put(name,rgb,al,size,smooth=.05):
    rgb=np.clip(rgb*np.ones(al.shape+(3,)),0,1); Image.fromarray((np.dstack([rgb,np.clip(al,0,1)])*255+.5).astype("uint8"),"RGBA").resize((size,size),Image.LANCZOS).save(f"{TEX}/{name}.png",optimize=True)
    ADDED[name]=dict(tex=name,meters=1,metal=0,color=[1,1,1],smooth=smooth,cut="blend")
WHITE=np.array((.74,.72,.66))[None,None,:]
def circle():
    k=Stick(5); r=k.r; m=S/2; out=.478*S; inn=.40*S
    for rad,w in((out,15),(inn,13)): k.arc(m,m,rad,r.uniform(0,40),r.uniform(372,400),w,7)
    k.arc(m,m,out-34,200,338,6,9,1)                                     # a first try that was drawn over
    P=[(m+inn*math.cos(math.radians(-90+72*i)),m-inn*math.sin(math.radians(-90+72*i))) for i in range(5)]   # one point toward the stairs
    for i in range(5): k.line([P[i],P[(i+2)%5]],14)
    k.arc(m,m,.155*S,20,395,9,5)
    n=31
    for i in range(n):
        a=i/n*360+r.uniform(-2,2); rad=(out-34+inn)/2+14; k.glyph(m+rad*math.cos(math.radians(a)),m-rad*math.sin(math.radians(a)),r.uniform(94,112),90-a,9)
    for i in range(5):                                                  # a letter in each of the star's arms, and small marks between
        a=math.radians(-90+72*i); k.glyph(m+inn*.70*math.cos(a),m-inn*.70*math.sin(a),104,90-(-90+72*i),9)
        b=a+math.radians(36); k.glyph(m+inn*.74*math.cos(b),m-inn*.74*math.sin(b),66,r.uniform(-30,30),7)
    al=k.mask(11)
    # The ring is broken on the east side: something was dragged out across it, or walked out.
    y,x=np.mgrid[0:S,0:S]; u=(x-m)/S; v=(m-y)/S; ang=np.degrees(np.arctan2(v,u)); rad=np.hypot(u,v)
    wob=noise(S,1.6,21,hi=90); gap=st(20,9,np.abs(ang-8+3.5*wob))*st(.29,.34,rad+.012*wob)
    # Four fingers went through it: each track clears the chalk it crosses and carries some of it on outward.
    hand=Image.new("L",(S,S)); d=ImageDraw.Draw(hand)
    for j,(off,r0,r1,w) in enumerate(((-7.6,.340,.458,24),(-2.9,.312,.488,30),(1.9,.316,.498,28),(6.9,.350,.468,22))):
        pts=[]
        for i in range(40):
            t=i/39; q=(r0+(r1-r0)*t)*S; a=math.radians(8+off*(1-.35*t)+2.6*math.sin(t*2.4+j*.4)); pts.append((m+q*math.cos(a)+r.gauss(0,1.5),m-q*math.sin(a)+r.gauss(0,1.5)))
        for i in range(39): d.line([pts[i],pts[i+1]],fill=255,width=max(6,int(w*(1-.45*(i/39)**3))))
    hand=np.asarray(hand.filter(ImageFilter.GaussianBlur(3.5)),float)/255; edge=np.asarray(Image.fromarray((hand*255).astype("uint8")).filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(4)),float)/255
    grit=np.clip(.5+.45*noise(S,.4,22,lo=120),0,1); push=st(.37,.43,rad)
    al=al*(1-hand*.9); smear=push*(hand*.07+np.clip(edge-hand,0,1)*.6)*(.35+.65*grit)
    al=np.clip(al*(1-gap*.97)+smear,0,.97)
    al*=st(.4995,.47,np.maximum(np.abs(u),np.abs(v)))
    put("dc_chalk_circle",WHITE,al,1024)
def sigil(i):
    k=Stick(40+i); r=k.r; m=S/2
    if i==0:      # a ring cut through by a stem that forks at both ends, letters down each side
        k.arc(m,m*.92,S*.22,100,455,26,9); k.line([(m,S*.12),(m+20,S*.88)],30); k.line([(m-170,S*.09),(m,S*.22),(m+170,S*.09)],26); k.line([(m-150,S*.90),(m+14,S*.76),(m+180,S*.89)],26); k.line([(m-S*.22,m*.92),(m+S*.22,m*.92)],22)
        for s in(-1,1): [k.glyph(m+s*S*.34,S*(.28+.17*j),190,r.uniform(-8,8),17) for j in range(3)]
    if i==1:      # a triangle standing on its point with a hooked bar over it
        k.line([(S*.2,S*.32),(S*.8,S*.30),(S*.5,S*.84),(S*.2,S*.32)],28); k.line([(S*.12,S*.2),(S*.88,S*.18),(S*.86,S*.29),(S*.79,S*.27)],26); k.arc(m,S*.48,S*.09,0,380,22,5); k.glyph(m,S*.48,150,0,16); [k.line([(S*x,S*.9),(S*x+12,S*.97)],20) for x in(.38,.46,.54,.62)]
    if i==2:      # lines of writing
        for row in range(5):
            x=S*.09+r.uniform(0,90)
            while x<S*.9: k.glyph(x,S*(.14+.18*row)+r.uniform(-14,14),r.uniform(190,240),r.uniform(-7,7),17); x+=r.uniform(145,200)
    if i==3:      # one big mark, not in chalk
        k.line([(S*.5,S*.1),(S*.47,S*.86)],58); k.arc(S*.5,S*.34,S*.2,200,520,46,16); k.line([(S*.2,S*.66),(S*.8,S*.58)],50); k.line([(S*.26,S*.84),(S*.5,S*.62),(S*.76,S*.86)],42)
    al=k.mask(60+i,dust=.12,wear=.8); y,x=np.mgrid[0:S,0:S]/S
    al*=st(.5,.47,np.maximum(np.abs(x-.5),np.abs(y-.5)))
    if i==3:
        runs=Image.new("L",(S,S)); d=ImageDraw.Draw(runs)
        for px,py,n in((.47,.84,260),(.21,.665,190),(.70,.59,330),(.5,.54,150),(.745,.85,110)): d.line([(px*S,py*S),(px*S+r.uniform(-9,9),py*S+n)],fill=225,width=13); d.ellipse((px*S-11,py*S+n-6,px*S+11,py*S+n+18),fill=235)
        al=np.clip(al*1.15+np.asarray(runs.filter(ImageFilter.GaussianBlur(3)),float)/255*.75,0,.95)
        put("dc_sigil3",np.array((.075,.018,.012))[None,None,:]*(1+.25*noise(S,1.4,70))[...,None],al,512,.22)
    else: put(f"dc_sigil{i}",WHITE,al,512)
if __name__=="__main__":
    circle(); [sigil(i) for i in range(4)]
    p=RES+"/materials.json"; j=json.load(open(p)); j.update(ADDED); json.dump(j,open(p,"w"),separators=(",",":"))
    print(len(ADDED),"pictures")
