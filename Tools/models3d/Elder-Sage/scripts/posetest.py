import bpy, sys, os, json
sys.path.insert(0, os.path.dirname(__file__))
import rlib, look, skin
args = sys.argv[sys.argv.index("--")+1:]
out, prefix, pose = args[0], args[1], json.loads(args[2]); P = json.loads(args[3]) if len(args)>3 else {}
ob = bpy.data.objects['Mesh_0']
skin.apply(ob.data, pose)
sc = rlib.setup_basic(tuple(P.get('res',(560,760)))); rlib.use_cycles(P.get('samples',40))
look.world('forest.exr', 0.4, sat=0.35); look.lights(k=P.get('k',0.27))
look.material(bpy.data.materials['Material_0']); look.color('Standard')
sc.render.film_transparent = P.get('transparent', False)
for name,(loc,tg,lens) in P.get('views',{"f":[[1.4,-7.3,0.3],[0,0,0.0],120]}).items():
    c = rlib.cam(loc,tg,lens=lens); rlib.render(os.path.join(out,"%s_%s.png"%(prefix,name))); bpy.data.objects.remove(c)
if P.get('save'): bpy.ops.wm.save_as_mainfile(filepath=P['save'], compress=False)
