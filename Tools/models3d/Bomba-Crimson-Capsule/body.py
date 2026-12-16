import numpy as np, tempfile
from pathlib import Path
from scipy.sparse import csr_matrix
tmp=Path(tempfile.gettempdir())/'MM-Crimson-Capsule'
D=np.load(tmp/'source.npz')
p=D['p'];col=D['col'];f=D['f'].reshape(-1,3)
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=1,keepdims=True),1e-8)
def ease(x,a,b):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)
z=p[:,2]
r=np.linalg.norm(p[:,:2],axis=1)
tube=(z>-.512)&(z<.250)
co=p.copy()
co[tube,:2]=.689*unit(p[tube,:2])
# Keep the crown of the button rigid and telescope its straight shank.
down=co.copy()
down[:,2]-=.100*np.clip((z-.814)/.114,0,1)*(r<.28)
inside=((z[f].mean(1)>-.510)&(z[f].mean(1)<.248)).astype('i')
edge=np.zeros(len(p),'i')
np.add.at(edge,f.ravel(),np.repeat(inside,3))
cnt=np.bincount(f.ravel(),minlength=len(p))
boundary=(edge>0)&(edge<cnt)
for cut in (-.510,.248):
    sel=boundary&(abs(z-cut)<.02)
    co[sel,2]=down[sel,2]=cut
edges=np.concatenate([f[:,[i,(i+1)%3]] for i in range(3)])
A=csr_matrix((np.ones(len(edges),'f'),edges.T),shape=(len(p),len(p)))
cnt=np.maximum(A@np.ones((len(p),1),'f'),1)
def blur(a,n):
    for i in range(n):a=.48*a+.52*(A@a)/cnt
    return a
normals=np.zeros_like(p)
v=np.cross(co[f[:,1]]-co[f[:,0]],co[f[:,2]]-co[f[:,0]])
for j in range(3):np.add.at(normals,f[:,j],v)
n=unit(blur(unit(normals),10))
# Smooth metal, retain the original bevels and the baked trim.
ax=np.c_[unit(p[:,:2]),0*z]
w=ease(r,.726,.734)*ease(r,.744,.736)*((abs(z+.132)<.60)&(abs(z+.132)>.43))
w=np.maximum(w,ease(z,.65,.69)*ease(z,.789,.766)*ease(r,.37,.377))
w=np.maximum(w,ease(z,.843,.862)*ease(z,.934,.908)*(r<.27))
n=unit(n*(1-w[:,None]*.87)+ax*w[:,None]*.87)
red,green,blue=blur(col,1).T
gold=ease(red-blue,.12,.50)*ease(red,.46,.8)
cap=ease(z,.840,.85)*(r<.275)
cyan=ease(blue-red,.285,.50)*ease(green,.52,.82)
cyan=np.maximum(cyan, ease(z,.806,.815)*ease(z,.848,.841)*(r<.27))
gold=np.maximum(gold,((z>.67)&(r>.275)).astype(float))
slot=np.sqrt(np.maximum(np.abs(p[:,0])-.108,0.)**2+np.minimum(np.abs(z-.364),np.abs(z+.627))**2)
cyan=np.maximum(cyan, ease(slot,.032,.019)*(np.abs(p[:,1])>.69))
cyan=np.maximum(cyan,ease(green,.65,.82)*ease(blue,.78,.91)*(np.abs(p[:,1])>.69))
tone=np.stack([gold,cap,cyan],axis=1)
np.savez(tmp/'body.npz',co=co,down=down,inside=inside,n=n.astype('f'),tone=tone.astype('f'))
print(len(p),tube.sum(),inside.sum(),np.where(down[:,2]!=p[:,2])[0].size)
