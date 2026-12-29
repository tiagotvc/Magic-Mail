import bpy, numpy as np
from collections import Counter
from mathutils import Vector
for ob in bpy.context.scene.objects:
 if ob.type!='MESH':continue
 m=ob.data;print(ob.name,Counter(f.material_index for f in m.polygons))
 for z in [5,25,40,60]:
  p=Vector((.001,-.51,z*.001*(1 if 'Inferior' not in ob.name else -1)))
  for _ in range(5):
   ok,hit,n,i=ob.ray_cast(p,(0,1,0))
   if not ok:break
   f=m.polygons[i]
   if hit.y>0:break
   print(z,round(hit.y,6),n.y,i,f.material_index,[(round(m.vertices[k].co.x*1000,1),round(m.vertices[k].co.z*1000,1)) for k in f.vertices][:6])
   p=hit+Vector((0,.00001,0))

