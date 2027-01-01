# Every sound is made here: synthesised effects plus ghost voices pushed through a dying radio.
import numpy as np, os, subprocess, sys
from scipy.signal import butter,sosfilt,fftconvolve,resample_poly
from scipy.io import wavfile
SR=44100; HERE=os.path.dirname(os.path.abspath(__file__)); OUT=HERE+"/../Assets/Resources/Audio"; os.makedirs(OUT,exist_ok=True); R=np.random.default_rng(13)
t=lambda s:np.arange(int(s*SR))/SR; wn=lambda s:R.standard_normal(int(s*SR))
def bp(x,lo,hi,o=2): return sosfilt(butter(o,[lo,min(hi,SR/2-200)],"band",fs=SR,output="sos"),x)
def lp(x,f,o=2): return sosfilt(butter(o,f,"low",fs=SR,output="sos"),x)
def hp(x,f,o=2): return sosfilt(butter(o,f,"high",fs=SR,output="sos"),x)
def verb(x,s=1.6,wet=.35,f=3500): n=int(s*SR); ir=lp(R.standard_normal(n),f)*np.exp(-np.arange(n)/SR*6/s); ir/=np.sqrt((ir**2).sum()); y=fftconvolve(np.pad(x,(0,n)),ir)[:len(x)+n]; return np.pad(x,(0,n))*(1-wet)+y*wet
def save(n,x,peak=.85,loop=False):
    x=np.asarray(x,float); x-=x.mean()
    if loop: k=int(.5*SR); f=np.linspace(0,1,k); x[:k]=x[:k]*np.sqrt(f)+x[-k:]*np.sqrt(1-f); x=x[:-k]
    else: k=min(len(x)//8,int(.02*SR)); x[-k:]*=np.linspace(1,0,k)
    x=x/np.abs(x).max()*peak; wavfile.write(f"{OUT}/{n}.wav",SR,(x*32767).astype(np.int16))
def hit(s,f,d,nz=.4,lo=80,hi=2500): q=t(s); return sum(np.sin(2*np.pi*a*q+i)*np.exp(-q*d*(1+i*.4))/(1+i*.5) for i,a in enumerate(f))+nz*bp(wn(s),lo,hi)*np.exp(-q*d*2.5)
def slow(n,s): k=max(2,int(s*n)+2); return np.interp(np.arange(int(s*SR)),np.linspace(0,s*SR,k),R.standard_normal(k))
for i in range(5): save(f"step{i}",lp(hit(.32,[62+7*i,118+9*i,205],26,.9,60,900+90*i),1500)+(0 if i%2 else .12*np.r_[np.zeros(int(.09*SR)),bp(wn(.23),500,1500)*np.exp(-t(.23)*22)][:int(.32*SR)]),.6)
for i in range(4): save(f"ghoststep{i}",verb(lp(hit(.4,[41+4*i,77,130],15,1.2,40,500),700),.7,.3),.95)
q=t(1.6); f=170+70*np.sin(q*5)+30*slow(9,1.6); save("creak",verb(bp(np.sign(np.sin(2*np.pi*np.cumsum(f/9)/SR))*np.abs(np.sin(2*np.pi*np.cumsum(f)/SR)),260,2300)*np.sin(np.pi*q/1.6)**.7*(.5+.5*np.abs(slow(14,1.6))),1,.25),.55)
save("slam",verb(hit(.7,[48,83,131,260],11,2.5,40,3500),1.6,.3),1); save("latch",hit(.13,[1400,2300,900],60,1.5,600,6000),.45); save("switch",hit(.06,[2300,3800],120,2,1500,8000),.5); save("breaker",verb(hit(.5,[70,140,900],22,2.5,60,5000),1.2,.3),.9)
kn=np.zeros(int(1.5*SR)); [kn.__setitem__(slice(int(a*SR),int(a*SR)+int(.25*SR)),kn[int(a*SR):int(a*SR)+int(.25*SR)]+b*hit(.25,[95,190,310,520],28,1,80,1500)) for a,b in((0,.8),(.36,.9),(.70,1))]; save("knock",verb(kn,1.4,.3),.95)
save("thud",verb(hit(.5,[58,101,170],16,1.6,50,1200),1,.25),.8); save("crash",verb(bp(wn(1.1),900,9000)*np.exp(-t(1.1)*7)*(1+slow(60,1.1)*.6)+hit(1.1,[2100,3300,4700,6100],9,.2),1,.2),.75)
save("tap",bp(wn(5),700,7000)*(1+.2*slow(30,5)),.35,True); save("static",(bp(wn(6),350,4200)*(1+.45*slow(25,6))+.6*bp(wn(6),900,1500)*(slow(7,6)>.6)),.5,True)
q=t(.09); [save(f"beep{i+1}",np.sin(2*np.pi*(620+230*i)*q)*np.minimum(1,(.09-q)*90)*np.minimum(1,q*400)+.25*np.sin(2*np.pi*3*(620+230*i)*q),.4) for i in range(5)]
S=9; q=t(S); w=bp(wn(S),90,700)*(1+.55*np.clip(slow(1.2,S),-1,1.6)); save("wind",w+.25*bp(wn(S),500,900,3)*np.clip(slow(1,S),0,2),.5,True)
cr=np.zeros(len(q)); 
for k in range(5): f0=3600+260*k+R.uniform(-60,60); rate=R.uniform(1.4,2.4); cr+=np.sin(2*np.pi*f0*q)*(np.sin(2*np.pi*rate*q+k)>.1)*np.clip(np.sin(2*np.pi*31*q+k),0,1)*R.uniform(.3,1)
save("crickets",cr,.22,True); S=12; q=t(S); save("house",.9*lp(wn(S),110)+.13*np.sin(2*np.pi*49*q)+.10*np.sin(2*np.pi*51.7*q)+.05*bp(wn(S),200,380,3)*np.clip(slow(1,S),0,2),.45,True)
S=8; q=t(S); dr=sum(np.sin(2*np.pi*f*q+3*np.sin(2*np.pi*r*q))/(1+i*.3) for i,(f,r) in enumerate(((36.7,.11),(38.9,.17),(55,.07),(58.3,.23),(110.5,.13),(116.5,.19)))); save("hunt",np.tanh(dr*.7)*(1+.3*np.sin(2*np.pi*1.7*q))+.6*bp(wn(S),60,240)+.05*bp(wn(S),2500,5200)*(1+np.sin(2*np.pi*8*q)),.8,True)
hb=np.zeros(int(1.0*SR)); 
for a,g in((0,1),(.28,.7)): z=t(.22); k=int(a*SR); hb[k:k+len(z)]+=g*np.sin(2*np.pi*(58-55*z)*z)*np.exp(-z*19)*np.minimum(1,z*160)
save("heart",hb,.95); S=2.6; q=t(S); save("breath",(bp(wn(S),420,2600)*np.exp(-((q-.6)/.34)**2)+.75*bp(wn(S),240,1500)*np.exp(-((q-1.75)/.42)**2))*(1+.35*np.sin(2*np.pi*27*q)),.6)
def formant(src,fs,bw=.12): return sum(g*bp(src,f*(1-bw),f*(1+bw)) for f,g in fs)
def scream(S,f0,f1,rough): q=t(S); f=f0+(f1-f0)*np.minimum(1,q*3)+42*slow(18,S)+22*np.sin(2*np.pi*(6+q)*q); ph=2*np.pi*np.cumsum(f)/SR; s=(((ph/np.pi)%2)-1)+.6*(((ph*1.043/np.pi)%2)-1)+.8*(((ph*.5/np.pi)%2)-1)+rough*wn(S); return np.tanh(formant(s,((950,1.4),(1750,1.2),(2900,1),(4200,.6)))*3)*np.minimum(1,q*28)*np.minimum(1,(S-q)*4)
save("scream",verb(scream(1.9,520,1150,.8),1.8,.28),1); save("kill",verb(np.r_[scream(1.1,380,1500,1.2),scream(.7,900,300,1.5)],1.4,.2),1)
S=4.2; q=t(S); f=330+55*np.sin(2*np.pi*.42*q-1.2)+7*np.sin(2*np.pi*5.4*q); ph=2*np.pi*np.cumsum(f)/SR; save("cry",verb(formant(((ph/np.pi)%2)-1+.35*wn(S),((620,1),(1080,.7),(2700,.25)))*np.clip(np.sin(2*np.pi*.95*q),0,1)**.6*np.minimum(1,(S-q)),2.6,.6),.7)
hu=np.zeros(int(6*SR)); 
for i,(n,l) in enumerate(((0,.75),(-3,.7),(2,.75),(0,1.1),(-3,.7),(-5,1.6))): z=t(l); k=int(sum((.75,.7,.75,1.1,.7,1.6)[:i])*SR); fr=294*2**(n/12)*(1+.006*np.sin(2*np.pi*5*z)); hu[k:k+len(z)]+=(np.sin(2*np.pi*fr*z)+.3*np.sin(4*np.pi*fr*z)+.05*bp(wn(l),300,1200))*np.sin(np.pi*z/l)**.5
save("hum",verb(hu,2.4,.5),.55); S=3; q=t(S); save("sting",verb(np.tanh(sum(np.sin(2*np.pi*f*q*(1-.012*q)) for f in(146,155,207,219,311,329,466,494))*.5)*np.exp(-q*1.2)*np.minimum(1,q*90)+hit(3,[34,51],2,.8,30,200),2.4,.35),.9)
S=2.8; q=t(S); save("riser",(bp(wn(S),200,3800)*(q/S)**3+.7*np.sin(2*np.pi*np.cumsum(60+240*(q/S)**2)/SR)*(q/S)**2)*np.minimum(1,(S-q)*60),.7); save("match",bp(wn(.9),1400,9000)*np.exp(-t(.9)*4.5)*np.minimum(1,t(.9)*30),.45); save("blow",bp(wn(.6),200,1600)*np.sin(np.pi*t(.6)/.6)**2,.5); save("salt",hp(wn(.6),4200)*np.sin(np.pi*t(.6)/.6)*(1+.5*slow(60,.6)),.3); save("scribble",bp(wn(1.6),1800,6500)*np.clip(np.sin(2*np.pi*6.5*t(1.6)+slow(5,1.6)*2),0,1)*np.minimum(1,(1.6-t(1.6))*6),.4); save("engine",np.tanh(sum(np.sin(2*np.pi*31*k*t(4)+k)/k for k in range(1,9)))+.3*lp(wn(4),300),.5,True); save("tick",hit(.05,[1900,2900],150,1,900,5000),.3); save("page",bp(wn(.35),900,7000)*np.sin(np.pi*t(.35)/.35)**1.5*(1+.4*slow(40,.35)),.3); save("pickup",hit(.12,[300,520],45,1,200,2500),.35); save("gong",verb(hit(4,[98,207,311,468,633],1.1,.2),2,.3),.7)
# ---- voices ----
words=[w.strip() for w in open(HERE+"/reply_words.txt") if w.strip() and not os.path.exists(f"{OUT}/say_m_{w.strip()}.wav")]   # a recorded voice (Tools/voice) is never overwritten by this synth one
def speak(text,pitch,speed,voice): p="/tmp/v.wav"; subprocess.run(["espeak-ng","-v",voice,"-p",str(pitch),"-s",str(speed),"-g","4","-w",p,text],check=True); r,x=wavfile.read(p); x=x.astype(float)/32768; return resample_poly(x,SR,r)
def low(x,k): return np.interp(np.arange(0,len(x),k),np.arange(len(x)),x)
for w in words:
    for g,(p,v,k) in dict(m=(4,"en-us+m3",.80),f=(32,"en-us+f4",.86)).items():
        x=speak(w.replace("_"," "),p,92,v); x=low(x,k); x=x/np.abs(x).max(); n=len(x); wh=bp(R.standard_normal(n),900,5200)*np.convolve(np.abs(x),np.ones(700)/700,"same")*3.2; y=np.tanh((bp(x,320,3000)*2.2+.5*bp(low(np.pad(x,(0,n)),1.0)[:n],180,900)+wh*.55)*1.8); gate=(np.repeat(R.random(n//900+1),900)[:n]>.06); pre=int(.22*SR); y=np.r_[np.zeros(pre),y*gate,np.zeros(int(.25*SR))]; st=bp(R.standard_normal(len(y)),350,4200); y=y+st*.16*(1+.8*(R.random(len(y)//2000+1).repeat(2000)[:len(y)]>.8)); save(f"say_{g}_{w}",y,.8)
for i,s in enumerate(("come here","behind you","you are alone","they left you","look at me","do not turn around")):
    x=low(speak(s,20,105,"en-us+f5"),.92); n=len(x); e=np.convolve(np.abs(x),np.ones(260)/260,"same"); sp=np.fft.rfft(x); wh=np.fft.irfft(np.abs(sp)*np.exp(2j*np.pi*R.random(len(sp))),n); y=bp(R.standard_normal(n),600,7000)*e/e.max(); f=fftconvolve(R.standard_normal(n),x[max(0,n//3-600):n//3+600],"same"); f=f/np.abs(f).max()*(e/e.max()); save(f"whisper{i}",verb(hp(y*.6+f,350),.6,.2),.6)
print(len(os.listdir(OUT)),"sounds")
