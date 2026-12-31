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
total=0
for mode in("player","editor"):
    src=[]; dll=list(eng)
    for n,d in pk.items():
        for f in glob.glob(os.path.join(d,"**","*.cs"),recursive=True):
            r=f[len(d):].replace("\\","/")
            if re.search(r"~/|/Tests?/|/Samples|/Documentation|/\.|Tests\.|/TestFramework",r) or mode=="player" and "/Editor" in r: continue
            src.append(f)
        dll+=[f for f in glob.glob(os.path.join(d,"**","*.dll"),recursive=True) if "~" not in f and "Editor" not in f and "Unity" in os.path.basename(f)]
    src+=[f for f in glob.glob(os.path.join(root,"Assets","**","*.cs"),recursive=True) if mode=="editor" or "Editor" not in f[len(root):]]
    df=defs+(["UNITY_EDITOR","UNITY_EDITOR_WIN","UNITY_EDITOR_64"] if mode=="editor" else []); seen={}; [seen.setdefault(os.path.basename(f),f) for f in dll]
    p=os.path.join(work,mode); os.makedirs(p,exist_ok=True); esc=lambda s:s.replace("&","&amp;")
    open(os.path.join(p,mode+".csproj"),"w").write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>latest</LangVersion><AllowUnsafeBlocks>true</AllowUnsafeBlocks><Nullable>disable</Nullable><GenerateAssemblyInfo>false</GenerateAssemblyInfo><TreatWarningsAsErrors>false</TreatWarningsAsErrors><WarningLevel>0</WarningLevel><RunAnalyzers>false</RunAnalyzers><DefineConstants>'+";".join(df)+'</DefineConstants></PropertyGroup><ItemGroup>'+"".join(f'<Compile Include="{esc(f)}"/>' for f in src)+"".join(f'<Reference Include="{esc(f[:-4].split(os.sep)[-1])}"><HintPath>{esc(f)}</HintPath></Reference>' for f in seen.values())+"</ItemGroup></Project>")
    out=subprocess.run(["dotnet","build",os.path.join(p,mode+".csproj"),"-nologo","-v:q","-clp:NoSummary"],capture_output=True,text=True,errors="replace").stdout; er=sorted({l.split(" [")[0].strip() for l in out.splitlines() if ": error " in l}); mine=[l for l in er if os.path.join(root,"Assets") in l]; print(f"== {mode}: {len(src)} files, {len(er)-len(mine)} complaints inside Unity's own packages (setup noise), {len(mine)} in the game")
    codes={}
    for l in er:
        if l not in mine: c=l.split(": error ")[1][:110]; codes[c]=codes.get(c,0)+1
    for c,k in sorted(codes.items(),key=lambda q:-q[1])[:14]: print("   noise",k,c)
    for l in mine: r=re.match(r"(.*)\((\d+),(\d+)\): error (.*)",l); print(l.replace(root,"")); r and print(f"::error file={os.path.relpath(r[1],root)},line={r[2]},col={r[3]}::{mode}: {r[4]}".replace("\\","/"))
    if not mine and len(er)==0 and out.strip(): print(out[-1500:])
    total+=len(mine)
sys.exit(1 if total else 0)
