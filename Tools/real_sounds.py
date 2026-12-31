# Cuts the game's sounds from real CC0 recordings (OpenGameArt, mirrored on GitHub). PHASMO_SRC=<folder with the opengameart-sound-effect-* repos>.
# Every source and its page is written to Assets/Resources/Audio/SOURCES.txt. The say_* ghost box words are not covered here.
import os, subprocess, glob, wave, numpy as np
SRC=os.environ.get("PHASMO_SRC","/home/claude/src/z"); OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"../Assets/Resources/Audio"); R=44100; credits={}
def get(pack,folder,name,used=None):
    repo=f"{SRC}/opengameart-sound-effect-{pack}"; ls=subprocess.run(["git","-C",repo,"ls-tree","-r","-z","HEAD","--name-only",folder],capture_output=True,text=True).stdout.split("\0"); p=next(f for f in ls if f.endswith("/"+name)); 
    if not os.path.exists(f"{repo}/{p}"): subprocess.run(["git","-C",repo,"checkout","-q","HEAD","--",p],check=True)
    a=np.frombuffer(subprocess.run(["ffmpeg","-v","error","-i",f"{repo}/{p}","-ac","1","-ar",str(R),"-f","f32le","-"],capture_output=True,check=True).stdout,np.float32).astype(float); assert len(a),p; get.last=(folder,name); return a
def speed(a,k): n=int(len(a)/k); return np.interp(np.arange(n)*k,np.arange(len(a)),a)
def low(a,f): F=np.fft.rfft(a); q=np.fft.rfftfreq(len(a),1/R); return np.fft.irfft(F/(1+(q/f)**4)**.5,len(a))
def high(a,f): F=np.fft.rfft(a); q=np.fft.rfftfreq(len(a),1/R); return np.fft.irfft(F*(q/f)**2/np.sqrt(1+(q/f)**4),len(a))
def trim(a,db=-38): e=np.abs(a); e=np.convolve(e,np.ones(441)/441,"same"); i=np.nonzero(e>e.max()*10**(db/20))[0]; return a[max(0,i[0]-300):i[-1]+2000]
def hits(a,gap=.22,db=-14):
    """Splits a recording of repeated steps into single ones."""
    e=np.convolve(np.abs(a),np.ones(600)/600,"same"); t=e.max()*10**(db/20); o=[]; last=-R
    for i in np.nonzero((e[1:]>t)&(e[:-1]<=t))[0]:
        if i-last>gap*R: o.append(max(0,i-500)); last=i
    return o
def loop(a,x=1.2): n=int(x*R); n=min(n,len(a)//3); w=np.linspace(0,1,n); b=a[:-n].copy(); b[:n]=b[:n]*np.sqrt(w)+a[-n:]*np.sqrt(1-w); return b
def save(name,a,peak=.9,rms=None,fade=.01,cut=None,looped=False):
    if cut: a=a[:int(cut*R)]
    a=np.array(a,float); a-=a.mean()
    if rms: a*=rms/max(1e-6,np.sqrt((a**2).mean()))
    m=np.abs(a).max(); a=a*(peak/m) if not rms or m>peak else a
    if not looped: n=min(int(fade*R),len(a)//4); k=min(int(.25*R),len(a)//3); a[:60]*=np.linspace(0,1,60); a[-k:]*=np.linspace(1,0,k)**1.5
    w=wave.open(f"{OUT}/{name}.wav","wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((np.clip(a,-1,1)*32767).astype("<i2").tobytes()); w.close(); credits[name]=get.last
G=get
s=G(10,"steps-in-wood-floor","steps in wood floor.wav"); h=hits(s); print("steps",len(h))
for i in range(5): j=h[(i*max(1,len(h)//5))%len(h)]; save(f"step{i}",trim(s[j:j+int(.42*R)]),.8)
for i,f in enumerate(("wood01.ogg","wood02.ogg","wood03.ogg","stone01.ogg")): a=G(11,"different-steps-on-wood-stone-leaves-gravel-and-mud",f); q=hits(a) or [0]; save(f"ghoststep{i}",low(speed(a[q[0]:q[0]+int(.5*R)],.62),2600),.95)
save("creak",trim(G(3,"creaky-door-hinge-spooky","creaky_door_hinge.wav")),.8,cut=2.8); d=G(12,"door-open-door-close-set","qubodup-DoorClose01.flac"); save("latch",trim(d),.6,cut=.9); d=G(12,"door-open-door-close-set","qubodup-DoorClose04.flac"); save("slam",low(speed(trim(d),.78),7000),.98,cut=2.2)
save("switch",trim(G(3,"light-switch-turn-on-and-off-sfx-0","light_switch_turn_on.mp3")),.6,cut=.5); save("breaker",trim(G(10,"sfx-circuit-breaker","switch off.wav")),.95,cut=2)
k=trim(G(9,"saw-or-wood-impact","saw_-_starninjas_0.ogg"))[:int(.45*R)]; k=low(speed(k,.7),1500); o=np.zeros(int(2.2*R)); [o.__setitem__(slice(p,p+len(k)),o[p:p+len(k)]+k*v) for p,v in((0,.9),(int(.42*R),1),(int(.80*R),.85)) if p+len(k)<=len(o)]; save("knock",o,.9)
save("thud",speed(trim(G(10,"75-cc0-breaking-falling-hit-sfx","bfh1_falling_03.ogg")),.8),.95,cut=1.5); save("crash",trim(G(11,"glass-break","glass_breaking.wav")),.9,cut=2.2)
save("tap",trim(G(9,"waterflow-sound","waterflow.mp3")),.6,cut=4.5,rms=.1); save("static",loop(G(8,"radio-noise-1","radio_noise_loop.wav")[:R*9]),.7,rms=.12,looped=True)
b=trim(G(11,"beep-tone-sound-sfx","beep.wav"))
for i in range(5): save(f"beep{i+1}",speed(b,.85+.13*i),.5,cut=.14)
save("wind",loop(G(3,"windy-ambient-noise","windy_ambiance_0.ogg")[:R*24]),.8,rms=.1,looped=True); save("crickets",loop(G(11,"cricket-sounds","cricketsounds090613.wav")[:R*20]),.7,rms=.07,looped=True); save("house",loop(G(8,"ambient-horror","ambient_horror.wav")[:R*30]),.7,rms=.09,looped=True); save("hunt",loop(G(4,"low-rumbling","low-rumbling-176033.mp3")[:R*20]),.9,rms=.16,looped=True)
save("heart",trim(G(12,"heartbeat-single-sound","heartbeat.mp3_.flac")),.95,cut=1.0); save("breath",loop(G(8,"horror-breathing","horrorbreathing.ogg")[:R*9],.4),.85,rms=.12,looped=True)
save("scream",trim(G(11,"horror-scream1","scream_horror1_0.mp3")),.98,cut=3.6); save("kill",trim(G(3,"jumpscare-sound","jumpscare.wav")),1,cut=3.4); save("cry",speed(trim(G(11,"ghost-monster-voice-moaning-growling","qubodup-GhostMoan03.wav")),.9),.8,cut=7); save("hum",G(8,"ghostly-humming","ghostly_humming.ogg"),.7,cut=9)
save("sting",trim(G(4,"mystery-sting","mystery_sting.ogg")),.85,cut=6); save("riser",trim(G(11,"horror-sfx","horror_effect1.wav")),.85,cut=3.2); save("match",trim(G(12,"zippo-click-sound","zipclick.flac")),.7,cut=1); save("blow",speed(trim(G(12,"short-wind-sound","short wind sound.wav")),1.3),.6,cut=.9)
save("salt",trim(G(11,"adding-salt","adding_salt_01.ogg")),.6,cut=1.2); save("scribble",trim(G(9,"pencil-sounds","pencil_write.flac")),.8,cut=2.4); save("engine",trim(G(10,"car-engine-start-01","generic_car_startengine.wav")),.8,cut=4); save("tick",trim(G(11,"clock-tick-0","Timetick.ogg")),.7,cut=.25); save("page",trim(G(9,"10-book-page-flips","book_flip.3.ogg")),.6,cut=.8); save("pickup",trim(G(9,"various-paper-sound-effects","paper_sound_-_2.mp3")),.5,cut=.45); save("gong",speed(trim(G(10,"pleasing-bell-sound-effect","pleasing-bell.wav")),.42),.8,cut=6)
for i,(p,d,f) in enumerate(((9,"voices-of-madness","a2-scared.ogg"),(9,"voices-of-madness","b1-menacing.ogg"),(8,"answer-me-0","answer_me_1.ogg"),(11,"i-see-you-voice","i_see_you_voice_0.mp3"),(9,"voices-of-madness","b4-scared.ogg"),(12,"ghost-breath","ghostbreath.flac"))): save(f"whisper{i}",high(trim(G(p,d,f)),260),.75,cut=3.6)
# ---- the ground underfoot. step0-4 above are indoor boards; these are everything else.
def step(name,a,pitch=1,lp=None,hp=None,rms=.11):
    a=speed(trim(a,-30),pitch)
    if lp: a=low(a,lp)
    if hp: a=high(a,hp)
    save(name,a,.8,rms=rms,cut=.38)
STEPS="different-steps-on-wood-stone-leaves-gravel-and-mud"; FAN="fantozzis-footsteps-grasssand-stone"
for i,(f,k) in enumerate((("wood01",.95),("wood03",.9),("wood02",.92),("wood01",1.07),("wood03",1.05))): step(f"step_porch{i}",G(11,STEPS,f+".ogg"),k,lp=5200)
g=G(11,STEPS,"gravel.ogg"); q=hits(g,.12,-18) or [0]
for i,k in enumerate((1,.92,1.08,.86,1.14)): j=q[i%len(q)]; step(f"step_gravel{i}",g[j:j+int(.3*R)],k,rms=.09)
for i,(f,k) in enumerate((("leaves01",.95),("leaves02",1),("leaves01",1.12),("leaves02",.86),("leaves01",.8))):
    a=speed(trim(G(11,STEPS,f+".ogg"),-30),k); b=low(trim(G(11,FAN,f"Fantozzi-Sand{'LR'[i%2]}{1+i%3}.flac"),-30),900); n=max(len(a),len(b)); o=np.zeros(n); o[:len(a)]+=a/np.abs(a).max(); o[:len(b)]+=.55*b/np.abs(b).max(); G(11,STEPS,f+".ogg"); step(f"step_grass{i}",o,lp=6000,rms=.075)
for i,f in enumerate(("L1","R1","L2","R2","L3")): step(f"step_dirt{i}",G(11,FAN,f"Fantozzi-Sand{f}.flac"),.9,lp=3800,rms=.09)
for i,f in enumerate(("L1","R1","L2","R2","L3")): step(f"step_concrete{i}",G(11,FAN,f"Fantozzi-Stone{f}.flac"),.88,lp=4500,rms=.09)
for i,f in enumerate(("R3","L3","R2","L1","R1")): step(f"step_tile{i}",G(11,FAN,f"Fantozzi-Stone{f}.flac"),1.16,hp=220,rms=.085)
# ---- the place itself (amb_ sounds are background: they duck under everything and the ghost never uses them)
save("amb_fridge",loop(G(8,"fridge-loop-1","amb_fridge_loop_1.wav"),.6),.7,rms=.08,looped=True)
save("amb_drip",loop(G(12,"dripping-water-loop","atmosbasement.mp3_.flac"),.8),.85,rms=.04,looped=True)
save("amb_buzz",loop(G(9,"electric-buzz","buzz_0.ogg"),.12),.7,rms=.07,looped=True)
save("amb_embers",loop(G(9,"fireplace-sound-loop","fire.wav")[:R*16]),.8,rms=.05,looped=True)
save("amb_draught",loop(high(G(12,"wind1","wind1.wav")[R*4:R*20],180)),.8,rms=.07,looped=True)
def part(a,i,sec):
    """The i-th loud moment of a longer recording."""
    e=np.convolve(a*a,np.ones(R//4)/(R//4),"same"); n=int(sec*R); got=[]
    for j in np.argsort(e)[::-1]:
        if all(abs(j-k)>n for k in got): got.append(j)
        if len(got)>i: break
    j=max(0,got[-1]-n//3); return a[j:j+n]
c=G(9,"tree-creaking","tree_creak.flac")
for i in range(2): save(f"amb_creak{i}",part(c,i,1.6),.7,fade=.08)
for i in range(2): save(f"amb_settle{i}",low(speed(part(c,i,1.5),.62+.06*i),1400),.7,fade=.1)
for i in range(2): save(f"amb_rattle{i}",trim(G(12,"wood-wobbling-rattling",f"qubodup-wobble{i+1}.wav")),.7)
for i,f in enumerate(("winch - Marker #9.wav","winch - Marker #8.wav")): save(f"amb_chain{i}",G(11,"chain-winch-sounds",f),.5,cut=1.4,fade=.05)
save("amb_rat0",trim(G(11,"squeaky-rat","qubodupSqueakyRatPain.flac")),.6); save("amb_rat1",trim(G(11,"mouse-imitation","mouse-2.wav")),.6)
save("amb_crow",trim(G(10,"crow-caw","crow_caw.wav")),.7); save("amb_crows",G(11,"crows-singing","Crows.ogg"),.7,cut=6,fade=.3)
save("amb_dog",low(trim(G(11,"dog-barking-mono","dog_barking_mono.wav")),1800),.7)
for i in range(2): save(f"amb_bat{i}",trim(G(9,"bat-screeches",f"bat_0{i+1}.flac")),.55)
court = "".join(l for l in open(f"{OUT}/SOURCES.txt") if l.startswith("court_")) if os.path.exists(f"{OUT}/SOURCES.txt") else ""   # from Tools/court_sounds.py
open(f"{OUT}/SOURCES.txt","w").write("Real recordings, all CC0, from OpenGameArt.org (page name, file):\n"+"".join(f"{k}: https://opengameart.org/content/{v[0]} ({v[1]})\n" for k,v in sorted(credits.items()))+court); print(len(credits),"sounds")
