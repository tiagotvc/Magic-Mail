import bpy, numpy as np
for o in bpy.data.objects: print("OBJ", o.name, o.type)
print("MATS", [m.name for m in bpy.data.materials])
m = bpy.data.objects['Mesh_0'].data
v = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', v); v = v.reshape(-1, 3)
print("PROBE n", len(v), "min", v.min(0).round(3), "max", v.max(0).round(3))
ax = np.abs(v[:, 0])
for x0 in np.arange(0.2, 1.05, 0.05):
    s = (ax >= x0) & (ax < x0 + 0.05)
    if s.sum(): print("PROBE |x| %.2f n %7d  z %.2f..%.2f  y %.2f..%.2f" % (x0, s.sum(), v[s, 2].min(), v[s, 2].max(), v[s, 1].min(), v[s, 1].max()))
for z0 in np.arange(-0.9, 1.0, 0.1):
    s = (v[:, 2] >= z0) & (v[:, 2] < z0 + 0.1)
    if s.sum(): print("PROBE z %.1f n %7d  |x| max %.2f p90 %.2f" % (z0, s.sum(), ax[s].max(), np.percentile(ax[s], 90)))
