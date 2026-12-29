# Deixa a bola mais clara e cartoon sem mexer na malha: cor por vertice mais viva, borda escura mais leve,
# mais luz propria (emissao) e luz de preenchimento por baixo.
import bpy, json
from mathutils import Vector

DEFAULT = {
  "groups": {
    "Violeta": {"sat": 1.25, "val": 1.75, "emit": 1.35, "edge": [0.10, 0.03, 0.22], "rough": 0.26},
    "Ouro":    {"sat": 1.12, "val": 1.25, "emit": 1.15, "edge": None, "rough": 0.28},
    "Prata":   {"sat": 1.0,  "val": 1.12, "emit": 1.1,  "edge": None, "rough": 0.28},
    "Gema":    {"sat": 1.08, "val": 1.12, "emit": 1.2,  "edge": "lift", "rough": 0.2},
    "Medalhao":{"sat": 1.1,  "val": 1.2,  "emit": 1.1,  "edge": None, "rough": None},
    "Raio":    {"sat": 1.0,  "val": 1.1,  "emit": 1.2,  "edge": None, "rough": None},
    "Corte":   {"sat": 1.0,  "val": 1.0,  "emit": 1.0,  "edge": None, "rough": None}
  },
  "ambient": [0.34, 0.30, 0.46], "light_mul": {"Light": 1.0, "Preenchimento": 1.4, "Recorte": 1.0, "Reflexo": 1.2},
  "under": {"energy": 14.0, "color": [0.80, 0.62, 1.0], "loc": [0.0, -2.6, -0.9], "size": 3.0},
  "front": {"energy": 6.0, "color": [1.0, 0.97, 0.95], "loc": [0.4, -3.2, 1.2], "size": 3.5}
}

def apply(cfg=None):
    cfg = cfg or DEFAULT
    for m in bpy.data.materials:
        if not m.node_tree: continue
        key = m.name.split(' ')[0]
        g = cfg["groups"].get(key)
        if not g: continue
        nt = m.node_tree
        bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        vc = next((n for n in nt.nodes if n.type == 'VERTEX_COLOR'), None)
        if vc:
            hsv = nt.nodes.new('ShaderNodeHueSaturation')
            hsv.inputs['Saturation'].default_value = g["sat"]; hsv.inputs['Value'].default_value = g["val"]
            for lk in list(vc.outputs['Color'].links):
                to = lk.to_socket; nt.links.remove(lk); nt.links.new(hsv.outputs['Color'], to)
            nt.links.new(vc.outputs['Color'], hsv.inputs['Color'])
        elif bsdf:
            c = bsdf.inputs['Base Color'].default_value
        if bsdf:
            bsdf.inputs['Emission Strength'].default_value *= g["emit"]
            if g["rough"] is not None: bsdf.inputs['Roughness'].default_value = g["rough"]
        # cor da borda (escurecimento por angulo): a primeira mistura ligada ao Layer Weight
        if g["edge"] is not None:
            for n in nt.nodes:
                if n.type == 'MIX_RGB' and n.name == 'Mix (Legacy)':
                    c = n.inputs['Color2'].default_value
                    if g["edge"] == "lift":
                        n.inputs['Color2'].default_value = (min(c[0]*3+0.02,1), min(c[1]*3+0.02,1), min(c[2]*3+0.02,1), 1)
                    else:
                        n.inputs['Color2'].default_value = (*g["edge"], 1)
    w = bpy.context.scene.world
    for n in w.node_tree.nodes:
        if n.type == 'MIX_RGB': n.inputs['Color1'].default_value = (*cfg["ambient"], 1)
    for o in bpy.data.objects:
        if o.type == 'LIGHT' and o.name in cfg["light_mul"]: o.data.energy *= cfg["light_mul"][o.name]
    for name in ("under", "front"):
        L = cfg.get(name)
        if not L: continue
        d = bpy.data.lights.new("RM_" + name, 'AREA'); d.energy = L["energy"]; d.color = L["color"]; d.size = L["size"]
        o = bpy.data.objects.new("RM_" + name, d); bpy.context.scene.collection.objects.link(o)
        o.location = L["loc"]
        o.rotation_euler = (Vector((0, 0, 0.536)) - Vector(L["loc"])).to_track_quat('-Z', 'Y').to_euler()
        d.use_shadow = False

def gems(cfg):
    """Tira o brilho pintado das gemas e troca por reflexo real (verniz liso) + luzes so de reflexo."""
    for m in bpy.data.materials:
        if not m.name.startswith('Gema') or not m.node_tree: continue
        nt = m.node_tree
        for n in nt.nodes:
            if n.type == 'MIX_RGB' and n.name in ('Mix (Legacy).001', 'Mix (Legacy).002'):
                for lk in list(n.inputs[0].links): nt.links.remove(lk)
                n.inputs[0].default_value = 0.0
        b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        b.inputs['Metallic'].default_value = 0.0
        b.inputs['Roughness'].default_value = cfg.get("rough", 0.1)
        b.inputs['Coat Weight'].default_value = 1.0
        b.inputs['Coat Roughness'].default_value = cfg.get("coat_rough", 0.03)
        b.inputs['Emission Strength'].default_value = cfg.get("emit", 0.7)
        if 'Specular IOR Level' in b.inputs: b.inputs['Specular IOR Level'].default_value = cfg.get("spec", 0.6)
    for i, L in enumerate(cfg.get("lights", [])):
        d = bpy.data.lights.new("RM_spec%d" % i, 'AREA'); d.energy = L["energy"]; d.color = L.get("color", [1, 1, 1])
        d.shape = L.get("shape", 'DISK')
        d.size = L["size"]
        if d.shape in ('RECTANGLE', 'ELLIPSE'): d.size_y = L["size_y"]
        d.diffuse_factor = 0.0; d.use_shadow = False
        o = bpy.data.objects.new(d.name, d); bpy.context.scene.collection.objects.link(o)
        o.location = L["loc"]
        o.rotation_euler = (Vector((0, 0, 0.536)) - Vector(L["loc"])).to_track_quat('-Z', 'Y').to_euler()

def dump_group():
    for g in bpy.data.node_groups:
        print("GROUP", g.name)
        for n in g.nodes: print("   G", n.type, n.name, getattr(n, 'operation', ''))

def gem_flat(cfg):
    """Gema sem pintura: cor unica (mediana da pintura), borda mais escura e um degrade claro do lado oposto a luz."""
    import numpy as np
    med = {}
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        me = o.data; att = me.color_attributes.get('Pintura')
        n = len(att.data); col = np.zeros(n * 4, dtype=np.float32); att.data.foreach_get('color', col); col = col.reshape(n, 4)
        mi = np.zeros(len(me.polygons), dtype=np.int32); me.polygons.foreach_get('material_index', mi)
        ls = np.zeros(len(me.polygons), dtype=np.int32); me.polygons.foreach_get('loop_start', ls)
        if att.domain == 'POINT':
            lv = np.zeros(len(me.loops), dtype=np.int32); me.loops.foreach_get('vertex_index', lv); idx = lv[ls]
        else: idx = ls
        for s, slot in enumerate(o.material_slots):
            if slot.material and slot.material.name.startswith('Gema'):
                c = col[idx[mi == s]]
                if len(c): med.setdefault(slot.material.name, []).append(c)
    for m in bpy.data.materials:
        if m.name not in med: continue
        c = np.concatenate(med[m.name])
        # cor da gema: mediana dos pontos mais saturados (ignora o clareado pintado)
        sat = c[:, :3].max(1) - c[:, :3].min(1)
        base = np.median(c[sat >= np.quantile(sat, 0.5)][:, :3], axis=0)
        print("GEMCOLOR", m.name, [round(float(x), 3) for x in base])
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        for sk in ('Base Color', 'Emission Color'):
            for lk in list(b.inputs[sk].links): nt.links.remove(lk)
        rgb = nt.nodes.new('ShaderNodeRGB'); rgb.outputs[0].default_value = (*[float(x) for x in base], 1)
        hsv = nt.nodes.new('ShaderNodeHueSaturation'); hsv.inputs['Saturation'].default_value = cfg.get("sat", 1.1); hsv.inputs['Value'].default_value = cfg.get("val", 1.0)
        nt.links.new(rgb.outputs[0], hsv.inputs['Color'])
        lite = nt.nodes.new('ShaderNodeHueSaturation'); lite.inputs['Saturation'].default_value = cfg.get("glow_sat", 0.85); lite.inputs['Value'].default_value = cfg.get("glow_val", 1.9)
        nt.links.new(hsv.outputs['Color'], lite.inputs['Color'])
        dark = nt.nodes.new('ShaderNodeHueSaturation'); dark.inputs['Saturation'].default_value = 1.15; dark.inputs['Value'].default_value = cfg.get("edge_val", 0.45)
        nt.links.new(hsv.outputs['Color'], dark.inputs['Color'])
        geo = nt.nodes.new('ShaderNodeNewGeometry')
        dot = nt.nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
        v = Vector(cfg.get("glow_dir", [0.35, -0.45, -0.82])).normalized(); dot.inputs[1].default_value = v
        nt.links.new(geo.outputs['Normal'], dot.inputs[0])
        mr = nt.nodes.new('ShaderNodeMapRange'); mr.interpolation_type = 'SMOOTHSTEP'
        mr.inputs['From Min'].default_value = cfg.get("glow_from", -0.25); mr.inputs['From Max'].default_value = cfg.get("glow_to", 0.75)
        mr.inputs['To Max'].default_value = cfg.get("glow", 0.75)
        nt.links.new(dot.outputs['Value'], mr.inputs['Value'])
        m1 = nt.nodes.new('ShaderNodeMixRGB'); nt.links.new(mr.outputs['Result'], m1.inputs[0])
        nt.links.new(hsv.outputs['Color'], m1.inputs[1]); nt.links.new(lite.outputs['Color'], m1.inputs[2])
        lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = 0.5
        er = nt.nodes.new('ShaderNodeMapRange'); er.interpolation_type = 'SMOOTHSTEP'
        er.inputs['From Min'].default_value = 0.45; er.inputs['From Max'].default_value = 0.98; er.inputs['To Max'].default_value = cfg.get("edge", 0.7)
        nt.links.new(lw.outputs['Facing'], er.inputs['Value'])
        m2 = nt.nodes.new('ShaderNodeMixRGB'); nt.links.new(er.outputs['Result'], m2.inputs[0])
        nt.links.new(m1.outputs[0], m2.inputs[1]); nt.links.new(dark.outputs['Color'], m2.inputs[2])
        nt.links.new(m2.outputs[0], b.inputs['Base Color']); nt.links.new(m2.outputs[0], b.inputs['Emission Color'])

def light_spec(cfg):
    """Quanto cada luz aparece nos reflexos (tira o veu leitoso das luzes grandes de preenchimento)."""
    for o in bpy.data.objects:
        if o.type == 'LIGHT' and o.name in cfg: o.data.specular_factor = cfg[o.name]

def no_glossy_world():
    """O ambiente ilumina, mas nao aparece nos reflexos (era ele que deixava um veu leitoso nas gemas)."""
    bpy.context.scene.world.cycles_visibility.glossy = False

def bolt(cfg):
    """Raio da frente com emissivo neon: cor fixa no nucleo e uma luz pequena da mesma cor banhando o medalhao."""
    for name, key in (("Raio | Nucleo emissivo", "core"), ("Raio | Luz dourada", "halo"), ("Raio | Chanfro", "bevel")):
        c = cfg.get(key); m = bpy.data.materials.get(name)
        if not c or not m: continue
        nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        for sk in ('Base Color', 'Emission Color'):
            for lk in list(b.inputs[sk].links): nt.links.remove(lk)
        b.inputs['Base Color'].default_value = (*c["base"], 1)
        b.inputs['Emission Color'].default_value = (*c["color"], 1)
        b.inputs['Emission Strength'].default_value = c["strength"]
    L = cfg.get("light")
    if L:
        d = bpy.data.lights.new("RM_bolt", 'POINT'); d.energy = L["energy"]; d.color = L["color"]; d.shadow_soft_size = L.get("radius", 0.04)
        d.specular_factor = 0.0; d.use_shadow = False
        o = bpy.data.objects.new("RM_bolt", d); bpy.context.scene.collection.objects.link(o); o.location = L["loc"]
