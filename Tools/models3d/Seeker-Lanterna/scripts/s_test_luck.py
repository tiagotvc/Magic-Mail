# teste da pintura cartoon da lanterna luck: args = rlib_dir out res elev yaw look_dir metal rough fire
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[5]); import rlib, s_look
out, res, elev, yaw = a[1], int(a[2]), float(a[3]), float(a[4])
metal, rough, fire = float(a[6]), float(a[7]), float(a[8])
sc = bpy.context.scene
ob = bpy.data.objects['Mesh_0']; ob.rotation_mode = 'XYZ'; ob.rotation_euler[2] = math.radians(yaw)
sc.render.resolution_x = sc.render.resolution_y = res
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
s_look.cartoon(hue_purple=0.0, sat_purple=1.0, val_purple=1.0, hue_gold=-0.004, sat_gold=1.22, val_gold=1.0, metal=metal, rough_min=rough)
# janelas: degradê limpo de rosa (magenta embaixo, rosa claro em cima)
s_look.fire(strength=fire, c0=(0.62, 0.04, 0.50, 1), c1=(1.0, 0.62, 0.90, 1), cm=(0.95, 0.20, 0.72, 1))
m = bpy.data.materials['Material_0']; nt = m.node_tree; N = nt.nodes; Lk = nt.links
bsdf = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
for n in N:
    if n.type == 'TEX_NOISE': n.inputs['Scale'].default_value = 0.01      # sem mancha: degradê puro
mask = bsdf.inputs['Emission Strength'].links[0].from_node.inputs[0].links[0].from_socket
def over(name, value):      # dentro da janela o valor passa a ser 'value' (sem brilho de vidro)
    sock = bsdf.inputs[name]
    mix = N.new('ShaderNodeMix'); mix.data_type = 'FLOAT'; Lk.new(mask, mix.inputs['Factor'])
    if sock.links: Lk.new(sock.links[0].from_socket, mix.inputs['A'])
    else: mix.inputs['A'].default_value = sock.default_value
    mix.inputs['B'].default_value = value; Lk.new(mix.outputs['Result'], sock)
over('Roughness', 1.0); over('Metallic', 0.0); over('Specular IOR Level', 0.0)
if 'Coat Weight' in bsdf.inputs: over('Coat Weight', 0.0)
rlib.use_cycles(96)
rlib.render(out)
print("LUCK TEST DONE", out)
