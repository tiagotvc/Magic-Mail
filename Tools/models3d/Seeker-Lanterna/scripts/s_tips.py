# Mede a ponta da asa direita em cada quadro de voo (fração do lado do quadro, a partir do centro; y para cima).
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
COLS, COUNT = 4, 8
im = bpy.data.images.load(a[0]); w, h = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
cw, ch = w // COLS, h // (COUNT // COLS)
cells = []
for i in range(COUNT):
    r, c = i // COLS, i % COLS; y0 = h - (r + 1) * ch
    cells.append(px[y0:y0 + ch, c * cw:(c + 1) * cw])
stack = np.stack(cells)
moving = np.clip(stack[..., :3].std(axis=0).sum(axis=-1) * 6.0 + stack[..., 3].std(axis=0) * 6.0, 0, 1)
body = stack[..., 3].min(axis=0) * (1.0 - moving)
ys, xs = np.mgrid[0:ch, 0:cw]
out = []
for i in range(COUNT):
    wing = (cells[i][..., 3] > 0.6) & (body < 0.4) & (xs > cw * 0.5)
    d = np.where(wing, (xs - cw * 0.5) ** 2 + (ys - ch * 0.5) ** 2, -1)
    k = np.argmax(d); ty, tx = divmod(k, cw)
    out.append("new Vector2(%.3ff, %.3ff)" % ((tx - cw * 0.5) / cw, (ty - ch * 0.5) / ch))
print("TIPS", ", ".join(out))
