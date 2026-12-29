import bpy, math, os
from mathutils import Vector
def setup_basic(res=(900,1100), engine='BLENDER_EEVEE'):
    sc = bpy.context.scene
    sc.render.engine = engine
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.film_transparent = False
    sc.render.image_settings.file_format = 'PNG'
    return sc
def world_color(col=(0.05,0.05,0.06), strength=1.0):
    w = bpy.data.worlds.new("W"); bpy.context.scene.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*col,1); bg.inputs[1].default_value = strength
    return w
def add_light(kind, loc, energy, color=(1,1,1), size=1.0, target=(0,0,1)):
    d = bpy.data.lights.new(kind+"L", kind); d.energy = energy; d.color = color
    if kind == 'AREA': d.size = size
    o = bpy.data.objects.new(d.name, d); bpy.context.scene.collection.objects.link(o)
    o.location = loc
    look(o, target); return o
def look(o, target):
    d = Vector(target) - Vector(o.location)
    o.rotation_euler = d.to_track_quat('-Z','Y').to_euler()
def cam(loc, target, ortho=None, lens=85):
    c = bpy.data.cameras.new("C"); o = bpy.data.objects.new("C", c)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc; look(o, target)
    if ortho: c.type='ORTHO'; c.ortho_scale = ortho
    else: c.lens = lens
    bpy.context.scene.camera = o; return o
def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDERED", path)
def use_cycles(samples=48):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for t in ('CUDA',):
        try:
            prefs.compute_device_type = t
            prefs.get_devices()
            devs = [d for d in prefs.devices if d.type == t]
            if devs:
                for d in prefs.devices: d.use = (d.type == t)
                sc.cycles.device = 'GPU'
                print("CYCLES GPU", t, [d.name for d in devs]); return
        except Exception as e:
            pass
    print("CYCLES CPU")
