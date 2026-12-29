# Som de energia carregando da light ball: recorta do meio do arquivo (o começo é fraco demais), com entrada suave
# curta, subida de volume ao longo do trecho e um fim curto. Args: origem, e trios (saída, início em s, duração em s).
import aud, sys, numpy as np
a = sys.argv[sys.argv.index("--") + 1:]
s = aud.Sound(a[0]); rate = int(s.specs[0]); data = s.data().astype(np.float32)
for out, start, seconds in zip(a[1::3], a[2::3], a[3::3]):
    start, seconds = float(start), float(seconds)
    d = data[int(start * rate):int((start + seconds) * rate)].copy()
    n = len(d); t = np.arange(n, dtype=np.float32) / max(1, n - 1)
    gain = 0.55 + 0.45 * t                                   # cresce até a explosão
    fade_in = np.clip(np.arange(n) / (0.04 * rate), 0, 1); fade_out = np.clip((n - 1 - np.arange(n)) / (0.05 * rate), 0, 1)
    d *= (gain * fade_in * fade_out)[:, None]
    d *= 0.9 / max(1e-6, float(np.abs(d).max()))
    aud.Sound.buffer(np.ascontiguousarray(d, dtype=np.float32), rate).write(out, rate, 2, aud.FORMAT_S16, aud.CONTAINER_WAV, aud.CODEC_PCM)
    print("CUT", out, start, seconds, n / rate)
