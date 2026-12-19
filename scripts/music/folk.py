"""Original instrumental arrangements of public-domain Filipino folk melodies.
Melodies: traditional (public domain). Arrangement, rhythm, harmony, sounds: original, made for Jeepney Rush."""
from synth import *

def L(s):  # "G3:1 C4:.5 r:1" -> [(note, beats)]
    return [(a, float(b)) for a, b in (x.split(':') for x in s.split())]

# Bahay Kubo (traditional). Pitches from the common school melody; rhythm is our arrangement.
BK = L("""G3:1 C4:1 D4:1 B3:1 G3:1 A3:1 B3:1 G3:1 r:1
E4:1 F4:1 G4:1 A4:1 G4:1 F4:1 D4:.5 D4:.5 E4:1 D4:1 C4:2
G3:.5 G3:.5 C4:1 D4:1 C4:1 B3:1 G3:2 G3:.5 A3:.5 A3:1 B3:1 A3:1 G3:2 r:1
G3:.5 A3:.5 A3:1 B3:1 A3:1 G3:1 C4:2 r:1""")
BK2 = L("""G3:1 C4:1 D4:1 C4:1 B3:1 G3:1 A3:.5 A3:.5 B3:1 A3:1 G3:2 r:1
E4:1 F4:1 G4:1 A4:1 G4:1 F4:1 D4:.5 D4:.5 D4:1 E4:1 D4:1 C4:2
G3:.5 G3:.5 C4:1 D4:1 C4:1 B3:1 G3:.5 A3:.5 A3:1 B3:1 G3:2 r:1
G3:.5 G3:.5 A3:1 A3:1 A3:1 B3:1 B3:1 B3:1 B3:1 A3:1 B3:1 C4:3""")

# Leron Leron Sinta (traditional) A-phrase; B-phrase is an original bridge for this arrangement.
LL_A = L("G4:.5 G4:.5 G4:.5 E4:.5 G4:.5 A4:.5 G4:.5 E4:.5 D4:.5 D4:.5 E4:.5 D4:.5 B3:.5 C4:1.5")
LL_B = L("E4:.5 E4:.5 F4:.5 G4:.5 A4:1 A4:1 G4:.5 F4:.5 E4:.5 D4:.5 E4:2 F4:.5 F4:.5 G4:.5 A4:.5 B4:1 G4:1 F4:.5 E4:.5 D4:.5 B3:.5 C4:2")

def beats(m): return sum(d for _, d in m)

def harmonize(m, win=2.0):
    """One chord (C/F/G7) per `win` beats, chosen by which chord holds most of the melody there."""
    n = int(np.ceil(beats(m) / win)); out = []; t = 0; spans = []
    for note, d in m: spans.append((t, t + d, note)); t += d
    for k in range(n):
        a, b = k * win, (k + 1) * win; score = {'C': 0.0, 'F': 0.0, 'G7': 0.0}
        for s, e, note in spans:
            ov = max(0, min(b, e) - max(a, s))
            if ov and note != 'r':
                pc = midi(note) % 12
                for c in score:
                    if pc in [x % 12 for x in CH[c]]: score[c] += ov * (1.3 if s == a else 1)
        best = max(score, key=lambda c: (score[c], c == 'C'))
        out.append(best)
    return out

def play(mix, t0, bpm, m, kind, gain, oct=1, pan=0.15, stac=0.9):
    b = 60 / bpm; t = t0
    for n, d in m:
        if n != 'r': mix.add(t, lead(midi(n) + 12 * oct, d * b * stac, kind), gain, pan)
        t += d * b
    return t

def bahay_kubo_budots(path, bpm=110):
    b = 60 / bpm; bar = 4 * b
    pad4 = lambda m: m + [('r', (-beats(m)) % 4)]
    v1, v2 = pad4(BK), pad4(BK2); mel = v1 + v2; chords = harmonize(mel, 2)
    off2 = int(beats(v1) / 2)                          # chord index where verse 2 starts
    plan = [('intro', 2), ('mel', int(beats(mel) / 4)), ('brk', 2), ('mel2', int(beats(v2) / 4)), ('out', 1)]
    total = sum(n for _, n in plan) * bar + 1.5; mix = Mix(total)
    t = 0
    for part, nb in plan:
        for k in range(nb):
            tb = t + k * bar
            ci = k * 2 + (off2 if part == 'mel2' else 0)
            ch = chords[ci % len(chords)] if part.startswith('mel') else ['C', 'F', 'G7', 'C'][k % 4]
            ch2 = chords[(ci + 1) % len(chords)] if part.startswith('mel') else ch
            root = chord_notes(ch, 36)[0]; root2 = chord_notes(ch2, 36)[0]
            full = part != 'intro' or k >= 2
            for i in range(4):
                if part != 'brk' or i % 2 == 0: mix.add(tb + i * b, kick(), 0.9)
            if full:
                for i in (1, 3): mix.add(tb + i * b, clap(), 0.42, 0.1)
            for i in range(8): mix.add(tb + (i + .5) * b / 2, tick(2600 if i % 2 else 3100), 0.12, -0.4 + 0.1 * (i % 3))
            for i in (0.75, 1.5, 2.75, 3.5): mix.add(tb + i * b, wood(800 + 300 * (i % 1 > 0.5)), 0.2, 0.4)
            if full:
                for i, o in enumerate([0, .75, 1.5, 2, 2.75, 3.5]):
                    r = root if o < 2 else root2
                    mix.add(tb + o * b, bass(r + (12 if i % 3 == 2 else 0), b * 0.45, 'squelch'), 0.5)
            if part.startswith('mel') or part == 'brk':
                for i in (.5, 1.5): mix.add(tb + i * b, pad(chord_notes(ch, 60), b * 0.3), 0.16, -0.2)
                for i in (2.5, 3.5): mix.add(tb + i * b, pad(chord_notes(ch2, 60), b * 0.3), 0.16, -0.2)
        if part == 'mel': play(mix, t, bpm, mel, 'square', 0.3, 1)
        if part == 'mel2':
            play(mix, t, bpm, v2, 'square', 0.24, 1); play(mix, t, bpm, v2, 'whistle', 0.12, 2, -0.3)
        if part == 'brk':   # chopped "Ba-hay ku-bo" hook, budots stutter
            for k, st in enumerate([0, 2, 4, 6][:2]):
                tt = t + st * b
                for j, nn in enumerate(['G3', 'C4', 'D4', 'B3'] if k % 2 == 0 else ['G3', 'A3', 'B3', 'G3']):
                    mix.add(tt + j * b * .5, lead(midi(nn) + 12, b * .3, 'square'), 0.28, 0.1)
            siren(t + 4.5 * b, mix, 1.2)
        if part == 'intro': horn(t + 0.5 * bar, mix); horn(t + 1.5 * bar, mix)
        if part == 'out': horn(t + b, mix)
        t += nb * bar
    mix.render(path, total - 0.5, 2.0); return total

def leron_acoustic(path, bpm=96):
    b = 60 / bpm; bar = 4 * b
    A = LL_A; Bp = LL_B
    song = A + A + Bp + A                                # 8+8+16+8 = 40 beats = 10 bars
    chords = harmonize(song, 2)
    plan = [('intro', 2), ('mel', 10), ('inst', 10), ('mel', 10), ('out', 2)]
    total = sum(n for _, n in plan) * bar + 1.5; mix = Mix(total)
    pat = [(0, 1), (1, 1), (1.5, -1), (2.5, -1), (3, 1), (3.5, -1)]
    t = 0
    for part, nb in plan:
        for k in range(nb):
            tb = t + k * bar
            if part in ('intro', 'out'): ch, ch2 = (['C', 'C', 'F', 'G7'][k % 4],) * 2
            else: ch, ch2 = chords[(2 * k) % len(chords)], chords[(2 * k + 1) % len(chords)]
            for o, dirn in pat:
                c = ch if o < 2 else ch2
                notes = [chord_notes(c, 40)[0]] + chord_notes(c, 52)
                seq = notes if dirn > 0 else notes[::-1]
                for j, m in enumerate(seq): mix.add(tb + o * b + j * 0.012, pluck(m, b * 1.3), 0.15 if dirn > 0 else 0.09, -0.3 + 0.15 * j)
            mix.add(tb, pluck(chord_notes(ch, 36)[0], b * 1.8), 0.33, 0)
            mix.add(tb + 2 * b, pluck(chord_notes(ch2, 36)[0] + 7, b * 1.8), 0.28, 0)
            if part != 'intro' or k >= 2:
                mix.add(tb + b, wood(1200), 0.08, 0.5); mix.add(tb + 3 * b, wood(1200), 0.08, 0.5)
                mix.add(tb + 2.5 * b, wood(700), 0.06, 0.5)
        if part == 'mel': play(mix, t, bpm, song, 'flute', 0.24, 1, 0.2, 0.95)
        if part == 'inst':                                  # melody on picked guitar, an octave down feel
            tt = t
            for n, d in song:
                if n != 'r': mix.add(tt, pluck(midi(n) + 12, d * b * 1.2, 0.8), 0.3, 0.25)
                tt += d * b
        t += nb * bar
    mix.render(path, total - 0.5, 2.5); return total

if __name__ == '__main__':
    import sys
    what = sys.argv[1:] or ['bk', 'll']
    if 'bk' in what: print('bahay kubo', bahay_kubo_budots('bahay_kubo_budots'))
    if 'll' in what: print('leron', leron_acoustic('leron_leron_acoustic'))
