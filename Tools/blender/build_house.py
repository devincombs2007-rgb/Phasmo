import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from kit import *; import house,props,real,farm,hand,clutter,gear,cellar
ONLY=sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else sys.argv[1:]      # names to rebuild; none = everything
M=RES+"/Models"; os.makedirs(M,exist_ok=True); tot=0
def save(n,part):
    global tot
    if ONLY and n not in ONLY: return 0
    reset(); o=part().obj(); sharp(o); v,t=export(f"{M}/{n}.bytes",o); tot+=t; return t
for n,f in (("shell",house.shell),("outside",house.outside),("van",farm.van),("farm",farm.farm),("corn",farm.corn),("scarecrow",farm.scarecrow),("door",house.door),("dressing",house.dressing),("grass",house.grass),*cellar.ALL.items(),*clutter.ALL.items(),*gear.ALL.items()): print(n,save(n,f))
for g in(real.FURN,real.GEAR,props.CUPS):
    for n,f in g.items(): print(n,save(n,f),end="; ")
if not ONLY or "fphand" in ONLY: reset(); o=hand.fphand(); v,t=export(f"{M}/fphand.bytes",o); print("fphand",t); tot+=t
for i,who in enumerate(("hunter2","hunter3","hunter4")):   # the same hand for the other people you can play
    if not ONLY or "fphand" in ONLY: reset(); o=hand.fphand(who); v,t=export(f"{M}/fphand{i+2}.bytes",o); print(f"fphand{i+2}",t); tot+=t
print("\ntriangles",tot)

real.commit()
