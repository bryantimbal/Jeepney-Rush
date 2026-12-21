"""
Cuts the jeepney engine loop, rev and brake whistle out of the Freesound field recording
"250802_084244_ph_jeepney_sounds" by kevp888 (sound 832290).

usage: python3 jeepney_recording.py <recording.mp3> <out_dir>
needs numpy and ffmpeg. Writes jeepney_engine.wav (seamless loop), jeepney_rev.wav, jeepney_brake.wav.
"""
import subprocess, sys, wave
import numpy as np

SR = 44100
# engine under load, pitch rising slowly from ~49 to ~53 Hz firing (clip A5)
LOOP = (355.2, 358.7)
# pulling away: firing 34 -> 57 Hz (clip A2)
REV = (193.15, 194.75)
# the brake sound the owner picked: clip B5 as a whole (steady ~1.4 kHz whistle over the engine)
BRAKE = (477.5, 480.55)
LOOP_RPM_NOTE = "firing ~49 Hz = about 2x idle -> EngineAudio.RecordedRpm"


def load(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "s16le", "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, np.int16).astype(np.float64) / 32768


def cut(x, a, b):
    return x[int(a * SR):int(b * SR)].copy()


def save(path, y, peak=0.89):
    y = y / (np.abs(y).max() + 1e-9) * peak
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((y * 32767).astype(np.int16).tobytes())


def highpass(y, hz):
    # gentle 2nd-order highpass (removes rumble from the mic/wind under the engine)
    import math
    w0 = 2 * math.pi * hz / SR; al = math.sin(w0) / (2 * 0.707); c = math.cos(w0)
    b0, b1, b2 = (1 + c) / 2, -(1 + c), (1 + c) / 2
    a0, a1, a2 = 1 + al, -2 * c, 1 - al
    out = np.zeros_like(y); x1 = x2 = y1 = y2 = 0.0
    for i, v in enumerate(y):
        o = (b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1, y2, y1 = x1, v, y1, o; out[i] = o
    return out


def f0_track(y, lo=35, hi=70, hop=0.05, win=0.4):
    """Firing frequency over time (harmonic sum), smoothed."""
    N = 1 << 15
    f = np.fft.rfftfreq(N, 1 / SR)
    ts, fs = [], []
    n = int(win * SR)
    for i in range(0, len(y) - n, int(hop * SR)):
        m = np.abs(np.fft.rfft(y[i:i + n] * np.hanning(n), N))
        cands = np.arange(lo, hi, 0.1)
        score = [sum(np.interp(c * k, f, m) for k in range(1, 7)) for c in cands]
        ts.append((i + n / 2) / SR); fs.append(cands[int(np.argmax(score))])
    fs = np.convolve(np.pad(fs, 3, mode="edge"), np.ones(7) / 7, "valid")
    return np.array(ts), fs


def flatten_pitch(y):
    """Time-warps so the engine keeps one pitch (a rising pitch can't loop)."""
    ts, fs = f0_track(y)
    # linear fit is enough for a slow, steady rise and is robust to a bad frame
    k, c = np.polyfit(ts, fs, 1)
    ref = c + k * ts.mean()
    pos, out = 0.0, []
    while pos < len(y) - 2:
        i = int(pos); fr = pos - i
        out.append(y[i] * (1 - fr) + y[i + 1] * fr)
        pos += ref / (c + k * pos / SR)  # read faster where the pitch is lower
    return np.array(out), ref


def make_loop(y, xfade=0.35):
    x = int(xfade * SR)
    body, tail = y[:-x].copy(), y[-x:]
    t = np.linspace(0, 1, x)
    # equal-power crossfade of the end into the start
    body[:x] = body[:x] * np.sin(t * np.pi / 2) + tail * np.cos(t * np.pi / 2)
    return body


def fades(y, a=0.01, b=0.08):
    y = y.copy(); na, nb = int(a * SR), int(b * SR)
    y[:na] *= np.linspace(0, 1, na); y[-nb:] *= np.linspace(1, 0, nb) ** 2
    return y


def isolate_whistle(y, lo=2200, hi=3100):
    """Keeps only the whistle (its tone and 2nd harmonic) out of the engine noise."""
    n, hop = 1024, 256
    win = np.hanning(n)
    out = np.zeros(len(y) + n); norm = np.zeros(len(y) + n)
    f = np.fft.rfftfreq(n, 1 / SR)
    for i in range(0, len(y) - n, hop):
        S = np.fft.rfft(y[i:i + n] * win)
        band = (f > lo) & (f < hi)
        k = np.argmax(np.abs(S) * band)
        mask = np.zeros_like(f)
        for h in (1, 2):
            mask += np.exp(-0.5 * ((f - f[k] * h) / 60) ** 2) * (1 if h == 1 else 0.6)
        out[i:i + n] += np.fft.irfft(S * mask, n) * win
        norm[i:i + n] += win ** 2
    return out[:len(y)] / np.maximum(norm[:len(y)], 1e-3)


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    x = load(src)
    loop, ref = flatten_pitch(highpass(cut(x, *LOOP), 25))
    loop = make_loop(loop)
    save(f"{dst}/jeepney_engine.wav", loop)
    save(f"{dst}/jeepney_rev.wav", fades(highpass(cut(x, *REV), 25), 0.02, 0.5))
    save(f"{dst}/jeepney_brake.wav", fades(cut(x, *BRAKE), 0.02, 0.3), 0.8)
    print(f"engine loop {len(loop)/SR:.2f}s at {ref:.1f} Hz firing ({LOOP_RPM_NOTE})")
