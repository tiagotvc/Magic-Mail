import bpy, tempfile, sys
from pathlib import Path
root=Path(tempfile.gettempdir())/'magic-mail-joias-141226'
root.mkdir(exist_ok=True)
sc=bpy.context.scene
assert sc.frame_end==144
sc.render.resolution_x=sc.render.resolution_y=720
sc.render.use_persistent_data=True
sc.render.image_settings.compression=12
sc.render.use_overwrite=False
sc.render.filepath=str(root/'frame-')
sc.cycles.samples=14
if 'cpu' not in sys.argv:
    pref=bpy.context.preferences.addons['cycles'].preferences
    pref.compute_device_type='OPTIX'
    pref.get_devices()
    for d in pref.devices:d.use=d.type=='OPTIX'
    if any(d.use for d in pref.devices):sc.cycles.device='GPU'
print(sc.cycles.device,flush=True)
bpy.ops.render.render(animation=True)
