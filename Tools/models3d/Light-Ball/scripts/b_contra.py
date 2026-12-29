# Metades contra-girando (cima para a esquerda, baixo para a direita): N quadros com fundo transparente, bola girando no eixo vertical, luz e camera paradas.
# uso: blender ... --python b_spin.py -- <pasta rlib> <pasta scripts> <pasta saida> <look.json> <tamanho> <quadros> [amostras]
import bpy, sys, json, math, os
a = sys.argv[sys.argv.index('--')+1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[1])
import rlib, b_look
cfg = json.loads(json.dumps(b_look.DEFAULT))
over = json.loads(open(a[3]).read())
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
size, count = int(a[4]), int(a[5])
sc.render.resolution_x = sc.render.resolution_y = size
sc.render.film_transparent = True
sc.render.image_settings.color_mode = 'RGBA'
rlib.use_cycles(int(a[6]) if len(a) > 6 else 96)
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
for i in range(count):
    path = os.path.join(a[2], "frame_%02d.png" % i)
    if os.path.exists(path): continue
    for o in meshes: o.rotation_euler[2] = math.radians(360.0 * i / count) * (1.0 if "Inferior" in o.name else -1.0)
    rlib.render(path)
print("SPIN DONE")
