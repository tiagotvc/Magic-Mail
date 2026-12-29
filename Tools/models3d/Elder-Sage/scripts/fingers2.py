import bpy, sys, os, numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import mlib
args = sys.argv[sys.argv.index("--")+1:]
outblend = args[0]; GAIN=float(args[1]); THR=float(args[2]); CAP=float(args[3]); PASSES=int(args[4]); SM=int(args[5])
ob = bpy.data.objects['Mesh_0']; m = ob.data
co, col, vuv = mlib.vert_colors(m); T = mlib.tris(m)
r,g,b = col[:,0],col[:,1],col[:,2]
handbox = (np.abs(co[:,0])>0.44)&(co[:,2]<0.02)&(co[:,2]>-0.32)
s = col[handbox]
print("FIN handbox verts", handbox.sum(), "col mean", s.mean(0), "pct", np.percentile(s,[5,50,95],axis=0))
skin = handbox&(r>0.45)&(g>0.25)&(b>0.2)&(b>0.42*r)&(g<0.85*r)   # peach / nails, not gold (low blue)
print("FIN skin verts", skin.sum(), "bbox", co[skin].min(0), co[skin].max(0))
idx = np.where(skin)[0]; remap = -np.ones(len(co), np.int64); remap[idx] = np.arange(len(idx))
E = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]])
E = E[skin[E[:,0]]&skin[E[:,1]]]; a = remap[E[:,0]]; bb = remap[E[:,1]]
n = len(idx); deg = np.bincount(a, minlength=n).astype(np.float32); deg[deg==0]=1
def smooth(F, it):
    F = F.copy()
    for _ in range(it):
        acc = np.zeros_like(F); np.add.at(acc, a, F[bb]); F = 0.5*F + 0.5*acc/deg[:,None]
    return F
P = co[idx].astype(np.float32).copy(); P0 = P.copy()
# distance to non-skin border: freeze verts near the cuff
border = np.zeros(n, bool)
Eall = np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]])
mix = skin[Eall[:,0]] ^ skin[Eall[:,1]]
bv = np.unique(Eall[mix]); bv = bv[skin[bv]]; border[remap[bv]] = True
fall = border.astype(np.float32)[:,None]
fall = smooth(fall, 40)[:,0]; free = np.clip(1-fall*6,0,1)
no = np.empty(len(co)*3, np.float32); m.vertices.foreach_get('normal', no); N = no.reshape(-1,3)[idx]
Ns = smooth(N, 25); Ns /= (np.linalg.norm(Ns,axis=1)[:,None]+1e-9)
Ps = smooth(P, SM)
c = ((Ps-P)*N).sum(1)
t = np.clip((c-THR)/(GAIN*THR), 0, 1); t = t*t*(3-2*t)
d = smooth((CAP*t)[:,None], 8)[:,0]
d = smooth(np.maximum(d, CAP*t*0.6)[:,None], 3)[:,0]*free
P = P - Ns*d[:,None]
co[idx] = P
print("FIN moved>1mm", (d>0.001).sum(), "max", d.max())
m.vertices.foreach_set('co', co.ravel()); m.update()
vm = np.zeros(len(co), bool); vm[idx[d>0.0003]] = True
mlib.select_verts(m, vm)
bpy.context.view_layer.objects.active = ob
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='VERT')
bpy.ops.mesh.vertices_smooth(factor=0.5, repeat=PASSES)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.wm.save_as_mainfile(filepath=outblend, compress=False)
print("FIN saved")
