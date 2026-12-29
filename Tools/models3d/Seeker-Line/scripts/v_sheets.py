# Seeker de combo (line + seeker, bomba + seeker): folha do voo de frente (8 quadros de 384 px, 4 colunas, quadro 0 em
# cima a esquerda) com as asas batendo, e a imagem parada de frente. As asas sao recortadas da malha unica pela posicao
# (fora da esfera do corpo, nos lados, em cima) e giram em torno do ombro. Derivado do s_sheets.py do seeker lanterna.
# args: rlib_dir look_dir outdir elev modo(test|sheet) [metal] [sat]
import bpy, sys, math, os, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[1]); import rlib, s_look
outdir, elev, mode = a[2], float(a[3]), a[4]
metal = float(a[5]) if len(a) > 5 else 0.5
sat = float(a[6]) if len(a) > 6 else 1.1
FRAMES, CELL, COLS, FLAP, LIFT = 8, 384, 4, 30.0, 4.0
sc = bpy.context.scene
ob = bpy.data.objects['Mesh_0']; ob.rotation_mode = 'XYZ'
sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
e = math.radians(elev); d = 8
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co)
c.type = 'ORTHO'; c.ortho_scale = 2.3; c.shift_y = 0.0
co.location = (0, -d*math.cos(e), d*math.sin(e)); co.rotation_euler = (math.pi/2 - e, 0, 0); sc.camera = co
def L(loc, en, size, col=(1,1,1)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = en; l.size = size; l.color = col
    o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0,0,0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
L((-2.5,-3.5,4.5), 270, 4); L((3.5,-3,1.5), 150, 5, (1,.95,.9)); L((0,-5,-1.5), 120, 6, (.85,.8,1)); L((2,4,3), 260, 3, (1,.9,.8))
w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get('Background'); bg.inputs[0].default_value = (1,1,1,1); bg.inputs[1].default_value = 0.34
# cartoon leve: sem mexer no matiz; um pouco mais de cor e menos espelho no metal
s_look.cartoon(hue_purple=0.0, sat_purple=sat, val_purple=1.0, hue_gold=0.0, sat_gold=sat, val_gold=1.0, metal=metal, rough_min=0.3)
# fogo dentro das janelas (vidro afundado em relacao a casca): a[7] = roxo | laranja
if len(a) > 7 and a[7] == 'roxo':
    s_look.fire(strength=0.75, centre=(0.0, 0.014, -0.205), rin=0.585, rout=0.62, zmin=-0.57, zmax=0.10, c0=(0.16, 0.01, 0.62, 1), c1=(0.58, 0.26, 1.0, 1), cm=(0.36, 0.05, 0.95, 1))

m = ob.data; n = len(m.vertices)
base = np.empty(n * 3, np.float32); m.vertices.foreach_get('co', base); base = base.reshape(-1, 3)
centre = np.array([0.0, 0.0, -0.15], np.float32)
dist = np.linalg.norm(base - centre, axis=1)
def smooth(x, lo, hi): t = np.clip((x - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
weight = smooth(dist, 0.72, 0.84) * smooth(np.abs(base[:, 0]), 0.36, 0.52) * smooth(base[:, 2], 0.10, 0.26)
print("WINGS verts", int((weight > 0.5).sum()), "of", n)
def pose(angle_deg):
    v = base.copy()
    for side in (1.0, -1.0):
        sel = (base[:, 0] * side > 0) & (weight > 0)
        piv = np.array([0.56 * side, 0.0, 0.24], np.float32)
        ang = math.radians(angle_deg) * weight[sel] * side
        p = base[sel] - piv
        cs, sn = np.cos(ang), np.sin(ang)
        x = p[:, 0] * cs - p[:, 2] * sn; z = p[:, 0] * sn + p[:, 2] * cs
        v[sel, 0] = x + piv[0]; v[sel, 2] = z + piv[2]
    m.vertices.foreach_set('co', v.ravel()); m.update()

if len(a) > 7 and a[7] == 'laranja':      # barril alado: fogo laranja atras das ripas
    s_look.fire(strength=1.0, centre=(-0.001, 0.014, -0.167), rin=0.585, rout=0.60, zmin=-0.48, zmax=0.19, c1=(1.0, 0.66, 0.10, 1), cm=(1.0, 0.40, 0.02, 1))
os.makedirs(outdir + "/voo", exist_ok=True)
rlib.use_cycles(96)
if mode == 'test':
    sc.render.resolution_x = sc.render.resolution_y = 512
    for name, ang in (("teste-asa-cima", LIFT + FLAP), ("teste-asa-baixo", LIFT - FLAP)):
        pose(ang); rlib.render(outdir + "/" + name + ".png")
    print("SEEKER TEST DONE"); raise SystemExit
sc.render.resolution_x = sc.render.resolution_y = 512
pose(LIFT); rlib.render(outdir + "/rest.png")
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
