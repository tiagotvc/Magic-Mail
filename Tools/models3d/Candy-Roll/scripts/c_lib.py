# Candy roll (line cleaner): cena, luz e giro das tampas roxas. O rolo tem o eixo em X, centro em (0, 0, ZC).
import bpy, math, numpy as np
from mathutils import Vector
ZC, CAP = 0.4176, 0.208      # centro do eixo; as tampas roxas são os vértices com |x| > CAP
ORTHO = 1.25                 # o rolo (1,0 de comprimento) ocupa 80% do quadro
_base = None
def obj(): return [o for o in bpy.data.objects if o.type == 'MESH'][0]
def coords():
    global _base
    m = obj().data; n = len(m.vertices)
    if _base is None:
        _base = np.empty(n * 3, np.float32); m.vertices.foreach_get('co', _base); _base = _base.reshape(n, 3).copy()
    return _base
def cut_seam():
    """Os triângulos que ligam tampa e anel esticariam no giro: ficam invisíveis (material transparente)."""
    o = obj(); m = o.data; b = coords()
    side = np.where(b[:, 0] < -CAP, -1, np.where(b[:, 0] > CAP, 1, 0)).astype(np.int8)
    tri = np.empty(len(m.polygons) * 3, np.int32); m.polygons.foreach_get('vertices', tri); tri = side[tri.reshape(-1, 3)]
    mixed = (tri.min(axis=1) != tri.max(axis=1))
    clear = bpy.data.materials.new('corte'); clear.use_nodes = True
    nt = clear.node_tree; nt.nodes.clear()
    t = nt.nodes.new('ShaderNodeBsdfTransparent'); out = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(t.outputs[0], out.inputs[0])
    m.materials.append(clear)
    m.polygons.foreach_set('material_index', mixed.astype(np.int32)); m.update()
    print("SEAM", int(mixed.sum()))
def twist(deg):
    """Tampa esquerda gira +deg e a direita -deg em torno do eixo do rolo."""
    b = coords(); co = b.copy(); m = obj().data
    for sign, mask in ((1.0, b[:, 0] < -CAP), (-1.0, b[:, 0] > CAP)):
        a = math.radians(deg) * sign; c, s = math.cos(a), math.sin(a)
        y, z = b[mask, 1], b[mask, 2] - ZC
        co[mask, 1] = y * c - z * s; co[mask, 2] = y * s + z * c + ZC
    m.vertices.foreach_set('co', co.ravel()); m.update()
def scene(res, vertical=False, sat=1.12, val=1.0):
    sc = bpy.context.scene
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    o = obj(); o.rotation_mode = 'XYZ'
    # em pé: o mesmo rolo girado no plano da câmera, com a mesma luz (a ponta direita vai para cima)
    piv = bpy.data.objects.new('pivo', None); sc.collection.objects.link(piv); piv.location = (0, 0, ZC)
    o.parent = piv; o.location = (0, 0, -ZC)
    if vertical: piv.rotation_euler = (0, math.radians(-90), 0)
    c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co)
    c.type = 'ORTHO'; c.ortho_scale = ORTHO
    co.location = (0, -6, ZC); co.rotation_euler = (math.pi / 2, 0, 0); sc.camera = co
    def L(loc, en, size, col=(1, 1, 1)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = en; l.size = size; l.color = col
        lo = bpy.data.objects.new('l', l); sc.collection.objects.link(lo); lo.location = loc
        lo.rotation_euler = (Vector((0, 0, ZC)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    L((-1.6, -3.0, 2.6), 150, 3)                 # principal, cima-esquerda
    L((2.2, -2.6, 1.0), 70, 4, (1, .95, .9))     # preenchimento
    L((0, -3.5, -1.2), 45, 5, (.85, .8, 1))      # baixo
    L((1.2, 2.5, 2.2), 120, 2.5, (1, .9, .8))    # contorno
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get('Background'); bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 0.40
    # look cartoon: cor da textura mais viva, menos metal espelhado
    for mat in list(bpy.data.materials):
        if not mat.use_nodes: continue
        nt = mat.node_tree; p = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if p is None: continue
        link = p.inputs['Base Color'].links[0] if p.inputs['Base Color'].links else None
        if link:
            h = nt.nodes.new('ShaderNodeHueSaturation'); h.inputs['Saturation'].default_value = sat; h.inputs['Value'].default_value = val
            src = link.from_socket; nt.links.remove(link)
            nt.links.new(src, h.inputs['Color']); nt.links.new(h.outputs['Color'], p.inputs['Base Color'])
        ml = p.inputs['Metallic'].links[0] if p.inputs['Metallic'].links else None
        if ml:
            mm = nt.nodes.new('ShaderNodeMath'); mm.operation = 'MULTIPLY'; mm.inputs[1].default_value = 0.45
            src = ml.from_socket; nt.links.remove(ml); nt.links.new(src, mm.inputs[0]); nt.links.new(mm.outputs[0], p.inputs['Metallic'])
    cut_seam()
    return sc
