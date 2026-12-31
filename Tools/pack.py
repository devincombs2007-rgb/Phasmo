# Runs in the cloud build: turns each scanned *_arm.jpg (shadow, roughness, metal) into the mask Unity's HDRP wants, and drops the original.
import glob, os; import numpy as np; from PIL import Image
D=os.path.join(os.path.dirname(os.path.abspath(__file__)),"../Assets/Resources/Textures"); n=0
for f in glob.glob(D+"/*_arm.jpg"):
    a=np.asarray(Image.open(f).convert("RGB")); Image.fromarray(np.dstack([a[...,2],a[...,0],np.zeros_like(a[...,0]),255-a[...,1]]),"RGBA").save(f[:-8]+"_m.png"); os.remove(f); n+=1
print(n,"masks packed")
