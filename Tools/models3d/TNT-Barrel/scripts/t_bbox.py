import bpy, sys, numpy as np
for p in sys.argv[sys.argv.index('--')+1:]:
    im = bpy.data.images.load(p); w, h = im.size
    a = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)[..., 3]
    ys, xs = np.where(a > 0.05)
    print("BBOX", p[-40:], w, h, "x", xs.min()/w, xs.max()/w, "y(from bottom)", ys.min()/h, ys.max()/h)
