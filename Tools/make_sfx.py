"""Generates every sound in the game from scratch (no samples, so no licences).

    python Tools/make_sfx.py

Needs numpy and scipy. Everything is in C major so overlapping sounds stay musical.
"""
import os
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Sfx")
rng = np.random.default_rng(7)


def hz(midi): return 440.0 * 2 ** ((midi - 69) / 12)
def time(seconds): return np.arange(int(SR * seconds)) / SR
def decay(t, tau, attack=0.002): return np.clip(t / attack, 0, 1) * np.exp(-t / tau)
def sweep(freq): return np.sin(2 * np.pi * np.cumsum(freq) / SR)
def noise(n): return rng.standard_normal(n)


def band(x, lo=None, hi=None):
    if lo: x = sosfilt(butter(2, lo, "high", fs=SR, output="sos"), x)
    if hi: x = sosfilt(butter(2, hi, "low", fs=SR, output="sos"), x)
    return x


def mallet(f, seconds, tau):
    """A soft marimba bar: fundamental, the 4th harmonic, and a felt knock."""
    t = time(seconds)
    body = np.sin(2 * np.pi * f * t) * decay(t, tau)
    bar = 0.22 * np.sin(2 * np.pi * f * 3.93 * t) * decay(t, tau * 0.22)
    knock = 0.10 * band(noise(len(t)), 300, 2500) * decay(t, 0.006, 0.0005)
    return body + bar + knock


def room(x, amount=0.16, tail=0.18):
    """A few short echoes, darker each time, so sounds aren't bone dry."""
    n = int(SR * tail)
    out = np.concatenate([x, np.zeros(n)])
    for i, ms in enumerate((23, 41, 67, 97, 131)):
        d = int(SR * ms / 1000)
        wet = band(x, None, 3800 - i * 550)
        out[d:d + len(x)] += wet[:len(out) - d] * amount * 0.72 ** i
    return out


def mix(*parts):
    n = max(int(SR * at) + len(x) for at, x in parts)
    out = np.zeros(n)
    for at, x in parts:
        i = int(SR * at)
        out[i:i + len(x)] += x
    return out


def save(name, x, rms_db, peak_db=-2.0):
    """Levels each sound by its loudest 50 ms, then caps the peak."""
    n = int(SR * 0.05)
    loud = band(x, 150)  # phone speakers don't play what's below this
    e = np.sqrt(np.convolve(loud ** 2, np.ones(n) / n, "valid").max()) if len(x) > n else np.sqrt(np.mean(loud ** 2))
    x = x * 10 ** (rms_db / 20) / e
    peak, cap = np.abs(x).max(), 10 ** (peak_db / 20)
    if peak > cap: x = np.tanh(x / peak * 1.1) / np.tanh(1.1) * cap
    f = int(SR * 0.008)
    x[-f:] *= np.linspace(1, 0, f)
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))


# Pop: a round bubble with a wooden core. One per juggle in a set of ten.
SCALE = [0, 2, 4, 5, 7, 9, 11, 12, 14, 16]
def pop(f):
    t = time(0.2)
    rise = f * (1 - 0.42 * np.exp(-t / 0.011))       # quick upward blip = "bubble"
    x = sweep(rise) * decay(t, 0.05, 0.0015)
    x += 0.28 * sweep(rise * 2) * decay(t, 0.022, 0.0015)
    x += 0.16 * band(noise(len(t)), 900, 5200) * decay(t, 0.004, 0.0004)
    return x


def main():
    os.makedirs(OUT, exist_ok=True)
    for i, s in enumerate(SCALE):
        save(f"pop{i}", pop(hz(64 + s)), -13)                           # E4 .. G#5 stepwise

    t = time(0.13)                                                      # ball on wall: soft knock
    save("wall", sweep(150 + 120 * np.exp(-t / 0.012)) * decay(t, 0.035)
         + 0.5 * np.sin(2 * np.pi * 410 * t) * decay(t, 0.016)
         + 0.12 * band(noise(len(t)), 400, 2200) * decay(t, 0.006, 0.0005), -20)

    t = time(0.09)                                                      # button: small wooden tock
    save("button", np.sin(2 * np.pi * hz(76) * t) * decay(t, 0.013, 0.001)
         + 0.55 * np.sin(2 * np.pi * hz(64) * t) * decay(t, 0.022, 0.001)
         + 0.1 * band(noise(len(t)), 1500, 6000) * decay(t, 0.003, 0.0003), -18)

    # New ball: the scale resolves upward (the tenth pop is G#5).
    save("split", room(mix((0, mallet(hz(76), 0.35, 0.09)), (0.055, mallet(hz(83), 0.4, 0.10)), (0.11, mallet(hz(88), 0.5, 0.13)))), -14)

    # Run over: three soft steps down and a low thud.
    t = time(0.4)
    thud = sweep(62 + 90 * np.exp(-t / 0.03)) * decay(t, 0.11)
    save("fail", room(mix((0, thud * 0.9), (0.02, mallet(hz(64), 0.5, 0.14)), (0.16, mallet(hz(61), 0.5, 0.15)), (0.32, mallet(hz(56), 0.8, 0.24)))), -14)

    # New best: a little fanfare that lands on a chord.
    up = [(i * 0.085, mallet(hz(n), 0.5, 0.13)) for i, n in enumerate((64, 68, 71, 76))]
    chord = [(0.36 + i * 0.012, mallet(hz(n), 1.1, 0.34) * 0.75) for i, n in enumerate((76, 80, 83, 88))]
    save("newbest", room(mix(*up, *chord), 0.2, 0.3), -13)

    # Theme unlocked: a run of light chimes.
    run = [(i * 0.05, mallet(hz(n), 0.6, 0.12 + i * 0.02) * (0.6 + i * 0.05)) for i, n in enumerate((76, 78, 80, 83, 85, 88, 92))]
    save("unlock", room(mix(*run, (0.42, mallet(hz(95), 0.9, 0.3) * 0.5)), 0.22, 0.35), -14)

    t = time(0.22)                                                      # panels: a breath of air
    air = noise(len(t)); shape = np.sin(np.pi * t / t[-1]) ** 1.6
    k = np.linspace(0, 1, len(t))
    save("whoosh", (band(air, 250, 900) * (1 - k) + band(air, 600, 2400) * k) * shape, -27)

    t = time(0.04)                                                      # score counting up
    save("tick", np.sin(2 * np.pi * hz(88) * t) * decay(t, 0.006, 0.0006), -24)


if __name__ == "__main__":
    main()
