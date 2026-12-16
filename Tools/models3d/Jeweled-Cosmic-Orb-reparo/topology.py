import bpy, numpy as np, tempfile
from pathlib import Path
m=bpy.data.objects['geometry_0'].data
loops=np.empty(len(m.loops),np.int32)
m.loops.foreach_get('vertex_index',loops)
assert len(loops)==len(m.polygons)*3
np.save(Path(tempfile.gettempdir())/'orb_faces1412.npy',loops.reshape(-1,3))
print(len(m.vertices),len(m.edges),len(m.polygons),len(m.uv_layers),[x.name for x in m.attributes],len(m.materials))
