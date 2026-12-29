import bpy, numpy as np
o = bpy.data.objects[0]; m = o.data; n = len(m.vertices)
co = np.empty(n * 3, np.float32); m.vertices.foreach_get('co', co); co = co.reshape(n, 3)
r = np.hypot(co[:, 1], co[:, 2] - 0.416)
b = np.clip(((co[:, 0] + 0.5) * 100).astype(int), 0, 99)
mx = np.zeros(100); np.maximum.at(mx, b, r)
print("PROFILE", " ".join("%d:%.3f" % (i, mx[i]) for i in range(0, 50)))
print("YC", co[:, 1].mean(), co[:, 2].mean())
