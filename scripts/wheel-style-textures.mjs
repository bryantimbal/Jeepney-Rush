/**
 * Steering wheel styles (Settings ▸ Controls ▸ Wheel style): Arrow pods, Jeepney, Sport.
 * Each style has three pictures: centred, turning left (left lamp lit), turning right.
 * The Classic wheel (ui_wheel.png) is unchanged. Original artwork drawn with HTML canvas.
 *
 *   node scripts/wheel-style-textures.mjs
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

const browser = await pw.chromium.launch();
const page = await browser.newPage();
const files = await page.evaluate(() => {
  const res = {}, S = 512, INK = '#10142a';
  let x;
  const glow = (col, blur, fn) => { x.save(); x.shadowColor = col; x.shadowBlur = blur; fn(); x.restore(); };
  const ring = (cx, cy, r0, r1, style) => { x.lineWidth = r1 - r0; x.strokeStyle = style; x.beginPath(); x.arc(cx, cy, (r0 + r1) / 2, 0, Math.PI * 2); x.stroke(); };
  function sun(cx, cy, r) {
    x.save(); x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.clip();
    x.fillStyle = '#1F4FD1'; x.fillRect(cx - r, cy - r, 2 * r, r); x.fillStyle = '#D8232A'; x.fillRect(cx - r, cy, 2 * r, r);
    x.fillStyle = '#FCD116'; x.translate(cx, cy);
    for (let i = 0; i < 8; i++) { x.rotate(Math.PI / 4); x.beginPath(); x.moveTo(-r * 0.12, -r * 0.32); x.lineTo(0, -r * 0.78); x.lineTo(r * 0.12, -r * 0.32); x.fill(); }
    x.beginPath(); x.arc(0, 0, r * 0.3, 0, Math.PI * 2); x.fill(); x.restore();
  }
  function chromeRing(cx, cy, r, w) {
    const g = x.createLinearGradient(cx, cy - r, cx, cy + r); g.addColorStop(0, '#ffffff'); g.addColorStop(0.45, '#9aa3b2'); g.addColorStop(0.55, '#5d6575'); g.addColorStop(1, '#e6e9ee');
    x.lineWidth = w; x.strokeStyle = g; x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.stroke();
  }
  function arrow(cx, cy, dir, s, col) { x.fillStyle = col; x.beginPath(); x.moveTo(cx - dir * s * 0.6, cy - s * 0.7); x.lineTo(cx + dir * s * 0.6, cy); x.lineTo(cx - dir * s * 0.6, cy + s * 0.7); x.closePath(); x.fill(); }
  function spoke(cx, cy, len, w, ang, c1, c2) {
    x.save(); x.translate(cx, cy); x.rotate(ang); const g = x.createLinearGradient(-w / 2, 0, w / 2, 0); g.addColorStop(0, c2); g.addColorStop(0.5, c1); g.addColorStop(1, c2);
    x.fillStyle = g; x.beginPath(); x.roundRect(-w / 2, 0, w, len, w / 2); x.fill(); x.lineWidth = 3; x.strokeStyle = 'rgba(0,0,0,0.5)'; x.stroke(); x.restore();
  }
  // A · Arrow pods: dark grip rim, grey ◀ ▶ pods (the one you turn toward lights green), see-through middle
  function pods(cx, cy, R, turn) {
    glow('rgba(0,0,0,0.6)', 14, () => ring(cx, cy, R * 0.72, R, '#14171f'));
    const g = x.createRadialGradient(cx, cy - R * 0.3, R * 0.6, cx, cy, R); g.addColorStop(0, '#4a5062'); g.addColorStop(1, '#151821');
    ring(cx, cy, R * 0.74, R - 4, g);
    x.lineWidth = R * 0.05; x.strokeStyle = 'rgba(255,255,255,0.22)'; x.beginPath(); x.arc(cx, cy, R * 0.9, -2.6, -0.55); x.stroke();
    for (let i = 0; i < 28; i++) { const a = i / 28 * Math.PI * 2; x.lineWidth = 3; x.strokeStyle = 'rgba(0,0,0,0.35)'; x.beginPath(); x.moveTo(cx + Math.cos(a) * R * 0.76, cy + Math.sin(a) * R * 0.76); x.lineTo(cx + Math.cos(a) * R * 0.8, cy + Math.sin(a) * R * 0.8); x.stroke(); }
    // cross bar holding the pods + the bottom spoke
    spoke(cx, cy, R * 0.78, R * 0.2, 0, '#e9edf2', '#7d8594');
    x.fillStyle = '#2a2f3b'; x.beginPath(); x.roundRect(cx - R * 0.74, cy - R * 0.08, R * 1.48, R * 0.16, R * 0.08); x.fill();
    for (const dir of [-1, 1]) {
      const px = cx + dir * R * 0.5, lit = turn === dir, pg = x.createLinearGradient(px, cy - R * 0.24, px, cy + R * 0.24);
      pg.addColorStop(0, lit ? '#2f7a4a' : '#6a7282'); pg.addColorStop(1, lit ? '#123a22' : '#2a2f3b');
      x.beginPath(); x.roundRect(px - R * 0.2, cy - R * 0.24, R * 0.4, R * 0.48, R * 0.2); x.fillStyle = pg; x.fill(); x.lineWidth = 5; x.strokeStyle = lit ? '#3EE07A' : '#11141b'; x.stroke();
      if (lit) glow('#3EE07A', 16, () => arrow(px, cy, dir, R * 0.11, '#9CFFB6')); else arrow(px, cy, dir, R * 0.11, '#ffffff');
    }
    x.beginPath(); x.arc(cx, cy, R * 0.27, 0, Math.PI * 2); x.fillStyle = '#0d0f15'; x.fill(); chromeRing(cx, cy, R * 0.27, R * 0.05); sun(cx, cy, R * 0.23);
  }
  // B · Jeepney: chrome rim wrapped in coloured tape, three chrome spokes, spinner knob, amber turn lamps
  function jeepney(cx, cy, R, turn) {
    glow('rgba(0,0,0,0.55)', 14, () => chromeRing(cx, cy, R * 0.87, R * 0.22));
    const tape = ['#D8232A', '#FCD116', '#1F4FD1', '#ffffff'];
    for (let i = 0; i < 48; i++) { const a = i / 48 * Math.PI * 2; x.lineWidth = R * 0.18; x.strokeStyle = tape[i % 4]; x.beginPath(); x.arc(cx, cy, R * 0.87, a, a + Math.PI * 2 / 48 * 0.82); x.stroke(); }
    x.lineWidth = R * 0.03; x.strokeStyle = 'rgba(255,255,255,0.35)'; x.beginPath(); x.arc(cx, cy, R * 0.93, -2.5, -0.6); x.stroke();
    for (const a of [0, Math.PI * 2 / 3, -Math.PI * 2 / 3]) spoke(cx, cy, R * 0.8, R * 0.13, a, '#ffffff', '#8a93a3');
    for (const dir of [-1, 1]) {
      const lx = cx + dir * R * 0.48, ly = cy + R * 0.24, lit = turn === dir;
      x.beginPath(); x.arc(lx, ly, R * 0.1, 0, Math.PI * 2); x.fillStyle = lit ? '#FFB000' : '#3a3020'; x.fill(); x.lineWidth = 4; x.strokeStyle = INK; x.stroke();
      if (lit) glow('#FFB000', 16, () => arrow(lx, ly, dir, R * 0.055, '#ffffff')); else arrow(lx, ly, dir, R * 0.055, '#c9b48a');
    }
    x.beginPath(); x.arc(cx, cy, R * 0.3, 0, Math.PI * 2); x.fillStyle = '#0d0f15'; x.fill(); chromeRing(cx, cy, R * 0.3, R * 0.06); sun(cx, cy, R * 0.25);
    const kx = cx + Math.cos(-2.2) * R * 0.87, ky = cy + Math.sin(-2.2) * R * 0.87;
    x.beginPath(); x.arc(kx, ky, R * 0.11, 0, Math.PI * 2); const kg = x.createRadialGradient(kx - 5, ky - 5, 2, kx, ky, R * 0.11); kg.addColorStop(0, '#ff9a9a'); kg.addColorStop(1, '#8d0610'); x.fillStyle = kg; x.fill(); x.lineWidth = 4; x.strokeStyle = '#F4C430'; x.stroke();
  }
  // C · Sport: thick black rim, red stitching, yellow top marker, carbon spokes, green turn arrows
  function sport(cx, cy, R, turn) {
    glow('rgba(0,0,0,0.6)', 14, () => ring(cx, cy, R * 0.7, R, '#0b0c10'));
    const g = x.createRadialGradient(cx, cy - R * 0.35, R * 0.5, cx, cy, R); g.addColorStop(0, '#3b3f48'); g.addColorStop(1, '#0e1014');
    ring(cx, cy, R * 0.72, R - 4, g);
    x.save(); x.setLineDash([R * 0.04, R * 0.03]); x.lineWidth = 3; x.strokeStyle = '#E63946';
    x.beginPath(); x.arc(cx, cy, R * 0.93, 0, Math.PI * 2); x.stroke(); x.beginPath(); x.arc(cx, cy, R * 0.78, 0, Math.PI * 2); x.stroke(); x.restore();
    x.fillStyle = '#FCD116'; x.beginPath(); x.arc(cx, cy, R - 2, -Math.PI / 2 - 0.09, -Math.PI / 2 + 0.09); x.arc(cx, cy, R * 0.72, -Math.PI / 2 + 0.11, -Math.PI / 2 - 0.11, true); x.fill();
    for (const a of [0, Math.PI / 2 + 0.12, -Math.PI / 2 - 0.12]) spoke(cx, cy, R * 0.74, R * 0.17, a, '#4b505c', '#1b1e25');
    for (const dir of [-1, 1]) { const lx = cx + dir * R * 0.5, ly = cy + R * 0.02, lit = turn === dir; if (lit) glow('#3EE07A', 16, () => arrow(lx, ly, dir, R * 0.08, '#7CFF9E')); else arrow(lx, ly, dir, R * 0.08, 'rgba(255,255,255,0.75)'); }
    x.beginPath(); x.arc(cx, cy, R * 0.26, 0, Math.PI * 2); x.fillStyle = '#0d0f15'; x.fill(); x.lineWidth = R * 0.04; x.strokeStyle = '#E63946'; x.stroke(); sun(cx, cy, R * 0.21);
  }
  for (const [name, fn] of [['ui_wheel_pods', pods], ['ui_wheel_jeepney', jeepney], ['ui_wheel_sport', sport]])
    for (const [suf, turn] of [['', 0], ['_l', -1], ['_r', 1]]) {
      const c = document.createElement('canvas'); c.width = c.height = S; x = c.getContext('2d');
      fn(S / 2, S / 2, 236, turn); // same footprint as the Classic wheel (about 478 of 512 px)
      res[name + suf] = c.toDataURL('image/png');
    }
  return res;
});
for (const [name, url] of Object.entries(files)) { writeFileSync(join(out, name + '.png'), Buffer.from(url.split(',')[1], 'base64')); console.log('wrote', name); }
await browser.close();
