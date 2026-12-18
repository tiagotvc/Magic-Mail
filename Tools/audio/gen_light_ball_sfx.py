# Sons da light ball (Assets/RoyalAves/Resources/Audio/LightBall), usados pelo LightBallLaser:
#   charge.wav   ignição no toque: uma faísca, um arco curto e um "vum" grave; acaba antes do primeiro raio
#   laser-1..5   estalo elétrico: a faísca seca + um pedaço de arco (cinco variações). Não é um por raio: tocam em
#                ritmo fixo enquanto os raios saem (LightBallLaser.ZapGaps)
#   burst.wav    estouro: trovão de faíscas e o soco grave da explosão, curto
# Na pausa entre o último raio e o estouro não toca nada (o silêncio é o que dá peso ao estouro).
# Feitos com gravações reais de eletricidade (Tools/audio/sources/eletricidade, todas CC0, ver README): os sons são
# recortes, grãos e camadas delas. Só o peso grave do estouro é sintetizado, porque faísca gravada não tem grave.
# Mono 44,1 kHz 16 bits. Rodar da raiz do projeto:
#   python Tools/audio/gen_light_ball_sfx.py
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join("Assets", "RoyalAves", "Resources", "Audio", "LightBall")
SOURCES = os.path.join("Tools", "audio", "sources", "eletricidade")


def source(name):
    with wave.open(os.path.join(SOURCES, name + ".wav")) as w:
        x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(float) / 32768
    return x / np.max(np.abs(x))


BUZZ = source("buzz")                    # zumbido de arco elétrico, irregular (1,1 s)
SPARK = source("spark")                  # uma faísca de gerador Tesla
SPARKS = source("continuousspark")       # seis faíscas seguidas do mesmo gerador
TURBO = source("turbo")                  # chiado contínuo de corrente


def seconds(length):
    return np.arange(int(SR * length)) / SR


def band(x, lo, hi):
    """Passa-faixa pelo espectro, com bordas macias."""
    spec = np.fft.rfft(x)
    freq = np.fft.rfftfreq(len(x), 1 / SR)
    rise = np.clip((freq - lo * 0.8) / max(1.0, lo * 0.2), 0, 1) if lo > 0 else np.ones_like(freq)
    fall = np.clip((hi * 1.25 - freq) / max(1.0, hi * 0.25), 0, 1)
    return np.fft.irfft(spec * rise * fall, len(x))


def sweep(freq):
    return np.sin(2 * np.pi * np.cumsum(freq) / SR)


def pitch(x, ratio):
    """Toca mais rápido (ratio > 1: mais agudo e mais curto) ou mais devagar."""
    return np.interp(np.arange(0, len(x) - 1, ratio), np.arange(len(x)), x)


def cut(x, start, length, attack=0.002, release=0.02):
    """Recorte de 'length' segundos a partir de 'start', com as pontas suavizadas."""
    a = int(SR * start) % max(1, len(x) - int(SR * length))
    piece = x[a:a + int(SR * length)].copy()
    i, o = max(1, int(SR * attack)), max(1, int(SR * release))
    piece[:i] *= np.linspace(0, 1, i)
    piece[-o:] *= np.linspace(1, 0, o)
    return piece


def put(mix, piece, at, gain=1.0):
    i = int(SR * at)
    if i >= len(mix):
        return
    piece = piece[:len(mix) - i]
    mix[i:i + len(piece)] += piece * gain


# a faísca isolada: do estalo em diante
_peak = int(np.argmax(np.abs(SPARK)))
SNAP = SPARK[max(0, _peak - int(SR * 0.002)):_peak + int(SR * 0.16)].copy()
SNAP[-int(SR * 0.03):] *= np.linspace(1, 0, int(SR * 0.03))
# uma faísca só do trem de faíscas
_first = int(np.argmax(np.abs(SPARKS[:int(SR * 0.04)])))
TICK = SPARKS[max(0, _first - int(SR * 0.001)):_first + int(SR * 0.03)].copy()
TICK[-int(SR * 0.008):] *= np.linspace(1, 0, int(SR * 0.008))
# os trechos mais fortes do zumbido de arco
BUZZ_STARTS = (0.26, 0.40, 0.66, 0.46, 0.20, 0.10, 0.74)


def fade(x, start=0.004, end=0.012):
    a, b = max(1, int(SR * start)), max(1, int(SR * end))
    x = x.copy()
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


def finish(x, peak, drive=1.2):
    """Satura de leve (junta as camadas e segura os picos) e normaliza no pico pedido."""
    x = np.tanh(x / np.max(np.abs(x)) * drive)
    return x / np.max(np.abs(x)) * peak


def save(name, x):
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(SR)
        out.writeframes(data.tobytes())
    print("%-10s %.2f s  pico %.2f  rms %.3f" % (name, len(x) / SR, np.max(np.abs(x)), np.sqrt(np.mean(x * x))))


def current(n, rate, gain):
    """Chiado de corrente lido cada vez mais rápido ('rate' amostra por amostra): a corrente 'subindo de giro'."""
    pos = np.cumsum(rate) % (len(TURBO) - 2)
    return np.interp(pos, np.arange(len(TURBO)), TURBO) * gain


def charge():
    t = seconds(0.42)
    n = len(t)
    x = np.zeros(n)
    rng = np.random.default_rng(11)
    # no toque, uma faísca e um arco curto
    put(x, SNAP, 0.0, 0.7)
    put(x, cut(BUZZ, 0.40, 0.16, 0.002, 0.08), 0.005, 0.7)
    # o "vum": grave que desce e um sopro no médio-grave
    x += np.tanh(1.6 * sweep(70 + 150 * np.exp(-t / 0.05)) * np.exp(-t / 0.1)) * 0.6
    x += band(rng.standard_normal(n), 150, 700) * np.exp(-t / 0.07) * 0.5
    # a corrente subindo de giro até o primeiro raio (0,25 s depois do toque)
    r = np.clip(t / 0.25, 0, 1)
    x += current(n, 0.8 + 0.9 * r, 0.25 * r) * np.clip((0.4 - t) / 0.12, 0, 1)
    save("charge", finish(fade(x, 0.0005, 0.03), 0.6, 1.8))


def zap(index, ratio, buzz_at, length):
    rng = np.random.default_rng(100 + index)
    t = seconds(length)
    x = np.zeros(len(t))
    put(x, pitch(SNAP, ratio), 0.0, 1.0)                                              # a faísca
    arc = pitch(cut(BUZZ, buzz_at, length * ratio, 0.001, 0.02), ratio)[:len(t)]
    arc = arc * np.exp(-t[:len(arc)] / 0.055)
    put(x, arc, 0.002, 1.1)                                                           # o arco, morrendo depressa
    # corpo do estalo: ruído no médio e uma batida curta (a faísca gravada é só agudo)
    x += band(rng.standard_normal(len(t)), 300, 1400) * np.exp(-t / 0.018) * 0.35
    x += sweep(130 + 240 * np.exp(-t / 0.015)) * np.exp(-t / 0.022) * 0.22
    save("laser-%d" % index, finish(fade(x, 0.0003, 0.02), 0.62, 1.8))


def burst():
    rng = np.random.default_rng(47)
    t = seconds(0.75)
    n = len(t)
    x = np.zeros(n)
    # trovão de faíscas: a mesma faísca em três tamanhos, quase juntas
    put(x, SNAP, 0.0, 1.0)
    put(x, pitch(SNAP, 0.7), 0.004, 0.9)
    put(x, pitch(SNAP, 0.5), 0.010, 0.8)
    crack = band(rng.standard_normal(n), 400, 9000) * np.exp(-t / 0.03) * 0.8
    # o soco da explosão (sintetizado: grave que desce + batida no médio-grave, que é o que o celular consegue tocar)
    sub = np.tanh(2.2 * sweep(45 + 135 * np.exp(-t / 0.055)) * np.exp(-t / 0.2)) * 0.5
    knock = np.tanh(1.8 * sweep(170 + 420 * np.exp(-t / 0.035)) * np.exp(-t / 0.11)) * 0.55
    body = np.zeros(n)
    for lo, hi, decay, level in ((60, 250, 0.22, 0.6), (250, 900, 0.16, 1.2), (900, 3000, 0.11, 1.1), (3000, 9000, 0.08, 0.7)):
        body += band(rng.standard_normal(n), lo, hi) * np.exp(-t / decay) * level
    x += crack + sub + knock + body * 0.8
    # o arco morrendo depressa, com poucas faíscas soltas
    tail = pitch(np.tile(BUZZ, 2), 0.85)[:n]
    x[:len(tail)] += tail * np.exp(-t[:len(tail)] / 0.12) * 1.8
    at = 0.03
    while at < 0.4:
        put(x, pitch(TICK, rng.uniform(0.7, 1.2)), at, rng.uniform(0.4, 1.0) * np.exp(-at / 0.15) * 1.3)
        at += rng.uniform(0.6, 1.4) / (4 + 40 * np.exp(-at / 0.25))
    x *= np.clip((0.75 - t) / 0.2, 0, 1)
    save("burst", finish(fade(x, 0.0003, 0.02), 0.92, 1.7))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    charge()
    zap(1, 1.00, BUZZ_STARTS[0], 0.20)
    zap(2, 0.88, BUZZ_STARTS[1], 0.22)
    zap(3, 1.12, BUZZ_STARTS[2], 0.18)
    zap(4, 0.94, BUZZ_STARTS[3], 0.21)
    zap(5, 1.06, BUZZ_STARTS[4], 0.19)
    burst()
