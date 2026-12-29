import bpy,numpy as np
for ob in bpy.context.scene.objects:
 print(ob.name,ob.type,ob.matrix_world,ob.dimensions)
 if ob.type!='MESH':continue
 m=ob.data
 print(m.name,len(m.vertices),len(m.polygons),m.uv_layers.keys(),m.attributes.keys(),m.materials.keys())
 def get(a,key,n,t=np.float32):
  r=np.zeros(len(a)*n,t);a.foreach_get(key,r);return r.reshape(-1,n)
 v=get(m.vertices,'co',3);print(v.min(0),v.max(0))
 np.savez('source',v=v,l=get(m.loops,'vertex_index',1,np.int32).ravel(),uv=get(m.uv_layers.active.data,'uv',2),f=get(m.loop_triangles,'loops',3,np.int32))
 for ma in m.materials:
  for n in ma.node_tree.nodes: print(n.name,getattr(n,'image',None))
for i,img in enumerate(bpy.data.images):
 print(i,img.name,img.filepath,img.packed_file,img.size[:],img.colorspace_settings.name)
 if img.packed_file: open('texture%d.png'%i,'wb').write(img.packed_file.data)

