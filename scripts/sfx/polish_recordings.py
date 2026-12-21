"""
Cleans and polishes the recorded jeepney clips in place (same cuts, same sounds, less noise).

usage: python3 polish_recordings.py <Resources/Audio dir> [out_dir]
needs numpy. Run it on the clips cut by jeepney_recording.py and the owner's pull-away cuts.

Per clip:
  * rumble highpass and a top lowpass (hiss above the useful band)
  * spectral noise reduction: the steady background (wind, road hiss, far traffic) is learned
    from the quietest moments of each frequency and subtracted; gains are smoothed over time and
    frequency so it doesn't "warble"
  * engine loop: processed as a circle (three copies, keep the middle), so it still loops seamlessly
  * brake: the tail click after the whistle is faded out
  * every clip keeps its original loudness (the brake keeps its whistle level), so the mix doesn't change
"""
import math, os, sys, wave
import numpy as np

SR = 44100


def read(path):
    with wave.open(path) as w:
        return np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float64) / 32768


def write(path, y):
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(y, -1, 1) * 32767).astype(np.int16).tobytes())


def biquad(y, b, a):
    out = np.zeros_like(y); x1 = x2 = y1 = y2 = 0.0
    b0, b1, b2 = (v / a[0] for v in b); a1, a2 = a[1] / a[0], a[2] / a[0]
    for i, v in enumerate(y):
        o = b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, v, y1, o; out[i] = o
    return out


def highpass(y, hz, q=0.707):
    w0 = 2 * math.pi * hz / SR; al = math.sin(w0) / (2 * q); c = math.cos(w0)
    return biquad(y, ((1 + c) / 2, -(1 + c), (1 + c) / 2), (1 + al, -2 * c, 1 - al))


def lowpass(y, hz, q=0.707):
    w0 = 2 * math.pi * hz / SR; al = math.sin(w0) / (2 * q); c = math.cos(w0)
    return biquad(y, ((1 - c) / 2, 1 - c, (1 - c) / 2), (1 + al, -2 * c, 1 - al))


def denoise(y, strength=1.6, floor=0.12, pct=12, n=2048, hop=512):
    """Spectral subtraction with a per-frequency noise profile (low percentile over time)."""
    win = np.hanning(n)
    pad = np.pad(y, (n, n))
    frames = [pad[i:i + n] * win for i in range(0, len(pad) - n, hop)]
    S = np.fft.rfft(np.array(frames), axis=1)
    P = np.abs(S) ** 2
    noise = np.percentile(P, pct, axis=0)
    noise = np.convolve(noise, np.ones(5) / 5, "same")
    g = np.clip(1 - strength * noise / (P + 1e-18), floor ** 2, 1.0) ** 0.5
    # smooth the gains (3 frames x 5 bins) to avoid "musical noise"
    k = np.ones((3, 5)) / 15
    from numpy.lib.stride_tricks import sliding_window_view as sw
    gp = np.pad(g, ((1, 1), (2, 2)), mode="edge")
    g = (sw(gp, (3, 5)) * k).sum(axis=(2, 3))
    out = np.zeros(len(pad)); norm = np.zeros(len(pad))
    for j, i in enumerate(range(0, len(pad) - n, hop)):
        out[i:i + n] += np.fft.irfft(S[j] * g[j], n) * win
        norm[i:i + n] += win ** 2
    return (out / np.maximum(norm, 1e-6))[n:n + len(y)]


def between_harmonics(y, depth=0.35, above=900, n=4096, hop=1024):
    """
    Keeps the engine's pitched partials and turns down the hiss between them: in each frame the
    floor (a running minimum over ~45 Hz) is attenuated, but only above <above> Hz so the
    low diesel growl stays whole.
    """
    win = np.hanning(n)
    pad = np.pad(y, (n, n))
    out = np.zeros(len(pad)); norm = np.zeros(len(pad))
    f = np.fft.rfftfreq(n, 1 / SR)
    k = max(2, int(45 / (SR / n)))
    from numpy.lib.stride_tricks import sliding_window_view as sw
    ramp = np.clip((f - above) / above, 0, 1)  # fades the effect in above <above> Hz
    for i in range(0, len(pad) - n, hop):
        S = np.fft.rfft(pad[i:i + n] * win)
        m = np.abs(S)
        floor = np.min(sw(np.pad(m, k, mode="edge"), 2 * k + 1), axis=1)[:len(m)]
        floor = np.convolve(floor, np.ones(2 * k + 1) / (2 * k + 1), "same") * 1.5
        g = np.clip(1 - floor / (m + 1e-12), depth, 1.0)
        g = 1 - ramp * (1 - g)
        out[i:i + n] += np.fft.irfft(S * g, n) * win
        norm[i:i + n] += win ** 2
    return (out / np.maximum(norm, 1e-6))[n:n + len(y)]


def soft_limit(y, knee=0.8):
    """Peaks above the knee are rounded off instead of turning the whole clip down."""
    a = np.abs(y); over = a > knee
    y = y.copy()
    y[over] = np.sign(y[over]) * (knee + (1 - knee) * np.tanh((a[over] - knee) / (1 - knee)))
    return y * 0.97


def level_like(y, ref):
    return y * (np.sqrt((ref ** 2).mean()) / (np.sqrt((y ** 2).mean()) + 1e-12))


def fade(y, a, b):
    y = y.copy(); na, nb = int(a * SR), int(b * SR)
    if na: y[:na] *= np.linspace(0, 1, na)
    if nb: y[-nb:] *= np.linspace(1, 0, nb) ** 2
    return y


def polish_engine(x):
    L = len(x)
    t = np.concatenate([x, x, x])  # treat the loop as a circle
    t = lowpass(highpass(t, 30), 7000)
    t = denoise(t, strength=2.0, floor=0.2, pct=25)
    t = between_harmonics(t, depth=0.4)
    y = t[L:2 * L]
    return level_like(y, x)


def polish_oneshot(x, hp=35, lp=6500, strength=2.6, floor=0.14, fades=(0.01, 0.15)):
    y = lowpass(highpass(x, hp), lp)
    y = denoise(y, strength=strength, floor=floor, pct=25)
    y = between_harmonics(y, depth=0.25)
    y = fade(y, *fades)
    return level_like(y, x)


def polish_brake(x):
    y = highpass(x, 120)
    y = lowpass(y, 10000)
    y = denoise(y, strength=3.0, floor=0.12, pct=40)  # the whistle is short: most of the clip is background
    # the click after the whistle (last ~8 %) goes
    y = fade(y, 0.008, 0.11)
    return y  # whistle stays at its own level; only the background around it drops


if __name__ == "__main__":
    src = sys.argv[1]; dst = sys.argv[2] if len(sys.argv) > 2 else src
    os.makedirs(dst, exist_ok=True)
    jobs = {
        "jeepney_engine.wav": polish_engine,
        "jeepney_rev.wav": lambda x: polish_oneshot(x, fades=(0.01, 0.3)),
        "jeepney_start.wav": lambda x: polish_oneshot(x, fades=(0.01, 0.4)),
        "jeepney_brake.wav": polish_brake,
    }
    for name, fn in jobs.items():
        x = read(os.path.join(src, name))
        y = fn(x)
        y = soft_limit(y)
        write(os.path.join(dst, name), y)
        print(f"{name}: {len(y)/SR:.2f}s rms {np.sqrt((y**2).mean()):.3f} peak {np.abs(y).max():.2f}")
