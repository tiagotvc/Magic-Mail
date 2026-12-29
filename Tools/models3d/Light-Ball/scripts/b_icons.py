import bpy, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
src = a[0]; jobs = [a[i:i+4] for i in range(1, len(a), 4)]
im = bpy.data.images.load(src); w, h = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
ys, xs = np.where(px[..., 3] > 0.02)
crop = px[ys.min():ys.max()+1, xs.min():xs.max()+1]
ch, cw = crop.shape[:2]
for out, tw, th, fill in jobs:
    tw, th, fill = int(tw), int(th), float(fill)
    s = min(tw * fill / cw, th * fill / ch)
    nw, nh = max(1, round(cw * s)), max(1, round(ch * s))
    t = bpy.data.images.new("t", cw, ch, alpha=True, float_buffer=True)
    pm = crop.copy(); pm[..., :3] *= pm[..., 3:4]
    t.pixels.foreach_set(pm.ravel()); t.scale(nw, nh)
    r = np.array(t.pixels[:], dtype=np.float32).reshape(nh, nw, 4)
    al = np.maximum(r[..., 3:4], 1e-5); r[..., :3] = np.where(r[..., 3:4] > 0, r[..., :3] / al, 0)
    canvas = np.zeros((th, tw, 4), np.float32)
    oy, ox = (th - nh) // 2, (tw - nw) // 2
    canvas[oy:oy+nh, ox:ox+nw] = np.clip(r, 0, 1)
    o = bpy.data.images.new("o", tw, th, alpha=True)
    o.pixels.foreach_set(canvas.ravel()); o.filepath_raw = out; o.file_format = 'PNG'; o.save()
    print("ICON", out, tw, th, nw, nh)
