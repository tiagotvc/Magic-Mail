import bpy, sys, os, json
sys.path.insert(0, os.path.dirname(__file__))
import rlib, look
args = sys.argv[sys.argv.index("--")+1:]
out, prefix = args[0], args[1]; P = json.loads(args[2]) if len(args)>2 else {}
sc = rlib.setup_basic(tuple(P.get('res',(900,1200)))); rlib.use_cycles(P.get('samples',96))
look.setup_girl(P)
for name,(loc,tg,lens) in P.get('views',{"f":[[0.75,-3.85,0.66],[0,0,0.5],105]}).items():
    c = rlib.cam(loc,tg,lens=lens); rlib.render(os.path.join(out,"%s_%s.png"%(prefix,name))); bpy.data.objects.remove(c)
