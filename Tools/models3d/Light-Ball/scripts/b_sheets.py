# Monta as folhas que o jogo le (Resources/Boosters/CosmicOrb): orb.png (parada, 512), twist.png (25 quadros da
# chegada: metades contra-girando de 0 a meia volta) e spin.png (24 quadros de uma volta contra-girando, com borrao).
# Grade de 5 colunas, celula de 384, quadro 0 em cima a esquerda.
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index('--')+1:]
giro, contra, out = a[0], a[1], a[2]
CELL, COLS = 384, 5

def load(path, size):
    img = bpy.data.images.load(path)
    if img.size[0] != size: img.scale(size, size)
    px = np.zeros(size * size * 4, dtype=np.float32); img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(size, size, 4)

def save(arr, path):
    h, w = arr.shape[:2]
    img = bpy.data.images.new("out", w, h, alpha=True)
    img.alpha_mode = 'STRAIGHT'
    img.pixels.foreach_set(np.clip(arr, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    bpy.data.images.remove(img)
    print("SAVED", path, w, h)

def hblur(img, r):
    # borrao de caixa horizontal (o giro e quase horizontal na tela): funde as copias do giro em riscos lisos
    pad = np.pad(img, ((0, 0), (r, r), (0, 0)), mode="edge")
    c = np.cumsum(pad, axis=1, dtype=np.float64)
    c = np.concatenate([np.zeros_like(c[:, :1]), c], axis=1)
    return ((c[:, 2 * r + 1:] - c[:, :-(2 * r + 1)]) / (2 * r + 1)).astype(np.float32)

def sheet(frames):
    rows = (len(frames) + COLS - 1) // COLS
    s = np.zeros((rows * CELL, COLS * CELL, 4), dtype=np.float32)
    for i, f in enumerate(frames):
        r, c = i // COLS, i % COLS
        y = (rows - 1 - r) * CELL          # linha 0 do array = base da imagem
        s[y:y + CELL, c * CELL:(c + 1) * CELL] = f
    return s

save(load(os.path.join(giro, "frame_00.png"), 512), os.path.join(out, "orb.png"))
fr = [load(os.path.join(contra, "frame_%02d.png" % i), CELL) for i in range(48)]
save(sheet(fr[:25]), os.path.join(out, "twist.png"))
pre = []
for f in fr:
    p = f.copy(); p[..., :3] *= p[..., 3:4]; pre.append(p)
spin = []
for j in range(24):
    acc = np.zeros_like(pre[0]); tot = 0.0
    for d, w in ((-2, 0.5), (-1, 1.0), (0, 1.4), (1, 1.0), (2, 0.5)):
        acc += pre[(2 * j + d) % 48] * w; tot += w
    acc /= tot
    acc = hblur(hblur(acc, 13), 9)
    al = np.maximum(acc[..., 3:4], 1e-5); acc[..., :3] /= al
    acc[..., 3] = fr[2 * j][..., 3]          # silhueta nitida do quadro do meio
    spin.append(acc)
save(sheet(spin), os.path.join(out, "spin.png"))
save(np.concatenate([spin[0], spin[7], fr[0]], axis=1), os.path.join(out, "_previa_spin.png"))
