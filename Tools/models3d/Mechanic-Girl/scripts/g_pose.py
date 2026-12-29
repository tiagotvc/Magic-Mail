import bpy, sys, os, json
sys.path.insert(0, os.path.dirname(__file__))
import rlib, look, g_poselib
args = sys.argv[sys.argv.index("--")+1:]
out, prefix, pose = args[0], args[1], json.loads(args[2]); P = json.loads(args[3]) if len(args)>3 else {}
ao = bpy.data.objects['GirlRig']
g_poselib.apply(ao, pose)
sc = rlib.setup_basic(tuple(P.get('res',(600,800)))); rlib.use_cycles(P.get('samples',48))
look.setup_girl(P)
for name,(loc,tg,lens) in P.get('views',{"f":[[0.75,-3.85,0.66],[0,0,0.5],105]}).items():
    c = rlib.cam(loc,tg,lens=lens); rlib.render(os.path.join(out,"%s_%s.png"%(prefix,name))); bpy.data.objects.remove(c)
