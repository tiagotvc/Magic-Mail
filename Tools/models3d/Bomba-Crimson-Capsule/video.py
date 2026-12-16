import bpy,tempfile
from pathlib import Path
folder=Path(tempfile.gettempdir())/'MM-Crimson-Capsule'/'blender'
folder.mkdir(exist_ok=True)
sc=bpy.context.scene
sc.render.resolution_x=sc.render.resolution_y=720
sc.render.filepath=str(folder/'f')
sc.eevee.taa_render_samples=5
sc.render.image_settings.compression=12
sc.frame_end=121
bpy.ops.render.render(animation=True)
