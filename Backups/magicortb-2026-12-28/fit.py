from base import *
ctr=np.array([0.,0.,.49])
D=v-ctr
Z=np.array([0.,-.19,.98])
for step in [.16,.11,.09,.08,.075,.07,.06,.05,.043,.036]*2:
 q=v[gold & (abs(D@Z)<step)]
 Z=np.linalg.eigh(np.cov(q.T))[1][:,0];Z*=np.sign(Z[2])
 ctr+=Z*((q.mean(0)-ctr)@Z)
 D=v-ctr
print('center',ctr,'vertical',Z)
X=np.cross(Z,[0,-1,0]);X/=np.linalg.norm(X);F=np.cross(Z,X)*-1
def polar():
 P=D@np.column_stack([X,F,Z]);x,y,z=P.T
 a=np.arctan2(x,y);h=np.arctan2(z,np.hypot(x,y));R=np.linalg.norm(P,axis=1)
 return P,x,y,z,a,h,R
P,x,y,z,a,h,R=polar()
if __name__=='__main__':
 def points(a,h,C,file):
  xy=np.column_stack([a,-h])*230+[724,362]
  im=np.zeros((725,1449,3),np.uint8)
  for i,j in [(1,0),(0,1),(1,1),(0,0)]:
   ix,iy=(xy+[i,j]).astype(int).T;im[iy,ix]=C
  Image.fromarray(im).save(file+'.png')
 points(a,h,C,'chart')
 print('range',P.min(0),P.max(0))
 for t in range(-180,180,10):
  ii=(a>np.radians(t))&(a<np.radians(t+10))&(abs(z)<.15)&gold
  print(t,np.round([z[ii].min(),z[ii].max(),R[ii].max()],4))

