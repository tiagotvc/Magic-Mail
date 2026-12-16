"""Render the embedded Meshy base colour on the source model. No file writes to the .blend."""
import bpy, math
from pathlib import Path
root=Path(__file__).resolve().parent
sc=bpy.context.scene
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='FLAT'
sc.display.shading.color_type='TEXTURE'
sc.display.shading.show_specular_highlight=False
sc.cycles.samples=6
sc.cycles.use_adaptive_sampling=False
sc.cycles.use_denoising=False
sc.render.resolution_x=sc.render.resolution_y=720
sc.render.resolution_percentage=100
sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGBA'
sc.view_settings.view_transform='Standard'
sc.view_settings.look='None'
camera=bpy.data.objects.new('Original',bpy.data.cameras.new('Original'))
sc.collection.objects.link(camera)
camera.data.type='ORTHO'
camera.data.ortho_scale=2.24
az=math.radians(71)
camera.location=(7*math.sin(az),-7*math.cos(az),.63)
camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
sc.camera=camera
mat=bpy.data.objects['geometry_0'].data.materials[0]
nt=mat.node_tree
nt.nodes.active=nt.nodes['Image Texture']
sc.render.filepath=str(root/'Meshy.png')
bpy.ops.render.render(write_still=True)
