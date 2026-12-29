# Batalha (prototipo): mapa top-down do mago das trevas e inimigos provisorios, tudo modelado por codigo.
# args: rlib_dir outdir what(map|tower|castle)
import bpy, sys, math, random
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); import rlib
outdir, what = a[1], a[2]
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
sc = bpy.context.scene
E = math.radians(58.0); K = 1.0 / math.sin(E)      # o chao estica em Y para a casa sair quadrada na imagem
random.seed(7)

def mat(name, col, rough=0.85, emit=None, strength=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough
    if emit: b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = strength
    return m
def put(o, m, smooth=False):
    o.data.materials.append(m)
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    return o
def box(loc, size, m, rot=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc); o = bpy.context.object
    o.scale = size; o.rotation_euler[2] = rot; return put(o, m)
def cyl(loc, r, h, m, verts=24, r2=None):
    if r2 is None: bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc)
    else: bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=h, location=loc)
    return put(bpy.context.object, m, True)
def ball(loc, r, m, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=loc); o = bpy.context.object
    o.scale = scale; return put(o, m)

STONE = mat('pedra', (0.20, 0.18, 0.28)); STONE2 = mat('pedra2', (0.28, 0.25, 0.38))
ROOF = mat('telhado', (0.34, 0.10, 0.55), 0.6); GOLD = mat('ouro', (0.85, 0.55, 0.12), 0.45)
GLOW = mat('brilho', (0.7, 0.3, 1.0), 0.4, (0.75, 0.30, 1.0), 2.2)
FIRE = mat('fogo', (1.0, 0.6, 0.2), 0.4, (1.0, 0.55, 0.15), 2.5)

def lights():
    rlib.world_color((0.26, 0.20, 0.42), 0.5)
    rlib.add_light('SUN', (-4, -6, 10), 3.2, (1.0, 0.92, 0.85), target=(0, 0, 0))
    rlib.add_light('SUN', (6, 2, 6), 1.0, (0.6, 0.5, 1.0), target=(0, 0, 0))

def camera(centre_v, wide, tall, res_wide):
    # v = distancia no chao ja projetada (1 = uma casa na imagem)
    target = Vector((0, centre_v * K, 0)); d = 40
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); sc.collection.objects.link(o)
    c.type = 'ORTHO'; c.ortho_scale = max(wide, tall); c.clip_end = 200
    o.location = target + Vector((0, -d * math.cos(E), d * math.sin(E))); o.rotation_euler = (math.pi / 2 - E, 0, 0)
    sc.camera = o
    sc.render.resolution_x = res_wide; sc.render.resolution_y = int(round(res_wide * tall / wide))

def tower(x, v, s=1.0):
    y = v * K
    cyl((x, y, 0.15 * s), 0.92 * s, 0.3 * s, STONE2, 10)
    cyl((x, y, 0.95 * s), 0.74 * s, 1.5 * s, STONE, 10)
    cyl((x, y, 1.78 * s), 0.9 * s, 0.26 * s, STONE2, 10)
    for i in range(8):
        an = i * math.pi / 4 + math.pi / 8
        box((x + math.cos(an) * 0.78 * s, y + math.sin(an) * 0.78 * s, 2.02 * s), (0.3 * s, 0.3 * s, 0.26 * s), STONE2, an)
    cyl((x, y, 2.45 * s), 0.62 * s, 1.1 * s, ROOF, 10, 0.02)
    ball((x, y, 3.08 * s), 0.16 * s, GLOW)
    box((x, y - 0.74 * s, 1.05 * s), (0.26 * s, 0.1 * s, 0.46 * s), FIRE)
    box((x, y - 0.76 * s, 0.42 * s), (0.42 * s, 0.1 * s, 0.6 * s), mat('porta', (0.10, 0.07, 0.14)))
    cyl((x, y, 1.62 * s), 0.76 * s, 0.07 * s, GOLD, 10)

def castle(x, v):
    y = v * K
    box((x, y, 0.15), (3.2, 2.0, 0.3), STONE2)
    box((x, y + 0.1, 0.95), (2.0, 1.3, 1.5), STONE)
    box((x, y + 0.1, 1.78), (2.2, 1.5, 0.22), STONE2)
    for i in range(5): box((x - 0.9 + i * 0.45, y - 0.62, 2.0), (0.26, 0.26, 0.24), STONE2)
    box((x, y - 0.57, 0.62), (0.7, 0.12, 0.95), GLOW)
    box((x, y - 0.6, 1.25), (0.9, 0.1, 0.12), GOLD)
    for sx in (-1, 1):
        tx = x + sx * 1.22
        cyl((tx, y, 1.25), 0.46, 2.2, STONE, 10)
        cyl((tx, y, 2.42), 0.56, 0.2, STONE2, 10)
        cyl((tx, y, 3.0), 0.5, 1.0, ROOF, 10, 0.02)
        ball((tx, y, 3.56), 0.12, GLOW)
        box((tx, y - 0.46, 1.5), (0.18, 0.08, 0.36), FIRE)
    cyl((x, y + 0.2, 2.7), 0.6, 1.6, ROOF, 4, 0.02)
    ball((x, y + 0.2, 3.6), 0.2, GLOW)

lights()
if what == 'map':
    WIDE, TALL, ZONE0, ZROWS = 11.0, 22.0, 10.0, 5      # em casas: largura, altura, onde a zona comeca, linhas da zona
    grass = mat('grama', (0.07, 0.16, 0.13))
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, TALL * 0.5 * K, -0.02)); g = bpy.context.object
    g.scale = (WIDE + 4, (TALL + 6) * K, 1); put(g, grass)
    ta = mat('casaA', (0.13, 0.26, 0.20)); tb = mat('casaB', (0.17, 0.32, 0.24)); rim = mat('borda', (0.24, 0.20, 0.36))
    box((0, (ZONE0 + ZROWS * 0.5) * K, 0.0), (9.3, (ZROWS + 0.3) * K, 0.04), rim)
    for r in range(ZROWS):
        for c in range(9):
            box((c - 4, (ZONE0 + r + 0.5) * K, 0.03), (0.96, 0.96 * K, 0.06), ta if (c + r) % 2 == 0 else tb)
    # caminho de pedra subindo pelo meio, acima da zona
    pa = mat('caminhoA', (0.30, 0.27, 0.40)); pb = mat('caminhoB', (0.24, 0.22, 0.33))
    v = ZONE0 + ZROWS + 0.2
    while v < TALL + 1:
        cx = math.sin(v * 0.55) * 0.5
        for i in range(4):
            box((cx - 0.75 + i * 0.5 + random.uniform(-0.05, 0.05), v * K, 0.04), (0.44, 0.38 * K, 0.08), pa if random.random() < 0.5 else pb, random.uniform(-0.08, 0.08))
        v += 0.46
    # pinheiros escuros, pedras e cristais, so fora das 9 colunas na altura da zona
    leaf = [mat('folha%d' % i, c, 0.9) for i, c in enumerate(((0.07, 0.20, 0.20), (0.09, 0.25, 0.22), (0.10, 0.16, 0.26)))]
    trunk = mat('tronco', (0.16, 0.10, 0.12)); rock = mat('rocha', (0.26, 0.24, 0.34))
    def pine(x, v, s):
        y = v * K; m = random.choice(leaf)
        cyl((x, y, 0.3 * s), 0.12 * s, 0.6 * s, trunk, 8)
        for i in range(3): cyl((x, y, (0.75 + i * 0.5) * s), (0.62 - i * 0.14) * s, 0.8 * s, m, 9, 0.03)
    for i in range(150):
        v = random.uniform(-1, TALL + 1); x = random.uniform(-WIDE * 0.5 - 1, WIDE * 0.5 + 1)
        inzone = ZONE0 - 0.6 < v < ZONE0 + ZROWS + 0.9
        if v < ZONE0 - 0.4 and abs(x) < 4.9: continue      # atras do tabuleiro: so chao
        if inzone and abs(x) < 5.1: continue
        if not inzone and abs(x) < 1.5 and v > ZONE0: continue      # deixa o caminho livre
        k = random.random()
        if k < 0.66: pine(x, v, random.uniform(0.9, 1.6))
        elif k < 0.86: ball((x, v * K, 0.12), random.uniform(0.2, 0.4), rock, (1, 1, 0.6))
        else:
            for j in range(3): cyl((x + j * 0.16 - 0.16, v * K + random.uniform(-0.1, 0.1), 0.3), 0.09, random.uniform(0.5, 0.9), GLOW, 5, 0.01)
    camera(TALL * 0.5, WIDE, TALL, 1056)
    sc.render.film_transparent = False
elif what == 'tower':
    tower(0, 0)
    camera(0.75, 2.6, 4.0, 416); sc.render.film_transparent = True
else:
    castle(0, 0)
    camera(0.75, 3.8, 4.0, 608); sc.render.film_transparent = True
sc.view_settings.view_transform = 'Standard'
rlib.use_cycles(64)
rlib.render(outdir + '/' + what + '.png')
