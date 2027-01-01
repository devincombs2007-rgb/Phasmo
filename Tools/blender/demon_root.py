# Takes the climb out of (and the drag back into) the hole out of Ashmaw's poses, so that every clip stands on the
# floor like any other character's, and writes how deep it really is, frame by frame, for the game to put it back.
# demon.py runs this after it exports; it does nothing to a file that has already been through it.
import struct, numpy as np
def read(path):
    b=open(path,'rb').read(); o=[4]
    def I(): v=struct.unpack_from('<i',b,o[0])[0]; o[0]+=4; return v
    def S():
        n=struct.unpack_from('<H',b,o[0])[0]; o[0]+=2; s=b[o[0]:o[0]+n].decode(); o[0]+=n; return s
    def A(t,n):
        a=np.frombuffer(b,t,n,o[0]).copy(); o[0]+=n*4; return a
    v=I(); ns=I(); d={'n':v,'pos':A('<f4',v*3).reshape(-1,3),'nor':A('<f4',v*3).reshape(-1,3),'uv':A('<f4',v*2).reshape(-1,2),'subs':[]}
    for _ in range(ns):
        name=S(); k=I(); d['subs'].append((name,A('<i4',k)))
    nb=I(); d['bones']=[]; d['clips']=[]
    if nb:
        for _ in range(nb):
            name=S(); p=I(); d['bones'].append((name,p,A('<f4',16)))
        d['J']=A('<i4',v*4).reshape(-1,4); d['W']=A('<f4',v*4).reshape(-1,4)
        for _ in range(I()):
            name=S(); f=I(); loop=I(); d['clips'].append([name,f,loop,A('<f4',f*nb*7).reshape(f,nb,7)])
    return d
def qm(q):
    x,y,z,w=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def skin(d,clip,fr):
    nb=len(d['bones']); W=[None]*nb; S=np.zeros((nb,4,4))
    for i,(n,p,bind) in enumerate(d['bones']):
        k=clip[3][fr,i]; L=np.eye(4); L[:3,:3]=qm(k[3:]); L[:3,3]=k[:3]
        W[i]=L if p<0 else W[p]@L; S[i]=W[i]@bind.reshape(4,4)
    P=np.c_[d['pos'],np.ones(d['n'])]; out=np.zeros((d['n'],3))
    for k in range(4):
        w=d['W'][:,k]; out+=w[:,None]*np.einsum('nij,nj->ni',S[d['J'][:,k]],P)[:,:3]
    return out

def _write_clips(path,d):
    """Puts the changed clip keys back into the file, byte for byte otherwise."""
    b=bytearray(open(path,'rb').read())
    for name,f,loop,keys in d['clips']:
        tag=struct.pack('<H',len(name))+name.encode()+struct.pack('<ii',f,loop); at=bytes(b).index(tag)+len(tag)
        b[at:at+keys.size*4]=keys.astype('<f4').tobytes()
    open(path,'wb').write(b)

def face_out(path):
    """Turns round any triangle wound against its own normals (the thin chain links twist as they are swept)."""
    d=read(path); b=bytearray(open(path,'rb').read()); P=d['pos']; N=d['nor']
    for name,t in d['subs']:
        t=t.reshape(-1,3); old=t.astype('<i4').tobytes(); at=bytes(b).index(old); g=np.cross(P[t[:,1]]-P[t[:,0]],P[t[:,2]]-P[t[:,0]]); bad=(g*N[t[:,0]]).sum(1)<-1e-9
        t=t.copy(); t[bad]=t[bad][:,[0,2,1]]; b[at:at+len(old)]=t.astype('<i4').tobytes()
    open(path,'wb').write(b)

def lift(dam_path,cs_path):
    d=read(dam_path); hips=[x[0] for x in d['bones']].index('hips'); table={}
    for c in d['clips']:
        if c[0] not in ('climb','dragged'): continue
        up=np.array([max(0.0,-skin(d,c,f)[:,1].min()-.25) for f in range(c[1])]); table[c[0]]=up
    if max(u.max() for u in table.values())<.01: return
    for c in d['clips']:
        if c[0] in table: c[3][:,hips,1]+=table[c[0]]
    _write_clips(dam_path,d)
    rows='\n'.join('        static readonly float[] %s = { %s };'%(k.capitalize(),', '.join('%.3ff'%v for v in u)) for k,u in table.items())
    open(cs_path,'w').write("""// Written by Tools/blender/demon_root.py from the demon model. Do not edit by hand.
using System;
namespace Phasmo.Core
{
    /// <summary>How far below where it is drawn Ashmaw really is while it climbs out or is dragged back, at 30 frames a second.</summary>
    public static class DemonDepth
    {
%s
        static float At(float[] a, float seconds) { float f = Math.Max(0, Math.Min(a.Length - 1.001f, seconds * 30)); int i = (int)f; return a[i] + (a[Math.Min(a.Length - 1, i + 1)] - a[i]) * (f - i); }
        /// <summary>Metres to lower the model, so many seconds into the climb.</summary>
        public static float Climbing(float seconds) => At(Climb, seconds);
        /// <summary>The same for the way back down.</summary>
        public static float Dragging(float seconds) => At(Dragged, seconds);
    }
}
""" % rows)

if __name__=="__main__":
    import os; here=os.path.dirname(os.path.abspath(__file__))
    lift(here+"/../../Assets/Resources/Models/demon.bytes", here+"/../../Assets/Scripts/Core/DemonDepth.cs")
