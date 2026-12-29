import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); import rlib
outdir, elev, n, cell = a[1], float(a[2]), int(a[3]), int(a[4])
res, yaw = 900, 0.0
sc = bpy.context.scene
ob = bpy.data.objects['Mesh_0']; ob.rotation_mode = 'XYZ'; ob.rotation_euler[2] = math.radians(yaw)
for p in ob.data.polygons[:1]: pass
sc.render.resolution_x = sc.render.resolution_y = res
sc.render.film_transparent = True
sc.view_settings.view_transform = 'Standard'
e = math.radians(elev); d = 8
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co)
c.type = 'ORTHO'; c.ortho_scale = 2.39; c.shift_y = -0.04
co.location = (0, -d*math.cos(e), d*math.sin(e))
co.rotation_euler = (math.pi/2 - e, 0, 0); sc.camera = co
def L(loc, en, size, col=(1,1,1)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = en; l.size = size; l.color = col
    o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
L((-2.5,-3.5,4.5), 380, 4)            # principal, cima-esquerda
L((3.5,-3,1.5), 200, 5, (1,.95,.9))   # preenchimento
L((0,-5,-1.5), 120, 6, (.85,.8,1))    # baixo
L((2,4,3), 350, 3, (1,.9,.8))         # contorno
w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get('Background'); bg.inputs[0].default_value = (1,1,1,1); bg.inputs[1].default_value = 0.42

import numpy as np, os
os.makedirs(outdir + "/giro", exist_ok=True)
rlib.use_cycles(128)
if not os.path.exists(outdir + "/rest.png"): rlib.render(outdir + "/rest.png")
sc.render.resolution_x = sc.render.resolution_y = cell
sc.cycles.samples = 64
cols = 6; rows = (n + cols - 1) // cols
sheet = np.zeros((rows * cell, cols * cell, 4), np.float32)
for i in range(n):
    ob.rotation_euler[2] = math.radians(360.0 * i / n)
    p = outdir + "/giro/frame_%02d.png" % i
    rlib.render(p)
    im = bpy.data.images.load(p)
    px = np.array(im.pixels[:], dtype=np.float32).reshape(cell, cell, 4)
    r, cc = i // cols, i % cols
    y0 = (rows - 1 - r) * cell
    sheet[y0:y0 + cell, cc * cell:(cc + 1) * cell] = px
    bpy.data.images.remove(im)
o = bpy.data.images.new("s", cols * cell, rows * cell, alpha=True)
o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = outdir + "/spin.png"; o.file_format = 'PNG'; o.save()
print("TNT SHEET DONE")
