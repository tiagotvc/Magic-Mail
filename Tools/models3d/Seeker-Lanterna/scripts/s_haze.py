# Quadros de voo com as asas invisíveis de tão rápidas (mosca, beija-flor): nenhuma pose nítida, só a névoa
# borrada de toda a batida, meio transparente e tremulando de um quadro para o outro. O corpo fica nítido.
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
COLS, COUNT = 4, 8
ALPHA, TINT, NEAR = 0.45, 0.30, 0.6      # força da névoa, quanto puxa para o amarelo, peso extra das poses do momento
GLOW = np.array([1.0, 0.90, 0.35], np.float32)
def blur(x, radius, passes=3):
    for _ in range(passes):
        for axis in (0, 1):
            acc = np.zeros_like(x)
            for d in range(-radius, radius + 1): acc += np.roll(x, d, axis)
            x = acc / (2 * radius + 1)
    return x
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
    # corpo = coberto em todos os quadros e sem mudar de cor; o resto (mesmo onde várias poses se sobrepõem) é asa
    moving = np.clip(stack.std(axis=0).sum(axis=-1, keepdims=True) * 6.0, 0.0, 1.0)
    body = stack[..., 3:4].min(axis=0) * (1.0 - moving)
    res = np.zeros_like(px)
    for i in range(COUNT):
        wts = np.ones(COUNT, np.float32); wts[i] += NEAR; wts[(i + 1) % COUNT] += NEAR * 0.5; wts /= wts.sum()
        mean = np.tensordot(wts, stack, axes=1)
        solid = cells[0] * body                                   # o corpo, nítido
        haze = blur(mean * (1.0 - body), 7) * (ALPHA * (0.85 + 0.15 * np.sin(i * 2.4)))      # só as asas, borradas
        hal = haze[..., 3:4]
        hrgb = np.where(hal > 1e-5, haze[..., :3] / np.maximum(hal, 1e-5), 0)
        hrgb = hrgb * (1.0 - TINT) + GLOW * TINT
        mix = solid + np.concatenate([hrgb * hal, hal], -1) * (1.0 - solid[..., 3:4])
        al = mix[..., 3:4]
        rgb = np.where(al > 1e-5, mix[..., :3] / np.maximum(al, 1e-5), 0)
        res[box(i)] = np.concatenate([np.clip(rgb, 0, 1), np.clip(al, 0, 1)], -1)
    t = bpy.data.images.new("o", w, h, alpha=True)
    t.pixels.foreach_set(res.ravel()); t.filepath_raw = out; t.file_format = 'PNG'; t.save()
    print("HAZE", out, w, h)
