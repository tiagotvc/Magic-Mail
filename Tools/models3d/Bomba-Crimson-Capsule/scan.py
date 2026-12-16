import bpy, numpy as np, tempfile,math
from pathlib import Path
from mathutils import Vector
tmp=Path(tempfile.gettempdir())/'MM-Crimson-Capsule'
tmp.mkdir(exist_ok=True)
root=Path(__file__).resolve().parent
sc=bpy.context.scene
mesh=max((o for o in sc.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
for o in list(sc.objects)[:12]: print(o.name,o.type,o.dimensions[:],o.location[:],o.rotation_euler[:],o.scale[:])
m=mesh.data
print('MESH',m.name,len(m.vertices),len(m.polygons),len(m.loops))
for mat in m.materials:
    for n in mat.node_tree.nodes:
        print(n.name,n.type,getattr(n,'image',None))
    mat.node_tree.nodes.active=mat.node_tree.nodes['Image Texture']
p=np.empty((len(m.vertices),3),'f')
m.vertices.foreach_get('co',p.ravel())
loops=np.empty(len(m.loops),'i')
m.loops.foreach_get('vertex_index',loops)
uv=np.empty((len(loops),2),'f')
m.uv_layers.active.data.foreach_get('uv',uv.ravel())
st=np.empty((len(p),2),'f')
st[loops]=uv
img=m.materials[0].node_tree.nodes['Image Texture'].image
w,h=img.size
pixels=np.empty((h,w,4),'f')
img.pixels.foreach_get(pixels.ravel())
col=pixels[(st[:,1]*h).astype(int)%h,(st[:,0]*w).astype(int)%w,:3]
print('bounds',p.min(0),p.max(0))
np.savez(tmp/'source.npz',p=p,col=col,f=loops)
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='FLAT'
sc.display.shading.color_type='TEXTURE'
sc.display.shading.show_specular_highlight=False
sc.render.resolution_x=sc.render.resolution_y=630
sc.render.resolution_percentage=100
sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGBA'
sc.view_settings.view_transform='Standard'
sc.view_settings.look='None'
camera=bpy.data.objects.new('Original',bpy.data.cameras.new('Original'))
sc.collection.objects.link(camera)
camera.data.type='ORTHO'
camera.data.ortho_scale=max(mesh.dimensions)*1.20
sc.camera=camera
for i,pos in enumerate([(0,-7,1.7),(6,4,3)]):
    camera.location=pos
    camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(root/('Meshy%d.png'%i))
    bpy.ops.render.render(write_still=True)
