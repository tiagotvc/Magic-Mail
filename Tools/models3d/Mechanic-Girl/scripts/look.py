import bpy, math, os
import rlib
HDRI_DIR = r"C:\Program Files\Blender Foundation\Blender 5.2\5.2\datafiles\studiolights\world"
def world(hdri="forest.exr", strength=0.55, bg=(0.16,0.2,0.32), sat=0.35, rot=0.0):
    w = bpy.data.worlds.new("LookW"); bpy.context.scene.world = w; w.use_nodes = True
    nt = w.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputWorld')
    tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Rotation'].default_value[2] = rot
    env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(os.path.join(HDRI_DIR, hdri))
    hs = nt.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = sat
    b1 = nt.nodes.new('ShaderNodeBackground'); b1.inputs[1].default_value = strength
    b2 = nt.nodes.new('ShaderNodeBackground'); b2.inputs[0].default_value = (*bg,1); b2.inputs[1].default_value = 1.0
    lp = nt.nodes.new('ShaderNodeLightPath'); mix = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(tc.outputs['Generated'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], env.inputs['Vector'])
    nt.links.new(env.outputs['Color'], hs.inputs['Color']); nt.links.new(hs.outputs['Color'], b1.inputs[0])
    nt.links.new(lp.outputs['Is Camera Ray'], mix.inputs[0]); nt.links.new(b1.outputs[0], mix.inputs[1]); nt.links.new(b2.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs['Surface'])
def lights(c=(0,0,0), k=1.0):
    cx,cy,cz = c
    L = []
    L.append(rlib.add_light('AREA', (cx-1.6,cy-2.6,cz+1.9), 420*k, (1.0,0.93,0.82), 2.2, (cx,cy,cz+0.25)))   # key, warm, soft
    L.append(rlib.add_light('AREA', (cx+2.4,cy-1.8,cz+0.3), 110*k, (0.80,0.88,1.0), 3.0, (cx,cy,cz)))        # fill, cool
    L.append(rlib.add_light('AREA', (cx+1.7,cy+2.3,cz+1.7), 520*k, (0.86,0.92,1.0), 1.2, (cx,cy,cz+0.35)))   # rim right
    L.append(rlib.add_light('AREA', (cx-1.9,cy+2.1,cz+1.3), 380*k, (1.0,0.9,0.8), 1.2, (cx,cy,cz+0.3)))      # rim left
    L.append(rlib.add_light('AREA', (cx,cy-1.2,cz-1.6), 60*k, (1.0,0.85,0.7), 2.5, (cx,cy,cz-0.3)))          # bounce from below
    return L
def material(mat, sss=0.12, rough_mul=0.85, sat=1.12, val=1.04, sheen=0.25, coat=0.0):
    nt = mat.node_tree; bsdf = next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    bc = bsdf.inputs['Base Color']
    if bc.is_linked and bc.links[0].from_node.type != 'HUE_SAT':
        src = bc.links[0].from_socket
        hs = nt.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = sat; hs.inputs['Value'].default_value = val
        nt.links.new(src, hs.inputs['Color']); nt.links.new(hs.outputs['Color'], bc)
    r = bsdf.inputs['Roughness']
    if r.is_linked and r.links[0].from_node.type != 'MATH':
        src = r.links[0].from_socket
        mm = nt.nodes.new('ShaderNodeMath'); mm.operation='MULTIPLY'; mm.inputs[1].default_value = rough_mul
        nt.links.new(src, mm.inputs[0]); nt.links.new(mm.outputs[0], r)
    bsdf.inputs['Subsurface Weight'].default_value = sss
    bsdf.inputs['Subsurface Radius'].default_value = (1.0, 0.45, 0.3)
    bsdf.inputs['Subsurface Scale'].default_value = 0.02
    bsdf.inputs['Sheen Weight'].default_value = sheen
    bsdf.inputs['Sheen Roughness'].default_value = 0.4
    bsdf.inputs['Coat Weight'].default_value = coat
def color(view='Standard', look='None', exposure=0.0, gamma=1.0):
    sc = bpy.context.scene
    sc.view_settings.view_transform = view
    try: sc.view_settings.look = look
    except Exception as e: print("LOOK look fail", e)
    sc.view_settings.exposure = exposure; sc.view_settings.gamma = gamma
def lights_scaled(c=(0,0,0.5), s=0.526, k=0.27):
    cx,cy,cz = c; e = k*s*s
    def L(off, energy, colr, size, toff):
        return rlib.add_light('AREA', (cx+off[0]*s, cy+off[1]*s, cz+off[2]*s), energy*e, colr, size*s, (cx+toff[0]*s, cy+toff[1]*s, cz+toff[2]*s))
    return [L((-1.6,-2.6,1.9),420,(1.0,0.93,0.82),2.2,(0,0,0.25)), L((2.4,-1.8,0.3),110,(0.80,0.88,1.0),3.0,(0,0,0)),
            L((1.7,2.3,1.7),520,(0.86,0.92,1.0),1.2,(0,0,0.35)), L((-1.9,2.1,1.3),380,(1.0,0.9,0.8),1.2,(0,0,0.3)),
            L((0,-1.2,-1.6),60,(1.0,0.85,0.7),2.5,(0,0,-0.3))]
def setup_girl(P=None):
    P = P or {}
    world('forest.exr', P.get('wstr',0.4), sat=0.35)
    lights_scaled(k=P.get('k',0.27))
    mat = next(m for m in bpy.data.materials if m.name.startswith('tripo_mat'))
    material(mat, sss=P.get('sss',0.10), rough_mul=P.get('rough',0.85), sat=P.get('sat',1.1), val=P.get('val',1.03), sheen=P.get('sheen',0.2))
    bsdf = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bsdf.inputs['Subsurface Scale'].default_value = 0.01
    color('Standard')
