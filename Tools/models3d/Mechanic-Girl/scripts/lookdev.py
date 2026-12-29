import bpy, sys, os, json
sys.path.insert(0, os.path.dirname(__file__))
import rlib, look
args = sys.argv[sys.argv.index("--")+1:]
out, prefix = args[0], args[1]; P = json.loads(args[2]) if len(args)>2 else {}
sc = rlib.setup_basic(tuple(P.get('res',(900,1200)))); rlib.use_cycles(P.get('samples',96))
look.world(P.get('hdri','forest.exr'), P.get('wstr',0.55), sat=P.get('wsat',0.35))
look.lights(k=P.get('k',1.0))
look.material(bpy.data.materials['Material_0'], sss=P.get('sss',0.12), rough_mul=P.get('rough',0.85), sat=P.get('sat',1.12), val=P.get('val',1.04), sheen=P.get('sheen',0.25))
look.color(P.get('view','Standard'), P.get('look','None'), P.get('exp',0.0))
ob = bpy.data.objects['Mesh_0']
for name,(loc,tg,lens) in P.get('views',{"front":[[0.0,-7.5,0.25],[0,0,0.0],100]}).items():
    c = rlib.cam(loc,tg,lens=lens); rlib.render(os.path.join(out,"%s_%s.png"%(prefix,name))); bpy.data.objects.remove(c)
