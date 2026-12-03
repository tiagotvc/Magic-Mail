# Martelo Postal 3D (power-up de uso). Gera o modelo, o UV e a textura pintada, e exporta para a Unity.
# Rodar:  blender -b -P Tools/models3d/hammer/build_hammer.py -- <raiz do projeto>
# Saídas: Assets/RoyalAves/Art/Boosters3D/Hammer/hammer.fbx, hammer-paint.png e Tools/models3d/hammer/hammer.blend
#
# Eixos no Blender: X = comprimento da cabeça, Z = para cima (cabo para baixo), -Y = face da frente.
# Unidade: altura da cabeça roxa ~ 0,92. Cor por vértice: R = dourado (brilho metálico no shader), A = largura do contorno.
import bpy, bmesh, math, os, sys
from mathutils import Vector

ROOT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
OUT_DIR = os.path.join(ROOT, "Assets", "RoyalAves", "Art", "Boosters3D", "Hammer")
SRC_DIR = os.path.join(ROOT, "Tools", "models3d", "hammer")
TEX_SIZE = 2048
os.makedirs(OUT_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def srgb(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple((v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4) for v in c) + (1.0,)


# Paletas tiradas da referência (escuro profundo, sombra, base, luz, brilho)
PALETTES = {
    "Purple": ["#261b36", "#3f2f57", "#5a4677", "#7a649c", "#a28dc4"],
    "Gold": ["#6e4010", "#a8701f", "#d9a23c", "#f2cc66", "#fff2b8"],
    "Cream": ["#9c8e6c", "#cbbf9c", "#ebe3c9", "#f7f2e2", "#ffffff"],
}

# ------------------------------------------------------------------------------------------ geometria


def octagon(s, c):
    a = s - c
    return [(s, -a), (s, a), (a, s), (-a, s), (-s, a), (-s, -a), (-a, -s), (a, -s)]


def circle(r, n=40):
    return [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n)]


def rounded_rect(hx, hy, r, n=6):
    pts = []
    for cx, cy, a0 in ((hx - r, hy - r, 0), (-hx + r, hy - r, 90), (-hx + r, -hy + r, 180), (hx - r, -hy + r, 270)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def loft(name, axis, sections, mat):
    """sections: [(t, [(u, v), ...])] com a mesma contagem de pontos; fecha as duas pontas."""
    bm = bmesh.new()
    rings = []
    for t, pts in sections:
        ring = []
        for u, v in pts:
            co = (t, u, v) if axis == "X" else (u, v, t)
            ring.append(bm.verts.new(co))
        rings.append(ring)
    n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(rings[0])
    bm.faces.new(list(reversed(rings[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


def box(name, size, center, mat):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(center)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


def bevel(ob, width, segments=3, angle=35):
    m = ob.modifiers.new("Bevel", "BEVEL")
    m.width = width
    m.segments = segments
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(angle)
    m.profile = 0.6
    return ob


def subdivide_long_faces(ob, cuts):
    # Mais vértices nas faces grandes: a pintura assada e o contorno ficam mais uniformes.
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    bm.to_mesh(ob.data)
    bm.free()


mats = {}
for key in ("Purple", "Gold", "Cream", "Emblem"):
    mats[key] = bpy.data.materials.new("Hammer" + key)

parts = []  # (objeto, dourado?, contorno)

# Cabeça roxa
head = box("Head", (1.12, 0.92, 0.92), (0, 0, 0), mats["Purple"])
subdivide_long_faces(head, 3)
bevel(head, 0.035, 3)
parts.append((head, 0, 1.0))

# Ponteiras douradas octogonais, com chanfro na ponta
for side in (1, -1):
    secs = [
        (0.548, octagon(0.515, 0.15)),
        (0.785, octagon(0.515, 0.15)),
        (0.845, octagon(0.43, 0.125)),
    ]
    secs = [(side * t, pts) for t, pts in secs]
    cap = loft("Cap" + ("R" if side > 0 else "L"), "X", secs, mats["Gold"])
    bevel(cap, 0.016, 2)
    parts.append((cap, 1, 1.0))

# Pino dourado em cima
nub = loft("TopNub", "Z", [(0.44, rounded_rect(0.17, 0.12, 0.08)), (0.525, rounded_rect(0.17, 0.12, 0.08)),
                            (0.555, rounded_rect(0.145, 0.095, 0.06))], mats["Gold"])
bevel(nub, 0.014, 2)
parts.append((nub, 1, 1.0))

# Colar dourado embaixo da cabeça (dois degraus)
collar = loft("Collar", "Z", [(-0.44, circle(0.205)), (-0.525, circle(0.205)), (-0.535, circle(0.175)),
                              (-0.605, circle(0.175))], mats["Gold"])
bevel(collar, 0.012, 2)
parts.append((collar, 1, 1.0))

# Cabo roxo de cima
shaft = loft("Shaft", "Z", [(-0.59, circle(0.118)), (-0.75, circle(0.118)), (-0.935, circle(0.118))], mats["Purple"])
parts.append((shaft, 0, 1.0))

# Anéis dourados e empunhadura creme
ring1 = loft("Ring1", "Z", [(-0.915, circle(0.152)), (-1.025, circle(0.152))], mats["Gold"])
bevel(ring1, 0.018, 3)
parts.append((ring1, 1, 1.0))
grip = loft("Grip", "Z", [(-1.01, circle(0.132)), (-1.14, circle(0.134)), (-1.28, circle(0.135)), (-1.42, circle(0.134)),
                          (-1.555, circle(0.132))], mats["Cream"])
parts.append((grip, 0, 1.0))
ring2 = loft("Ring2", "Z", [(-1.54, circle(0.152)), (-1.65, circle(0.152))], mats["Gold"])
bevel(ring2, 0.018, 3)
parts.append((ring2, 1, 1.0))

# Pomo roxo com fundo arredondado
pommel_secs = [(-1.635, circle(0.142)), (-1.70, circle(0.146))]
for i in range(1, 7):
    a = math.radians(90 * i / 7)
    pommel_secs.append((-1.70 - 0.075 * math.sin(a), circle(0.146 * math.cos(a))))
pommel_secs.append((-1.778, circle(0.012)))
pommel = loft("Pommel", "Z", pommel_secs, mats["Purple"])
bevel(pommel, 0.012, 2)
parts.append((pommel, 0, 1.0))


# Emblema dourado (tridente) em relevo nas duas faces
def stroke(name, pts, radii, depth=0.021):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = depth
    cu.bevel_resolution = 3
    cu.use_fill_caps = True
    cu.resolution_u = 10
    sp = cu.splines.new("NURBS")
    sp.points.add(len(pts) - 1)
    for p, (x, z), r in zip(sp.points, pts, radii):
        p.co = (x, 0.0, z, 1.0)
        p.radius = r
    sp.order_u = min(4, len(pts))
    sp.use_endpoint_u = True
    ob = bpy.data.objects.new(name, cu)
    scene.collection.objects.link(ob)
    return ob


EMB_Z = 0.07
strokes = [
    # garfo de cima (ψ): pontas viradas para fora
    ([(-0.098, 0.192), (-0.080, 0.150), (-0.074, 0.085), (-0.045, 0.030), (0.0, 0.012), (0.045, 0.030), (0.074, 0.085),
      (0.080, 0.150), (0.098, 0.192)], [0.15, 0.55, 0.85, 1.0, 1.05, 1.0, 0.85, 0.55, 0.15]),
    # haste central com ponta
    ([(0.0, -0.165), (0.0, -0.06), (0.0, 0.08), (0.0, 0.17), (0.0, 0.215)], [0.55, 1.0, 1.05, 0.7, 0.05]),
    # travessa
    ([(-0.05, -0.040), (0.0, -0.046), (0.05, -0.040)], [0.45, 0.95, 0.45]),
    # pés de baixo
    ([(0.0, -0.085), (-0.022, -0.125), (-0.040, -0.165), (-0.052, -0.192)], [0.9, 0.85, 0.6, 0.15]),
    ([(0.0, -0.085), (0.022, -0.125), (0.040, -0.165), (0.052, -0.192)], [0.9, 0.85, 0.6, 0.15]),
]
for face_sign in (-1, 1):
    objs = []
    for k, (pts, radii) in enumerate(strokes):
        objs.append(stroke("EmblemStroke%d" % k, [(x, z + EMB_Z) for x, z in pts], radii))
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
    emb = bpy.context.view_layer.objects.active
    emb.name = "Emblem" + ("Front" if face_sign < 0 else "Back")
    # achata (relevo baixo) e encosta na face da cabeça
    for v in emb.data.vertices:
        v.co.y = v.co.y * 0.4 + face_sign * 0.462
        if face_sign > 0:
            v.co.x = -v.co.x  # espelha para ficar certo visto de trás
    if face_sign > 0:
        emb.data.flip_normals()
    emb.data.materials.clear()
    emb.data.materials.append(mats["Emblem"])
    parts.append((emb, 1, 0.0))

# ------------------------------------------------------------------------------------------ aplicar, cores, juntar

for ob, gold, outline in parts:
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    me = ob.data
    col = me.color_attributes.new(name="Col", type="BYTE_COLOR", domain="CORNER")
    for d in col.data:
        d.color = (float(gold), 0.0, 0.0, outline)

bpy.ops.object.select_all(action="DESELECT")
for ob, _, _ in parts:
    ob.select_set(True)
bpy.context.view_layer.objects.active = head
bpy.ops.object.join()
hammer = bpy.context.view_layer.objects.active
hammer.name = "Hammer"
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))

# UV
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=0.006, scale_to_bounds=False)
bpy.ops.object.mode_set(mode="OBJECT")

# ------------------------------------------------------------------------------------------ pintura assada
# Três mapas, cada material com o seu acabamento:
#   hammer-paint.png  cor pintada à mão (sRGB)
#   hammer-normal.png relevo (normal em espaço tangente)
#   hammer-mask.png   R = curvatura das quinas, G = cavidade/AO, B = brilho (linear)
# Roxo: esmalte pintado com pinceladas, amassados e lascas nas quinas. Dourado: metal martelado com riscos e bordas
# polidas. Empunhadura: tira de couro enrolada em espiral com costura e grão. Emblema: ouro polido.

img = bpy.data.images.new("hammer-paint", TEX_SIZE, TEX_SIZE, alpha=False)
img.colorspace_settings.name = "sRGB"
img_normal = bpy.data.images.new("hammer-normal", TEX_SIZE, TEX_SIZE, alpha=False)
img_normal.colorspace_settings.name = "Non-Color"
img_mask = bpy.data.images.new("hammer-mask", TEX_SIZE, TEX_SIZE, alpha=False)
img_mask.colorspace_settings.name = "Non-Color"

SOCKETS = {}


def build_material(mat, kind, palette):
    try:
        mat.use_nodes = True
    except Exception:
        pass
    nt = mat.node_tree
    nt.nodes.clear()
    N, L = nt.nodes, nt.links

    def val(x):
        return x

    def m(op, a, b=None, c=None):
        n = N.new("ShaderNodeMath")
        n.operation = op
        for i, v in enumerate((a, b, c)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            else:
                L.new(v, n.inputs[i])
        return n.outputs[0]

    def noise(vec, scale, detail=2.0, rough=0.5, stretch=None):
        if stretch:
            mp = N.new("ShaderNodeMapping")
            mp.inputs["Scale"].default_value = stretch
            L.new(vec, mp.inputs["Vector"])
            vec = mp.outputs["Vector"]
        n = N.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = detail
        n.inputs["Roughness"].default_value = rough
        L.new(vec, n.inputs["Vector"])
        return n.outputs["Fac"]

    def voronoi(vec, scale, feature="SMOOTH_F1", out="Distance"):
        n = N.new("ShaderNodeTexVoronoi")
        n.feature = feature
        n.inputs["Scale"].default_value = scale
        L.new(vec, n.inputs["Vector"])
        return n.outputs[out]

    def smooth(x, lo, hi):
        n = N.new("ShaderNodeMapRange")
        n.interpolation_type = "SMOOTHSTEP"
        n.inputs["From Min"].default_value = lo
        n.inputs["From Max"].default_value = hi
        L.new(x, n.inputs["Value"])
        return n.outputs["Result"]

    geom = N.new("ShaderNodeNewGeometry")
    co = N.new("ShaderNodeTexCoord").outputs["Object"]
    sep_co = N.new("ShaderNodeSeparateXYZ")
    L.new(co, sep_co.inputs[0])
    sep_n = N.new("ShaderNodeSeparateXYZ")
    L.new(geom.outputs["Normal"], sep_n.inputs[0])

    # curvatura das quinas (bevel x normal geométrica) e cavidade (AO larga + vinco estreito)
    bev = N.new("ShaderNodeBevel")
    bev.samples = 8
    bev.inputs["Radius"].default_value = 0.028
    vdot = N.new("ShaderNodeVectorMath")
    vdot.operation = "DOT_PRODUCT"
    L.new(bev.outputs["Normal"], vdot.inputs[0])
    L.new(geom.outputs["Normal"], vdot.inputs[1])
    edge = m("MINIMUM", m("MULTIPLY", m("SUBTRACT", 1.0, vdot.outputs["Value"]), 10.0), 1.0)
    ao = N.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.14
    ao.only_local = True
    ao.samples = 16
    crease = N.new("ShaderNodeAmbientOcclusion")
    crease.inputs["Distance"].default_value = 0.022
    crease.only_local = True
    crease.samples = 16
    occ = m("SUBTRACT", 1.0, ao.outputs["AO"])
    ink = m("MINIMUM", m("MULTIPLY", m("SUBTRACT", 1.0, crease.outputs["AO"]), 1.6), 1.0)
    cavity = m("MULTIPLY", m("SUBTRACT", 1.0, m("MULTIPLY", occ, 0.8)), m("SUBTRACT", 1.0, ink))

    big = noise(co, 4.5, 3.0, 0.55)
    if kind == "Purple":
        strokes = noise(co, 16.0, 1.0, 0.5, stretch=(1.0, 1.0, 7.0))
        dents = voronoi(co, 7.0)
        chip_n = noise(co, 26.0, 3.0, 0.6)
        chips = m("MULTIPLY", smooth(edge, 0.25, 0.6), smooth(chip_n, 0.52, 0.6))
        f = m("ADD", m("MULTIPLY", m("SUBTRACT", big, 0.5), 0.28), m("MULTIPLY", m("SUBTRACT", strokes, 0.5), 0.16))
        f = m("ADD", f, m("MULTIPLY", dents, 0.10))
        f = m("ADD", f, m("MULTIPLY", edge, 0.35))
        f = m("ADD", f, m("MULTIPLY", chips, 0.35))
        height = m("ADD", m("MULTIPLY", strokes, 0.35), m("MULTIPLY", dents, 0.6))
        height = m("SUBTRACT", height, m("MULTIPLY", chips, 0.8))
        gloss = m("ADD", 0.35, m("MULTIPLY", chips, -0.2))
    elif kind in ("Gold", "Emblem"):
        dents = voronoi(co, 5.5 if kind == "Gold" else 12.0)
        scratch = noise(co, 34.0, 2.0, 0.6, stretch=(1.0, 6.0, 1.0))
        scratch = smooth(m("ABSOLUTE", m("SUBTRACT", scratch, 0.5)), 0.018, 0.0)  # linhas finas
        if kind == "Emblem":
            scratch = m("MULTIPLY", scratch, 0.0)
        f = m("ADD", m("MULTIPLY", m("SUBTRACT", big, 0.5), 0.08), m("MULTIPLY", dents, 0.16))
        f = m("ADD", f, m("MULTIPLY", edge, 0.6))
        f = m("SUBTRACT", f, m("MULTIPLY", scratch, 0.18))
        height = m("SUBTRACT", m("MULTIPLY", dents, 0.6), m("MULTIPLY", scratch, 0.2))
        gloss = m("ADD", 0.82, m("MULTIPLY", edge, 0.18))
    else:  # Cream: tira de couro em espiral
        ang = m("DIVIDE", m("ARCTAN2", sep_co.outputs["Y"], sep_co.outputs["X"]), 6.2832)
        band = m("FRACT", m("ADD", m("MULTIPLY", sep_co.outputs["Z"], 9.5), ang))
        ridge = m("SINE", m("MULTIPLY", band, 3.14159))          # 0 na emenda, 1 no meio da tira
        ridge = m("POWER", m("MAXIMUM", ridge, 0.0), 0.45)
        seam = smooth(ridge, 0.35, 0.0)
        grain = noise(co, 70.0, 2.0, 0.7)
        stitch = m("MULTIPLY", smooth(m("ABSOLUTE", m("SUBTRACT", band, 0.5)), 0.03, 0.0),
                   smooth(m("SINE", m("MULTIPLY", m("ADD", ang, m("MULTIPLY", sep_co.outputs["Z"], 0.0)), 150.0)), 0.2, 0.6))
        f = m("ADD", m("MULTIPLY", m("SUBTRACT", big, 0.5), 0.2), m("MULTIPLY", m("SUBTRACT", grain, 0.5), 0.12))
        f = m("SUBTRACT", f, m("MULTIPLY", seam, 0.45))
        f = m("ADD", f, m("MULTIPLY", ridge, 0.12))
        f = m("SUBTRACT", f, m("MULTIPLY", stitch, 0.25))
        height = m("ADD", m("MULTIPLY", ridge, 1.0), m("MULTIPLY", grain, 0.12))
        height = m("SUBTRACT", height, m("MULTIPLY", stitch, 0.2))
        gloss = m("ADD", 0.22, m("MULTIPLY", ridge, 0.12))

    f = m("ADD", f, 0.56)
    f = m("ADD", f, m("MULTIPLY", sep_n.outputs["Z"], 0.08))
    f = m("SUBTRACT", f, m("MULTIPLY", occ, 0.5))
    f = m("SUBTRACT", f, ink)

    ramp = N.new("ShaderNodeValToRGB")
    els = ramp.color_ramp.elements
    stops = [0.08, 0.36, 0.56, 0.80, 0.98]
    els[0].position, els[0].color = stops[0], srgb(palette[0])
    els[1].position, els[1].color = stops[-1], srgb(palette[-1])
    for pos, hexc in zip(stops[1:-1], palette[1:-1]):
        e = els.new(pos)
        e.color = srgb(hexc)
    L.new(f, ramp.inputs["Fac"])

    mask = N.new("ShaderNodeCombineXYZ")
    L.new(edge, mask.inputs[0])
    L.new(cavity, mask.inputs[1])
    L.new(gloss, mask.inputs[2])

    bump = N.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = {"Gold": 0.3, "Emblem": 0.2, "Cream": 0.8}.get(kind, 0.5)
    bump.inputs["Distance"].default_value = 0.012
    L.new(height, bump.inputs["Height"])
    bsdf = N.new("ShaderNodeBsdfPrincipled")
    L.new(bump.outputs["Normal"], bsdf.inputs["Normal"])

    emit = N.new("ShaderNodeEmission")
    out = N.new("ShaderNodeOutputMaterial")
    tex = N.new("ShaderNodeTexImage")
    N.active = tex
    SOCKETS[mat.name] = dict(color=ramp.outputs["Color"], mask=mask.outputs[0], emit=emit, bsdf=bsdf, out=out, tex=tex, nt=nt)


def route(pass_name, image):
    for s in SOCKETS.values():
        nt = s["nt"]
        for link in list(s["out"].inputs["Surface"].links):
            nt.links.remove(link)
        for link in list(s["emit"].inputs["Color"].links):
            nt.links.remove(link)
        if pass_name == "NORMAL":
            nt.links.new(s["bsdf"].outputs[0], s["out"].inputs["Surface"])
        else:
            nt.links.new(s["color"] if pass_name == "COLOR" else s["mask"], s["emit"].inputs["Color"])
            nt.links.new(s["emit"].outputs[0], s["out"].inputs["Surface"])
        s["tex"].image = image
        nt.nodes.active = s["tex"]


build_material(mats["Purple"], "Purple", PALETTES["Purple"])
build_material(mats["Gold"], "Gold", PALETTES["Gold"])
build_material(mats["Cream"], "Cream", PALETTES["Cream"])
build_material(mats["Emblem"], "Emblem", PALETTES["Gold"])

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 48
bpy.ops.object.select_all(action="DESELECT")
hammer.select_set(True)
bpy.context.view_layer.objects.active = hammer

for pass_name, image, file_name in (("COLOR", img, "hammer-paint.png"), ("MASK", img_mask, "hammer-mask.png"),
                                    ("NORMAL", img_normal, "hammer-normal.png")):
    route(pass_name, image)
    if pass_name == "NORMAL":
        scene.render.bake.normal_space = "TANGENT"
        bpy.ops.object.bake(type="NORMAL", margin=12, use_clear=True)
    else:
        bpy.ops.object.bake(type="EMIT", margin=12, use_clear=True)
    image.filepath_raw = os.path.join(OUT_DIR, file_name)
    image.file_format = "PNG"
    image.save()
    print("BAKED", file_name)

# ------------------------------------------------------------------------------------------ exportar

# A pintura já está na textura: um material só (um submesh na Unity, uma chamada de desenho).
hammer.data.materials.clear()
hammer.data.materials.append(mats["Purple"])
for poly in hammer.data.polygons:
    poly.material_index = 0
mats["Purple"].name = "HammerToon"

bpy.ops.export_scene.fbx(
    filepath=os.path.join(OUT_DIR, "hammer.fbx"),
    use_selection=True,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z",
    axis_up="Y",
    bake_space_transform=True,
    mesh_smooth_type="OFF",
    use_mesh_modifiers=True,
    colors_type="LINEAR",
    add_leaf_bones=False,
    bake_anim=False,
    path_mode="STRIP",
    embed_textures=False,
)
print("EXPORTED")

# ------------------------------------------------------------------------------------------ conferência rápida (textura sem luz)

for mat in mats.values():
    nt = mat.node_tree
    nt.nodes.clear()
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    emit = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tex.outputs["Color"], emit.inputs["Color"])
    nt.links.new(emit.outputs[0], out.inputs["Surface"])

cam_data = bpy.data.cameras.new("Cam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 3.0
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
world = bpy.data.worlds.new("W")
world.color = (0.85, 0.85, 0.85)
scene.world = world
scene.render.resolution_x = 640
scene.render.resolution_y = 800
scene.cycles.samples = 8
check_dir = sys.argv[sys.argv.index("--") + 2] if len(sys.argv) > sys.argv.index("--") + 2 else SRC_DIR
for label, rot in (("front", (90, 0, 0)), ("threequarter", (80, 0, 32))):
    hammer.rotation_euler = (0, math.radians(-18), 0)
    cam.rotation_euler = tuple(math.radians(a) for a in rot)
    d = cam.rotation_euler.to_matrix() @ Vector((0, 0, 1))
    cam.location = Vector((0, 0, -0.55)) + d * 8
    scene.render.filepath = os.path.join(check_dir, "hammer-check-%s.png" % label)
    bpy.ops.render.render(write_still=True)
hammer.rotation_euler = (0, 0, 0)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SRC_DIR, "hammer.blend"))
print("DONE")
