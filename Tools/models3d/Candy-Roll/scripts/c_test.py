import bpy, sys, os
a = sys.argv[sys.argv.index('--') + 1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[1]); import rlib, c_lib
out = a[2]; os.makedirs(out, exist_ok=True)
vertical = len(a) > 3 and a[3] == 'V'
c_lib.scene(768, vertical); rlib.use_cycles(96)
for deg in [float(x) for x in a[4:]] or [0.0]:
    c_lib.twist(deg); rlib.render(out + "/teste_%s_%03d.png" % ('V' if vertical else 'H', round(deg)))
print("CANDY TEST DONE")
