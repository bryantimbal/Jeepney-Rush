"""
Engine loop from the owner's second jeepney recording (a 2:38 drive through the gears).
Replaces jeepney_engine.wav; the rev, pull-away and brake clips stay as they are.

usage: python3 jeepney_engine_v2.py <recording.mp3> <out_dir>
needs numpy and ffmpeg.

Polish, in order:
  1. cut the steadiest cruising stretch (1:26-1:34, ~62 Hz firing, dominant 2nd harmonic ~125 Hz)
  2. rumble highpass (30 Hz) and a gentle top lowpass (wind / road hiss above ~7 kHz)
  3. hiss reduction: the floor between the engine harmonics is pushed down ~8 dB
  4. a little warmth: +3 dB low shelf around the firing note, soft saturation for punch
  5. pitch flattened (so it can loop), phase-aligned crossfade loop, loudness matched
"""
import math, sys
import numpy as np
from jeepney_recording import load, save, highpass, flatten_pitch, SR

LOOP = (86.0, 94.5)


def lowpass(y, hz):
    w0 = 2 * math.pi * hz / SR; al = math.sin(w0) / (2 * 0.707); c = math.cos(w0)
    b0, b1, b2 = (1 - c) / 2, 1 - c, (1 - c) / 2
    a0, a1, a2 = 1 + al, -2 * c, 1 - al
    out = np.zeros_like(y); x1 = x2 = y1 = y2 = 0.0
    for i, v in enumerate(y):
        o = (b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1, y2, y1 = x1, v, y1, o; out[i] = o
    return out


def low_shelf(y, hz, gain_db):
    A = 10 ** (gain_db / 40); w0 = 2 * math.pi * hz / SR; c = math.cos(w0); s = math.sin(w0)
    al = s / 2 * math.sqrt(2); sa = 2 * math.sqrt(A) * al
    b0 = A * ((A + 1) - (A - 1) * c + sa); b1 = 2 * A * ((A - 1) - (A + 1) * c); b2 = A * ((A + 1) - (A - 1) * c - sa)
    a0 = (A + 1) + (A - 1) * c + sa; a1 = -2 * ((A - 1) + (A + 1) * c); a2 = (A + 1) + (A - 1) * c - sa
    out = np.zeros_like(y); x1 = x2 = y1 = y2 = 0.0
    for i, v in enumerate(y):
        o = (b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1, y2, y1 = x1, v, y1, o; out[i] = o
    return out


def dehiss(y, depth=0.4, n=4096, hop=1024):
    """Spectral gate: the floor between harmonics (a running minimum over ~50 Hz) is turned down."""
    win = np.hanning(n)
    out = np.zeros(len(y) + n); norm = np.zeros(len(y) + n)
    k = max(3, int(50 / (SR / n)))
    for i in range(0, len(y) - n, hop):
        S = np.fft.rfft(y[i:i + n] * win)
        m = np.abs(S)
        pad = np.pad(m, k, mode="edge")
        floor = np.min(np.lib.stride_tricks.sliding_window_view(pad, 2 * k + 1), axis=1)[:len(m)]
        floor = np.convolve(floor, np.ones(2 * k + 1) / (2 * k + 1), "same") * 1.6
        g = np.clip(1 - floor / (m + 1e-12), depth, 1.0)
        out[i:i + n] += np.fft.irfft(S * g, n) * win
        norm[i:i + n] += win ** 2
    return out[:len(y)] / np.maximum(norm[:len(y)], 1e-3)


def aligned_loop(y, xfade=0.08, search=0.06):
    """
    Seamless loop: the end point is chosen (within ~50 ms) so the tail is in phase with
    the head, then the tail is crossfaded into the head. In phase means no dip or
    "whoosh" where the loop wraps.
    """
    x = int(xfade * SR)
    head = y[:x]
    best, best_e = -2.0, len(y)
    for e in range(len(y) - int(search * SR), len(y) + 1):
        tail = y[e - x:e]
        c = float(np.dot(tail, head) / (np.linalg.norm(tail) * np.linalg.norm(head) + 1e-12))
        if c > best: best, best_e = c, e
    tail = y[best_e - x:best_e]
    body = y[:best_e - x].copy()
    t = np.linspace(0, 1, x)
    body[:x] = body[:x] * t + tail * (1 - t)  # in phase: a linear fade keeps the level flat
    return body, best


def warm(y):
    y = low_shelf(y, 140, 3.0)
    y = y / (np.abs(y).max() + 1e-9)
    return np.tanh(1.6 * y) / np.tanh(1.6)


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    x = load(src)
    y = x[int(LOOP[0] * SR):int(LOOP[1] * SR)].copy()
    y = lowpass(highpass(y, 30), 7000)
    y = dehiss(y)
    y = warm(y)
    y, ref = flatten_pitch(y)
    y, match = aligned_loop(y)
    # loudness: the same RMS as the old loop so the in-game mix doesn't change
    crest = np.abs(y).max() / np.sqrt((y ** 2).mean())
    save(f"{dst}/jeepney_engine.wav", y, peak=min(0.95, 0.147 * crest))
    print(f"engine loop {len(y)/SR:.2f}s at {ref:.1f} Hz firing, seam match {match:.3f}")
