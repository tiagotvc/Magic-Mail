# Folhas do candy roll (line cleaner). args: rlib dir, scripts dir, outdir, H|V
#   nucleo-X.png  768 px, parado
#   giro-X.png    32 quadros de 384 px em 8 colunas: as tampas roxas dão uma volta, uma para cada lado (quadro 0 = parado)
#   (só H) ponta-esquerda.png / ponta-direita.png: metades do quadro parado só com as tampas, para o efeito de uso
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]
sys.path.insert(0, a[0]); sys.path.insert(0, a[1]); import rlib, c_lib
out, ax = a[2], a[3]; vertical = ax == 'V'
os.makedirs(out + "/giro-" + ax, exist_ok=True)
REST, CELL, N, COLS = 768, 384, 32, 8
sc = c_lib.scene(REST, vertical); rlib.use_cycles(128)
c_lib.twist(0.0); rest = out + "/nucleo-%s.png" % ax; rlib.render(rest)
def load(p, side):
    im = bpy.data.images.load(p); px = np.array(im.pixels[:], dtype=np.float32).reshape(side, side, 4); bpy.data.images.remove(im); return px
def save(px, p):
    h, w = px.shape[:2]; o = bpy.data.images.new("o", w, h, alpha=True)
    o.pixels.foreach_set(px.ravel()); o.filepath_raw = p; o.file_format = 'PNG'; o.save(); bpy.data.images.remove(o)
if not vertical:
    px = load(rest, REST); half = REST // 2
    gap = int(round(c_lib.CAP / c_lib.ORTHO * REST))      # do centro até onde começa a tampa
    caps = px.copy(); caps[:, half - gap:half + gap, :] = 0.0
    save(caps[:, :half].copy(), out + "/ponta-esquerda.png"); save(caps[:, half:].copy(), out + "/ponta-direita.png")
sc.render.resolution_x = sc.render.resolution_y = CELL; sc.cycles.samples = 64
rows = N // COLS; sheet = np.zeros((rows * CELL, COLS * CELL, 4), np.float32)
for i in range(N):
    c_lib.twist(360.0 * i / N)
    p = out + "/giro-%s/frame_%02d.png" % (ax, i); rlib.render(p)
    r, c = i // COLS, i % COLS; y0 = (rows - 1 - r) * CELL
    sheet[y0:y0 + CELL, c * CELL:(c + 1) * CELL] = load(p, CELL)
save(sheet, out + "/giro-%s.png" % ax)
print("CANDY SHEET DONE", ax)
