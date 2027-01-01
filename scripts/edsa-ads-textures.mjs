/**
 * EDSA digital billboards: Jeepney Rush ads and "ADVERTISE HERE" panels, original artwork.
 * The atlas is 4 boards (columns, 256 px) x 8 frames (rows, 96 px) = 1024 x 768. A digital board
 * (columns 0-2) shows frame f = row f; the game steps every board to the next frame together by
 * moving the texture down one row (SceneryCities.EdsaAdFrames, EDSA billboard tick), and each
 * column starts its ad list at a different point so the boards never all show the same ad.
 * Column 3 is a plain rented-space board that reads "ADVERTISE HERE" in every frame.
 *
 *   node scripts/edsa-ads-textures.mjs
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
@font-face{font-family:'Luckiest Guy';src:url(${font('luckiest-guy/files/luckiest-guy-latin-400-normal.woff2')})}
@font-face{font-family:'Nunito';font-weight:900;src:url(${font('nunito/files/nunito-latin-900-normal.woff2')})}
</style></head><body></body></html>`);
const png = await page.evaluate(async () => {
  await document.fonts.load('40px "Luckiest Guy"'); await document.fonts.load('900 20px Nunito');
  const D = '"Luckiest Guy", Impact, sans-serif', B = 'Nunito, Arial, sans-serif';
  const CW = 256, CH = 96, c = document.createElement('canvas'); c.width = CW * 4; c.height = CH * 8;
  const x = c.getContext('2d');
  const fit = (t, maxW, size, f) => { let s = size; do { x.font = f(s); if (x.measureText(t).width <= maxW) break; s -= 1; } while (s > 8); };
  const text = (t, cx, cy, maxW, size, fill, f, stroke) => {
    fit(t, maxW, size, f); x.textAlign = 'center'; x.textBaseline = 'middle';
    if (stroke) { x.lineJoin = 'round'; x.lineWidth = stroke[1]; x.strokeStyle = stroke[0]; x.strokeText(t, cx, cy); }
    x.fillStyle = fill; x.fillText(t, cx, cy);
  };
  const disp = (s) => `${s}px ${D}`, body = (s) => `900 ${s}px ${B}`;
  // a small jeepney silhouette (side view, facing right)
  const jeep = (ox, oy, s, col) => {
    x.save(); x.translate(ox, oy); x.scale(s, s);
    x.fillStyle = col; x.beginPath(); x.roundRect(0, 8, 70, 22, 4); x.fill();
    x.beginPath(); x.moveTo(70, 14); x.lineTo(86, 18); x.lineTo(88, 30); x.lineTo(70, 30); x.fill();
    x.fillStyle = '#ffffff'; x.fillRect(4, 0, 62, 5); x.fillStyle = '#1b2436'; for (let i = 0; i < 5; i++) x.fillRect(6 + i * 12, 12, 9, 7);
    x.fillStyle = '#111'; for (const wx of [16, 70]) { x.beginPath(); x.arc(wx, 31, 7, 0, 7); x.fill(); }
    x.fillStyle = '#c9ced6'; for (const wx of [16, 70]) { x.beginPath(); x.arc(wx, 31, 3, 0, 7); x.fill(); }
    x.restore();
  };
  const ads = [
    (ox, oy) => { // 0: the game itself
      const g = x.createLinearGradient(0, oy, 0, oy + CH); g.addColorStop(0, '#2b1a6b'); g.addColorStop(1, '#0f1a44'); x.fillStyle = g; x.fillRect(ox, oy, CW, CH);
      for (let i = 0; i < 9; i++) { x.fillStyle = ['#e63946', '#ffd166', '#1d4ed8', '#fff', '#06d6a0'][i % 5]; x.beginPath(); x.moveTo(ox + i * 29, oy); x.lineTo(ox + i * 29 + 26, oy); x.lineTo(ox + i * 29 + 13, oy + 10); x.fill(); }
      text('JEEPNEY RUSH', ox + 150, oy + 44, 190, 36, '#ffd166', disp, ['#7a1f1f', 5]);
      text('BIYAHE NA! LARO NA!', ox + 150, oy + 76, 180, 15, '#ffffff', body);
      jeep(ox + 8, oy + 38, 0.62, '#e63946');
    },
    (ox, oy) => { // 1: Pasada Fever
      x.fillStyle = '#ff7b00'; x.fillRect(ox, oy, CW, CH);
      for (let i = 0; i < 12; i++) { x.fillStyle = 'rgba(255,220,0,0.35)'; x.beginPath(); x.moveTo(ox + CW / 2, oy + CH / 2); x.arc(ox + CW / 2, oy + CH / 2, 200, i * 0.52, i * 0.52 + 0.26); x.fill(); }
      text('PASADA FEVER!', ox + CW / 2, oy + 40, 228, 38, '#ffffff', disp, ['#9d0208', 6]);
      text('PUNUIN ANG JEEP, DOBLE ANG KITA', ox + CW / 2, oy + 76, 228, 15, '#3d1f00', body);
    },
    (ox, oy) => { // 2: e-jeepneys
      const g = x.createLinearGradient(ox, 0, ox + CW, 0); g.addColorStop(0, '#06d6a0'); g.addColorStop(1, '#118ab2'); x.fillStyle = g; x.fillRect(ox, oy, CW, CH);
      text('BAGO! E-JEEPNEY', ox + 150, oy + 38, 190, 30, '#ffffff', disp, ['#073b4c', 5]);
      text('TAHIMIK • MATIPID • MALINIS', ox + 150, oy + 72, 190, 14, '#073b4c', body);
      jeep(ox + 10, oy + 36, 0.6, '#f1faee');
      x.fillStyle = '#ffd166'; x.beginPath(); x.moveTo(ox + 40, oy + 14); x.lineTo(ox + 30, oy + 32); x.lineTo(ox + 38, oy + 32); x.lineTo(ox + 32, oy + 46); x.lineTo(ox + 48, oy + 26); x.lineTo(ox + 40, oy + 26); x.fill();
    },
    (ox, oy) => { // 3: career
      x.fillStyle = '#1d3557'; x.fillRect(ox, oy, CW, CH);
      x.fillStyle = '#ffd166'; for (let i = 0; i < 3; i++) { const cx = ox + 30 + i * 24, cy = oy + 30; x.beginPath(); for (let k = 0; k < 10; k++) { const r = k % 2 ? 5 : 11, a = -Math.PI / 2 + k * Math.PI / 5; x.lineTo(cx + Math.cos(a) * r, cy + Math.sin(a) * r); } x.fill(); }
      text('CAREER MODE', ox + 170, oy + 32, 160, 28, '#ffd166', disp, ['#0b1a30', 4]);
      text('KUMITA NG BITUIN AT LISENSYA!', ox + CW / 2, oy + 72, 228, 15, '#ffffff', body);
    },
    null, // 4: ADVERTISE HERE (drawn below)
    (ox, oy) => { // 5: the stick shift
      x.fillStyle = '#2a2d36'; x.fillRect(ox, oy, CW, CH);
      x.strokeStyle = '#e9edf2'; x.lineWidth = 5; x.lineCap = 'round'; x.beginPath();
      for (const d of [0, 20, 40]) { x.moveTo(ox + 22 + d, oy + 24); x.lineTo(ox + 22 + d, oy + 70); } x.moveTo(ox + 22, oy + 47); x.lineTo(ox + 62, oy + 47); x.stroke();
      x.fillStyle = '#e63946'; x.beginPath(); x.arc(ox + 42, oy + 24, 8, 0, 7); x.fill();
      text('KAMBYO NA!', ox + 160, oy + 36, 170, 30, '#ffffff', disp, ['#000', 4]);
      text('MANUAL TRANSMISSION', ox + 160, oy + 70, 170, 15, '#ffd166', body);
    },
    (ox, oy) => { // 6: routes
      x.fillStyle = '#ffd166'; x.fillRect(ox, oy, CW, CH);
      x.fillStyle = '#e63946'; x.fillRect(ox, oy + CH - 16, CW, 16);
      text('LIBUTIN ANG PILIPINAS', ox + CW / 2, oy + 34, 232, 26, '#1d3557', disp);
      text('MAYNILA • BAGUIO • CEBU • DAVAO', ox + CW / 2, oy + 62, 232, 14, '#7a1f1f', body);
      text('LARO NA', ox + CW / 2, oy + CH - 8, 200, 12, '#ffffff', body);
    },
    (ox, oy) => { // 7: safe driving (a public-service board)
      x.fillStyle = '#f1faee'; x.fillRect(ox, oy, CW, CH);
      x.fillStyle = '#2a9d8f'; x.fillRect(ox, oy, 14, CH); x.fillRect(ox + CW - 14, oy, 14, CH);
      text('INGAT SA BIYAHE!', ox + CW / 2, oy + 38, 210, 30, '#2a9d8f', disp);
      text('HUMINTO SA TAMANG SAKAYAN', ox + CW / 2, oy + 72, 210, 14, '#1d3557', body);
    },
  ];
  const advertise = (ox, oy, digital) => {
    x.fillStyle = digital ? '#0b0b10' : '#ffffff'; x.fillRect(ox, oy, CW, CH);
    if (!digital) { x.fillStyle = '#e63946'; x.fillRect(ox, oy, CW, 10); x.fillRect(ox, oy + CH - 10, CW, 10); }
    text('ADVERTISE HERE', ox + CW / 2, oy + 42, 230, 36, digital ? '#ffd166' : '#1d3557', disp, digital ? ['#7a3b00', 4] : null);
    text(digital ? 'PRIME LED SPACE ON EDSA' : 'THIS SPACE FOR RENT', ox + CW / 2, oy + 74, 220, 15, digital ? '#ffffff' : '#e63946', body);
  };
  for (let col = 0; col < 4; col++) for (let f = 0; f < 8; f++) {
    const ox = col * CW, oy = f * CH;
    x.save(); x.beginPath(); x.rect(ox, oy, CW, CH); x.clip();
    if (col === 3) advertise(ox, oy, false);
    else { const i = (f + 3 * col) % 8; if (ads[i]) ads[i](ox, oy); else advertise(ox, oy, true); }
    // LED pixel grid on the digital boards
    if (col < 3) { x.fillStyle = 'rgba(0,0,0,0.13)'; for (let yy = oy; yy < oy + CH; yy += 3) x.fillRect(ox, yy, CW, 1); for (let xx = ox; xx < ox + CW; xx += 3) x.fillRect(xx, oy, 1, CH); }
    x.restore();
  }
  return c.toDataURL('image/png');
});
writeFileSync(join(out, 'edsa_ads.png'), Buffer.from(png.split(',')[1], 'base64'));
await browser.close();
console.log('edsa_ads.png');
