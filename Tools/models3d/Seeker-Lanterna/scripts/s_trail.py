# Quadros de voo com batida de asa de inseto: o corpo fica nítido; a asa nunca aparece opaca. Cada quadro mostra a
# asa inteira da pose atual meio transparente e, atrás dela, as poses anteriores inteiras cada vez mais apagadas
# e claras (o rastro pega a asa toda, não só a ponta).
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
COLS, COUNT = 4, 8
NOW = 0.58                                # força da asa na pose atual
TRAIL = [0.40, 0.28, 0.18, 0.10]          # poses anteriores (da mais recente para a mais antiga)
TINT = 0.55                               # quanto o rastro puxa para a cor clara
GLOW = np.array([1.0, 0.93, 0.55], np.float32)
for src, out in zip(a[0::2], a[1::2]):
    im = bpy.data.images.load(src); w, h = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
    rows = COUNT // COLS; cw, ch = w // COLS, h // rows
    def box(i):
        r, c = i // COLS, i % COLS; y0 = h - (r + 1) * ch      # pixels do Blender começam embaixo
        return slice(y0, y0 + ch), slice(c * cw, (c + 1) * cw)
    cells = []
    for i in range(COUNT):
        f = px[box(i)].copy(); f[..., :3] *= f[..., 3:4]; cells.append(f)      # alfa pré-multiplicado
    stack = np.stack(cells)
    # corpo = coberto em todos os quadros e sem mudar de cor; o resto é asa
    moving = np.clip(stack.std(axis=0).sum(axis=-1, keepdims=True) * 6.0, 0.0, 1.0)
    body = stack[..., 3:4].min(axis=0) * (1.0 - moving)
    solid = cells[0] * body
    wings = [f * (1.0 - body) for f in cells]
    def over(top, under): return top + under * (1.0 - top[..., 3:4])
    def layer(wing, strength, tint):
        al = wing[..., 3:4]
        rgb = np.where(al > 1e-5, wing[..., :3] / np.maximum(al, 1e-5), 0)
        rgb = rgb * (1.0 - tint) + GLOW * tint
        al = al * strength
        return np.concatenate([rgb * al, al], -1)
    res = np.zeros_like(px)
    for i in range(COUNT):
        acc = np.zeros_like(cells[0])
        for j in range(len(TRAIL), 0, -1):
            acc = over(layer(wings[(i - j) % COUNT], TRAIL[j - 1], TINT), acc)
        acc = over(layer(wings[i], NOW, 0.15), acc)
        acc = over(solid, acc)
        al = acc[..., 3:4]
        res[box(i)] = np.concatenate([np.clip(np.where(al > 1e-5, acc[..., :3] / np.maximum(al, 1e-5), 0), 0, 1), np.clip(al, 0, 1)], -1)
    t = bpy.data.images.new("o", w, h, alpha=True)
    t.pixels.foreach_set(res.ravel()); t.filepath_raw = out; t.file_format = 'PNG'; t.save()
    print("TRAIL", out, w, h)
