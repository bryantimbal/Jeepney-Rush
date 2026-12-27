#!/usr/bin/env python3
"""Mixes the promo reel's soundtrack from the game's own audio (unity/tools/ExportAudio): the patok
"Sound Trip" budots track, looped, with game sound effects on the beats of the edit.

    dotnet run --project unity/tools/ExportAudio -- scripts/store-assets/.raw/audio
    python3 scripts/store-assets/reel/soundtrack.py          → scripts/store-assets/.raw/audio/reel_mix.wav
"""
import os, sys, wave
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
AUD = os.path.join(ROOT, 'scripts/store-assets/.raw/audio')
sys.path.insert(0, os.path.dirname(__file__))
from compose import SEGMENTS, FPS  # noqa: E402  (same timeline as the video)

RATE = 44100
starts, t = {}, 0.0
for name, dur in SEGMENTS:
    starts[name] = t; t += round(dur * FPS) / FPS
TOTAL = t

def load(name):
    with wave.open(os.path.join(AUD, name + '.wav')) as w:
        return np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768

n = int(TOTAL * RATE) + RATE
mix_m, sfx = np.zeros(n, np.float32), np.zeros(n, np.float32)

# ---- music: the Sound Trip loop (15 s, seamless) under everything
loop = load('music_soundtrip')
loop = loop / max(1e-6, np.abs(loop).max())
for k in range(0, n, len(loop)): mix_m[k:k + len(loop)] = loop[:min(len(loop), n - k)]

def put(name, at, vol):
    s = load(name) * vol; i = int(at * RATE); j = min(n, i + len(s))
    if i < n: sfx[i:j] += s[:j - i]

def boom(at, vol=0.9):
    """Low impact under the 1,000+ slam: a falling sine with a noise crack."""
    d = 0.9; tt = np.arange(int(d * RATE)) / RATE
    f = 40 + 90 * np.exp(-tt * 9)
    s = np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-tt * 4.5)
    s += np.random.default_rng(1).normal(0, 1, len(tt)) * np.exp(-tt * 28) * 0.35
    i = int(at * RATE); sfx[i:i + len(s)] += (s * vol).astype(np.float32)

def crash(at, vol=0.35, d=1.6):
    """A bright cymbal wash (high-passed noise) for the big moments."""
    rng = np.random.default_rng(int(at * 100)); x = rng.normal(0, 1, int(d * RATE)).astype(np.float32)
    x = np.diff(x, prepend=0)  # crude high-pass
    tt = np.arange(len(x)) / RATE; s = x * np.exp(-tt * 3.2) * vol
    i = int(at * RATE); j = min(n, i + len(s)); sfx[i:j] += s[:j - i]

# ---- the edit
put('sfx_horntoot', 0.02, 0.8)                  # beep beep! the reel opens on a jeepney horn
boom(0.57, 0.4); put('sfx_newbest', 0.57, 0.55); crash(0.57, 0.3)   # 1,000+ lands
put('sfx_coinrush', 0.95, 0.5)                  # INSTALLS! / SA GOOGLE PLAY
h = starts['reviews']
for k, tl in enumerate([0.45, 1.35, 3.15, 4.05]): put('sfx_coin' if k % 2 == 0 else 'sfx_comboup', h + tl, 0.55)
put('sfx_purchase', starts['livery1'] + 0.05, 0.7)   # bagong porma! (livery)
put('sfx_horn', starts['nayon'] + 0.15, 0.55)
put('sfx_whistle', starts['bicol'] + 0.1, 0.35)      # "13 RUTA"
put('sfx_airbrake', starts['driver'] + 0.05, 0.4)
d0 = starts['driver']
for k in range(1, 8): put('sfx_wiper', d0 + k * 0.475, 0.45)   # a thunk at each end of the wiper stroke
put('sfx_hornjingle', starts['outro'] + 0.25, 0.75)  # the musical horn tune on the logo
crash(starts['outro'], 0.35)
put('sfx_levelup', starts['outro'] + 1.0, 0.45)
# a turbo whoosh into every cut (not between the three livery shots)
for name, _ in SEGMENTS[1:]:
    if name in ('livery2', 'livery3'): continue
    put('sfx_turbo', max(0, starts[name] - 0.18), 0.32)

# ---- duck the music a little under the effects, then master
env = np.convolve(np.abs(sfx), np.ones(2205) / 2205, mode='same')
duck = 1 - 0.35 * np.clip(env * 6, 0, 1)
music = mix_m * 0.62 * duck
fade_in = np.clip(np.arange(n) / (0.05 * RATE), 0, 1)
tt = np.arange(n) / RATE
fade_out = np.clip((TOTAL - tt) / 1.4, 0, 1)
mono = (music + sfx * 0.85) * fade_in * fade_out
mono = np.tanh(mono * 1.25) / np.tanh(1.25)   # soft limiter
mono = mono[:int(TOTAL * RATE)]
# a touch of width: the music's right channel 11 ms late
d = int(0.011 * RATE)
mus_r = np.concatenate([np.zeros(d, np.float32), (music * fade_in * fade_out)[:len(mono) - d]])
left = mono
right = mono + 0.18 * (mus_r - (music * fade_in * fade_out)[:len(mono)])
st = np.stack([left, right], 1)
st = st / max(1e-6, np.abs(st).max()) * 0.94
with wave.open(os.path.join(AUD, 'reel_mix.wav'), 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
    w.writeframes((st * 32767).astype(np.int16).tobytes())
print('wrote', os.path.join(AUD, 'reel_mix.wav'), f'{TOTAL:.2f} s')
