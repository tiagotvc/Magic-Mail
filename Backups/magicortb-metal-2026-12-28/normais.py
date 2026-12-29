import bpy,numpy as np,math
ob=bpy.data.objects['magic orb 3d model']
m=ob.data;g=np.zeros(len(m.vertices),'i');m.attributes['Elemento'].data.foreach_get('value',g)
ids=np.where(g==1)[0]
pts=np.array([m.vertices[i].co[:] for i in ids])*1000
a=math.radians(42.2)
side=[1,0,0];n=[0,-math.cos(a),math.sin(a)];up=np.cross(n,side)
p=pts@np.column_stack([side,up,n])
idx=np.full(len(g),-1);idx[ids]=np.arange(len(ids))
tr=np.array([f.vertices[:] for f in m.polygons if len(f.vertices)==3 and g[f.vertices[0]]==1 and f.material_index in (1,4)])
q=idx[tr]
def check(p):
 n=np.cross(p[q[:,1]]-p[q[:,0]],p[q[:,2]]-p[q[:,0]])
 k=n[:,2]<0
 print(k.sum(),n[:,2].min(),p[q[k]].mean(1)[:14])
check(p)
edges=np.vstack((q[:,[0,1]],q[:,[1,2]],q[:,[2,0]]));mask=np.linalg.norm(p[:,:2],axis=1)<98
for i in range(10):
 mean=np.array([np.bincount(edges[:,0],weights=x[edges[:,1]],minlength=len(p))/np.maximum(1,np.bincount(edges[:,0],minlength=len(p))) for x in p.T]).T
 p[mask]=p[mask]*.4+mean[mask]*.6
 if i in (0,1,3,9):check(p)

