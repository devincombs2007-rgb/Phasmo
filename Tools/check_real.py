# Type-checks the game against the real Unity install and the real HDRP source. Needs no Unity licence, because nothing is run in the editor.
import os, sys, glob, json, re, subprocess, urllib.request, tarfile, io
ed=os.path.dirname(os.environ["UNITY_EDITOR_PATH"]); data=os.path.join(ed,"Data") if os.path.isdir(os.path.join(ed,"Data")) else os.path.join(ed,"..","Data"); root=os.getcwd(); work=os.path.join(root,"Temp","real"); os.makedirs(work,exist_ok=True)
man=json.load(open("Packages/manifest.json"))["dependencies"]; built={}
for d in glob.glob(os.path.join(data,"Resources","PackageManager","BuiltInPackages","*")): built[os.path.basename(d)]=d
want=[k for k in man if not k.startswith("com.unity.modules")]; pk={}; todo=[(k,man[k]) for k in want]
while todo:
    n,v=todo.pop()
    if n in pk or n.startswith("com.unity.modules"): continue
    d=built.get(n)
    if not d:
        d=os.path.join(work,n)
        try:
            meta=json.load(urllib.request.urlopen("https://packages.unity.com/"+n)); ver=v if v in meta["versions"] else meta["dist-tags"]["latest"]; tarfile.open(fileobj=io.BytesIO(urllib.request.urlopen(meta["versions"][ver]["dist"]["tarball"]).read())).extractall(d); d=os.path.join(d,"package"); print("fetched",n,ver)
        except Exception as e: print("could not get",n,v,e); continue
    pk[n]=d; j=json.load(open(os.path.join(d,"package.json"),encoding="utf-8")); print("package",n,j.get("version"),"built in" if n in built else ""); todo+=list(j.get("dependencies",{}).items())
eng=glob.glob(os.path.join(data,"Managed","UnityEngine","*.dll")); print("engine assemblies",len(eng)); ver=re.search(r"m_EditorVersion: (\d+)\.(\d+)",open("ProjectSettings/ProjectVersion.txt").read()); M,m=int(ver[1]),int(ver[2])
defs=["UNITY_%d_%d_OR_NEWER"%(a,b) for a in(2017,2018,2019,2020,2021,2022,2023) for b in(1,2,3,4)]+["UNITY_6000_%d_OR_NEWER"%b for b in range(m+1)]+["UNITY_5_3_OR_NEWER","UNITY_6000_%d"%m,"UNITY_6000","ENABLE_INPUT_SYSTEM","UNITY_64","NET_STANDARD_2_1","CSHARP_7_3_OR_NEWER","ENABLE_UNITY_COLLECTIONS_CHECKS","UNITY_WSA","UNITY_STANDALONE_WIN" if False else "ENABLE_WINMD_SUPPORT_OFF"]
# The .NET reference assemblies the game compiles against, and the checker that reads method bodies (see realcheck/Check.cs).
sdk=subprocess.run(["dotnet","--list-sdks"],capture_output=True,text=True,check=True).stdout.strip().splitlines()[-1].split("[",1)[1].rstrip("]")
std=glob.glob(os.path.join(os.path.dirname(sdk),"packs","NETStandard.Library.Ref","*","ref","netstandard2.1","*.dll")); assert std,"no netstandard reference assemblies"
tool=os.path.join(work,"checker"); b=subprocess.run(["dotnet","build",os.path.join(root,"Tools","realcheck","Check.csproj"),"-c","Release","-nologo","-v:q","-o",tool],capture_output=True,text=True,errors="replace")
if b.returncode: print(b.stdout[-3000:]); sys.exit(2)
total=0
for mode in("player","editor"):
    src=[]; dll=list(eng)
    for n,d in pk.items():
        for f in glob.glob(os.path.join(d,"**","*.cs"),recursive=True):
            r=f[len(d):].replace("\\","/")
            if re.search(r"~/|/Tests?/|/Samples|/Documentation|/\.|Tests\.|/TestFramework",r) or mode=="player" and "/Editor" in r: continue
            src.append(f)
        dll+=[f for f in glob.glob(os.path.join(d,"**","*.dll"),recursive=True) if "~" not in f and "Editor" not in f and "Unity" in os.path.basename(f)]
    game=[f for f in glob.glob(os.path.join(root,"Assets","**","*.cs"),recursive=True) if mode=="editor" or "Editor" not in f[len(root):]]
    df=defs+(["UNITY_EDITOR","UNITY_EDITOR_WIN","UNITY_EDITOR_64"] if mode=="editor" else []); seen={}; [seen.setdefault(os.path.basename(f),f) for f in dll]
    lst=os.path.join(work,mode+".txt"); open(lst,"w",encoding="utf-8").write("\n".join(["D"+x for x in df]+["R"+x for x in std+list(seen.values())]+["S"+x for x in src]+["M"+x for x in game]))
    run=subprocess.run(["dotnet",os.path.join(tool,"Check.dll"),lst],capture_output=True,text=True,errors="replace")
    out=[l.split("\t") for l in run.stdout.splitlines()]; done=[l for l in out if l[0]=="DONE"]
    if run.returncode or not done: print(run.stdout[-1500:],run.stderr[-3000:]); sys.exit(2)
    mine=[l for l in out if l[0]=="GAME"]; noise=[l for l in out if l[0]=="NOISE"]; print(f"== {mode}: {len(src)+len(game)} files, {len(noise)} complaints inside Unity's own packages (setup noise), {len(mine)} in the game")
    codes={}
    for l in noise: c=l[1][:110]; codes[c]=codes.get(c,0)+1
    for c,k in sorted(codes.items(),key=lambda q:-q[1])[:14]: print("   noise",k,c)
    for _,f,line,col,msg in mine: rel=os.path.relpath(f,root).replace("\\","/"); print(f"{rel}({line},{col}): {msg}"); print(f"::error file={rel},line={line},col={col}::{mode}: {msg}")
    total+=len(mine)
sys.exit(1 if total else 0)
