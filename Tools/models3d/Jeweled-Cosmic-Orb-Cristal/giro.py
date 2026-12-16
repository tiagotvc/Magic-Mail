import bpy, tempfile,sys
from pathlib import Path
sc=bpy.context.scene
tmp=Path(tempfile.gettempdir())/'MM-Orb-Cristal-1614'/'giro'
tmp.mkdir(exist_ok=True,parents=True)
sc.render.resolution_x=sc.render.resolution_y=640
sc.eevee.taa_render_samples=4
sc.render.filepath=str(tmp/'orb')
sc.render.image_settings.compression=10
sc.frame_start=int(sys.argv[-2])
sc.frame_end=int(sys.argv[-1])
bpy.ops.render.render(animation=True)
