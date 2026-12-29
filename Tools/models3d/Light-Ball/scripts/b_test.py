import bpy, sys, json, math
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[1])
import rlib, b_look
cfg = json.loads(json.dumps(b_look.DEFAULT))
if len(a) > 4:
    over = json.loads(open(a[4]).read())
    for k, v in over.items():
        if k == "groups":
            for gk, gv in v.items(): cfg["groups"][gk].update(gv)
        else: cfg[k] = v
b_look.apply(cfg)
if cfg.get("gem"): b_look.gems(cfg["gem"])
if cfg.get("light_spec"): b_look.light_spec(cfg["light_spec"])
if cfg.get("no_glossy_world"): b_look.no_glossy_world()
if cfg.get("bolt"): b_look.bolt(cfg["bolt"])
if cfg.get("gem_flat"): b_look.gem_flat(cfg["gem_flat"])
sc = bpy.context.scene
res = int(a[3]); sc.render.resolution_x = sc.render.resolution_y = res
yaw = float(a[5]) if len(a) > 5 else 0.0
for o in bpy.data.objects:
    if o.type == 'MESH': o.rotation_euler[2] = math.radians(yaw)
rlib.use_cycles(96)
rlib.render(a[2])
