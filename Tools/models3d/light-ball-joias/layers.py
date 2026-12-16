"""Native transparent layers for independent 2D playback."""
import bpy,tempfile
from pathlib import Path
root=Path(tempfile.gettempdir())/'magic-mail-joias-141226'
root.mkdir(exist_ok=True)
sc=bpy.context.scene
sc.render.resolution_x=sc.render.resolution_y=160
sc.render.use_persistent_data=True
sc.render.image_settings.compression=12
sc.cycles.samples=16
pref=bpy.context.preferences.addons['cycles'].preferences
pref.compute_device_type='OPTIX'
pref.get_devices()
for d in pref.devices:d.use=d.type=='OPTIX'
if any(d.use for d in pref.devices):sc.cycles.device='GPU'
sc.frame_set(1)
for index,key in enumerate(['topo','base','centro']):
    for coll in bpy.data.collections:
        if coll.name[:2] in ('01','02','03'):coll.hide_render=int(coll.name[:2])!=index+1
    sc.render.filepath=str(root/(key+'-'))
    if index==2:
        sc.frame_set(1)
        sc.render.filepath=str(root/'centro.png')
        bpy.ops.render.render(write_still=True)
    else:
        bpy.ops.render.render(animation=True)
