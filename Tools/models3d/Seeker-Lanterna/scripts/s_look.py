# Seeker (lanterna dourada): fogo dentro do vidro. O modelo é uma malha só com uma textura; o vidro é a parte
# cinza-clara (pouca saturação) da cor base, dentro da faixa de altura das janelas.
import bpy
def fire(strength=1.05, centre=(-0.001, 0.024, -0.246), rin=0.585, rout=0.62, zmin=-0.62, zmax=0.12, debug=False,
         c0=(1.0, 0.20, 0.0, 1), c1=(1.0, 0.86, 0.22, 1), cm=(1.0, 0.52, 0.02, 1)):
    m = bpy.data.materials['Material_0']; nt = m.node_tree; N = nt.nodes; L = nt.links
    bsdf = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    base = bsdf.inputs['Base Color'].links[0].from_socket
    hsv = N.new('ShaderNodeSeparateColor'); hsv.mode = 'HSV'; L.new(base, hsv.inputs[0])
    def math(op, a, b=None, clamp=True):
        n = N.new('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L.new(v, n.inputs[i])
        return n.outputs[0]
    def ramp(v, lo, hi):   # 0 abaixo de lo, 1 acima de hi
        n = N.new('ShaderNodeMapRange'); n.inputs['From Min'].default_value = lo; n.inputs['From Max'].default_value = hi
        L.new(v, n.inputs['Value']); return n.outputs[0]
    # vidro = parte afundada: mais perto do centro do corpo do que a casca (medido: vidro at� 0,575, casca de 0,66 em diante)
    geo = N.new('ShaderNodeTexCoord'); sep = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Object'], sep.inputs[0])
    dist = N.new('ShaderNodeVectorMath'); dist.operation = 'DISTANCE'; dist.inputs[1].default_value = centre
    L.new(geo.outputs['Object'], dist.inputs[0])
    inside = math('SUBTRACT', 1.0, ramp(dist.outputs['Value'], rin, rout))
    inz = math('MULTIPLY', ramp(sep.outputs[2], zmin - 0.03, zmin), math('SUBTRACT', 1.0, ramp(sep.outputs[2], zmax, zmax + 0.03)))
    mask = math('MULTIPLY', inside, inz)
    # Fogo cartoon: degrad� limpo (amarelo no meio das janelas, laranja nas pontas e embaixo), com s� um toque de
    # mancha para n�o ficar chapado.
    ax = math('ABSOLUTE', sep.outputs[0], None)
    across = math('SUBTRACT', 1.0, ramp(ax, 0.05, 0.50))            # 1 no meio, 0 nas pontas das janelas
    up = ramp(sep.outputs[2], zmin, zmax)                           # 0 embaixo, 1 em cima
    noise = N.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 2.4; noise.inputs['Detail'].default_value = 1.0
    L.new(geo.outputs['Object'], noise.inputs['Vector'])
    fac = math('ADD', math('ADD', math('MULTIPLY', across, 0.36), math('MULTIPLY', up, 0.54)), math('MULTIPLY', noise.outputs['Fac'], 0.10))
    cr = N.new('ShaderNodeValToRGB'); e = cr.color_ramp.elements
    e[0].position = 0.22; e[0].color = c0; e[1].position = 0.92; e[1].color = c1
    mid = cr.color_ramp.elements.new(0.58); mid.color = cm
    L.new(fac, cr.inputs['Fac'])
    if debug:
        em = N.new('ShaderNodeEmission'); L.new(mask, em.inputs['Color'])
        out = next(n for n in N if n.type == 'OUTPUT_MATERIAL'); L.new(em.outputs[0], out.inputs['Surface']); return
    mixc = N.new('ShaderNodeMix'); mixc.data_type = 'RGBA'
    L.new(mask, mixc.inputs['Factor']); L.new(base, mixc.inputs['A']); L.new(cr.outputs['Color'], mixc.inputs['B'])
    L.new(mixc.outputs['Result'], bsdf.inputs['Base Color'])
    L.new(cr.outputs['Color'], bsdf.inputs['Emission Color'])
    L.new(math('MULTIPLY', mask, strength, clamp=False), bsdf.inputs['Emission Strength'])

# Cor mais cartoon, perto dos outros power-ups: roxo mais violeta, escuro e saturado; dourado mais quente; menos
# espelho (o metal refletia o céu branco e lavava a cor). Chamar ANTES de fire().
def cartoon(hue_purple=-0.045, sat_purple=1.25, val_purple=0.80, hue_gold=-0.012, sat_gold=1.18, val_gold=0.97,
            metal=0.35, rough_min=0.38):
    m = bpy.data.materials['Material_0']; nt = m.node_tree; N = nt.nodes; L = nt.links
    bsdf = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    base = bsdf.inputs['Base Color'].links[0].from_socket
    hsv = N.new('ShaderNodeSeparateColor'); hsv.mode = 'HSV'; L.new(base, hsv.inputs[0])
    isp = N.new('ShaderNodeMapRange'); isp.inputs['From Min'].default_value = 0.45; isp.inputs['From Max'].default_value = 0.55
    L.new(hsv.outputs[0], isp.inputs['Value'])      # 1 = roxo (matiz alto), 0 = dourado
    def mix(a, b):
        n = N.new('ShaderNodeMix'); n.data_type = 'FLOAT'; L.new(isp.outputs[0], n.inputs['Factor'])
        n.inputs['A'].default_value = a; n.inputs['B'].default_value = b; return n.outputs['Result']
    def op(kind, x, y, clamp=False):
        n = N.new('ShaderNodeMath'); n.operation = kind; n.use_clamp = clamp
        L.new(x, n.inputs[0]); L.new(y, n.inputs[1]); return n.outputs[0]
    h = op('ADD', hsv.outputs[0], mix(hue_gold, hue_purple))
    s = op('MULTIPLY', hsv.outputs[1], mix(sat_gold, sat_purple), True)
    v = op('MULTIPLY', hsv.outputs[2], mix(val_gold, val_purple), True)
    comb = N.new('ShaderNodeCombineColor'); comb.mode = 'HSV'
    L.new(h, comb.inputs[0]); L.new(s, comb.inputs[1]); L.new(v, comb.inputs[2])
    L.new(comb.outputs[0], bsdf.inputs['Base Color'])
    for name, kind, val in (('Metallic', 'MULTIPLY', metal), ('Roughness', 'MAXIMUM', rough_min)):
        sock = bsdf.inputs[name]
        if sock.links:
            src = sock.links[0].from_socket
            n = N.new('ShaderNodeMath'); n.operation = kind; L.new(src, n.inputs[0]); n.inputs[1].default_value = val
            L.new(n.outputs[0], sock)
        else: sock.default_value = sock.default_value * val if kind == 'MULTIPLY' else max(sock.default_value, val)
    w = bpy.context.scene.world
    if w: w.cycles_visibility.glossy = False
    # um brilho limpo de estúdio (só reflexo, não clareia a cor), em cima à esquerda, como nos outros power-ups
    from mathutils import Vector
    for loc, energy, size in (((-2.2, -3.2, 3.6), 260.0, 1.6), ((2.6, -2.6, 0.6), 60.0, 2.2)):
        l = bpy.data.lights.new('brilho', 'AREA'); l.energy = energy; l.size = size
        o = bpy.data.objects.new('brilho', l); bpy.context.scene.collection.objects.link(o); o.location = loc
        o.rotation_euler = (Vector((0, 0, -0.2)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        o.visible_diffuse = False

# Luck (laranja e prata), pintura cartoon aprovada (teste A): pouco metal, mais fosco, e as janelas num degrade rosa
# limpo (magenta embaixo, rosa claro em cima), sem mancha e sem brilho de vidro.
def luck(metal=0.3, rough=0.45, strength=0.55):
    cartoon(hue_purple=0.0, sat_purple=1.0, val_purple=1.0, hue_gold=-0.004, sat_gold=1.22, val_gold=1.0, metal=metal, rough_min=rough)
    fire(strength=strength, c0=(0.62, 0.04, 0.50, 1), c1=(1.0, 0.62, 0.90, 1), cm=(0.95, 0.20, 0.72, 1))
    m = bpy.data.materials['Material_0']; nt = m.node_tree; N = nt.nodes; Lk = nt.links
    bsdf = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    for n in N:
        if n.type == 'TEX_NOISE': n.inputs['Scale'].default_value = 0.01
    mask = bsdf.inputs['Emission Strength'].links[0].from_node.inputs[0].links[0].from_socket
    def over(name, value):
        sock = bsdf.inputs[name]
        mix = N.new('ShaderNodeMix'); mix.data_type = 'FLOAT'; Lk.new(mask, mix.inputs['Factor'])
        if sock.links: Lk.new(sock.links[0].from_socket, mix.inputs['A'])
        else: mix.inputs['A'].default_value = sock.default_value
        mix.inputs['B'].default_value = value; Lk.new(mix.outputs['Result'], sock)
    over('Roughness', 1.0); over('Metallic', 0.0); over('Specular IOR Level', 0.0)
    if 'Coat Weight' in bsdf.inputs: over('Coat Weight', 0.0)
