#!/usr/bin/env python3
"""Composes the 1,000+ installs promo reel: titles, player reviews, transitions and the game's own music + sound effects
over the raw 3D frames from reel/render.mjs.  Output: 1080x1920 H.264 + AAC, 30 fps.

    python3 scripts/store-assets/reel/compose.py [out.mp4]
"""
import math, os, random, subprocess, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
RAW = os.path.join(ROOT, 'scripts/store-assets/.raw/reel')
RES = os.path.join(ROOT, 'unity/JeepneyRush/Assets/JeepneyRush/Resources')
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'store/promo/jeepney-rush-1000-installs-reel.mp4')
W, H, FPS = 1080, 1920, 30
# keep in step with render.mjs
SEGMENTS = [('hook', 3.2), ('reviews', 6.0), ('livery1', 1.3), ('livery2', 1.2), ('livery3', 1.3), ('nayon', 3.2),
            ('bicol', 2.0), ('intramuros', 2.0), ('ilocos', 2.0), ('quiapo', 2.0), ('baguio', 2.0), ('driver', 3.4), ('outro', 4.6)]

INK, GOLD, RED, WHITE, ORANGE = (27, 16, 51), (252, 209, 22), (230, 57, 70), (255, 255, 255), (247, 127, 0)
LUCKY = os.path.join(RES, 'Fonts/LuckiestGuy-Regular.ttf')
NUNITO = os.path.join(RES, 'Fonts/Nunito-Black.ttf')
_fonts = {}
def font(path, size):
    k = (path, size)
    if k not in _fonts: _fonts[k] = ImageFont.truetype(path, size)
    return _fonts[k]

def ease_out_back(k, s=1.9):
    k = min(1.0, max(0.0, k)) - 1
    return k * k * ((s + 1) * k + s) + 1
def ease_out(k):
    k = min(1.0, max(0.0, k)); return 1 - (1 - k) ** 3
def clamp01(k): return min(1.0, max(0.0, k))

# ------------------------------------------------------------------ cached text / card layers
_layers = {}
def text_layer(text, path, size, fill, stroke=INK, sw=0, shadow=True):
    k = ('t', text, path, size, fill, stroke, sw, shadow)
    if k in _layers: return _layers[k]
    f = font(path, size)
    l, t, r, b = f.getbbox(text, stroke_width=sw)
    pad = sw + 24
    img = Image.new('RGBA', (r - l + pad * 2, b - t + pad * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if shadow:
        sh = Image.new('RGBA', img.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).text((pad - l + 6, pad - t + 10), text, font=f, fill=(0, 0, 0, 150), stroke_width=sw, stroke_fill=(0, 0, 0, 150))
        img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(6)))
        d = ImageDraw.Draw(img)
    d.text((pad - l, pad - t), text, font=f, fill=fill, stroke_width=sw, stroke_fill=stroke)
    _layers[k] = img
    return img

def pill_layer(text, size, bg, fg, padx=34, pady=16, radius=40, path=NUNITO):
    k = ('p', text, size, bg, fg, path)
    if k in _layers: return _layers[k]
    f = font(path, size)
    l, t, r, b = f.getbbox(text)
    w, h = r - l + padx * 2, b - t + pady * 2
    img = Image.new('RGBA', (w + 16, h + 20), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((8, 14, w + 8, h + 14), radius, fill=(0, 0, 0, 90))
    d.rounded_rectangle((8, 6, w + 8, h + 6), radius, fill=bg, outline=INK, width=5)
    d.text((8 + padx - l, 6 + pady - t), text, font=f, fill=fg)
    _layers[k] = img
    return img

def star_points(cx, cy, r):
    return [(cx + math.cos(-math.pi / 2 + i * math.pi / 5) * (r if i % 2 == 0 else r * 0.45),
             cy + math.sin(-math.pi / 2 + i * math.pi / 5) * (r if i % 2 == 0 else r * 0.45)) for i in range(10)]

def wrap(text, f, maxw):
    words, lines, cur = text.split(), [], ''
    for w in words:
        t = (cur + ' ' + w).strip()
        if f.getlength(t) <= maxw: cur = t
        else: lines.append(cur); cur = w
    if cur: lines.append(cur)
    return lines

def review_card(text):
    k = ('r', text)
    if k in _layers: return _layers[k]
    cw = 900
    f = font(NUNITO, 50)
    lines = wrap('“' + text + '”', f, cw - 90)
    lh = 64
    ch = 120 + len(lines) * lh + 60
    img = Image.new('RGBA', (cw + 24, ch + 30), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((12, 22, cw + 12, ch + 22), 44, fill=(0, 0, 0, 110))
    d.rounded_rectangle((12, 8, cw + 12, ch + 8), 44, fill=WHITE, outline=INK, width=6)
    for i in range(5): d.polygon(star_points(70 + i * 62, 74, 26), fill=GOLD, outline=(200, 140, 0))
    d.text((cw - 250, 52), 'Google Play', font=font(NUNITO, 34), fill=(110, 110, 125))
    for i, ln in enumerate(lines): d.text((50, 118 + i * lh), ln, font=f, fill=INK)
    _layers[k] = img
    return img

def tag_layer(text, bg=RED):
    k = ('g', text, bg)
    if k in _layers: return _layers[k]
    img = pill_layer(text, 54, bg, WHITE, padx=36, pady=14, radius=22, path=LUCKY).rotate(5, expand=True, resample=Image.BICUBIC)
    _layers[k] = img
    return img

def paste(base, layer, cx, cy, scale=1.0, alpha=1.0, rot=0.0):
    if alpha <= 0.01 or scale <= 0.01: return
    l = layer
    if abs(scale - 1) > 0.002: l = l.resize((max(1, int(l.width * scale)), max(1, int(l.height * scale))), Image.BICUBIC)
    if abs(rot) > 0.01: l = l.rotate(rot, expand=True, resample=Image.BICUBIC)
    if alpha < 0.999:
        a = l.getchannel('A').point(lambda v: int(v * alpha)); l = l.copy(); l.putalpha(a)
    base.alpha_composite(l, (int(cx - l.width / 2), int(cy - l.height / 2)))

def dim(base, a):
    base.alpha_composite(Image.new('RGBA', base.size, (10, 6, 24, int(255 * a))))

def gradient_band(base, top, h, a):
    g = Image.new('L', (1, h))
    for y in range(h): g.putpixel((0, y), int(255 * a * (1 - y / h) ** 1.4 if top else 255 * a * (y / h) ** 1.4))
    band = Image.new('RGBA', (W, h), (8, 4, 20, 255)); band.putalpha(g.resize((W, h)))
    base.alpha_composite(band, (0, 0 if top else H - h))

# ------------------------------------------------------------------ confetti
rng = random.Random(7)
CONFETTI = [(rng.uniform(0, W), rng.uniform(-900, -20), rng.uniform(220, 520), rng.uniform(-90, 90), rng.uniform(0, 6.28),
             rng.choice([GOLD, RED, WHITE, ORANGE, (6, 214, 160), (17, 138, 178), (0, 56, 168)]), rng.uniform(14, 30)) for _ in range(160)]
def confetti(base, t):
    d = ImageDraw.Draw(base)
    for x0, y0, vy, vx, ph, col, s in CONFETTI:
        y = y0 + vy * t; x = x0 + vx * t + math.sin(t * 3 + ph) * 30
        if y > H + 40: continue
        a = t * 5 + ph; w = s * abs(math.cos(a)) + 3
        d.polygon([(x - w, y - s / 2), (x + w, y - s / 2 + 4), (x + w, y + s / 2), (x - w, y + s / 2 - 4)], fill=col)

# ------------------------------------------------------------------ static art
logo = Image.open(os.path.join(RES, 'Textures/logo.png')).convert('RGBA')
burst = Image.open(os.path.join(RES, 'Textures/ui_sunburst.png')).convert('RGBA')
# the app's real Google Play icon (Assets/JeepneyRush/Art/Icon, same file as store/play/icon-512.png)
icon = Image.open(os.path.join(ROOT, 'unity/JeepneyRush/Assets/JeepneyRush/Art/Icon/icon-512.png')).convert('RGBA')
def rounded(img, r):
    m = Image.new('L', img.size, 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, img.width - 1, img.height - 1), r, fill=255)
    o = img.copy(); o.putalpha(m); return o
def badge(size):
    """The app icon as a rounded tile with a white rim and a soft shadow."""
    rim = max(6, size // 40); r = int(size * 0.22)
    tile = rounded(icon.resize((size, size), Image.LANCZOS), r)
    out = Image.new('RGBA', (size + rim * 2 + 40, size + rim * 2 + 50), (0, 0, 0, 0))
    sh = Image.new('RGBA', out.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((20, 34, 20 + size + rim * 2, 34 + size + rim * 2), r + rim, fill=(0, 0, 0, 150))
    out.alpha_composite(sh.filter(ImageFilter.GaussianBlur(12)))
    ImageDraw.Draw(out).rounded_rectangle((20, 20, 20 + size + rim * 2, 20 + size + rim * 2), r + rim, fill=WHITE)
    out.alpha_composite(tile, (20 + rim, 20 + rim))
    return out
icon_s, icon_b = badge(290), badge(470)
logo_b = logo.resize((640, int(640 * logo.height / logo.width)), Image.LANCZOS)

REVIEWS = ["She's beautiful, smooth and has emotion.",
           "Great game with high potential, always wanted to play a jeepney driving game but there was none…",
           "i love this game app!",
           "so beautiful the game"]
ROUTES = {'bicol': ('BICOL', 'Bulkang Mayon at ASHFALL!'), 'intramuros': ('INTRAMUROS', 'at Binondo'),
          'ilocos': ('ILOCOS', 'Bangui windmills'), 'quiapo': ('QUIAPO', 'at Divisoria'), 'baguio': ('BAGUIO', 'Paakyat sa bundok!')}
LIVS = {'livery1': 'SUNBURST', 'livery2': 'CHROME KABAYO', 'livery3': 'PINOY PRIDE'}

def title_block(img, u, tag, title, sub, y=250, tag_bg=RED):
    gradient_band(img, True, 620, 0.7)
    paste(img, tag_layer(tag, tag_bg), W / 2 - 150, y - 70, ease_out_back(u / 0.25), 1.0, 0)
    k = ease_out_back((u - 0.08) / 0.3)
    paste(img, text_layer(title, LUCKY, 124 if len(title) < 12 else 104, WHITE, INK, 12), W / 2 + (1 - clamp01((u - 0.08) / 0.3)) * -700, y + 70, 1.0, clamp01(k))
    if sub:
        paste(img, pill_layer(sub, 44, (27, 16, 51, 225), GOLD), W / 2, y + 205, ease_out_back((u - 0.25) / 0.3), clamp01((u - 0.25) / 0.15))

def overlay(seg, img, u, dur):
    if seg == 'hook':
        gradient_band(img, True, 900, 0.75); gradient_band(img, False, 700, 0.6)
        paste(img, icon_s, W / 2, 225, ease_out_back(u / 0.35), clamp01(u / 0.2), -4 * (1 - ease_out(u / 0.5)))
        if u > 0.35:
            k = clamp01((u - 0.35) / 0.22); s = 3.2 - 2.2 * ease_out(k)
            paste(img, text_layer('1,000+', LUCKY, 290, GOLD, INK, 18), W / 2, 640, s, clamp01(k * 2))
            confetti(img, u - 0.35)
        paste(img, text_layer('INSTALLS!', LUCKY, 150, WHITE, INK, 14), W / 2, 850, ease_out_back((u - 0.62) / 0.3), clamp01((u - 0.62) / 0.1))
        paste(img, pill_layer('SA GOOGLE PLAY', 52, GOLD, INK), W / 2, 995, ease_out_back((u - 0.85) / 0.3), clamp01((u - 0.85) / 0.1))
        k = ease_out((u - 1.4) / 0.4)
        paste(img, text_layer('SALAMAT PO, MGA KA-PASADA!', LUCKY, 76, WHITE, RED, 9), W / 2, 1170 + (1 - k) * 300, 1.0, clamp01((u - 1.4) / 0.2))
    elif seg == 'reviews':
        dim(img, 0.5)
        paste(img, text_layer('5 STARS', LUCKY, 120, GOLD, INK, 12), W / 2, 200, ease_out_back(u / 0.3))
        paste(img, text_layer('MULA SA INYO!', LUCKY, 84, WHITE, INK, 10), W / 2, 315, ease_out_back((u - 0.1) / 0.3))
        for wave, (pair, t_in, t_out) in enumerate([(REVIEWS[:2], 0.45, 2.95), (REVIEWS[2:], 3.15, 99)]):
            if u < t_in or u > t_out + 0.35: continue
            y = 450
            for j, r in enumerate(pair):
                c = review_card(r); t0 = t_in + j * 0.9
                side = -1 if (wave * 2 + j) % 2 == 0 else 1
                k = ease_out_back((u - t0) / 0.4, 1.4)
                out = ease_out((u - t_out) / 0.35) if u > t_out else 0
                paste(img, c, W / 2 + side * (1 - clamp01(k)) * 1100 - side * out * 1200, y + c.height / 2, 1.0, clamp01((u - t0) / 0.12), side * -1.2)
                y += c.height + 30
    elif seg.startswith('livery'):
        uu = u + {'livery1': 0, 'livery2': 1.3, 'livery3': 2.5}[seg]
        title_block(img, uu, 'BAGO SA TALYER!', 'LIVERY', 'Ipinta ang PANGALAN mo at plaka!')
        gradient_band(img, False, 900, 0.5)
        paste(img, text_layer(LIVS[seg], LUCKY, 96, GOLD, INK, 11), W / 2, 1245, ease_out_back(u / 0.25))
        paste(img, pill_layer('9 DISENYO', 44, WHITE, INK), W / 2, 1360, ease_out_back((uu - 0.4) / 0.3))
    elif seg == 'nayon':
        title_block(img, u, 'BAGONG RUTA!', 'SA AMING NAYON', 'Kalabaw, manok at farm trucks!', tag_bg=(42, 157, 143))
    elif seg in ROUTES:
        name, sub = ROUTES[seg]
        first = seg == 'bicol'
        uu = u if first else 1.0
        gradient_band(img, True, 420, 0.65)
        paste(img, text_layer('13 RUTA', LUCKY, 120, GOLD, INK, 12), W / 2, 170, ease_out_back(uu / 0.3))
        paste(img, text_layer('SA BUONG PILIPINAS', LUCKY, 70, WHITE, INK, 9), W / 2, 285, ease_out_back((uu - 0.1) / 0.3))
        gradient_band(img, False, 1000, 0.45)
        k = ease_out_back(u / 0.3)
        paste(img, text_layer(name, LUCKY, 140, WHITE, INK, 14), W / 2 + (1 - clamp01(k)) * 800, 1080, 1.0, clamp01(u / 0.1))
        paste(img, pill_layer(sub, 46, GOLD, INK), W / 2, 1215, ease_out_back((u - 0.15) / 0.3))
    elif seg == 'driver':
        title_block(img, u, 'DRIVER VIEW', 'PARANG TOTOO!', 'May wiper pa pag umuulan!', tag_bg=(58, 134, 255))
    elif seg == 'outro':
        dim(img, 0.55)
        b = burst.resize((1500, 1500)).rotate(-u * 12, resample=Image.BICUBIC)
        a = b.getchannel('A').point(lambda v: int(v * 0.45)); b.putalpha(a)
        img.alpha_composite(b, (int(W / 2 - 750), int(420 - 750)))
        paste(img, icon_b, W / 2, 420, ease_out_back(u / 0.4) * (1 + 0.025 * math.sin(u * 5)))
        paste(img, logo_b, W / 2, 830, ease_out_back((u - 0.2) / 0.4))
        paste(img, text_layer('I-DOWNLOAD NA!', LUCKY, 132, GOLD, INK, 13), W / 2, 1075, ease_out_back((u - 0.45) / 0.35))
        paste(img, pill_layer('LIBRE SA GOOGLE PLAY', 54, WHITE, INK), W / 2, 1240, ease_out_back((u - 0.7) / 0.35))
        pulse = 1 + 0.04 * math.sin(u * 7) if u > 1.3 else 1
        paste(img, text_layer('Hanapin: JEEPNEY RUSH', NUNITO, 52, WHITE, INK, 6), W / 2, 1360, pulse * ease_out_back((u - 1.0) / 0.35))
        if u > 0.35: confetti(img, (u - 0.35) * 0.9)

def frames():
    t_global = 0
    for si, (seg, dur) in enumerate(SEGMENTS):
        n = round(dur * FPS)
        for i in range(n):
            u = i / FPS
            src = Image.open(os.path.join(RAW, seg, f'f{i:04d}.jpg')).convert('RGB')
            # punch-in at each cut (livery shots flow into each other without it)
            if not (seg in ('livery2', 'livery3')):
                z = 1 + 0.07 * (1 - ease_out(u / 0.3))
                if z > 1.001:
                    cw, ch = int(W / z), int(H / z)
                    src = src.crop(((W - cw) // 2, (H - ch) // 2, (W - cw) // 2 + cw, (H - ch) // 2 + ch)).resize((W, H), Image.BICUBIC)
            # a little shake when 1,000+ lands
            if seg == 'hook' and 0.55 < u < 0.8:
                s = int(18 * (0.8 - u) / 0.25)
                src = src.transform(src.size, Image.AFFINE, (1, 0, rng.randint(-s, s), 0, 1, rng.randint(-s, s)))
            img = src.convert('RGBA')
            overlay(seg, img, u, dur)
            # white flash on the cut (and on the 1,000+ impact)
            fl = max(0.0, 0.55 * (1 - u / 0.12)) if si > 0 and seg not in ('livery2', 'livery3') else 0.0
            if seg == 'hook' and 0.55 < u < 0.75: fl = max(fl, 0.7 * (0.75 - u) / 0.2)
            if fl > 0: img.alpha_composite(Image.new('RGBA', (W, H), (255, 255, 255, int(255 * fl))))
            # fade to black at the very end
            if si == len(SEGMENTS) - 1 and u > dur - 0.4: img.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, int(255 * clamp01((u - (dur - 0.4)) / 0.4)))))
            yield img.convert('RGB')
            t_global += 1

def main():
    total = sum(round(d * FPS) for _, d in SEGMENTS) / FPS
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    music = os.path.join(ROOT, 'scripts/store-assets/.raw/audio/reel_mix.wav')  # reel/soundtrack.py
    cmd = ['ffmpeg', '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
           '-i', music, '-filter_complex', f'[1:a]atrim=0:{total:.3f}[a]',
           '-map', '0:v', '-map', '[a]', '-c:v', 'libx264', '-preset', 'slow', '-crf', '18', '-pix_fmt', 'yuv420p', '-profile:v', 'high',
           '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-shortest', OUT]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for img in frames(): p.stdin.write(img.tobytes())
    p.stdin.close(); p.wait()
    print('wrote', OUT, f'{total:.1f} s')

def stills(spec, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    for item in spec.split(','):
        seg, t = item.split(':'); t = float(t); dur = dict(SEGMENTS)[seg]
        i = min(round(t * FPS), round(dur * FPS) - 1)
        img = Image.open(os.path.join(RAW, seg, f'f{i:04d}.jpg')).convert('RGBA')
        overlay(seg, img, i / FPS, dur)
        img.convert('RGB').save(os.path.join(out_dir, f'{seg}_{t}.jpg'), quality=88)

if __name__ == '__main__':
    if os.environ.get('STILLS'): stills(os.environ['STILLS'], os.environ.get('STILLS_DIR', '.'))
    else: main()
