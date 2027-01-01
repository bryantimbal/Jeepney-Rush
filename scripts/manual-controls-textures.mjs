/**
 * Textures for the manual-transmission controls: the CLUTCH, BRAKE and GAS pedals (up and
 * pressed) and the engine lamp of the gauge cluster. Original artwork drawn with HTML canvas.
 *
 *   node scripts/manual-controls-textures.mjs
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
await page.setContent(`<html><head><style>
@font-face{font-family:'Nunito';font-weight:900;src:url(${font('nunito/files/nunito-latin-900-normal.woff2')})}
</style></head><body></body></html>`);
const files = await page.evaluate(async () => {
  await document.fonts.load('900 40px Nunito');
  const res = {};
  const cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
  const INK = '#10142a';

  // pedal: a rounded trapezoid (a little narrower at the top), glossy, with grip ridges, an icon and the label
  const pedal = (name, top, bottom, rim, icon, label, pressed) => {
    const W = 256, H = 336, [c, x] = cv(W, H);
    const shape = (inset) => {
      const t = 30 + inset, b = W - 12 - inset, l0 = 30 + inset, r0 = W - 30 - inset, l1 = 12 + inset, r1 = W - 12 - inset, y0 = 10 + inset, y1 = H - 14 - inset, R = 34 - inset * 0.5;
      x.beginPath(); x.moveTo(l0 + R, y0); x.lineTo(r0 - R, y0); x.quadraticCurveTo(r0, y0, r0 + 2, y0 + R);
      x.lineTo(r1, y1 - R); x.quadraticCurveTo(r1, y1, r1 - R, y1); x.lineTo(l1 + R, y1); x.quadraticCurveTo(l1, y1, l1, y1 - R);
      x.lineTo(l0 - 2, y0 + R); x.quadraticCurveTo(l0, y0, l0 + R, y0); x.closePath();
    };
    // drop shadow / base plate
    x.save(); x.translate(0, pressed ? 2 : 8); shape(0); x.fillStyle = 'rgba(0,0,0,0.55)'; x.fill(); x.restore();
    if (pressed) x.translate(0, 6);
    shape(0); x.fillStyle = INK; x.fill();
    shape(8); const g = x.createLinearGradient(0, 18, 0, H - 22); g.addColorStop(0, pressed ? bottom : top); g.addColorStop(1, bottom); x.fillStyle = g; x.fill();
    x.lineWidth = 5; x.strokeStyle = rim; x.stroke();
    // gloss
    x.save(); shape(8); x.clip(); const gl = x.createLinearGradient(0, 18, 0, 150); gl.addColorStop(0, pressed ? 'rgba(255,255,255,0.12)' : 'rgba(255,255,255,0.4)'); gl.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gl; x.fillRect(0, 0, W, 160); x.restore();
    // grip ridges
    for (let i = 0; i < 4; i++) {
      const y = 48 + i * 22, inset = 48 - i * 3;
      x.lineCap = 'round'; x.lineWidth = 9; x.strokeStyle = 'rgba(0,0,0,0.28)'; x.beginPath(); x.moveTo(inset, y + 2); x.lineTo(W - inset, y + 2); x.stroke();
      x.lineWidth = 6; x.strokeStyle = 'rgba(255,255,255,0.45)'; x.beginPath(); x.moveTo(inset, y); x.lineTo(W - inset, y); x.stroke();
    }
    // icon + label
    x.save(); x.translate(W / 2, 196); icon(x); x.restore();
    x.font = '900 40px Nunito'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineJoin = 'round';
    x.lineWidth = 8; x.strokeStyle = 'rgba(0,0,0,0.45)'; x.strokeText(label, W / 2, 272); x.fillStyle = '#ffffff'; x.fillText(label, W / 2, 272);
    res[name] = c.toDataURL('image/png');
  };
  const white = (x) => { x.fillStyle = '#ffffff'; x.strokeStyle = '#ffffff'; x.lineCap = 'round'; x.lineJoin = 'round'; x.shadowColor = 'rgba(0,0,0,0.4)'; x.shadowOffsetY = 3; x.shadowBlur = 4; };
  const clutchIcon = (x) => { // a foot pressing a pedal
    white(x); x.lineWidth = 10; x.beginPath(); x.moveTo(-34, 30); x.lineTo(30, 30); x.stroke();
    x.beginPath(); x.moveTo(-26, 18); x.quadraticCurveTo(-30, -4, -8, -8); x.lineTo(8, -26); x.lineTo(24, -26); x.lineTo(18, -2); x.quadraticCurveTo(30, 8, 30, 18); x.closePath(); x.fill();
    x.lineWidth = 8; x.beginPath(); x.moveTo(12, -30); x.lineTo(22, -44); x.stroke();
  };
  const brakeIcon = (x) => { // brake warning lamp: (!) in a ring
    white(x); x.lineWidth = 8; x.beginPath(); x.arc(0, 0, 30, 0, Math.PI * 2); x.stroke();
    x.beginPath(); x.arc(0, 0, 42, -2.3, -0.84); x.stroke(); x.beginPath(); x.arc(0, 0, 42, 0.84, 2.3); x.stroke();
    x.fillRect(-5, -20, 10, 26); x.beginPath(); x.arc(0, 15, 6, 0, Math.PI * 2); x.fill();
  };
  const gasIcon = (x) => { // chevrons up
    white(x); x.lineWidth = 13;
    for (const dy of [-14, 16]) { x.beginPath(); x.moveTo(-30, dy + 14); x.lineTo(0, dy - 14); x.lineTo(30, dy + 14); x.stroke(); }
  };
  for (const p of [false, true]) {
    const s = p ? '_down' : '';
    pedal('ui_pedal_clutch' + s, '#5AB6FF', '#1457C8', '#9CD5FF', clutchIcon, 'CLUTCH', p);
    pedal('ui_pedal_brake' + s, '#C9CFDA', '#6B7383', '#EEF1F6', brakeIcon, 'BRAKE', p);
    pedal('ui_pedal_gas' + s, '#6CF08E', '#109A3E', '#B4FFC6', gasIcon, 'GAS', p);
  }
  // engine lamp (white, tinted in the game: green = running, red = stalled)
  { const [c, x] = cv(128, 96); x.fillStyle = '#fff'; x.strokeStyle = '#fff'; x.lineJoin = 'round';
    x.beginPath(); x.moveTo(30, 30); x.lineTo(58, 30); x.lineTo(58, 22); x.lineTo(44, 22); x.lineTo(44, 14); x.lineTo(84, 14); x.lineTo(84, 22); x.lineTo(70, 22); x.lineTo(70, 30);
    x.lineTo(90, 30); x.lineTo(100, 42); x.lineTo(112, 42); x.lineTo(112, 34); x.lineTo(122, 34); x.lineTo(122, 72); x.lineTo(112, 72); x.lineTo(112, 62); x.lineTo(100, 62); x.lineTo(90, 80);
    x.lineTo(40, 80); x.lineTo(30, 70); x.lineTo(18, 70); x.lineTo(18, 80); x.lineTo(6, 80); x.lineTo(6, 40); x.lineTo(18, 40); x.lineTo(18, 50); x.lineTo(30, 50); x.closePath(); x.fill();
    res.ui_engine = c.toDataURL('image/png'); }
  return res;
});
for (const [name, url] of Object.entries(files)) { writeFileSync(join(out, name + '.png'), Buffer.from(url.split(',')[1], 'base64')); console.log('wrote', name); }
await browser.close();
