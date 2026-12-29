from trim import *
from scipy.interpolate import PchipInterpolator
pi=np.pi
sn,cs=np.sin,np.cos
def unit(v):return v/np.linalg.norm(v,axis=-1,keepdims=True)
def ease(a,b,t):
 k=np.clip((t-a)/(b-a),0.,1.);return k*k*(3-2*k)
def mix(a,b,t):
 t=np.asarray(t)[...,None];return (1-t)*np.asarray(a)+t*np.asarray(b)
def ramp(x,d):return np.stack([np.interp(x,list(d),col) for col in np.array(list(d.values())).T],axis=-1)
def rgb(v):return np.array(list(bytes.fromhex(v)),float)
def grad(x,d):return ramp(x,{k:rgb(v) for k,v in d.items()})
def vec(x,y,z):return np.stack(np.broadcast_arrays(x,y,z),-1)
def circle(n):return np.arange(n)*2*pi/n
V=[];Cout=[];Fout=[];M=[];UV=[];W=[];group=[]
def verts(p,c,weight=0,grp=0):
 start=len(V);V.extend(p);Cout.extend(np.broadcast_to(c,p.shape));W.extend(np.broadcast_to(weight,(len(p),)));group.extend([grp]*len(p));return np.arange(start,len(V))
def faces(q,mat,uvs=None):
 Fout.append(q);M.append(np.full(len(q),mat));UV.append(uvs if uvs is not None else np.zeros((len(q),3,2),np.float32))
def strip(p,q,mat,closed=True):
 a,b=p,np.roll(p,-1);c,d=q,np.roll(q,-1)
 if not closed:a,b,c,d=a[:-1],b[:-1],c[:-1],d[:-1]
 faces(np.vstack([vec(a,b,d),vec(a,d,c)]),mat)
def ziploops(p,q,ang,other,mat):
 i=np.argmin(ang%(2*pi));j=np.argmin(other%(2*pi))
 p,q=np.roll(p,-i),np.roll(q,-j)
 a,b=np.unwrap(np.roll(ang,-i)%(2*pi)),np.unwrap(np.roll(other,-j)%(2*pi))
 a=np.r_[a,a[0]+2*pi];b=np.r_[b,b[0]+2*pi]
 i=j=0;ff=[]
 while i<len(p) or j<len(q):
  ii,jj=p[i%len(p)],q[j%len(q)]
  if j==len(q) or (i<len(p) and a[i+1]+a[i]<b[j+1]+b[j]):
   i+=1;ff.append([ii,jj,p[i%len(p)]])
  else:
   j+=1;ff.append([ii,jj,q[j%len(q)]])
 faces(np.array(ff),mat)
def patchdata(U,V,W,r):
 idx,ids=patch(U,V,W,r)
 order,tri=np.unique(l[f[idx]],return_inverse=True)
 return order,np.searchsorted(order,ids),tri.reshape(-1,3),uv[f[idx]]
# retained Tripo dome, local tangents and original UVs
ID,edge,gt,guv=patchdata(-u,-t,d,.087)
U,T,H=-u[ID]*1000,-t[ID]*1000,d[ID]*1000
Dome=np.hypot(U,T)
smooth=PchipInterpolator([0,15,35,55,70,80,87,90,94,97,99],[515.92,515.15,511.63,505.04,498.72,491.84,485.63,482,477,473.2,471.25])
H=mix(H[:,None],smooth(Dome)[:,None],.22+.78*ease(67,84,Dome))[:,0]
print('Source dome faces',len(gt))
# colour key at edge, lower reflection, hot reflection. Values match the front palette.
pal=[['ed8b00','ffcc06','ffe109'],['102cce','0087ff','00dbff'],['7906ac','ca17f1','eb55ff'],['b83204','ff7204','ffac1c'],['177400','60d202','98f61b'],['b6000c','ff2912','ff5119'],['94004b','f50a98','ff65d3']]
def enamel(p):
 z=p[:,2];a=np.arctan2(p[:,0],-p[:,1]);h=np.arcsin(np.clip(z/460,-1,1))
 base=grad(h,{-1.58:'844285',-1.28:'854583',-1.03:'673881',-.76:'452370',-.49:'43216a',-.19:'32144e',0:'260e44',.16:'45165e',.35:'5e2f83',.65:'764297',.95:'8e4eb3',1.25:'8046a0',1.58:'703b93'})
 # Broad brush shine that softens into the violet lacquer around each setting
 k=(.5+.5*np.cos(6*(a+.125)))*np.exp(-((h-.95)/.35)**2)
 base+=k[:,None]*[29,20,25]
 lower=(.5+.5*np.cos(6*a))*np.exp(-((h+1.08)/.23)**2)
 base+=lower[:,None]*[14,8,2]
 return base
N=160;ang=circle(N);LAT=np.deg2rad(42.2)
def jewel(i,sgn,color):
 pole=i==6;az=(i%6)*pi/3;lat=sgn*(pi/2 if pole else LAT)
 n=vec(sn(az)*cs(lat),-cs(az)*cs(lat),sn(lat));side=vec(cs(az),sn(az),0);up=np.cross(n,side)
 def place(u,t,h):return u[:,None]*side+t[:,None]*up+np.asarray(h)[...,None]*n
 def rim(r):
  a,b,c=map(rgb,pal[color])
  k=sn(r-.54)
  return mix(mix(a,b,ease(-.98,.75,-k)),c,.25*ease(.2,1,k))
 grp=1+i+(7 if sgn<0 else 0)
 A=np.arctan2(T,U)
 patchids=verts(place(U,T,H),rim(A),1-ease(77,87,Dome),grp)
 faces(patchids[gt],4+color,guv)
 prev=patchids[edge]
 # Radii / heights sampled from yellow setting, regularized into concentric edge loops
 for r in [89,91,93,95,97,99]:
  c=rim(ang)*(1-.22*ease(94,99,r))
  ids=verts(place(r*cs(ang),r*sn(ang),smooth(r)),c,0,grp)
  if r==89:ziploops(prev,ids,A[edge],ang,1)
  else:strip(prev,ids,1)
  prev=ids
 lit=.5+.5*sn(ang-.52)
 glint=np.exp(-((sn(ang-.56)-1)/.18)**2)
 bounce=np.maximum(-sn(ang+.24),0)**3
 for r,h,dark,light,mat in [
 (99.9,470.55,'572240','a05413',2),(101,470.4,'391a39','6f3b25',2),
 (102,470.6,'583647','d49439',2),(103.3,471.35,'775b6b','f8c56b',2),
 (104.6,472.75,'9690ae','fff7eb',2),(106,473.45,'c0b6d2','fffcff',2),
 (108,473.85,'afaaca','f7f5ff',2),(111,473.83,'736d99','e4ddfb',2),
 (118,472.63,'69608d','d6d1f0',2),(121,472.08,'81769e','e6e2ff',2),
 (123,471.4,'968bac','eeeaff',2),(124.5,470.45,'655682','ded7ff',2),
 (127,468.12,'483766','bfb8e0',2),(130,465.0,'625073','aea8d1',2),
 (132.5,461.7,'976d5b','a6a0c6',2),(133.6,459.2,'c38750','a59ac7',2),
 (134,456,'674158','6d6394',2),(134,448,'372040','534270',2),
 (134.3,441,'2c153d','4a2b66',2),(135,437,'220e33','3d205b',0),
 (136.5,435.45,'261136','41235c',0),(138,435.15,'311447','512974',0),
 (139.5,435.55,'411858','5c3380',0),(141,436.6,'502567','77419a',0),
 (142.5,437.27,'773f97','9c61ba',0),(144,436.97,'9155b0','b676d4',0),
 (145.5,436.45,'713e94','8d4eae',0),(147,np.sqrt(460**2-147**2),'000000','000000',0)]:
  p=place(r*cs(ang),r*sn(ang),h)
  c=mix(rgb(dark),rgb(light),lit)
  if 105<r<133:c+=glint[:,None]*[14,14,12]+bounce[:,None]*[20,10,1]
  if mat==0:c=mix(c,enamel(p),ease(139,147,r)*.84+.16)
  ids=verts(p,c,0,grp);strip(prev,ids,mat);prev=ids
 return prev,n

# The original center carries its own texture and raised bolt.
ids,bound,tri,buv=patchdata(x+.002,z+.007,y,.100)
U0,T0,B0=1000*(x[ids]+.002),1000*(z[ids]+.007),1000*y[ids]
r0=np.hypot(U0,T0);fall=ease(62,99,r0)
T0-=8.65*(1-fall)*np.exp(-((U0/69)**4))
B0=(1-fall)*B0+fall*450
# Relax the scan where its thin return lip had folded into the frame.
import scipy.sparse as sp
edges=np.vstack((tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]))
A=sp.coo_matrix((np.ones(len(edges)),edges.T),shape=(len(U0),len(U0))).tocsr()
A=A+A.T;A=sp.diags(1/np.asarray(A.sum(1)).ravel())@A
azb=np.unwrap(np.arctan2(T0[bound],U0[bound]))
azb=ndimage.gaussian_filter1d(np.r_[azb-2*pi,azb,azb+2*pi],2)[len(bound):2*len(bound)]
xyb=np.stack([U0,T0,B0],axis=1)
xyb[bound]=vec(99.7*cs(azb),99.7*sn(azb),450)
blend=ease(80,91,r0);blend[bound]=0
for _ in range(68):xyb=mix(xyb,A@xyb,blend*.83)
U0,T0,B0=xyb.T
ba=np.arctan2(T0,U0)
bolt=verts(vec(U0,-B0,T0),mix(rgb('a94b13'),rgb('522122'),ease(87,101,r0)),1-ease(93,99,r0),15)
faces(bolt[tri],3,buv)
print('Original emblem triangles',len(tri))
# gold trim in a continuous loop. Horizontal dimension is measured along the belt.
J=96; L=384;K=J+L;angB=np.linspace(0,pi/2,J+1);seam=np.linspace(0,1,L+1)[1:]
def full(q,flip=1):return np.r_[q,flip*q[-2:0:-1]]
def position(rad,wide,extra):
 # half outline on the right of the button
 if wide==0:
  X=rad*sn(angB);Z=rad*cs(angB)
 else:
  angle=np.arccos(wide/rad)
  X=rad*sn(angle*angB/(pi/2));Z=rad*cs(angle*angB/(pi/2))
 j=np.r_[0,seam]
 step=(pi*490-X[-1])
 X=np.r_[X,X[-1]+step*(.65*seam+.35*seam**2)]
 Z=np.r_[Z,np.full(L,wide)]
 if wide>0:
  # fillet between the circlet and the band
  for a0 in (X[J-4:J+6],Z[J-4:J+6]):a0[:]=ndimage.gaussian_filter1d(a0,1.42,mode='nearest')
 return full(X,-1),full(Z)
def beltmap(S,Z,depth):
 # flatten the front setting and transition to the circular belt
 theta=S/490;f=(1-ease(117,286,np.abs(S)))
 x=sn(theta)*depth
 y=cs(theta)*depth
 return vec(x*(1-f)+S*f,-(y*(1-f)+(depth-(14+5*ease(76,164,np.abs(S)))*ease(447,488,depth))*f),Z)
def belt(sgn):
 # connect original emblem around both sides at the end
 first=None;prev=None
 # color across the central groove and over both bevels
 for rad,wide,depth,dark,light,mat in [
 (105,0,450,'582019','793312',3),(106,0,452,'863410','a04a12',1),
 (106.5,0,462,'9d3f09','bf6207',1),(107,0,480,'a84906','cd6d05',1),
 (107.4,1.4,486,'a64500','d47706',1),(108.5,2.55,490,'af4c02','d88005',1),
 (110,3.6,493,'bd5a01','e4930b',1),(112,4.9,495,'dc7905','ffb814',1),
 (114,6.8,496,'e68c03','ffd34a',1),(116,9,496.55,'e88800','ffc030',1),
 (119,12,496.9,'dc7400','fda60a',1),(123,17,497,'d97300','fba305',1),
 (130,26,497.1,'d97000','fbaa06',1),(138,36,497.2,'dd7700','ffb50a',1),
 (145,47,497.4,'e78000','ffbf0c',1),(149,53,497.45,'ef9100','ffca14',1),
 (152,57,497.3,'ffac04','ffe04d',1),(154,60,496.86,'ffbe17','fff694',1),
 (156,62,495.9,'f28e02','ffe248',1),(158,64,494.36,'d66a00','ffbf08',1),
 (159.6,66,492,'bc5600','f89a00',1),(160.8,67.25,488,'a34200','ed8401',1),
 (161.4,68,483,'983c03','cb6202',1),(161.8,68.3,472,'853404','b75807',1),
 (162,68.5,463,'6a2707','984004',1),(162.15,68.6,459,'8b3800','b45a03',1)]:
  S,Zb=position(rad,wide,0)
  if wide==0 and depth>450:Zb=np.maximum(Zb,(depth-450)*.029)
  p=beltmap(S,Zb*sgn,depth)
  glow=.12+.65*np.exp(-((S+42)/194)**2)+.18*(.5+.5*cs(S/92))
  glow*=1 if sgn==1 else .59
  c=mix(rgb(dark),rgb(light),glow)
  if sgn==-1 and wide>49:c*=.80
  if wide==0 and prev is None:
   # start the wall at inner circle, taper to the same level as the body on sides
   p[:,1]+=2*(1-ease(100,184,abs(S)))
  ip=verts(p,c,0,16)
  if prev is not None:strip(prev,ip,mat)
  else:first=ip
  prev=ip
 # transition from vertical gold wall into inset violet lacquer
 for rad,wide,dep,dark,light in [
 (162.7,69,-4,'27112e','36113b'),(164,70,-4.5,'33103f','411654'),
 (165.3,71.5,-3.45,'4f1f63','612574'),(166.5,73,-1.8,'703381','9340a4'),
 (168,74.7,-.42,'633074','a355ba'),(170,77,0,'512466','80349b'),
 (172,80,0,'46215a','652479'),(174,83,0,'441d5b','662879')]:
  S,Zb=position(rad,wide,0)
  # Move to the sphere, constant projected arc along its surface
  theta=(S/490)*(1+.062*(1-ease(125,410,abs(S))))
  rr=np.sqrt((460+dep)**2-Zb**2)
  p=vec(sn(theta)*rr,-cs(theta)*rr,Zb*sgn)
  c=mix(rgb(dark),rgb(light),glow)
  c=mix(c,enamel(p),ease(166,174,rad))
  ip=verts(p,c,0,16);strip(prev,ip,1 if rad<163 else 0);prev=ip
 return first,prev,S,Zb
def hemisphere(sgn,colors):
 holes=[];norms=[]
 for i,color in enumerate(colors):
  rim,n=jewel(i,sgn,color);holes.append(rim);norms.append(n)
 inner,wall,S,Zb=belt(sgn)
 # real Tripo vertices projected back onto the undamaged mean shell, remove old settings
 sph=unit(vec(x,-y,z))*460
 h=sgn*sph[:,2]
 inds=np.where((h>86.2)&(h<432.5)&((sph@np.array(norms).T).max(1)<np.sqrt(460**2-151**2)))[0]
 # Evenly thin out dense scans where the former settings used to be
 p=sph[inds];keys=np.round(p/2.45).astype(int)
 inds=inds[np.unique(keys,axis=0,return_index=True)[1]]
 p=sph[inds].copy();he=p[:,2]*sgn
 S0=np.arctan2(p[:,0],-p[:,1])*460
 edge=np.interp(abs(S0),S[:K+1]*(460/490)*(1+.062*(1-ease(125,410,S[:K+1]))),Zb[:K+1])
 # Cut space for medallion by filtering the original points, preserve precise boundary.
 keep=(he>edge+3.8)
 p=p[keep];inds=inds[keep]
 print('cleaned source vertices',sgn,len(p))
 shell=verts(p,enamel(p))
 baseids=np.concatenate([shell,wall]+holes)
 pp=np.array(V)[baseids]
 hull=spatial.ConvexHull(pp)
 tr=hull.simplices
 # excise planar caps at each bezel and below band
 idx=np.r_[np.full(len(shell),-1),np.zeros(len(wall)),np.repeat(np.arange(1,8),N)]
 remove=(idx[tr].min(1)==idx[tr].max(1))&(idx[tr[:,0]]>=0)
 tr=tr[~remove]
 faces(baseids[tr],0)
 return inner
top=hemisphere(1,[0,1,6,4,2,5,3])
bottom=hemisphere(-1,[4,6,5,2,0,1,3])
# Join the original center to the frame, bolt is bisected with it in Blender.
ring=np.r_[top[:J+1][::-1],top[-1:-J:-1],bottom[-J:],bottom[:J]]
print(len(ring))
p=np.array(V)[ring]
ar=np.arctan2(p[:,2],p[:,0])
print(np.percentile(np.diff(np.unwrap(ar)),[0,10,50,90,100]))
ziploops(bolt[bound],ring,ba[bound],ar,3)
vv=np.array(V);ff=np.vstack(Fout).astype(np.int32)
mats=np.concatenate(M);uvf=np.vstack(UV)
# merge vertices at the common plane only
vv[np.abs(vv)<1e-8]=0
_,selected,remap=np.unique(np.c_[np.round(vv,7),np.where(vv[:,2]==0,0,np.arange(len(vv))+1)],axis=0,return_index=True,return_inverse=True)
ff=remap[ff]
vv=vv[selected]
edge,cnt=np.unique(np.sort(np.vstack([ff[:,[i,(i+1)%3]] for i in range(3)]),axis=1),axis=0,return_counts=True)
print('edge audit',np.unique(cnt,return_counts=True),len(vv),len(ff))
bad=edge[cnt!=2]
if len(bad): print(vv[bad[:6]])
np.savez('edit',v=vv.astype('f')*.001,f=ff,m=mats,uv=uvf.astype('f'),color=np.clip(np.array(Cout)[selected],0,255),weight=np.array(W)[selected],group=np.array(group)[selected])




