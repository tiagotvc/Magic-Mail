"""Modela o martelo roxo/dourado (referencia: modelo do Meshy) como cena Blender editavel.

Uso:
  blender -b -P modelar.py -- --out <pasta> [--samples 96]
"""

import argparse
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

TAU = math.tau

# Medidas tiradas das vistas do Meshy. X = comprimento da cabeca, Z = cima, -Y = frente.
BODY_X, BODY_Y, BODY_Z = .61, .46, .59
BODY_CUT = .10          # chanfro das arestas longas do corpo
CAP_TAPER = .26         # do corpo ate o aro da face de impacto
CAP_DOME = .13          # quanto a face de impacto estufa
CAP_FACE = (.40, .50, .145)  # meia profundidade, meia altura e chanfro do aro da face
CENTER = Vector((0, 0, -.55))
PAINT_LIGHT = Vector((-.12, -.6, .72)).normalized()


def options():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--samples", type=int, default=96)
    return parser.parse_args(sys.argv[sys.argv.index("--") + 1:])


def srgb(value):
    value /= 255
    return value / 12.92 if value <= .04045 else ((value + .055) / 1.055) ** 2.4


def rgba(hex_value):
    return tuple(srgb(int(hex_value[i:i + 2], 16)) for i in (0, 2, 4)) + (1,)


def material(name, color, roughness=.3, metallic=0, coat=.3, emission=0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    mat.diffuse_color = rgba(color)
    shader.inputs["Base Color"].default_value = rgba(color)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Coat Weight"].default_value = coat
    shader.inputs["Coat Roughness"].default_value = .12
    if emission:
        shader.inputs["Emission Color"].default_value = rgba(color)
        shader.inputs["Emission Strength"].default_value = emission
    return mat


def painted(name, stops, roughness=.26, metallic=0, coat=.45, glow=.14, height_mix=.12):
    """Material com degrade pintado: o tom vem da direcao da face e da altura,
    nao so da luz da cena (visual de textura pintada a mao)."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    tree = mat.node_tree
    shader = tree.nodes.get("Principled BSDF")
    geometry = tree.nodes.new("ShaderNodeNewGeometry")
    dot = tree.nodes.new("ShaderNodeVectorMath")
    dot.operation = "DOT_PRODUCT"
    dot.inputs[1].default_value = PAINT_LIGHT
    tree.links.new(geometry.outputs["Normal"], dot.inputs[0])
    split = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(geometry.outputs["Position"], split.inputs[0])
    blend = tree.nodes.new("ShaderNodeMath")
    blend.operation = "MULTIPLY_ADD"
    tree.links.new(split.outputs["Z"], blend.inputs[0])
    blend.inputs[1].default_value = height_mix
    tree.links.new(dot.outputs["Value"], blend.inputs[2])
    remap = tree.nodes.new("ShaderNodeMapRange")
    remap.inputs["From Min"].default_value = -1
    remap.inputs["From Max"].default_value = 1
    tree.links.new(blend.outputs[0], remap.inputs["Value"])
    ramp = tree.nodes.new("ShaderNodeValToRGB")
    elements = ramp.color_ramp.elements
    while len(elements) < len(stops):
        elements.new(.5)
    for element, (position, color) in zip(elements, stops):
        element.position = position
        element.color = rgba(color)
    tree.links.new(remap.outputs["Result"], ramp.inputs["Fac"])
    tree.links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
    tree.links.new(ramp.outputs["Color"], shader.inputs["Emission Color"])
    shader.inputs["Emission Strength"].default_value = glow
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Coat Weight"].default_value = coat
    shader.inputs["Coat Roughness"].default_value = .1
    mat.diffuse_color = rgba(stops[len(stops) // 2][1])
    return mat


def add_object(name, mesh, mats, parent):
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for mat in mats:
        mesh.materials.append(mat)
    obj.parent = parent
    return obj


def build_mesh(name, verts, faces, smooth_shading):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    for poly in mesh.polygons:
        poly.use_smooth = smooth_shading
    return mesh


def bevel(obj, width, segments, edge_material=None, angle=20):
    mod = obj.modifiers.new("Chanfro", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(angle)
    mod.harden_normals = True
    if edge_material is not None:
        mod.material = edge_material
    return mod


def lathe(name, profile, mat, parent, segments=72):
    """Revolve um perfil (raio, z) em torno do eixo Z."""
    verts, faces = [], []
    for radius, z in profile:
        for step in range(segments):
            angle = TAU * step / segments
            verts.append((radius * math.cos(angle), radius * math.sin(angle), z))
    for row in range(len(profile) - 1):
        for step in range(segments):
            a = row * segments + step
            b = row * segments + (step + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    obj = add_object(name, build_mesh(name, verts, faces, True), [mat], parent)
    # Arestas vivas do perfil viram quinas arredondadas com brilho.
    bevel(obj, .012, 3, angle=25)
    return obj


def band(inner, outer, z_top, z_bottom, lip=.028):
    """Cinta: parede reta com as duas bordas chanfradas."""
    return [
        (inner, z_top), (outer - lip, z_top), (outer, z_top - lip),
        (outer, z_bottom + lip), (outer - lip, z_bottom), (inner, z_bottom),
    ]


def octagon(x, half_y, half_z, cut):
    return [
        (x, half_y - cut, half_z), (x, half_y, half_z - cut),
        (x, half_y, -(half_z - cut)), (x, half_y - cut, -half_z),
        (x, -(half_y - cut), -half_z), (x, -half_y, -(half_z - cut)),
        (x, -half_y, half_z - cut), (x, -(half_y - cut), half_z),
    ]


def loft(sections, side=1):
    """Liga secoes octogonais ao longo de X e fecha as pontas."""
    verts, faces = [], []
    for x, half_y, half_z, cut in sections:
        verts += [(side * px, py, pz) for px, py, pz in octagon(x, half_y, half_z, cut)]
    for row in range(len(sections) - 1):
        for step in range(8):
            a = row * 8 + step
            b = row * 8 + (step + 1) % 8
            faces.append((a, b, b + 8, a + 8))
    faces.append(tuple(range(8)))
    faces.append(tuple(range(len(verts) - 8, len(verts))))
    return verts, faces


def body(parent, purple):
    # Caixa com as quatro arestas longas chanfradas (secao octogonal).
    verts, faces = loft([(-BODY_X, BODY_Y, BODY_Z, BODY_CUT), (BODY_X, BODY_Y, BODY_Z, BODY_CUT)])
    obj = add_object("Corpo", build_mesh("Corpo", verts, faces, True), [purple], parent)
    bevel(obj, .028, 4)
    return obj


def cap_collar(name, side, parent, gold, gold_light):
    """Colar octogonal junto ao corpo e as facetas que descem ate o aro da face."""
    face_y, face_z, face_cut = CAP_FACE
    sections = [
        (BODY_X - .03, BODY_Y, BODY_Z, BODY_CUT),
        (BODY_X, .515, .645, .165),
        (BODY_X + .06, .515, .645, .165),
        (BODY_X + .078, .488, .618, .16),
        (BODY_X + CAP_TAPER, face_y, face_z, face_cut),
    ]
    verts, faces = loft(sections, side)
    obj = add_object(name, build_mesh(name, verts, faces, False), [gold, gold_light], parent)
    bevel(obj, .014, 2, edge_material=1, angle=12)
    return obj


def cap_face(name, side, parent, gold, gold_light):
    """Face de impacto: almofada lisa e abaulada dentro de um aro claro."""
    face_y, face_z, face_cut = CAP_FACE
    corners = [(y, z) for _, y, z in octagon(0, face_y, face_z, face_cut)]
    outline = []
    per_edge = 6
    for index, start in enumerate(corners):
        end = corners[(index + 1) % 8]
        for step in range(per_edge):
            t = step / per_edge
            outline.append((start[0] + (end[0] - start[0]) * t, start[1] + (end[1] - start[1]) * t))
    count = len(outline)
    scales = [1, .955, .93, .86, .76, .62, .46, .30, .15]
    verts, faces, face_mats = [], [], []
    for ring, scale in enumerate(scales):
        if ring < 2:
            lift = (1 - scale) * .35       # aro: sobe pouco, quase plano
        else:
            lift = .016 + (CAP_DOME - .016) * (1 - (scale / .93) ** 2.4)
        # Para dentro, o contorno vai virando elipse: tira as quinas da almofada.
        round_mix = min(1, (1 - scale) * 1.6)
        for y, z in outline:
            angle = math.atan2(z / face_z, y / face_y)
            ey, ez = face_y * math.cos(angle), face_z * math.sin(angle)
            py = (y + (ey - y) * round_mix) * scale
            pz = (z + (ez - z) * round_mix) * scale
            verts.append((side * (BODY_X + CAP_TAPER + lift), py, pz))
    for ring in range(len(scales) - 1):
        for step in range(count):
            a = ring * count + step
            b = ring * count + (step + 1) % count
            faces.append((a, b, b + count, a + count))
            face_mats.append(1 if ring == 0 else 0)
    center = len(verts)
    verts.append((side * (BODY_X + CAP_TAPER + CAP_DOME), 0, 0))
    last = (len(scales) - 1) * count
    for step in range(count):
        faces.append((last + step, last + (step + 1) % count, center))
        face_mats.append(0)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    for poly, index in zip(mesh.polygons, face_mats):
        poly.material_index = index
        poly.use_smooth = True
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    return add_object(name, mesh, [gold, gold_light], parent)


def arc(center_x, center_z, radius_x, radius_z, start, end, steps=24):
    return [
        (center_x + radius_x * math.cos(math.radians(start + (end - start) * i / steps)),
         center_z + radius_z * math.sin(math.radians(start + (end - start) * i / steps)))
        for i in range(steps + 1)
    ]


def rounded_rect(half_w, half_h, radius, steps=8):
    points = []
    for cx, cz, start in ((half_w - radius, half_h - radius, 0), (-(half_w - radius), half_h - radius, 90),
                          (-(half_w - radius), -(half_h - radius), 180), (half_w - radius, -(half_h - radius), 270)):
        points += arc(cx, cz, radius, radius, start, start + 90, steps)
    return points


def emblem_shapes():
    spike = [(0, .34), (.024, .12), (.032, -.08), (0, -.34), (-.032, -.08), (-.024, .12)]
    moon = (
        arc(0, .235, .19, .19, 158, 382, 36)
        + arc(0, .268, .15, .165, 378, 162, 36)
    )
    bar = [(-.135, .0), (.135, .0), (.155, -.025), (.135, -.05), (-.135, -.05), (-.155, -.025)]
    hooks = (
        arc(0, -.20, .15, .13, 0, 180)
        + [(-.205, -.285)]
        + arc(0, -.215, .098, .098, 180, 0)
        + [(.205, -.285)]
    )
    return {"Espigao": spike, "Lua": moon, "Barra": bar, "Ganchos": hooks}


def plate(name, points, mat, parent, lift, extrude, bevel_depth, offset_z=0):
    """Chapa 2D extrudada (curva), no plano local XY do pai."""
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "2D"
    curve.fill_mode = "BOTH"
    curve.extrude = extrude
    curve.bevel_depth = bevel_depth
    curve.bevel_resolution = 5
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for point, (x, z) in zip(spline.points, points):
        point.co = (x, z + offset_z, 0, 1)
    spline.use_cyclic_u = True
    curve.materials.append(mat)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    obj.location = (0, 0, lift)
    return obj


def front_face(name, facing, parent, purple, purple_light, gold):
    """Painel com borda clara e o emblema em relevo, numa das faces largas."""
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    root.parent = parent
    root.location = (0, facing * BODY_Y, 0)
    root.rotation_euler = (math.pi / 2, 0, 0 if facing < 0 else math.pi)
    half_w, half_h = BODY_X - .11, BODY_Z - BODY_CUT - .035
    plate(f"{name}-Borda", rounded_rect(half_w + .014, half_h + .014, .095), purple_light, root, .003, .004, .002)
    plate(f"{name}-Painel", rounded_rect(half_w, half_h, .08), purple, root, .008, .006, .006)
    for piece, points in emblem_shapes().items():
        extrude = .012 if piece == "Espigao" else .009
        plate(f"{name}-{piece}", points, gold, root, .028, extrude, .012, offset_z=-.035)
    return root


def build():
    purple_stops = [(0, "16043A"), (.5, "2A0A5E"), (.78, "3C1180"), (.92, "4C1E9C"), (1, "7444C8")]
    gold_stops = [(0, "9A4600"), (.35, "D07000"), (.62, "EE8E00"), (.82, "FFAE14"), (.93, "FFC83A"), (1, "FFE480")]
    purple = painted("Roxo", purple_stops, roughness=.22, coat=.5, glow=.1)
    purple_light = material("Roxo claro", "6636BE", roughness=.25, coat=.4, emission=.12)
    gold = painted("Ouro", gold_stops, roughness=.2, metallic=.45, coat=.5)
    gold_light = material("Ouro claro", "FFD63A", roughness=.2, metallic=.1, coat=.4, emission=.2)
    emblem_gold = painted("Ouro emblema", [(0, "A85000"), (.55, "E88400"), (.78, "FFB018"), (.9, "FFD448"), (1, "FFF2A8")],
                          roughness=.22, metallic=.2, glow=.2, height_mix=.3)
    cream = painted("Creme", [(0, "B9A47C"), (.5, "E6D6AC"), (.78, "F7ECCB"), (1, "FFFCF0")], roughness=.4, coat=.25)

    root = bpy.data.objects.new("Martelo", None)
    bpy.context.scene.collection.objects.link(root)

    body(root, purple)
    for side, label in ((-1, "esquerda"), (1, "direita")):
        cap_collar(f"Colar {label}", side, root, gold, gold_light)
        cap_face(f"Face {label}", side, root, gold, gold_light)
    front_face("Frente", -1, root, purple, purple_light, emblem_gold)
    front_face("Costas", 1, root, purple, purple_light, emblem_gold)

    # Botao do topo: tronco de cone grosso, mais largo em cima, tampo plano.
    top = BODY_Z
    lathe("Botao superior", [
        (0, top - .03), (.262, top - .03), (.265, top + .01), (.292, top + .12),
        (.29, top + .16), (.268, top + .18), (0, top + .18),
    ], gold, root)

    bottom = -BODY_Z
    lathe("Flange", [
        (0, bottom + .03), (.19, bottom + .03), (.205, bottom - .03), (.265, bottom - .075),
        (.265, bottom - .10), (.24, bottom - .112), (0, bottom - .112),
    ], gold, root)
    lathe("Haste roxa", [(.16, bottom - .09), (.16, bottom - .36)], purple, root)
    lathe("Cinta do meio", band(.15, .212, bottom - .33, bottom - .46), gold, root)
    lathe("Cabo creme", [(.155, bottom - .44), (.21, bottom - 1.01)], cream, root)
    lathe("Cinta inferior", band(.19, .258, bottom - .99, bottom - 1.15, lip=.034), gold, root)
    pommel_z = bottom - 1.13
    lathe("Pomo", [
        (.228 * math.cos(math.radians(a)) ** .75, pommel_z - .16 * math.sin(math.radians(a)))
        for a in range(0, 91, 9)
    ], purple, root)
    return root


def area_light(name, location, energy, size, color=(1, 1, 1), strip=None):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.size = size
    if strip:
        # Faixa estreita: aparece como risco de brilho nos reflexos.
        data.shape = "RECTANGLE"
        data.size_y = strip
    data.color = color
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = location
    direction = CENTER - Vector(location)
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def studio(scene, samples):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 800
    scene.render.resolution_y = 1000
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"

    world = bpy.data.worlds.new("Estudio")
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (.8, .78, .85, 1)
    background.inputs["Strength"].default_value = .3
    scene.world = world

    area_light("Luz principal", (-2.6, -4.2, 3.2), 170, 3.5, (1, .97, .9))
    area_light("Preenchimento", (3.4, -3.2, .2), 95, 4.5, (.9, .92, 1))
    area_light("Contraluz", (1.5, 3.5, 2.8), 300, 3)
    area_light("Faixa esquerda", (-3.0, -3.6, .6), 85, .35, strip=5)
    area_light("Faixa direita", (3.2, -3.0, 1.2), 55, .3, strip=5)
    area_light("Faixa de cima", (0, -1.6, 4.2), 90, 5, strip=.5)
    area_light("Luz de baixo", (0, -2.5, -4), 50, 4)

    camera_data = bpy.data.cameras.new("Camera")
    camera_data.lens = 85
    camera = bpy.data.objects.new("Camera", camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    return camera


def aim(camera, azimuth, elevation, distance=8.0):
    azimuth, elevation = math.radians(azimuth), math.radians(elevation)
    offset = Vector((
        distance * math.sin(azimuth) * math.cos(elevation),
        -distance * math.cos(azimuth) * math.cos(elevation),
        distance * math.sin(elevation),
    ))
    camera.location = CENTER + offset
    camera.rotation_euler = (-offset).to_track_quat("-Z", "Y").to_euler()


def main():
    args = options()
    args.out = args.out.resolve()
    args.out.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    build()
    camera = studio(scene, args.samples)

    views = {
        "frente": (0, 4),
        "tres-quartos-esquerda": (-38, 10),
        "tres-quartos-direita": (38, 10),
        "lado": (72, 6),
        "topo": (20, 55),
        "baixo": (0, -50),
    }
    for name, (azimuth, elevation) in views.items():
        aim(camera, azimuth, elevation)
        scene.render.filepath = str(args.out / f"{name}.png")
        bpy.ops.render.render(write_still=True)

    aim(camera, 0, 4)
    bpy.ops.wm.save_as_mainfile(filepath=str(args.out / "martelo.blend"))
    bpy.ops.export_scene.gltf(filepath=str(args.out / "martelo.glb"), export_apply=True)


if __name__ == "__main__":
    main()
