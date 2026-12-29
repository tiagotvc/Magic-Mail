import bpy, numpy as np
m = bpy.data.objects['Mesh_0'].data
v = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', v); v = v.reshape(-1, 3)
# esfera do corpo: ajuste por mínimos quadrados nos vértices de baixo (z < -0.3), longe das asas
low = v[v[:, 2] < -0.35]
A = np.c_[2 * low, np.ones(len(low))]; b = (low ** 2).sum(1)
sol = np.linalg.lstsq(A, b, rcond=None)[0]; c = sol[:3]; R = float(np.sqrt(sol[3] + (c ** 2).sum()))
print("PROBE centre", c.round(3), "R", round(R, 3))
d = np.linalg.norm(v - c, axis=1)
front = (np.abs(v[:, 0]) < 0.35) & (v[:, 1] < -0.2)
for z0 in np.arange(-0.7, 0.45, 0.05):
    s = front & (v[:, 2] >= z0) & (v[:, 2] < z0 + 0.05)
    if s.sum(): print("PROBE z %.2f n %6d  r min %.3f p10 %.3f med %.3f max %.3f" % (z0, s.sum(), d[s].min(), np.percentile(d[s], 10), np.median(d[s]), d[s].max()))
