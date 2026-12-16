from pathlib import Path
import tempfile, numpy as np
from scipy.spatial import cKDTree
from scipy.optimize import least_squares
f=Path(tempfile.gettempdir())
data=np.load(f/'orb_meshy_1412.npz')
p=data['p'].astype(float)
col=data['col']**2.2
r=np.linalg.norm(p,axis=1)
def axis(e,a):
    e,a=np.deg2rad([e,a])
    return np.array([np.cos(e)*np.sin(a),-np.cos(e)*np.cos(a),np.sin(e)])
def norm(x):return x/np.linalg.norm(x)
ns=[]
for sign in [1,-1]:
    ns += [axis(sign*23,22.5+45*i) for i in range(8)]
    ns += [axis(sign*53,a) for a in ([6,68,129,182,246,307] if sign>0 else [-4,67,128,183,245,307])]
    ns += [axis(sign*90,0)]
ns=np.array(ns)
dist,idx=cKDTree(ns).query(p/r[:,None])
def report(i):
    mask=(idx==i)&(dist<.27)
    q=p[mask];color=col[mask];rad=r[mask];n=ns[i]
    v=norm(np.cross(n,[1,0,0]));w=np.cross(n,v)
    # Fit the plane of the setting from the crest and outer shoulder.
    head=q[rad>np.percentile(rad,89)].mean(0)
    a=q[(rad>.911)&(rad<np.percentile(rad,78))]
    e=np.linalg.eigh(np.cov(a.T))[1][:,0]
    if e@n<0:e=-e
    print(i,len(q),n.round(3),'principal',e.round(3),'apex',head.round(3))
    for normal in [n,e]:
        b=norm(np.cross(normal,[1,0,0]))
        c=np.cross(normal,b)
        xyz=(q-head)@np.array([b,c,normal]).T
        xy=xyz[:,:2];z=xyz[:,2]
        sel=(rad>.912)&(np.linalg.norm(xy,axis=1)>.143)
        xy0=xy[sel]
        center=least_squares(lambda a: np.linalg.norm(xy0-a[:2],axis=1)-a[2],[0,0,.178],loss='soft_l1',f_scale=.004).x
        d=np.linalg.norm(xy-center[:2],axis=1)
        print(center.round(4))
        hist=np.histogram2d(z,d,bins=[30,56],range=[[-.143,.037],[0,.224]])[0]
        for line in hist[::-1]:print(''.join(' .-+x8#@'[np.searchsorted([1,4,11,23,60,130,270],h,side='right')] for h in line))
if __name__=='__main__':
    for i in [1,9,14]:report(i)
