import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from kit import *; import house,props
M=RES+"/Models"; os.makedirs(M,exist_ok=True); tot=0
def save(n,part):
    global tot; reset(); o=part().obj(); sharp(o); v,t=export(f"{M}/{n}.bytes",o); tot+=t; return t
for n,f in (("shell",house.shell),("outside",house.outside),("van",house.van),("door",house.door)): print(n,save(n,f))
for g in(props.FURN,props.GEAR,props.CUPS):
    for n,f in g.items(): print(n,save(n,f),end="; ")
print("\ntriangles",tot)
