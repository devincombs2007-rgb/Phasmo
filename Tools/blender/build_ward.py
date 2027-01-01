# Builds the East Ward's models and materials. usage: python3 build_ward.py [names...]   (none = everything)
# Needs PHASMO_SRC like assets.py does; the converted files are in the project, so the game build never needs this.
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from ward import *
ONLY=sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else sys.argv[1:]
make_ward.write(); materials(); M=RES+"/Models"; tot=0
for n,f in (("ward_shell",shell),("ward_outside",outside),("ward_grass",grass),("ward_dressing",dressing),*FURN.items()):
    if ONLY and n not in ONLY: continue
    reset(); o=f().obj(); sharp(o); v,t=export(f"{M}/{n}.bytes",o); tot+=t; print("MODEL",n,t,[round(q,2) for q in o.dimensions],flush=True)
commit(); print("MODEL total triangles",tot)
