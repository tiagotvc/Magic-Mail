from pathlib import Path
from math import *
import numpy as np, tempfile
tmp=Path(tempfile.gettempdir())/'MM-Orb-Model-1614'
root=Path(__file__).resolve().parent
D=np.load(tmp/'input.npz')
p=D['p'];f=D['f'];col=D['color']
r=np.linalg.norm(p,axis=1)
az=np.degrees(np.arctan2(p[:,0],-p[:,1]))%360
def norm(n):return n/np.linalg.norm(n)
def direct(el,az):
    t=radians(az);l=radians(el)
    return np.array([cos(l)*sin(t),-cos(l)*cos(t),sin(l)])
def mat(n):
    x=norm(np.cross([0,0,1] if abs(n[2])<.98 else [0,1,0],n))
    return np.stack([x,np.cross(n,x),n],axis=1)
def read():
    for sign in [1,-1]:
        for lo,hi,lim in ((.14,.56,.978),(.56,.882,.958),(.882,1,.93)):
            ix=np.where((p[:,2]*sign>=lo)&(p[:,2]*sign<hi)&(r>lim))[0]
            theta=az[ix]
            if lo>.88: yield ix; continue
            h=np.histogram(theta,bins=360,range=(0,360))[0]
            start=np.argmax(h==0)
            rel=(theta-start)%360
            order=np.argsort(rel)
            for group in np.split(order,np.where(np.diff(rel[order])>4)[0]+1):
                if len(group)>30: yield ix[group]
groups=list(read())
axes=np.stack([norm(p[ii].mean(0)) for ii in groups])
if __name__=='__main__':
    for i,ii in enumerate(groups):
        n=axes[i];print(i,len(ii),round(degrees(atan2(n[0],-n[1]))%360,2),round(degrees(asin(n[2])),2),np.round(np.median(col[ii],axis=0),2),np.round(col[ii].std(0),2))
