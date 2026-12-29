# Corta o trecho com som do laser e grava 12 variantes subindo um pouco de tom (wav mono 16 bit 44,1 kHz).
import sys, os, wave, aud, numpy as np
a = sys.argv[sys.argv.index('--')+1:]
src, out = a[0], a[1]
s = aud.Sound(src); rate, ch = s.specs; d = s.data().mean(axis=1)
i0, i1 = int(0.262 * rate), int(0.725 * rate)
clip = d[i0:i1].astype(np.float64)
clip *= 0.85 / np.abs(clip).max()
OUT = 44100
for k in range(12):
    pitch = 1.0 + 0.03 * k
    n = int(len(clip) / rate * OUT / pitch)
    x = np.arange(n) * (rate / OUT) * pitch
    y = np.interp(x, np.arange(len(clip)), clip)
    fi, fo = int(0.003 * OUT), int(0.03 * OUT)
    y[:fi] *= np.linspace(0, 1, fi); y[-fo:] *= np.linspace(1, 0, fo)
    w = wave.open(os.path.join(out, "zap-%d.wav" % (k + 1)), "wb")
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(OUT)
    w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes()); w.close()
    print("WROTE", k + 1, round(n / OUT, 3), "s pitch", pitch)
