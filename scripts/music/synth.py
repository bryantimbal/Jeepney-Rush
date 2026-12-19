"""Tiny offline arranger: original instrumentals synthesized from scratch (no samples)."""
import numpy as np, subprocess, wave
SR = 44100
PEAK = 0.85
rng = np.random.default_rng(7)

def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
NOTE = {'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def midi(n):  # "C5", "F#4", "Bb3"
    k = NOTE[n[0]]; i = 1
    if n[i] == '#': k += 1; i += 1
    elif n[i] == 'b': k -= 1; i += 1
    return 12 * (int(n[i:]) + 1) + k

def env(n, a=0.005, d=0.1, s=0.6, r=0.08):
    t = np.arange(n) / SR; e = np.ones(n) * s
    na = int(a * SR); nd = int(d * SR); nr = int(r * SR)
    e[:na] = np.linspace(0, 1, max(na, 1))[:len(e[:na])]
    e[na:na + nd] = np.linspace(1, s, max(nd, 1))[:len(e[na:na + nd])]
    if nr and n > nr: e[-nr:] *= np.linspace(1, 0, nr)
    return e

class Mix:
    def __init__(self, secs): self.buf = np.zeros((int(secs * SR) + SR, 2))
    def add(self, t, sig, gain=1.0, pan=0.0):
        i = int(t * SR); sig = sig[: max(0, len(self.buf) - i)]
        l = np.cos((pan + 1) * np.pi / 4); r = np.sin((pan + 1) * np.pi / 4)
        self.buf[i:i + len(sig), 0] += sig * gain * l * 1.41; self.buf[i:i + len(sig), 1] += sig * gain * r * 1.41
    def render(self, path, secs, fade=2.5):
        b = self.buf[: int(secs * SR)].copy()
        nf = int(fade * SR); b[-nf:] *= np.linspace(1, 0, nf)[:, None]
        b = np.tanh(b * 1.1) ; b /= max(1e-9, np.abs(b).max()) / PEAK
        pcm = (b * 32767).astype(np.int16)
        with wave.open(path + '.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', path + '.wav', '-c:a', 'libvorbis', '-q:a', '4', path + '.ogg'], check=True)
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', path + '.wav', '-c:a', 'libmp3lame', '-b:a', '160k', path + '.mp3'], check=True)

# ---------------------------------------------------------------- instruments
def kick(dur=0.35):
    n = int(dur * SR); t = np.arange(n) / SR
    f = 50 + 110 * np.exp(-t * 35); ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * np.exp(-t * 9) + 0.3 * np.sin(ph * 0.5) * np.exp(-t * 6)
def snare(dur=0.22, tone=190):
    n = int(dur * SR); t = np.arange(n) / SR
    return 0.7 * rng.standard_normal(n) * np.exp(-t * 18) + 0.4 * np.sin(2 * np.pi * tone * t) * np.exp(-t * 25)
def clap():
    n = int(0.25 * SR); t = np.arange(n) / SR; s = np.zeros(n)
    for k, o in enumerate([0, 0.011, 0.022]):
        i = int(o * SR); m = n - i; s[i:] += rng.standard_normal(m) * np.exp(-np.arange(m) / SR * (60 if k < 2 else 14))
    return np.convolve(s, [1, -0.6], 'same') * 0.6
def hat(open_=False):
    n = int((0.25 if open_ else 0.06) * SR); t = np.arange(n) / SR
    x = rng.standard_normal(n); x = np.diff(np.concatenate([[0], x]))
    return x * np.exp(-t * (12 if open_ else 70)) * 0.35
def tick(f=2600):  # the budots "tik"
    n = int(0.05 * SR); t = np.arange(n) / SR
    return np.sin(2 * np.pi * f * t) * np.exp(-t * 90) + 0.2 * rng.standard_normal(n) * np.exp(-t * 120)
def wood(f=900):
    n = int(0.12 * SR); t = np.arange(n) / SR
    return (np.sin(2 * np.pi * f * t) + 0.4 * np.sin(2 * np.pi * f * 2.7 * t)) * np.exp(-t * 40)

def saw(f, n, det=0.0):
    t = np.arange(n) / SR; out = 0
    for d in ([-det, 0, det] if det else [0]):
        out = out + 2 * ((t * f * (1 + d)) % 1) - 1
    return out / (3 if det else 1)
def square(f, n, duty=0.5):
    t = np.arange(n) / SR; return np.where((t * f) % 1 < duty, 1.0, -1.0)
def lowpass(x, cut):
    a = np.exp(-2 * np.pi * cut / SR); y = np.zeros_like(x); acc = 0.0
    # vectorised one-pole via lfilter-free recursion (chunked python loop on short notes is fine)
    for i in range(len(x)): acc = (1 - a) * x[i] + a * acc; y[i] = acc
    return y

def lead(m, dur, kind='square', vib=0.012):
    n = int(dur * SR); t = np.arange(n) / SR; f = hz(m) * (1 + vib * np.sin(2 * np.pi * 5.5 * t) * np.clip(t * 4, 0, 1))
    ph = np.cumsum(f) / SR
    if kind == 'square': w = np.where(ph % 1 < 0.35, 1.0, -1.0) * 0.6 + np.sin(2 * np.pi * ph) * 0.5
    elif kind == 'whistle': w = np.sin(2 * np.pi * ph) + 0.08 * rng.standard_normal(n) * np.exp(-t * 20)
    elif kind == 'flute': w = np.sin(2 * np.pi * ph) + 0.25 * np.sin(4 * np.pi * ph) + 0.03 * rng.standard_normal(n)
    else: w = 2 * (ph % 1) - 1
    return w * env(n, 0.01, 0.08, 0.75, min(0.08, dur * 0.4))
def bass(m, dur, kind='sub'):
    n = int(dur * SR); t = np.arange(n) / SR; f = hz(m)
    if kind == 'squelch':  # budots wobble: saw through a falling "filter" (harmonic fade)
        w = sum(np.sin(2 * np.pi * f * k * t) / k * np.exp(-t * (6 + 4 * k)) for k in range(1, 9))
    else: w = np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t)
    return w * env(n, 0.004, 0.05, 0.85, 0.03)
def pluck(m, dur, bright=0.5):  # Karplus-Strong nylon/steel string
    f = hz(m); N = max(2, int(SR / f)); n = int(dur * SR)
    buf = rng.uniform(-1, 1, N); out = np.zeros(n); dec = 0.996 if f < 200 else 0.993
    for i in range(n):
        j = i % N; out[i] = buf[j]; nxt = buf[(i + 1) % N]
        buf[j] = dec * (bright * buf[j] + (1 - bright) * 0.5 * (buf[j] + nxt)) if False else dec * 0.5 * (buf[j] + nxt)
    return out * env(n, 0.001, 0.02, 1.0, 0.05)
def pad(ms, dur):
    n = int(dur * SR); t = np.arange(n) / SR
    w = sum(saw(hz(m), n, 0.004) for m in ms) / len(ms)
    return w * env(n, 0.25, 0.3, 0.7, 0.4) * 0.5
def horn(t0, mix, gain=0.35):  # jeepney "beep-beep" (two tones)
    for k, o in enumerate([0, 0.22]):
        n = int(0.16 * SR); tt = np.arange(n) / SR
        s = sum(np.sign(np.sin(2 * np.pi * f * tt)) for f in (440, 554)) * 0.5 * env(n, 0.005, 0.02, 0.9, 0.02)
        mix.add(t0 + o, s, gain, 0.2)
def siren(t0, mix, dur=1.0, gain=0.18):
    n = int(dur * SR); t = np.arange(n) / SR; f = 700 + 500 * np.sin(2 * np.pi * 1.5 * t)
    mix.add(t0, np.sin(2 * np.pi * np.cumsum(f) / SR) * env(n, 0.05, 0.1, 0.8, 0.2), gain, -0.3)

CH = {'C': [0, 4, 7], 'F': [5, 9, 12], 'G': [7, 11, 14], 'G7': [7, 11, 14, 17], 'Am': [9, 12, 16], 'Dm': [2, 5, 9], 'Em': [4, 7, 11], 'E7': [4, 8, 11, 14], 'A7': [9, 13, 16, 19], 'D7': [2, 6, 9, 12]}
def chord_notes(name, base=48): return [base + x for x in CH[name]]
