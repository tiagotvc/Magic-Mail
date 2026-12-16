import bpy,numpy as np,tempfile
from pathlib import Path
tmp=Path(tempfile.gettempdir())/'MM-Orb-Model-1614'
tmp.mkdir(exist_ok=True)
m=bpy.data.objects['Mesh_0'].data
p=np.empty((len(m.vertices),3),'f')
m.vertices.foreach_get('co',p.ravel())
loops=np.empty(len(m.loops),'i')
m.loops.foreach_get('vertex_index',loops)
assert len(loops)==len(m.polygons)*3
uv=np.empty((len(loops),2),'f')
m.uv_layers.active.data.foreach_get('uv',uv.ravel())
st=np.empty((len(p),2),'f')
st[loops]=uv
img=bpy.data.images['Image_0']
w,h=img.size
pixels=np.empty((h,w,4),'f')
img.pixels.foreach_get(pixels.ravel())
col=pixels[(st[:,1]*h).astype(int)%h,(st[:,0]*w).astype(int)%w,:3]
print('mesh',p.shape,len(m.edges),len(m.polygons),p.min(0),p.max(0),'color',np.percentile(col,[1,50,99],axis=0))
np.savez(tmp/'input.npz',p=p,f=loops.reshape(-1,3),color=col)
for a in np.arange(-1,1,.05):
 sel=(p[:,2]>=a)&(p[:,2]<a+.05)
 if not np.any(sel):continue
 q=p[sel];r=np.linalg.norm(q,axis=1)
 print('%+.3f'%a,len(q),np.round(np.percentile(r,[3,40,85,99]),3),np.round(np.median(col[sel],axis=0),2))
