# Run on the untouched Meshy .blend with Blender in background mode.
import bpy,numpy as np,os,tempfile
from pathlib import Path
root=Path(__file__).resolve().parent
m=bpy.data.objects['geometry_0'].data
p=np.empty((len(m.vertices),3),np.float32)
m.vertices.foreach_get('co',p.ravel())
print('mesh:',len(p),len(m.polygons),p.min(0),p.max(0))
uvs=m.uv_layers.active.data
uv=np.empty((len(uvs),2),np.float32)
uvs.foreach_get('uv',uv.ravel())
indices=np.empty(len(m.loops),np.int32)
m.loops.foreach_get('vertex_index',indices)
st=np.empty((len(p),2),np.float32)
st[indices]=uv
img=bpy.data.images['Image_0']
w,h=img.size
field=np.empty((h,w,4),np.float32)
img.pixels.foreach_get(field.ravel())
rgb=field[(st[:,1]*h).astype(int)%h,(st[:,0]*w).astype(int)%w,:3]
rgb=np.clip(1.055*np.power(rgb,1/2.4)-.055,0,1)
print('color',np.round(np.percentile(rgb,[10,50,90],axis=0),2))
np.savez(Path(tempfile.gettempdir())/'orb_meshy_1412.npz',p=p,col=rgb)
for a in np.arange(-1,1,.05):
 sel=(p[:,2]>=a)&(p[:,2]<a+.05)
 if not np.any(sel):continue
 q=p[sel];r=np.linalg.norm(q,axis=1)
 print('%+.3f'%a,len(q),np.round(np.percentile(r,[5,40,85,99]),3),np.round(np.median(rgb[sel],axis=0),2))
