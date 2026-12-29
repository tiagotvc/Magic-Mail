from fit import *
n=np.array([.005854,.78595,.618262])
e=np.cross(n,[1,0,0]);e/=np.linalg.norm(e);w=np.cross(e,n)
# x horizontal, y fwd, z vertical; w=e cross n points left
w=-w
u,t,d=P@w,P@e,P@n
s=np.hypot(u,t)
# inspect real surface normals and UV of the medallion & dome
if __name__=='__main__':
 print(w,e)
 for name,U,V,W,sz in [('front',x+.002,z+.011,y,.193),('yellow',u,t,d,.155)]:
  mask=(W>.4)&(np.abs(U)<sz)&(np.abs(V)<sz)
  print(name,mask.sum())
  from scipy.interpolate import LinearNDInterpolator
  # Vertex preview
  A,B=np.mgrid[-1:1:450j,-1:1:450j]*sz
  val=LinearNDInterpolator(np.c_[U[mask],V[mask]],np.c_[C[mask],W[mask]],fill_value=0)(B,-A)
  Image.fromarray(val[:,:,:3].astype('uint8')).save(name+'.png')
  for i in range(-160,170,10):
   j=(np.abs(V-i*.001)<.004)&(abs(U)<.004)&(W>.4)
   if j.any():print(i,np.round(np.percentile(W[j],[10,50,90]),4))

