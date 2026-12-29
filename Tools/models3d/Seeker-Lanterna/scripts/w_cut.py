# Batidas de asa do seeker: recorta o trecho firme, acelera (já no arquivo) e fecha o loop sem emenda
# (o fim do trecho é misturado no começo). Toca em loop do começo do voo até acertar a peça.
import aud, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
START, END, SPEED, CROSS = 1.30, 2.25, 1.7, 0.06
s = aud.Sound(a[0]); rate = int(s.specs[0]); d = s.data()[int(START * rate):int(END * rate)].astype(np.float32)
n = int(len(d) / SPEED); at = np.arange(n) * SPEED; i = at.astype(int); f = (at - i)[:, None]
fast = d[i] * (1 - f) + d[np.minimum(i + 1, len(d) - 1)] * f
c = int(rate * CROSS); ramp = np.linspace(0, 1, c, dtype=np.float32)[:, None]
body = fast[:-c].copy(); body[:c] = body[:c] * ramp + fast[-c:] * (1 - ramp)      # o fim entra por baixo do começo
body *= 0.85 / max(1e-6, float(np.abs(body).max()))
aud.Sound.buffer(np.ascontiguousarray(body, dtype=np.float32), rate).write(a[1], rate, 2, aud.FORMAT_S16, aud.CONTAINER_WAV, aud.CODEC_PCM)
print("CUT", body.shape, len(body) / rate)
