#!/usr/bin/env python3
"""Lays mockups out on one labelled design board (BOARD selects which; default: manual transmission)."""
import os, sys
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'scripts/store-assets/.raw/mockups')
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(SRC, 'manual_board.png')
F = os.path.join(ROOT, 'unity/JeepneyRush/Assets/JeepneyRush/Resources/Fonts')
lucky = lambda s: ImageFont.truetype(os.path.join(F, 'LuckiestGuy-Regular.ttf'), s)
nunito = lambda s: ImageFont.truetype(os.path.join(F, 'Nunito-Black.ttf'), s)
INK, GOLD = (27, 16, 51), (252, 209, 22)
PW, PH, GAP, TOP = 540, 960, 40, 190
panels = [
    ('1_hud_chase', 'CHASE VIEW HUD', ['Rev gauge with the gear number', 'Shift light: 5 LEDs fill as revs climb', 'SHIFT UP glows gold when it is time', 'Green-zone shift: SAKTONG KAMBYO! +50']),
    ('2_cockpit', 'DRIVER VIEW', ['Tachometer beside the speedometer', 'Long jeepney gear stick, red knob', 'with the 1-3-5 / 2-4-R pattern', 'Same SHIFT buttons; HUD gauge hidden']),
    ('3_stall', 'STALL AT A PARA STOP', ['Pulling away in 3rd+ stalls the engine', 'Gear number flashes red', 'Big START button: tap and go again', 'Hint: 1st gear muna!']),
    ('4_settings', 'SETTINGS > CONTROLS', ['TRANSMISSION: Automatic / Manual', 'Shifter: UP/DOWN buttons or H-pattern', 'Shift hints on for new drivers', 'E-Jeepney stays single-speed']),
]
PREFIX = 'manual_'
TITLE, SUB = 'MANUAL TRANSMISSION', 'Design mockup  ·  not in the game yet  ·  steering is unchanged'
if os.environ.get('BOARD') == 'h':
    TITLE, SUB = 'H-PATTERN SHIFTER', 'Settings > Controls > Shifter: H-pattern  ·  design mockup  ·  steering is unchanged'
    panels = [
        ('h1_chase', 'CHASE VIEW', ['The gate replaces the SHIFT buttons', 'Drag the red knob: 3, neutral, 4', 'Green slot + dotted path = hint', 'Rev gauge and shift lights stay above']),
        ('h2_cockpit', 'DRIVER VIEW', ['Same gate, beside GAS and BRAKE', 'Tachometer on the dash', 'The 3D gear stick moves with it', 'Hint: 2 to 3 shown in green']),
        ('h3_gate', 'HOW IT WORKS', ['Neutral is the middle bar', 'Snaps into slots with a click', 'Let go early: back to your gear', 'R locked while moving']),
    ]
if os.environ.get('BOARD') == 'nayon':
    TITLE, SUB = 'SA AMING NAYON: BAGONG HARANG', 'Design mockup  ·  5 new road obstacles  ·  speed, braking and lanes only, steering unchanged'
    panels = [
        ('videoke', 'VIDEOKE PARTY', ['Tent, videoke, dancers on the shoulder', 'The singer sways onto your lane edge', 'Slow down or BUSINA: they step back', 'Pass slowly: riders sing along, +rating']),
        ('bayanihan', 'BAYANIHAN', ['6 neighbours carry an aparador across', 'Both lanes blocked: stop and wait', 'Honking = rating down ("Bastos!")', 'Wait patiently: "Salamat po!" +coins']),
        ('basketball', 'STREET BASKETBALL', ['Roadside court, a game in progress', 'Loose ball rolls into your lane', 'A kid chases it: brake hard', 'BUSINA: the kid stops at the edge']),
        ('palay', 'PALAY SA KALSADA', ['Rice drying on your lane for ~30 m', 'Use the oncoming lane when it is clear', 'Run it over: farmers angry, rating down', 'Sunny daytime only: no rain, no typhoon']),
        ('bridge', 'WOODEN BRIDGE', ['One-lane plank bridge over a ravine', 'Oncoming first? Wait your turn', 'Max 20 km/h: faster = clatter, jolts', 'Rain: slippery deck, longer braking']),
    ]
    PREFIX = 'nayon_'
if os.environ.get('BOARD') == 'bridge':
    TITLE, SUB = 'TULAY NA KAHOY', 'Sa Aming Nayon  ·  one-lane wooden bridge over a ravine (after your photos)  ·  design mockup'
    panels = [
        ('bridge', 'WHILE DRIVING', ['Road narrows past red-white posts', 'ISA-ISA LANG sign, max 20 km/h', 'A tricycle is crossing: wait your turn', 'Muddy approaches at both ends']),
        ('bridge_eye', 'TIMBER RAILS (PHOTO 1)', ['Weathered crosswise planks, gaps', 'Long planks laid as wheel tracks', 'A loose plank, a log patch', 'Grey timber posts and rails']),
        ('bridge_eye_steel', 'STEEL RAILS (PHOTO 2)', ['Same wooden deck', 'Rusty red steel truss rails', 'with X bracing', 'Pick one, or mix them per bridge']),
        ('bridge_side', 'THE RAVINE', ['~7 m drop, rocky creek below', 'Timber stringers on timber piers', 'Over 20 km/h: planks clatter, jolts', 'Rain: slippery planks, longer braking']),
    ]
    PREFIX = 'nayon_'
if os.environ.get('BOARD') == 'samar':
    TITLE, SUB = 'SAMAR-LEYTE: SAN JUANICO', 'Proposed route  ·  Tacloban to Samar over the longest bridge in the Philippines  ·  design mockup'
    panels = [
        ('sj_aerial', 'THE S-CURVE', ['2.16 km across San Juanico Strait', 'The bridge bends right, then left', 'Dozens of green islets below', 'Run starts in Tacloban, ends in Samar']),
        ('sj_chase', 'ON THE BRIDGE', ['Two-way, one lane each direction', 'No overtaking, no stops on the span', 'Steel arch truss over the main span', 'Crossing it: +bonus, rating up']),
        ('sj_low', 'SUNSET CROSSING', ['Golden-hour shift, bangkas below', 'Sea wind on the arch: speed cap,', 'not steering (steering unchanged)', 'Photo-mode spot for the Album']),
        ('sj_samar', 'SAMAR SIDE', ['Coastal two-way road, coconut groves', 'PABILI stalls: binagol, moron,', 'banig mats, tinapa', 'WELCOME TO SAMAR arch sign']),
    ]
    PREFIX = 'nr_'
if os.environ.get('BOARD') == 'davao':
    TITLE, SUB = 'DAVAO CITY', 'Proposed route  ·  the big city of Mindanao, under Mount Apo  ·  design mockup'
    panels = [
        ('dv_city', 'CITY STREETS', ['Mount Apo over the skyline', 'Strict speed-limit zones', 'Speed-gun enforcer: over = fine', 'and a rating hit (braking only)']),
        ('dv_fruit', 'FRUIT CAPITAL', ['Durian, pomelo, mangosteen,', 'lanzones and marang stands', 'PABILI: durian for a passenger', 'NO DURIAN INSIDE sign: rating check']),
        ('dv_kadayawan', 'KADAYAWAN', ['August festival event', 'Street dancers and a flower float', 'Slow down and follow the parade', 'Festival bonus for patience']),
        ('dv_park', "PEOPLE'S PARK", ['The durian-shaped dome by the road', 'I-love-Davao letters, palms', 'Davao livery jeepney', 'Landmark stop for the Album']),
    ]
    PREFIX = 'nr_'
W = GAP + len(panels) * (PW + GAP); H = TOP + PH + 300
board = Image.new('RGB', (W, H), (30, 22, 56)); d = ImageDraw.Draw(board)
d.text((GAP, 40), TITLE, font=lucky(78), fill=GOLD, stroke_width=6, stroke_fill=INK)
d.text((GAP + 4, 128), SUB, font=nunito(32), fill=(210, 205, 230))
for i, (name, title, notes) in enumerate(panels):
    x = GAP + i * (PW + GAP)
    img = Image.open(os.path.join(SRC, f'{PREFIX}{name}.png')).convert('RGB').resize((PW, PH), Image.LANCZOS)
    m = Image.new('L', (PW, PH), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, PW - 1, PH - 1), 36, fill=255)
    d.rounded_rectangle((x - 6, TOP - 6, x + PW + 6, TOP + PH + 6), 42, fill=INK)
    board.paste(img, (x, TOP), m)
    if name == '2_cockpit':  # zoomed inset of the dash + gear knob
        full = Image.open(os.path.join(SRC, f'{PREFIX}{name}.png')).convert('RGB')
        crop = full.crop((380, 1090, 1080, 1500)).resize((350, 205), Image.LANCZOS)
        ix, iy = x + PW - 350 - 14, TOP + 150
        d.rounded_rectangle((ix - 6, iy - 6, ix + 356, iy + 245), 18, fill=GOLD)
        board.paste(crop, (ix, iy))
        d.text((ix + 10, iy + 208), 'ZOOM: tach, speedo, knob', font=nunito(24), fill=INK)
    d.text((x, TOP + PH + 26), title, font=lucky(42), fill=GOLD, stroke_width=3, stroke_fill=INK)
    for j, n in enumerate(notes):
        d.text((x + 4, TOP + PH + 86 + j * 44), '• ' + n, font=nunito(27), fill=(240, 238, 250))
board.save(OUT); print('wrote', OUT)
