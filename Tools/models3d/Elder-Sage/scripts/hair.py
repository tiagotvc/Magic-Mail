import bpy, sys, os, numpy as np, math
sys.path.insert(0, os.path.dirname(__file__))
import mlib
from mathutils import kdtree
args = sys.argv[sys.argv.index("--")+1:]
outblend = args[0]; ANG = math.radians(float(args[1])); RINGS = int(args[2]); PUSH = float(args[3])
ob = bpy.data.objects['Mesh_0']; m = ob.data
bpy.context.view_layer.objects.active = ob; ob.select_set(True)
def classify(col):
    mx = col.max(1); mn = col.min(1); sat = (mx-mn)/(mx+1e-6)
    purple = (col[:,2]>col[:,0]*1.15)&(col[:,2]>col[:,1]*1.3)&(sat>0.3)
    white = (sat<0.18)&(mx>0.35)
    return white, purple
co, col, vuv = mlib.vert_colors(m); T = mlib.tris(m)
white, purple = classify(col)
box = (np.abs(co[:,0])<0.2)&(co[:,1]>0.03)&(co[:,1]<0.3)&(co[:,2]>0.45)&(co[:,2]<0.64)
E = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]); a,b = E[:,0],E[:,1]
seam = ((white[a]&purple[b])|(purple[a]&white[b]))&box[a]&box[b]
sel = np.zeros(len(co), bool); sel[np.unique(E[seam])] = True
for _ in range(RINGS):
    g = sel.copy(); g[a[sel[b]]] = True; g[b[sel[a]]] = True; sel = g
fsel = sel[T].any(1)
print("HAIR delete faces", fsel.sum(), "verts", sel.sum())
mlib.select_faces(m, fsel)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE')
bpy.ops.mesh.delete(type='FACE')
bpy.ops.object.mode_set(mode='OBJECT')
n1 = len(m.polygons)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='EDGE')
bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.mesh.select_non_manifold()
bpy.ops.mesh.fill_holes(sides=0)
bpy.ops.object.mode_set(mode='OBJECT')
n2 = len(m.polygons)
print("HAIR polys after delete", n1, "after fill", n2)
assert n1 > 2000000, 'delete removed too much'
# UVs of new faces: collapse to uv of first vertex (from old faces)
nl = len(m.loops)
lv = np.empty(nl, np.int32); m.loops.foreach_get('vertex_index', lv)
uv = np.empty(nl*2, np.float32); m.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1,2)
ls = np.empty(n2, np.int32); m.polygons.foreach_get('loop_start', ls)
lt = np.empty(n2, np.int32); m.polygons.foreach_get('loop_total', lt)
old_end = ls[n1] if n2>n1 else nl
vuv = np.zeros((len(m.vertices),2), np.float32); vuv[lv[:old_end]] = uv[:old_end]
newv = set()
for p in range(n1, n2):
    s, t = ls[p], lt[p]
    uv[s:s+t] = vuv[lv[s]]
    newv.update(lv[s:s+t].tolist())
m.uv_layers[0].data.foreach_set('uv', uv.ravel())
print("HAIR new faces", n2-n1, "sizes", sorted(set(lt[n1:n2].tolist())), "cap verts", len(newv))
# triangulate ngons
mlib.select_faces(m, np.arange(n2)>=n1)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE')
bpy.ops.mesh.quads_convert_to_tris(quad_method='BEAUTY', ngon_method='BEAUTY')
bpy.ops.object.mode_set(mode='OBJECT')
# recompute arrays
co, col, vuv = mlib.vert_colors(m); white, purple = classify(col)
n = len(co)
pivot = np.array([0.0, 0.085, 0.705], np.float32)
pony = white&(co[:,1]>0.055)&(co[:,2]>0.5)&(co[:,2]<0.74)&(np.abs(co[:,0])<0.1)
d = np.linalg.norm(co-pivot, axis=1)
w = np.clip((d-0.01)/(0.07-0.01),0,1); w = w*w*(3-2*w); wy = np.clip((co[:,1]-0.06)/(0.1-0.06),0,1); wy = wy*wy*(3-2*wy); w = w*wy; w[~pony] = 0
# contact centre (for cape push)
capev = purple&(np.abs(co[:,0])<0.2)&(co[:,1]>0.03)&(co[:,1]<0.3)&(co[:,2]>0.45)&(co[:,2]<0.64)
cc = np.array([0.0, 0.105, 0.585], np.float32)
dc = np.linalg.norm(co-cc, axis=1)
wc = np.exp(-(dc/0.045)**2); wc[~capev] = 0
no = np.empty(n*3, np.float32); m.vertices.foreach_get('normal', no); no = no.reshape(-1,3)
co2 = co.copy()
# rotate ponytail about X through pivot, per-vertex angle
th = ANG*w; c, s = np.cos(th), np.sin(th)
y = co[:,1]-pivot[1]; z = co[:,2]-pivot[2]
co2[:,1] = pivot[1] + y*c - z*s
co2[:,2] = pivot[2] + y*s + z*c
# push cape inward along its normal
co2 -= no*(PUSH*wc)[:,None]
m.vertices.foreach_set('co', co2.ravel()); m.update()
# gap check
pi = np.where(pony&(w>0.5))[0]; ci = np.where(capev)[0]
kd = kdtree.KDTree(len(ci))
for i,k in enumerate(ci): kd.insert(co2[k], i)
kd.balance()
dmin = 9; 
for k in pi[::7]:
    _,_,dd = kd.find(co2[k]); dmin = min(dmin, dd)
print("HAIR min gap ponytail-cape", round(dmin,4), "pony verts", pony.sum())
# local smooth around caps
vs = np.zeros(n, bool); vs[list(newv)] = True if len(newv)<=n else False
T = mlib.tris(m); E = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]); a,b = E[:,0],E[:,1]
for _ in range(6):
    g = vs.copy(); g[a[vs[b]]] = True; g[b[vs[a]]] = True; vs = g
mlib.select_verts(m, vs)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='VERT')
bpy.ops.mesh.vertices_smooth(factor=0.5, repeat=8)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.wm.save_as_mainfile(filepath=outblend, compress=False)
print("HAIR saved", outblend)
