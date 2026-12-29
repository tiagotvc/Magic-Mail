import numpy as np,sys
sys.path.insert(0,'lib')
from scipy import optimize,ndimage,spatial
from PIL import Image
data=np.load('source.npz')
v,l,uv,f=map(data.get,['v','l','uv','f'])
tex=np.asarray(Image.open('texture0.png'))
def getC(uv):
 x,y=(uv*4096).astype(int).clip(0,4095).T;return tex[4095-y,x,:3]
C=np.zeros_like(v);C[l]=getC(uv)
r,g,b=C.T
gold=(r>160)&(g>62)&(b<60)
p=v[gold]
if __name__=='__main__':
 print(len(p),p.mean(0),np.linalg.eigh(np.cov(p.T)))
 for k in range(3):
  h=np.histogram(p[:,k],bins=45)[0];print(h)
 print('extreme',v[v.argmax(0)],v[v.argmin(0)])


