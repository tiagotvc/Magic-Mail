from common import *
from scipy.spatial import cKDTree
from scipy.interpolate import CubicSpline
from scipy.sparse import csr_matrix
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=1,keepdims=True),1e-8)
def smooth(a):
    x=np.clip(a,0,1)
    return x*x*(3-2*x)
def radius(t):
    return np.interp(abs(t),[.14,.225,.325,.375,.425,.475,.525,.575,.625,.675,.725,.775,.825,.875,.925,.975,1],[.905,.906,.9051,.9042,.9028,.9011,.8993,.8973,.8945,.8918,.8886,.8848,.8807,.8766,.8719,.8691,.867])
def section(coords,profile):
    t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(profile,axis=0),axis=1))]
    interp=CubicSpline(t,profile)
    pts=np.linspace(0,t[-1],8001)
    vals=interp(pts)
    idx=cKDTree(vals).query(coords)[1]
    deriv=interp(pts[idx],1)
    return vals[idx],unit(np.stack([-deriv[:,1],deriv[:,0]],axis=1))
def master():
    M=mat(axes[0]);q=p@M
    d=np.linalg.norm(q[:,:2],axis=1)
    keep=(d<.23)&(q[:,2]>.888)
    fi=np.flatnonzero(keep[f].all(axis=1))
    vi,inv=np.unique(f[fi].ravel(),return_inverse=True)
    tri=inv.reshape(-1,3)
    patch=q[vi].copy()
    edges=np.concatenate([tri[:,[i,(i+1)%3]] for i in range(3)])
    _,idx,ct=np.unique(np.sort(edges,axis=1),axis=0,return_index=True,return_counts=True)
    rim=edges[idx[ct==1]]
    assert ct.max()==2 and len(vi)-len(idx)+len(fi)==1 and min(d[vi[rim[:,0]]])>.189
    A=csr_matrix((np.ones(len(edges)),edges.T),shape=(len(vi),len(vi)))
    total=A@np.ones((len(vi),1))
    def relax(a,n):
        for i in range(n):a=.56*a+.44*(A@a)/total
        return a
    patch=relax(patch,5)
    # Trace of the selected blue setting, in its tangent plane. Fair the
    # original vertices around this meridian, retaining Meshy's triangulation.
    meridian=[[0,patch[:,2].max()],[.045,1.014],[.086,1.006],[.110,.994],[.123,.988],[.131,.980],[.14,.965],[.148,.95],[.154,.935],[.156,.921],[.157,.906],[.159,.902],[.161,.907],[.161,.924],[.162,.937],[.165,.942],[.169,.944],[.174,.942],[.180,.938],[.188,.934],[.192,.931],[.195,.926],[.1956,.914],[.1956,.900],[.1956,.883]]
    print('original gem',[(round(x,3),round(float(np.median(q[(abs(d-x)<.003)&keep,2])),4)) for x,z in meridian[:6]])
    for a in meridian[:5]:a[1]=np.median(q[(abs(d-a[0])<.003)&keep,2])
    def trace(patch):
        xy=unit(patch[:,:2])
        rz=np.stack([np.linalg.norm(patch[:,:2],axis=1),patch[:,2]],axis=1)
        v,n=section(rz,meridian)
        return rz,v,unit(np.c_[xy*n[:,0,None],n[:,1]])
    rz,v,n=trace(patch)
    fixed=.05*rz+.95*v
    patch=relax(np.c_[unit(patch[:,:2])*fixed[:,0,None],fixed[:,1]],6)
    rz,v,n=trace(patch)
    n=unit(relax(n,4))
    gem=rz[:,0]<.159
    x=patch[:,:2]/.164
    ideal=np.c_[x,np.sqrt(np.clip(1-np.sum(x*x,axis=1),.001,1))]
    n[gem]=unit(.956*ideal[gem]+.044*n[gem])
    n=unit(relax(n,2))
    # Blend the glass and rim at sub-triangle precision in the recessed joint.
    seat=smooth((rz[:,0]-.155)/.008)
    kind=2.-seat
    radial=unit(patch[:,:2])
    inner=unit(np.c_[radial*(1.-2.*seat[:,None]),.53+0.*seat])
    w=(smooth((rz[:,0]-.149)/.006)*smooth((.169-rz[:,0])/.007))[:,None]
    n=unit(n*(1.-w)+inner*w)
    tone=np.tile([.975,.625,.15],(len(vi),1))
    tone[gem]=(1+.115*(relax(col[vi],7)[gem,1]-.61))[:,None]
    ao=np.where(gem,1.-.42*smooth((rz[:,0]-.132)/.026),1.-.47*smooth((.938-rz[:,1])/.025)*smooth((.17-rz[:,0])/.009))
    tone=tone*(1.-w)+w*(np.array([.975,.625,.15])*seat[:,None]+(1.-seat[:,None]))
    ao=ao*(1.-w[:,0])+w[:,0]*(.68+.21*seat)
    ao*=1-.22*smooth((.91-rz[:,1])/.032)
    patch[:,2]-=.904
    patch[:,2]-=.038*smooth((.918-rz[:,1])/.028)*smooth((rz[:,0]-.18)/.012)
    # Close the underside inside the existing shell.
    caps=np.c_[rim[:,::-1],np.full(len(rim),len(vi))]
    tri=np.vstack([tri,caps])
    patch=np.vstack([patch,[0,0,-.06]])
    n=np.vstack([n,[0,0,-1]])
    tone=np.vstack([tone,tone[~gem][0]])
    np.savez(tmp/'setting.npz',fi=fi,vi=vi,radial=np.r_[rz[:,0],.2].astype('f'),tri=tri.astype('i'),co=patch.astype('f'),normal=n.astype('f'),tone=tone.astype('f'),mask=np.ones(len(patch),'f'),kind=np.r_[kind,1].astype('f'),ao=np.r_[ao,1].astype('f'),basis=np.stack([mat(axis) for axis in axes]),pos=axes*radius(axes[:,2,None]))
    print(len(fi),len(rim),patch.min(0),patch.max(0))
master()
u=p/r[:,None]
dist,ix=cKDTree(axes).query(u)
R=radius(u[:,2])
amount=smooth((.284-dist)/.042)
co=p+u*((R-r)*amount)[:,None]
z=p[:,2]
# Smooth only the rotation seam where oppositely turning surfaces meet.
normal=unit(u*[1,1,1.10])
for sign,edge,lip in [(1,.123,.105),(-1,.108,.093)]:
    h=z*sign
    keep=(h>=0)&(h<.151)
    zz=h[keep]
    rho=np.linalg.norm(p[keep,:2],axis=1)
    grid=np.linspace(.002,.15,100)
    profile=np.array([[np.median(rho[abs(zz-k)<.0015]),k] for k in grid])
    target=np.interp(zz,grid,profile[:,0])
    w=smooth((.017-abs(zz-edge))/.009)
    co[keep,:2]*=(1+w*(target/rho-1))[:,None]
    slope=np.gradient(profile[:,0],grid)
    nz=-np.interp(zz,grid,slope)
    normal[keep]=unit(np.c_[unit(p[keep,:2]),sign*nz])
top=z-.121
base=-z-.106
center=np.minimum(.124-z,z+.109)
kind=np.where(center>0,1.,0.)
channel=(z>=-.028)&(z<=.023)
kind[channel]=3
tone=np.tile([.292,.065,.46],(len(p),1))
tone[kind==1]=[.98,.64,.14]
tone[channel]=[.18,.85,1.]
tone[channel]+=np.exp(-((z[channel]+.004)/.013)**2)[:,None]*np.array([.67,.18,.07])
tone[(kind==1)]*=1+.116*np.exp(-((np.abs(z[kind==1])-.04)/.022)**2)[:,None]
mask=np.where(kind>0,.985,.53+.47*smooth((.311-dist)/.067))
ao=(1-.49*np.exp(-np.maximum(dist*R-.195,0)*44))*(1.-.28*np.exp(-np.minimum(abs(top),abs(base))*105))
np.savez(tmp/'body.npz',co=co.astype('f'),normal=normal.astype('f'),tone=tone.astype('f'),mask=mask.astype('f'),kind=kind.astype('f'),ao=ao.astype('f'),Topo=np.minimum(top,dist-.174),Base=np.minimum(base,dist-.174),Centro=center)
