import numpy as np, re
def load(path):
    tok = open(path).read().split()
    joints = []; stack = []; i = 0
    while tok[i] != "MOTION":
        t = tok[i]
        if t in ("ROOT", "JOINT"): joints.append(dict(name=tok[i+1], parent=stack[-1] if stack else -1, chans=[])); cur = len(joints)-1; i += 2; continue
        if t == "End": joints.append(dict(name=joints[stack[-1]]["name"]+"_end", parent=stack[-1], chans=[])); cur = len(joints)-1; i += 2; continue
        if t == "{": stack.append(cur)
        elif t == "}": stack.pop()
        elif t == "OFFSET": joints[stack[-1]]["off"] = np.array([float(x) for x in tok[i+1:i+4]]); i += 4; continue
        elif t == "CHANNELS": n = int(tok[i+1]); joints[stack[-1]]["chans"] = tok[i+2:i+2+n]; i += 2+n; continue
        i += 1
    n = int(tok[i+2]); dt = float(tok[i+5]); data = np.array(tok[i+6:], float).reshape(n, -1)
    def rot(ax, a):
        c, s = np.cos(np.radians(a)), np.sin(np.radians(a))
        return np.array({"X": [[1,0,0],[0,c,-s],[0,s,c]], "Y": [[c,0,s],[0,1,0],[-s,0,c]], "Z": [[c,-s,0],[s,c,0],[0,0,1]]}[ax])
    P = np.zeros((n, len(joints), 3))
    for f in range(n):
        k = 0; R = [None]*len(joints)
        for j, jt in enumerate(joints):
            off = jt["off"].copy(); M = np.eye(3)
            for ch in jt["chans"]:
                v = data[f, k]; k += 1
                if ch.endswith("position"): off["XYZ".index(ch[0])] = v
                else: M = M @ rot(ch[0], v)
            p = jt["parent"]
            if p < 0: P[f, j] = off; R[j] = M
            else: P[f, j] = P[f, p] + R[p] @ off; R[j] = R[p] @ M
    Q = np.stack([P[..., 0], -P[..., 2], P[..., 1]], -1) * 0.056444   # Y-up -> Z-up, to metres
    return {jt["name"]: Q[:, j] for j, jt in enumerate(joints)}, dt
