/**
 * Version 2.0 control textures: the H-pattern shifter panel (leather, orange stitching, the
 * slots), the gear knob (top view with the engraved pattern and the chrome stem) and the wide
 * CLUTCH / BRAKE / GAS pedals of the H-pattern layout (up and pressed). Original artwork.
 * Wide pedals are 600 x 420. The slim console (portrait, 2.0) uses the wide gate panel (1400 x 500)
 * and slim pedals (600 x 230, the icon beside the name). The slot geometry matches Logic/ShiftGate.cs (columns 0.2 / 0.5 / 0.8, top 0.24, bottom 0.78, bar 0.5).
 *
 *   node scripts/v2-controls-textures.mjs
 */
import { createRequire } from 'node:module';
import { execSync } from 'node:child_process';
import { writeFileSync, mkdirSync } from 'node:fs';
import { join } from 'node:path';

const require = createRequire(import.meta.url);
let pw;
try { pw = require('playwright'); } catch { pw = require(`${execSync('npm root -g').toString().trim()}/playwright`); }
const root = new URL('..', import.meta.url).pathname;
const out = join(root, 'unity/JeepneyRush/Assets/JeepneyRush/Resources/Textures');
mkdirSync(out, { recursive: true });
const font = (f) => 'file://' + join(root, 'node_modules/@fontsource', f);

const browser = await pw.chromium.launch();
const page = await browser.newPage();
await page.goto('file://' + join(root, 'package.json'));
await page.setContent(`<html><head><style>@font-face{font-family:'Nunito';font-weight:900;src:url(${font('nunito/files/nunito-latin-900-normal.woff2')})}</style></head><body></body></html>`);
const files = await page.evaluate(async () => {
  await document.fonts.load('900 40px Nunito');
  const res = {}, INK = '#10142a';
  let x;
  const cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; x = c.getContext('2d'); return c; };
  const glow = (col, blur, fn) => { x.save(); x.shadowColor = col; x.shadowBlur = blur; fn(); x.restore(); };
  const txt = (s, px, py, size, fill) => { x.font = '900 ' + size + 'px Nunito'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = fill; x.fillText(s, px, py); };

  // ---- shifter panel
  for (const [name, W, H] of [['ui_gate_panel', 1180, 700], ['ui_gate_panel_wide', 1400, 500]]) { const c = cv(W, H), m = 14, z = H / 700;
    glow('rgba(0,0,0,0.6)', 14, () => { x.beginPath(); x.roundRect(m, m, W - 2 * m, H - 2 * m, 90 * z); x.fillStyle = '#0b0d14'; x.fill(); });
    const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#343948'); g.addColorStop(1, '#1d2029');
    x.beginPath(); x.roundRect(m + 14, m + 14, W - 2 * m - 28, H - 2 * m - 28, 78 * z); x.fillStyle = g; x.fill();
    // leather grain
    for (let i = 0; i < 1400; i++) { x.fillStyle = `rgba(255,255,255,${Math.random() * 0.025})`; x.fillRect(m + 30 + Math.random() * (W - 2 * m - 60), m + 30 + Math.random() * (H - 2 * m - 60), 2, 2); }
    x.save(); x.setLineDash([22, 16]); x.lineWidth = 5; x.strokeStyle = '#D0762F'; x.beginPath(); x.roundRect(m + 44 * z, m + 44 * z, W - 2 * m - 88 * z, H - 2 * m - 88 * z, 60 * z); x.stroke(); x.restore();
    const cols = [0.2, 0.5, 0.8].map(v => v * W), top = 0.24 * H, bot = 0.78 * H, mid = 0.5 * H;
    const groove = (w, col) => { x.lineCap = 'round'; x.lineJoin = 'round'; x.lineWidth = w; x.strokeStyle = col; x.beginPath(); for (const cc of cols) { x.moveTo(cc, top); x.lineTo(cc, bot); } x.moveTo(cols[0], mid); x.lineTo(cols[2], mid); x.stroke(); };
    groove(120 * z, '#4a5060'); groove(104 * z, '#0f1117'); groove(88 * z, '#05060a');
    x.lineCap = 'round'; x.lineWidth = 4; x.strokeStyle = 'rgba(255,255,255,0.08)'; x.beginPath(); for (const cc of cols) { x.moveTo(cc - 40 * z, top); x.lineTo(cc - 40 * z, bot); } x.stroke();
    res[name] = c.toDataURL('image/png'); }

  // ---- gear knob: ball centre at (128,128), stem below
  { const c = cv(256, 380), kx = 128, ky = 128, R = 112;
    x.lineCap = 'round'; x.strokeStyle = '#8d939f'; x.lineWidth = 44; x.beginPath(); x.moveTo(kx, ky + 60); x.lineTo(kx, 352); x.stroke();
    x.strokeStyle = '#eef1f5'; x.lineWidth = 12; x.beginPath(); x.moveTo(kx - 9, ky + 70); x.lineTo(kx - 9, 344); x.stroke();
    glow('rgba(0,0,0,0.7)', 14, () => { x.beginPath(); x.arc(kx, ky, R, 0, Math.PI * 2); const g = x.createRadialGradient(kx - 36, ky - 44, 10, kx, ky, R + 6); g.addColorStop(0, '#62677a'); g.addColorStop(0.5, '#1d2028'); g.addColorStop(1, '#050608'); x.fillStyle = g; x.fill(); });
    x.beginPath(); x.arc(kx, ky, R, 0, Math.PI * 2); x.lineWidth = 7; x.strokeStyle = '#8a909c'; x.stroke();
    x.strokeStyle = '#ffffff'; x.lineWidth = 7; x.lineCap = 'round'; x.beginPath();
    for (const d of [-40, 0, 40]) { x.moveTo(kx + d, ky - 22); x.lineTo(kx + d, ky + 22); } x.moveTo(kx - 40, ky); x.lineTo(kx + 40, ky); x.stroke();
    txt('1', kx - 40, ky - 46, 30, '#fff'); txt('3', kx, ky - 46, 30, '#fff'); txt('5', kx + 40, ky - 46, 30, '#fff');
    txt('2', kx - 40, ky + 48, 30, '#fff'); txt('4', kx, ky + 48, 30, '#fff'); txt('R', kx + 40, ky + 48, 30, '#FF4D4D');
    res.ui_gear_knob = c.toDataURL('image/png'); }

  // ---- wide pedals 600 x 420
  const kinds = { clutch: ['#5AB6FF', '#1457C8', '#9CD5FF', 'CLUTCH', 'rgba(80,160,255,0.55)'], brake: ['#D3D8E2', '#6B7383', '#F2F4F8', 'BRAKE', 'rgba(255,255,255,0.3)'], gas: ['#6CF08E', '#0F9A3C', '#B4FFC6', 'GAS', 'rgba(80,255,120,0.6)'] };
  for (const slim of [false, true]) for (const [kind, [top, bot, rim, label, halo]] of Object.entries(kinds)) for (const pressed of [false, true]) {
    const W = 600, H = slim ? 230 : 420, c = cv(W, H), bx = 24, by = pressed ? (slim ? 24 : 30) : (slim ? 14 : 18), bw = W - 48, bh = H - (slim ? 50 : 64), sl = bw * 0.07;
    const shape = (i) => { const y0 = by + i, y1 = by + bh - i, l0 = bx + sl + i, r0 = bx + bw - sl - i, l1 = bx + i, r1 = bx + bw - i, R = slim ? 40 : 50;
      x.beginPath(); x.moveTo(l0 + R, y0); x.lineTo(r0 - R, y0); x.quadraticCurveTo(r0, y0, r0 + 6, y0 + R); x.lineTo(r1, y1 - R); x.quadraticCurveTo(r1, y1, r1 - R, y1);
      x.lineTo(l1 + R, y1); x.quadraticCurveTo(l1, y1, l1, y1 - R); x.lineTo(l0 - 6, y0 + R); x.quadraticCurveTo(l0, y0, l0 + R, y0); x.closePath(); };
    if (!pressed) { x.save(); x.translate(0, 14); shape(0); x.fillStyle = 'rgba(0,0,0,0.6)'; x.fill(); x.restore(); }
    glow(halo, pressed ? 8 : 16, () => { shape(0); x.fillStyle = INK; x.fill(); });
    shape(14); const g = x.createLinearGradient(0, by, 0, by + bh); g.addColorStop(0, pressed ? bot : top); g.addColorStop(1, bot); x.fillStyle = g; x.fill(); x.lineWidth = 8; x.strokeStyle = rim; x.stroke();
    x.save(); shape(14); x.clip(); const gl = x.createLinearGradient(0, by, 0, by + bh * 0.5); gl.addColorStop(0, pressed ? 'rgba(255,255,255,0.15)' : 'rgba(255,255,255,0.45)'); gl.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gl; x.fillRect(bx, by, bw, bh * 0.5); x.restore();
    for (let i = 0; i < (slim ? 2 : 3); i++) { const y = by + (slim ? 34 : 52) + i * (slim ? 22 : 30), ins = bx + sl + 80 + i * 8; x.lineCap = 'round'; x.lineWidth = 12; x.strokeStyle = 'rgba(0,0,0,0.25)'; x.beginPath(); x.moveTo(ins, y + 3); x.lineTo(W - ins, y + 3); x.stroke(); x.lineWidth = 8; x.strokeStyle = 'rgba(255,255,255,0.5)'; x.beginPath(); x.moveTo(ins, y); x.lineTo(W - ins, y); x.stroke(); }
    x.font = '900 74px Nunito'; const lw = slim ? x.measureText(label).width : 0;
    const cx = slim ? W / 2 - lw / 2 - 20 : W / 2, iy = slim ? by + bh * 0.62 : by + bh * 0.47, isc = slim ? 1.25 : 1.6;
    x.save(); x.fillStyle = '#fff'; x.strokeStyle = '#fff'; x.lineCap = 'round'; x.lineJoin = 'round'; x.shadowColor = 'rgba(0,0,0,0.4)'; x.shadowOffsetY = 4; x.shadowBlur = 6; x.translate(cx, iy); x.scale(isc, isc);
    if (kind === 'gas') { x.lineWidth = 11; for (const d of [-10, 14]) { x.beginPath(); x.moveTo(-28, d + 12); x.lineTo(0, d - 12); x.lineTo(28, d + 12); x.stroke(); } }
    if (kind === 'brake') { x.lineWidth = 6; x.beginPath(); x.arc(0, 0, 22, 0, Math.PI * 2); x.stroke(); x.beginPath(); x.arc(0, 0, 32, -2.3, -0.84); x.stroke(); x.beginPath(); x.arc(0, 0, 32, 0.84, 2.3); x.stroke(); x.fillRect(-4, -14, 8, 18); x.beginPath(); x.arc(0, 11, 4.5, 0, Math.PI * 2); x.fill(); }
    if (kind === 'clutch') { x.beginPath(); x.moveTo(-30, 18); x.quadraticCurveTo(-32, -2, -10, -4); x.lineTo(6, -22); x.lineTo(22, -22); x.lineTo(16, 0); x.quadraticCurveTo(30, 6, 30, 18); x.closePath(); x.fill(); x.lineWidth = 7; x.beginPath(); x.moveTo(-34, 26); x.lineTo(34, 26); x.stroke(); }
    x.restore();
    x.font = '900 74px Nunito'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineJoin = 'round'; x.lineWidth = 12; x.strokeStyle = 'rgba(0,0,0,0.45)'; const lx = slim ? W / 2 + 46 : cx, ly = slim ? iy + 2 : by + bh - 56;
    x.strokeText(label, lx, ly); x.fillStyle = '#fff'; x.fillText(label, lx, ly);
    res[(slim ? 'ui_pedals_' : 'ui_pedalw_') + kind + (pressed ? '_down' : '')] = c.toDataURL('image/png');
  }
  return res;
});
for (const [name, url] of Object.entries(files)) { writeFileSync(join(out, name + '.png'), Buffer.from(url.split(',')[1], 'base64')); console.log('wrote', name); }
await browser.close();
