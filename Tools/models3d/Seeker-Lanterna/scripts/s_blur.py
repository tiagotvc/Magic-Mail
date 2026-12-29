# Quadros de voo com as asas em vulto: cada quadro vira a média (alfa pré-multiplicado) de todos os quadros da batida,
# com peso maior no próprio quadro. O corpo é igual em todos, então fica nítido; só as asas borram.
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
COLS, COUNT, OWN, GAIN = 4, 8, 1.6, 1.5
for src, out in zip(a[0::2], a[1::2]):
    im = bpy.data.images.load(src); w, h = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
    rows = COUNT // COLS; cw, ch = w // COLS, h // rows
    cells = []
    for i in range(COUNT):
        r, c = i // COLS, i % COLS
        y0 = h - (r + 1) * ch      # pixels do Blender começam embaixo
        f = px[y0:y0 + ch, c * cw:(c + 1) * cw].copy(); f[..., :3] *= f[..., 3:4]; cells.append(f)
    # onde os quadros diferem é asa: ali o vulto vira um clarão amarelo (a própria asa acesa, sem efeito por cima)
    stack = np.stack(cells); wing = np.clip(stack.std(axis=0).sum(axis=-1, keepdims=True) * 4.0, 0.0, 1.0)
    for _ in range(3):      # suaviza a máscara
        wing = (wing + np.roll(wing, 2, 0) + np.roll(wing, -2, 0) + np.roll(wing, 2, 1) + np.roll(wing, -2, 1)) / 5.0
    GLOW = np.array([1.0, 0.90, 0.30], np.float32)
    res = np.zeros_like(px)
    for i in range(COUNT):
        wts = np.ones(COUNT, np.float32); wts[i] = OWN; wts /= wts.sum()
        m = sum(wt * f for wt, f in zip(wts, cells))
        al = m[..., 3:4]
        boosted = np.where(al < 0.999, 1.0 - (1.0 - al) ** GAIN, al)      # vulto um pouco mais visível
        rgb = np.where(al > 1e-5, m[..., :3] / np.maximum(al, 1e-5), 0)
        rgb = rgb * (1.0 - 0.8 * wing) + (GLOW + 0.25 * rgb) * (0.8 * wing)
        o = np.concatenate([np.clip(rgb, 0, 1), boosted], axis=-1)
        r, c = i // COLS, i % COLS; y0 = h - (r + 1) * ch
        res[y0:y0 + ch, c * cw:(c + 1) * cw] = o
    t = bpy.data.images.new("o", w, h, alpha=True)
    t.pixels.foreach_set(res.ravel()); t.filepath_raw = out; t.file_format = 'PNG'; t.save()
    print("BLUR", out, w, h)
