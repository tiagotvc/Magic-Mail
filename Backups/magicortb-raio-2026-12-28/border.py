import bpy,bmesh
from collections import Counter
def opened(obj):
 bm=bmesh.new();bm.from_mesh(obj.data)
 remove=[f for f in bm.faces if f.material_index==3 or len(f.verts)>10]
 bmesh.ops.delete(bm,geom=remove,context='FACES')
 return bm
if __name__=='__main__':
 for ob in bpy.context.scene.objects:
  if ob.type!='MESH':continue
  bm=opened(ob)
  edge=[e for e in bm.edges if e.is_boundary];print(ob.name,len(edge),Counter(f.material_index for e in edge for f in e.link_faces))
  edge=[e for e in edge if max(abs(v.co.z) for v in e.verts)>.00113]
  print('arc',len(edge))
  verts=sorted(set(v for e in edge for v in e.verts),key=lambda v:v.co.x)
  print('arc points',len(verts))
  for v in verts[:6]+verts[::24]+verts[-6:]:print(tuple(round(c*1000,3) for c in v.co))
  print('materials',ob.data.materials.keys())
  print('attrs',bm.verts.layers.float_color.keys(),bm.verts.layers.int.keys())
  bm.free()

