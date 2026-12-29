import bpy, numpy as np,bmesh
from mathutils.bvhtree import BVHTree
from collections import Counter
obs=[ob for ob in bpy.context.scene.objects if ob.type=='MESH']
for ob in obs:
 m=ob.data
 vs=np.empty(len(m.vertices)*3,'f');m.vertices.foreach_get('co',vs);vs=vs.reshape(-1,3)
 g=np.zeros(len(vs),'i');m.attributes['Elemento'].data.foreach_get('value',g)
 print(ob.name,ob.location[:],ob.dimensions[:],vs.min(0),vs.max(0),len(m.polygons),'invalid',m.validate(verbose=False))
 print('settings',np.unique(g,return_counts=True))
 bm=bmesh.new();bm.from_mesh(m)
 print('manifold',sum(not e.is_manifold for e in bm.edges),sum(not v.is_manifold for v in bm.verts),'vol',bm.calc_volume(signed=True))
 bm.free()
 bvh=BVHTree.FromObject(ob,bpy.context.evaluated_depsgraph_get())
 bad=[]
 for i,j in bvh.overlap(bvh):
  if i>=j:continue
  A=m.polygons[i];B=m.polygons[j]
  if set(A.vertices).isdisjoint(B.vertices):
   bad.append((i,j))
 print('self hits',len(bad),Counter((m.polygons[i].material_index,m.polygons[j].material_index) for i,j in bad),flush=True)
 for i,j in bad[:6]:print(i,j,tuple(round(a,5) for a in m.polygons[i].center),tuple(round(a,5) for a in m.polygons[j].center))
 if bad:
  np.save('bad'+str(np.sign(vs[0,2])),np.array([[m.polygons[i].center[:],m.polygons[j].center[:]] for i,j in bad]))
 print('minimum vertical clearance',np.abs(vs[(g>0)&(g<15),2]).min()-np.abs(vs[g==16,2]).max())
print('textures',[(i.name,bool(i.packed_file)) for i in bpy.data.images])

# Validate all fourteen local setting meshes against the yellow one after reloading
assert len(obs)==2
assert max(abs(obs[0].dimensions[i]-obs[1].dimensions[i]) for i in range(3))<1e-6
assert (obs[0].location-obs[1].location).length<1e-7
assert all(a.packed_file for a in bpy.data.images if a.name.startswith('magic_orb_'))
import math
sets=[]
for ob in sorted(obs,key=lambda q:q.name):
 m=ob.data
 g=np.zeros(len(m.vertices),'i');m.attributes['Elemento'].data.foreach_get('value',g)
 vs=np.empty(len(m.vertices)*3,'f');m.vertices.foreach_get('co',vs);vs=vs.reshape(-1,3)
 isup=ob==bpy.data.objects['magic orb 3d model']
 sign=1 if isup else -1
 assert np.min(sign*vs[:,2])>.00111
 for j in range(7):
  idx=1+j+(0 if isup else 7)
  a=j*math.pi/3;lat=sign*math.radians(90 if j==6 else 42.2)
  n=np.array([math.sin(a)*math.cos(lat),-math.cos(a)*math.cos(lat),math.sin(lat)])
  side=np.array([math.cos(a),math.sin(a),0])
  p=vs[g==idx]@np.column_stack([side,np.cross(n,side),n])
  assert len(p)==9072
  sets.append(p)
  print('setting',idx,'outer radius',np.linalg.norm(p[:,:2],axis=1).max(),'height',p[:,2].max())
for p in sets:
 assert np.max(abs(np.sort(p,axis=0)-np.sort(sets[0],axis=0)))<1e-6
print('PASS 14 equal settings; symmetric dimensions, 60 degrees; separate Z pivots at common origin.')

for ob in obs:
 m=ob.data
 gi=np.zeros(len(m.vertices),'i');m.attributes['Elemento'].data.foreach_get('value',gi)
 vs=np.zeros(3*len(gi),'f');m.vertices.foreach_get('co',vs);vs=vs.reshape(-1,3)
 mat=np.empty(len(m.polygons),'i');m.polygons.foreach_get('material_index',mat)
 lv=np.empty(len(m.loops),'i');m.loops.foreach_get('vertex_index',lv)
 st=np.empty(len(mat),'i');m.polygons.foreach_get('loop_start',st)
 for group in np.unique(gi[(gi>0)&(gi<15)]):
  sel=(mat>=4)&(mat<=10)&(gi[lv[st]]==group)
  ids=lv[st[sel,None]+np.arange(3)]
  pts=vs[ids]
  normal=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0])
  n=pts.mean(axis=(0,1))
  assert np.min(normal@n)>0
  print('dome',group,len(pts),'faces facing out')
print('PASS 14 domes winding, no folded triangles')


