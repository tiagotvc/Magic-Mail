# Seeker lanterna: imagem parada (512) e folha do voo (8 quadros de 384 px, 4 colunas, quadro 0 em cima à esquerda)
# com as asas batendo. As asas são recortadas da malha única pela posição (fora da esfera do corpo, nos lados) e
# giram em torno do ombro, com peso suave na raiz para não rasgar.
import bpy, sys, math, os, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[1]); import rlib, s_look
outdir, elev = a[2], float(a[3])
FRAMES, CELL, COLS, FLAP, LIFT = 8, 384, 4, 32.0, 6.0
sc = bpy.context.scene
ob = bpy.data.objects['Mesh_0']; ob.rotation_mode = 'XYZ'
ob.rotation_euler[2] = math.radians(float(a[5])) if len(a) > 5 else 0.0      # de lado (três quartos): negativo vira a frente para a esquerda
sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
e = math.radians(elev); d = 8
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co)
c.type = 'ORTHO'; c.ortho_scale = 2.3; c.shift_y = -0.03
co.location = (0, -d*math.cos(e), d*math.sin(e)); co.rotation_euler = (math.pi/2 - e, 0, 0); sc.camera = co
def L(loc, en, size, col=(1,1,1)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = en; l.size = size; l.color = col
    o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
L((-2.5,-3.5,4.5), 270, 4); L((3.5,-3,1.5), 150, 5, (1,.95,.9)); L((0,-5,-1.5), 120, 6, (.85,.8,1)); L((2,4,3), 260, 3, (1,.9,.8))
w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get('Background'); bg.inputs[0].default_value = (1,1,1,1); bg.inputs[1].default_value = 0.34
if len(a) > 4 and a[4] == 'luck':
    # vers�o luck (laranja e prata): s� aviva o laranja; o fogo fica mais claro para destacar do corpo laranja
    s_look.cartoon(hue_purple=0.0, sat_purple=1.0, val_purple=1.0, hue_gold=-0.008, sat_gold=1.15, val_gold=0.93, metal=0.65, rough_min=0.32)
    s_look.fire(strength=1.0, c0=(0.20, 0.02, 0.70, 1), c1=(0.66, 0.36, 1.0, 1), cm=(0.42, 0.08, 1.0, 1))      # fogo roxo
else:
    s_look.cartoon(); s_look.fire()

m = ob.data; n = len(m.vertices)
base = np.empty(n * 3, np.float32); m.vertices.foreach_get('co', base); base = base.reshape(-1, 3)
centre = np.array([-0.001, 0.024, -0.246], np.float32)
dist = np.linalg.norm(base - centre, axis=1)
def smooth(x, lo, hi): t = np.clip((x - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
weight = smooth(dist, 0.70, 0.82) * smooth(np.abs(base[:, 0]), 0.36, 0.46) * smooth(base[:, 2], -0.20, -0.05)
print("WINGS verts", int((weight > 0.5).sum()), "of", n)
def pose(angle_deg):
    v = base.copy()
    for side in (1.0, -1.0):
        sel = (base[:, 0] * side > 0) & (weight > 0)
        piv = np.array([0.52 * side, 0.0, 0.10], np.float32)
        ang = math.radians(angle_deg) * weight[sel] * side      # ponta sobe com ângulo positivo dos dois lados
        p = base[sel] - piv
        cs, sn = np.cos(ang), np.sin(ang)
        x = p[:, 0] * cs - p[:, 2] * sn; z = p[:, 0] * sn + p[:, 2] * cs
        v[sel, 0] = x + piv[0]; v[sel, 2] = z + piv[2]
    m.vertices.foreach_set('co', v.ravel()); m.update()

os.makedirs(outdir + "/voo", exist_ok=True)
rlib.use_cycles(128)
sc.render.resolution_x = sc.render.resolution_y = 512
pose(0.0); rlib.render(outdir + "/rest.png")
sc.render.resolution_x = sc.render.resolution_y = CELL; sc.cycles.samples = 72
rows = (FRAMES + COLS - 1) // COLS
sheet = np.zeros((rows * CELL, COLS * CELL, 4), np.float32)
for i in range(FRAMES):
    pose(LIFT + FLAP * math.sin(2 * math.pi * i / FRAMES))
    p = outdir + "/voo/frame_%02d.png" % i
    rlib.render(p)
    im = bpy.data.images.load(p)
    px = np.array(im.pixels[:], dtype=np.float32).reshape(CELL, CELL, 4)
    r, cc = i // COLS, i % COLS
    sheet[(rows - 1 - r) * CELL:(rows - r) * CELL, cc * CELL:(cc + 1) * CELL] = px
    bpy.data.images.remove(im)
o = bpy.data.images.new("s", COLS * CELL, rows * CELL, alpha=True)
o.pixels.foreach_set(sheet.ravel()); o.filepath_raw = outdir + "/fly.png"; o.file_format = 'PNG'; o.save()
print("SEEKER SHEET DONE")
