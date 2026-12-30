/**
 * Renders every texture the Unity project needs (road, facades, signs, jeepney
 * art, UI logo) with HTML canvas in headless Chromium and writes PNGs into
 * unity/JeepneyRush/Assets/JeepneyRush/Resources/Textures.
 *
 *   node scripts/unity-textures.mjs
 *
 * All artwork is original and generated from code.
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
@font-face{font-family:'Nunito';font-weight:800;src:url(${font('nunito/files/nunito-latin-800-normal.woff2')})}
</style></head><body><span style="font-family:'Luckiest Guy'">a</span><span style="font-family:Nunito;font-weight:900">a</span><span style="font-family:Nunito;font-weight:800">a</span></body></html>`);
await page.evaluate(async () => { await document.fonts.load('40px "Luckiest Guy"'); await document.fonts.load('900 20px Nunito'); await document.fonts.load('800 20px Nunito'); await document.fonts.ready; });

const textures = await page.evaluate(() => {
  const D = '"Luckiest Guy", Impact, sans-serif';
  const B = 'Nunito, Arial, sans-serif';
  const out = {};
  const cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };
  const noise = (ctx, w, h, n, a, light) => { for (let i = 0; i < n; i++) { const v = Math.floor(Math.random() * 60) + (light ? 170 : 20); ctx.fillStyle = `rgba(${v},${v},${v},${a * Math.random()})`; ctx.fillRect(Math.random() * w, Math.random() * h, 1 + Math.random() * 2, 1 + Math.random() * 2); } };
  const fit = (ctx, text, x, y, maxW, size, fontFn) => { let s = size; do { ctx.font = fontFn(s); if (ctx.measureText(text).width <= maxW) break; s -= 2; } while (s > 8); return s; };
  const outlined = (ctx, text, x, y, maxW, size, fill, stroke, lw, fontFn = (s) => `${s}px ${D}`) => {
    fit(ctx, text, x, y, maxW, size, fontFn); ctx.lineJoin = 'round'; ctx.lineWidth = lw; ctx.strokeStyle = stroke; ctx.strokeText(text, x, y); ctx.fillStyle = fill; ctx.fillText(text, x, y);
  };
  const star = (ctx, x, y, r, color) => { ctx.fillStyle = color; ctx.beginPath(); for (let i = 0; i < 10; i++) { const a = (i / 10) * Math.PI * 2 - Math.PI / 2; const rr = i % 2 ? r * 0.45 : r; ctx.lineTo(x + Math.cos(a) * rr, y + Math.sin(a) * rr); } ctx.fill(); };
  const sun = (ctx, x, y, r, color) => {
    ctx.fillStyle = color;
    ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI * 2); ctx.fill();
    for (let i = 0; i < 8; i++) { const a = (i / 8) * Math.PI * 2; ctx.save(); ctx.translate(x, y); ctx.rotate(a); ctx.beginPath(); ctx.moveTo(r * 1.15, -r * 0.18); ctx.lineTo(r * 2.1, 0); ctx.lineTo(r * 1.15, r * 0.18); ctx.fill(); ctx.beginPath(); ctx.moveTo(r * 1.15, -r * 0.42); ctx.lineTo(r * 1.75, -r * 0.3); ctx.lineTo(r * 1.15, -r * 0.2); ctx.fill(); ctx.beginPath(); ctx.moveTo(r * 1.15, r * 0.42); ctx.lineTo(r * 1.75, r * 0.3); ctx.lineTo(r * 1.15, r * 0.2); ctx.fill(); ctx.restore(); }
  };
  const flower = (ctx, x, y, r) => { ctx.fillStyle = '#fff'; for (let i = 0; i < 5; i++) { const a = i / 5 * Math.PI * 2; ctx.beginPath(); ctx.ellipse(x + Math.cos(a) * r * 0.6, y + Math.sin(a) * r * 0.6, r * 0.55, r * 0.3, a, 0, Math.PI * 2); ctx.fill(); } ctx.fillStyle = '#ffd23f'; ctx.beginPath(); ctx.arc(x, y, r * 0.3, 0, Math.PI * 2); ctx.fill(); };
  const gloss = (ctx, w, h) => { const g = ctx.createLinearGradient(0, 0, 0, h); g.addColorStop(0, 'rgba(255,255,255,0.22)'); g.addColorStop(0.35, 'rgba(255,255,255,0)'); g.addColorStop(1, 'rgba(0,0,0,0.18)'); ctx.fillStyle = g; ctx.fillRect(0, 0, w, h); };
  const save = (name, c) => (out[name] = c.toDataURL('image/png'));
  // a woven bayong (market bag) icon: the PABILI symbol, never used for SAKAYAN / PARA
  const bayong = (x, cx, cy, s) => {
    x.save(); x.translate(cx, cy); x.scale(s, s);
    x.lineWidth = 10; x.strokeStyle = '#1b1033';
    x.beginPath(); x.arc(-22, -40, 26, Math.PI, 0); x.stroke(); x.beginPath(); x.arc(22, -40, 26, Math.PI, 0); x.stroke();   // handles
    x.beginPath(); x.moveTo(-70, -40); x.lineTo(70, -40); x.lineTo(56, 60); x.lineTo(-56, 60); x.closePath();
    x.fillStyle = '#f4a261'; x.fill(); x.lineWidth = 8; x.stroke();
    x.save(); x.clip(); x.strokeStyle = '#c8742c'; x.lineWidth = 6;                                                 // weave
    for (let i = -90; i < 90; i += 18) { x.beginPath(); x.moveTo(i, -40); x.lineTo(i + 40, 60); x.stroke(); x.beginPath(); x.moveTo(i + 40, -40); x.lineTo(i, 60); x.stroke(); }
    x.restore();
    x.fillStyle = '#e63946'; x.fillRect(-64, -12, 128, 20); x.fillStyle = '#ffd166'; x.fillRect(-64, -6, 128, 6);        // a woven band
    x.restore();
  };

  // -------------------------------------------------- talyer customization: windshield banners, rear stickers, sign boards, mudflap print
  {
    const banner = (name, text, bg, fg, edge) => {
      const [c, x] = cv(512, 64);
      x.fillStyle = bg; x.fillRect(0, 0, 512, 64); x.fillStyle = edge; x.fillRect(0, 0, 512, 5); x.fillRect(0, 59, 512, 5);
      x.textAlign = 'center'; x.textBaseline = 'middle'; outlined(x, text, 256, 35, 480, 42, fg, edge, 5);
      save(name, c);
    };
    banner('cos_ws_godbless', 'GOD BLESS OUR TRIP', '#0B2545', '#FFFFFF', '#C8102E');
    banner('cos_ws_sakayna', 'SAKAY NA!', '#FCD116', '#C8102E', '#1B1033');
    banner('cos_ws_bahalana', 'BAHALA NA', '#1B1B1B', '#FCD116', '#C8102E');
    banner('cos_ws_hari', 'HARI NG KALSADA', '#7A5C00', '#FFE08A', '#1B1033');
    banner('cos_ws_pasada', 'PASADA PASS', '#0B2545', '#FCD116', '#1F3FBF');
    const sticker = (name, draw) => { const [c, x] = cv(256, 256); x.clearRect(0, 0, 256, 256); draw(x); gloss(x, 256, 256); save(name, c); };
    sticker('cos_rear_bayad', (x) => {
      x.fillStyle = '#FCD116'; x.beginPath(); x.roundRect(8, 8, 240, 240, 26); x.fill(); x.lineWidth = 10; x.strokeStyle = '#1B1033'; x.stroke();
      x.textAlign = 'center'; x.textBaseline = 'middle';
      outlined(x, 'BAYAD', 128, 70, 210, 64, '#C8102E', '#1B1033', 6); outlined(x, 'MUNA', 128, 128, 210, 50, '#1B1033', '#FCD116', 2); outlined(x, 'BAGO BABA', 128, 186, 220, 44, '#C8102E', '#1B1033', 5);
    });
    sticker('cos_rear_howsmy', (x) => {
      x.fillStyle = '#FFFFFF'; x.beginPath(); x.roundRect(8, 8, 240, 240, 26); x.fill(); x.lineWidth = 10; x.strokeStyle = '#0B2545'; x.stroke();
      x.textAlign = 'center'; x.textBaseline = 'middle';
      outlined(x, "HOW'S MY", 128, 62, 220, 44, '#0B2545', '#FFFFFF', 2); outlined(x, 'DRIVING?', 128, 116, 220, 50, '#C8102E', '#0B2545', 5);
      x.fillStyle = '#0B2545'; x.font = `900 30px ${B}`; x.fillText('TEXT: 0917-JEEP', 128, 186);
    });
    sticker('cos_rear_santonino', (x) => {
      x.fillStyle = '#7A0F1A'; x.beginPath(); x.ellipse(128, 128, 116, 122, 0, 0, Math.PI * 2); x.fill(); x.lineWidth = 9; x.strokeStyle = '#E0B23A'; x.stroke();
      x.fillStyle = '#E0B23A'; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2; x.beginPath(); x.moveTo(128, 70); x.lineTo(128 + Math.cos(a) * 52, 70 + Math.sin(a) * 52); x.lineTo(128 + Math.cos(a + 0.12) * 52, 70 + Math.sin(a + 0.12) * 52); x.fill(); }
      x.fillStyle = '#C68642'; x.beginPath(); x.arc(128, 72, 22, 0, Math.PI * 2); x.fill();                         // face
      x.fillStyle = '#E0B23A'; x.beginPath(); x.moveTo(108, 52); x.lineTo(114, 34); x.lineTo(122, 48); x.lineTo(128, 30); x.lineTo(134, 48); x.lineTo(142, 34); x.lineTo(148, 52); x.fill(); // crown
      x.fillStyle = '#C8102E'; x.beginPath(); x.moveTo(98, 100); x.lineTo(158, 100); x.lineTo(176, 214); x.lineTo(80, 214); x.fill(); // red robe
      x.fillStyle = '#E0B23A'; x.fillRect(88, 200, 80, 10); x.fillRect(124, 100, 8, 100);
      x.fillStyle = '#E0B23A'; x.beginPath(); x.arc(160, 132, 13, 0, Math.PI * 2); x.fill(); x.fillRect(157, 112, 6, 10); // globus cruciger
      x.fillStyle = '#FFFFFF'; x.font = `900 22px ${B}`; x.textAlign = 'center'; x.fillText('SANTO NIÑO', 128, 238);
    });
    sticker('cos_rear_araw', (x) => {
      x.fillStyle = '#FFFFFF'; x.beginPath(); x.arc(128, 128, 120, 0, Math.PI * 2); x.fill(); x.lineWidth = 8; x.strokeStyle = '#0038A8'; x.stroke();
      sun(x, 128, 128, 34, '#FCD116');
      star(x, 128, 34, 18, '#FCD116'); star(x, 48, 186, 18, '#FCD116'); star(x, 208, 186, 18, '#FCD116');
    });
    sticker('cos_rear_lisensyado', (x) => {
      x.fillStyle = '#18C06A'; x.beginPath(); x.roundRect(8, 40, 240, 176, 22); x.fill(); x.lineWidth = 10; x.strokeStyle = '#0B3D2E'; x.stroke();
      x.textAlign = 'center'; x.textBaseline = 'middle';
      outlined(x, 'LISENSYADO!', 128, 106, 220, 44, '#FFFFFF', '#0B3D2E', 6);
      x.fillStyle = '#0B3D2E'; x.font = `900 24px ${B}`; x.fillText('PROFESSIONAL DRIVER', 128, 160);
    });
    const routeSign = (name, a, b, bg, fg, edge) => {
      const [c, x] = cv(512, 128);
      x.fillStyle = bg; x.fillRect(0, 0, 512, 128); x.fillStyle = edge; x.fillRect(0, 0, 512, 10); x.fillRect(0, 118, 512, 10);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      if (b) { outlined(x, a, 256, 44, 470, 46, fg, edge, 6); outlined(x, b, 256, 92, 470, 46, fg, edge, 6); }
      else outlined(x, a, 256, 68, 470, 80, fg, edge, 8);
      save(name, c);
    };
    routeSign('cos_sign_quiapo', 'QUIAPO', 'CUBAO', '#FFFFFF', '#C8102E', '#0038A8');
    routeSign('cos_sign_baclaran', 'BACLARAN', 'DIVISORIA', '#FCD116', '#0B2545', '#C8102E');
    routeSign('cos_sign_monumento', 'MONUMENTO', 'LAWTON', '#FFFFFF', '#0B6E4F', '#C8102E');
    routeSign('cos_sign_cebu', 'COLON', 'IT PARK', '#0077B6', '#FFFFFF', '#FCD116');
    routeSign('cos_sign_baguio', 'BAGUIO', 'LA TRINIDAD', '#1F5C45', '#FFFFFF', '#E0B23A');
    routeSign('cos_sign_especial', 'SPECIAL TRIP', null, '#C8102E', '#FCD116', '#1B1033');
    // ---- Paskong Pasada (Christmas event) rewards
    const parol = (x, cx, cy, r, c1, c2) => {
      star(x, cx, cy, r, c1); star(x, cx, cy, r * 0.55, c2);
      x.fillStyle = '#FFFFFF'; x.beginPath(); x.arc(cx, cy, r * 0.14, 0, Math.PI * 2); x.fill();
      x.strokeStyle = c2; x.lineWidth = Math.max(2, r * 0.08); x.lineCap = 'round';
      for (const dx of [-0.3, 0, 0.3]) { x.beginPath(); x.moveTo(cx + dx * r, cy + r * 0.6); x.quadraticCurveTo(cx + dx * r + r * 0.1, cy + r * 1.1, cx + dx * r, cy + r * 1.5); x.stroke(); }
    };
    {
      const [c, x] = cv(512, 128);
      const g = x.createLinearGradient(0, 0, 0, 128); g.addColorStop(0, '#FFF3B0'); g.addColorStop(0.5, '#FFD23F'); g.addColorStop(1, '#B8860B');
      x.fillStyle = '#1B1033'; x.fillRect(0, 0, 512, 128); x.fillStyle = g; x.fillRect(6, 6, 500, 116);
      parol(x, 64, 52, 40, '#C8102E', '#FFFFFF'); parol(x, 448, 52, 40, '#1E7B45', '#FFFFFF');
      x.textAlign = 'center'; x.textBaseline = 'middle';
      outlined(x, 'GOLDEN PAROL', 256, 50, 300, 46, '#C8102E', '#1B1033', 6); outlined(x, 'SIMBANG GABI', 256, 96, 300, 30, '#1B1033', '#FFF3B0', 2);
      save('cos_sign_goldenparol', c);
    }
    sticker('cos_rear_belen', (x) => {
      // the Belen: Star of Bethlehem over the stable, Mary, Joseph and the Child (simple silhouettes)
      x.fillStyle = '#0B2545'; x.beginPath(); x.roundRect(8, 8, 240, 240, 26); x.fill(); x.lineWidth = 9; x.strokeStyle = '#FFD23F'; x.stroke();
      star(x, 128, 46, 22, '#FFD23F'); x.fillStyle = 'rgba(255,210,63,0.35)'; x.beginPath(); x.moveTo(128, 60); x.lineTo(90, 150); x.lineTo(166, 150); x.fill();
      x.fillStyle = '#6B4226'; x.beginPath(); x.moveTo(52, 132); x.lineTo(128, 86); x.lineTo(204, 132); x.lineTo(196, 140); x.lineTo(128, 98); x.lineTo(60, 140); x.fill();
      x.fillRect(62, 134, 10, 80); x.fillRect(184, 134, 10, 80);
      x.fillStyle = '#F4F1DE'; x.beginPath(); x.arc(98, 170, 12, 0, Math.PI * 2); x.fill(); x.beginPath(); x.arc(158, 166, 13, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#4D9DE0'; x.beginPath(); x.moveTo(84, 214); x.quadraticCurveTo(98, 176, 112, 214); x.fill();   // Mary
      x.fillStyle = '#8B5A2B'; x.beginPath(); x.moveTo(142, 214); x.quadraticCurveTo(158, 172, 174, 214); x.fill(); // Joseph
      x.fillStyle = '#C8A165'; x.fillRect(114, 198, 28, 14); x.fillStyle = '#F4F1DE'; x.beginPath(); x.arc(128, 196, 7, 0, Math.PI * 2); x.fill(); // manger + Child
      x.fillStyle = '#FFD23F'; x.font = `900 22px ${B}`; x.textAlign = 'center'; x.fillText('MALIGAYANG PASKO', 128, 238);
    });
    {
      const [c, x] = cv(128, 128);
      x.fillStyle = '#141414'; x.fillRect(0, 0, 128, 128);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillStyle = '#E63946'; x.beginPath(); x.moveTo(64, 60); x.bezierCurveTo(64, 46, 40, 40, 36, 56); x.bezierCurveTo(32, 72, 64, 84, 64, 96); x.bezierCurveTo(64, 84, 96, 72, 92, 56); x.bezierCurveTo(88, 40, 64, 46, 64, 60); x.fill();
      outlined(x, 'MAHAL', 64, 22, 116, 26, '#FFFFFF', '#141414', 2); outlined(x, 'KITA', 64, 112, 116, 24, '#FFFFFF', '#141414', 2);
      save('cos_mud_mahal', c);
    }
  }
  // -------------------------------------------------- jeepney: Pilipinas Classic
  {
    const [c, x] = cv(1024, 256);
    x.fillStyle = '#C8102E'; x.fillRect(0, 0, 1024, 256);
    // blue + white pinstripes at the top edge
    x.fillStyle = '#1F3FBF'; x.fillRect(0, 0, 1024, 18); x.fillStyle = '#fff'; x.fillRect(0, 18, 1024, 5);
    // sun with rays + three stars (flag motif)
    sun(x, 200, 128, 34, '#FCD116');
    star(x, 330, 70, 20, '#FCD116'); star(x, 380, 52, 20, '#FCD116'); star(x, 430, 70, 20, '#FCD116');
    // yellow sweep
    x.fillStyle = '#FCD116'; x.beginPath(); x.moveTo(0, 256); x.bezierCurveTo(300, 150, 600, 250, 1024, 175); x.lineTo(1024, 200); x.bezierCurveTo(600, 270, 300, 175, 0, 256); x.fill();
    x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'Pilipinas', 640, 120, 520, 120, '#ffffff', '#0B1E6B', 16);
    x.fillStyle = '#fff'; fit(x, 'LUZON  •  VISAYAS  •  MINDANAO', 640, 42, 520, 22, (s) => `800 ${s}px ${B}`); x.fillText('LUZON  •  VISAYAS  •  MINDANAO', 640, 42);
    for (let i = 0; i < 4; i++) flower(x, 880 + (i % 2) * 50, 60 + i * 30, 14);
    gloss(x, 1024, 256);
    save('jeepney_side_pilipinas', c);
  }
  {
    const [c, x] = cv(512, 416);
    x.fillStyle = '#C8102E'; x.fillRect(0, 0, 512, 416);
    x.fillStyle = '#1B1033'; x.fillRect(0, 0, 512, 70);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillStyle = '#FCD116'; fit(x, 'GOD BLESS OUR TRIP', 256, 38, 470, 44, (s) => `${s}px ${D}`); x.fillText('GOD BLESS OUR TRIP', 256, 38);
    // open doorway with benches inside
    x.fillStyle = '#140F1A'; x.fillRect(150, 80, 212, 336);
    x.fillStyle = '#8B1E2D'; x.fillRect(150, 250, 40, 166); x.fillRect(322, 250, 40, 166);
    x.fillStyle = '#ffe9a8'; x.fillRect(200, 84, 112, 6);
    sun(x, 75, 170, 26, '#FCD116'); sun(x, 437, 170, 26, '#FCD116');
    // plate
    x.fillStyle = '#fff'; x.fillRect(20, 300, 120, 44); x.strokeStyle = '#0A7B3E'; x.lineWidth = 4; x.strokeRect(20, 300, 120, 44);
    x.fillStyle = '#0A7B3E'; fit(x, 'PUJ 2026', 80, 323, 108, 28, (s) => `900 ${s}px ${B}`); x.fillText('PUJ 2026', 80, 323);
    x.fillStyle = '#FCD116'; x.fillRect(0, 380, 150, 10); x.fillRect(362, 380, 150, 10);
    gloss(x, 512, 416);
    save('jeepney_rear_pilipinas', c);
  }
  {
    const [c, x] = cv(512, 128);
    x.fillStyle = '#fff'; x.fillRect(0, 0, 512, 128);
    x.fillStyle = '#1F3FBF'; x.fillRect(0, 0, 512, 10); x.fillStyle = '#C8102E'; x.fillRect(0, 118, 512, 10);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'PILIPINAS', 256, 68, 470, 84, '#1F3FBF', '#C8102E', 8);
    save('jeepney_sign_pilipinas', c);
  }
  // -------------------------------------------------- jeepney: San Juan Express
  {
    const [c, x] = cv(1024, 256);
    x.fillStyle = '#8E2BD9'; x.fillRect(0, 0, 1024, 256);
    // sunburst from the front-lower corner (front is u=0 on the art)
    const cols = ['#FF8A1F', '#FFD23F', '#FFFFFF', '#FF5A36', '#FFB703'];
    for (let i = 0; i < 9; i++) { x.fillStyle = cols[i % cols.length]; x.beginPath(); x.moveTo(-40, 290); const a0 = -Math.PI / 2 + i * 0.13, a1 = a0 + 0.07; x.lineTo(-40 + Math.cos(a0) * 700, 290 + Math.sin(a0) * 700); x.lineTo(-40 + Math.cos(a1) * 700, 290 + Math.sin(a1) * 700); x.fill(); }
    x.fillStyle = '#8E2BD9'; x.fillRect(420, 0, 604, 256);
    x.fillStyle = '#25C98B'; x.fillRect(0, 196, 1024, 14); x.fillStyle = '#FFD23F'; x.fillRect(0, 214, 1024, 10); x.fillStyle = '#D62828'; x.fillRect(0, 228, 1024, 10);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'San Juan - San Fernando', 700, 100, 560, 70, '#ffffff', '#3C0F66', 10);
    star(x, 470, 60, 14, '#FFD23F'); star(x, 940, 60, 14, '#FFD23F');
    gloss(x, 1024, 256);
    save('jeepney_side_sanjuan', c);
  }
  {
    const [c, x] = cv(512, 416);
    x.fillStyle = '#8E2BD9'; x.fillRect(0, 0, 512, 416);
    x.fillStyle = '#3C0F66'; x.fillRect(0, 0, 512, 70);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillStyle = '#FFD23F'; fit(x, 'SALAMAT PO!', 256, 38, 470, 46, (s) => `${s}px ${D}`); x.fillText('SALAMAT PO!', 256, 38);
    x.fillStyle = '#140F1A'; x.fillRect(150, 80, 212, 336);
    x.fillStyle = '#8B1E2D'; x.fillRect(150, 250, 40, 166); x.fillRect(322, 250, 40, 166);
    x.fillStyle = '#25C98B'; x.fillRect(0, 360, 150, 12); x.fillRect(362, 360, 150, 12);
    x.fillStyle = '#FF8A1F'; x.fillRect(0, 376, 150, 10); x.fillRect(362, 376, 150, 10);
    x.fillStyle = '#fff'; x.fillRect(20, 300, 120, 44); x.strokeStyle = '#0A7B3E'; x.lineWidth = 4; x.strokeRect(20, 300, 120, 44);
    x.fillStyle = '#0A7B3E'; fit(x, 'SJ 1965', 80, 323, 108, 28, (s) => `900 ${s}px ${B}`); x.fillText('SJ 1965', 80, 323);
    gloss(x, 512, 416);
    save('jeepney_rear_sanjuan', c);
  }
  {
    const [c, x] = cv(512, 128);
    x.fillStyle = '#8E2BD9'; x.fillRect(0, 0, 512, 128);
    x.fillStyle = '#FFD23F'; x.fillRect(0, 96, 512, 10); x.fillStyle = '#25C98B'; x.fillRect(0, 106, 512, 8);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillStyle = '#fff'; fit(x, 'SAN JUAN - SAN FERNANDO', 256, 52, 480, 52, (s) => `${s}px ${D}`); x.fillText('SAN JUAN - SAN FERNANDO', 256, 52);
    save('jeepney_sign_sanjuan', c);
  }

  // -------------------------------------------------- road: 3 lanes x 3.2 m + shoulders = 11.2 m wide, 12 m per tile
  {
    const W = 512, H = 512, roadW = 11.2;
    const [c, x] = cv(W, H);
    x.fillStyle = '#45474e'; x.fillRect(0, 0, W, H);
    noise(x, W, H, 3500, 0.18); noise(x, W, H, 900, 0.08, true);
    for (let i = 0; i < 4; i++) { x.fillStyle = `rgba(20,20,24,${0.1 + Math.random() * 0.1})`; x.beginPath(); x.ellipse(Math.random() * W, Math.random() * H, 20 + Math.random() * 40, 30 + Math.random() * 60, Math.random(), 0, Math.PI * 2); x.fill(); }
    const px = (m) => W / 2 + (m / roadW) * W;
    for (const lx of [-3.2, 0, 3.2]) { x.fillStyle = 'rgba(25,25,30,0.2)'; x.fillRect(px(lx - 0.8) - 10, 0, 20, H); x.fillRect(px(lx + 0.8) - 10, 0, 20, H); }
    x.fillStyle = '#f2f2ee';
    for (const lx of [-1.6, 1.6]) for (let d = 0; d < 2; d++) x.fillRect(px(lx) - 5, d * H / 2 + H / 8, 10, H / 4);
    x.fillStyle = '#f5c518'; x.fillRect(px(-5.2) - 6, 0, 12, H); x.fillRect(px(5.2) - 6, 0, 12, H);
    save('road', c);
    // two-way roads (provincial, coastal): the left lane carries oncoming traffic, separated by a
    // solid double yellow line ("bawal mag-overtake" centre line)
    const [c2, x2] = cv(W, H);
    x2.drawImage(c, 0, 0);
    x2.fillStyle = '#45474e'; x2.fillRect(px(-1.6) - 8, 0, 16, H);
    x2.fillStyle = '#f5c518'; x2.fillRect(px(-1.6) - 14, 0, 9, H); x2.fillRect(px(-1.6) + 5, 0, 9, H);
    save('road_twoway', c2);
  }

  // -------------------------------------------------- Baguio: asphalt, a two-lane mountain city road (one lane each way,
  // 3.6 m lanes at x = -1.8 / +1.8): solid double yellow centre line (passing zones break the right-hand line with
  // patches of the same asphalt colour, #45474D, so the band around the centre is kept plain), white edge lines at
  // +-3.7 m, concrete gutters along the kerbs; 12 m per tile
  {
    const W = 512, H = 512, roadW = 11.2;
    const [c, x] = cv(W, H);
    const px = (m) => W / 2 + (m / roadW) * W;
    x.fillStyle = '#45474d'; x.fillRect(0, 0, W, H);
    noise(x, W, H, 5200, 0.14); noise(x, W, H, 1600, 0.08, true);
    for (let i = 0; i < 5; i++) { x.fillStyle = `rgba(20,20,24,${0.08 + Math.random() * 0.08})`; x.beginPath(); x.ellipse(px(Math.random() > 0.5 ? 1.8 : -1.8) + (Math.random() - 0.5) * 60, Math.random() * H, 14 + Math.random() * 26, 26 + Math.random() * 50, Math.random(), 0, Math.PI * 2); x.fill(); }
    for (const lx of [-1.8, 1.8]) for (const off of [-0.8, 0.8]) { x.fillStyle = 'rgba(25,25,30,0.18)'; x.fillRect(px(lx + off) - 10, 0, 20, H); }
    // a patched crack or two
    for (let i = 0; i < 3; i++) { let cx = px((Math.random() - 0.5) * 6), cy = Math.random() * H; x.beginPath(); x.moveTo(cx, cy); for (let k = 0; k < 6; k++) { cx += (Math.random() - 0.5) * 26; cy += Math.random() * 16; x.lineTo(cx, cy); } x.strokeStyle = 'rgba(22,22,26,0.55)'; x.lineWidth = 2; x.stroke(); }
    // plain band around the centre line (passing-zone patches must match it)
    x.fillStyle = '#45474d'; x.fillRect(px(-0.6), 0, px(0.6) - px(-0.6), H);
    // concrete gutters
    x.fillStyle = '#9d9a92'; x.fillRect(0, 0, px(-5.0), H); x.fillRect(px(5.0), 0, W - px(5.0), H);
    x.fillStyle = 'rgba(60,58,54,0.5)'; for (let r = 0; r < 6; r++) { x.fillRect(0, r * H / 6, px(-5.0), 2); x.fillRect(px(5.0), r * H / 6, W - px(5.0), 2); }
    noise(x, px(-5.0), H, 300, 0.15);
    // paint
    x.fillStyle = '#f5c518'; x.fillRect(px(-0.16) - 4, 0, 8, H); x.fillRect(px(0.16) - 4, 0, 8, H);
    x.fillStyle = '#f2f2ee'; x.fillRect(px(-3.7) - 5, 0, 10, H); x.fillRect(px(3.7) - 5, 0, 10, H);
    save('road_baguio', c);
  }
  // -------------------------------------------------- provincial highway (Provincial Road, Bicol): asphalt, two lanes, one each
  // way (3.6 m lanes at x = -1.8 / +1.8): double yellow centre line, white edge lines at +-3.7 m, worn asphalt shoulders
  // with a yellow outer line; 12 m per tile
  {
    const W = 512, H = 512, roadW = 11.2;
    const [c, x] = cv(W, H);
    const px = (m) => W / 2 + (m / roadW) * W;
    x.fillStyle = '#47494f'; x.fillRect(0, 0, W, H);
    noise(x, W, H, 5000, 0.15); noise(x, W, H, 1500, 0.08, true);
    for (const lx of [-1.8, 1.8]) for (const off of [-0.8, 0.8]) { x.fillStyle = 'rgba(25,25,30,0.18)'; x.fillRect(px(lx + off) - 10, 0, 20, H); }
    for (let i = 0; i < 5; i++) { x.fillStyle = `rgba(20,20,24,${0.08 + Math.random() * 0.08})`; x.beginPath(); x.ellipse(px(Math.random() > 0.5 ? 1.8 : -1.8) + (Math.random() - 0.5) * 60, Math.random() * H, 14 + Math.random() * 26, 26 + Math.random() * 50, Math.random(), 0, Math.PI * 2); x.fill(); }
    // shoulders: older, lighter asphalt
    x.fillStyle = 'rgba(150,146,136,0.28)'; x.fillRect(0, 0, px(-3.85), H); x.fillRect(px(3.85), 0, W - px(3.85), H);
    noise(x, px(-3.85), H, 400, 0.12);
    for (let i = 0; i < 3; i++) { let cx = px((Math.random() - 0.5) * 6), cy = Math.random() * H; x.beginPath(); x.moveTo(cx, cy); for (let k = 0; k < 6; k++) { cx += (Math.random() - 0.5) * 26; cy += Math.random() * 16; x.lineTo(cx, cy); } x.strokeStyle = 'rgba(22,22,26,0.55)'; x.lineWidth = 2; x.stroke(); }
    x.fillStyle = '#f5c518'; x.fillRect(px(-0.16) - 4, 0, 8, H); x.fillRect(px(0.16) - 4, 0, 8, H);
    x.fillStyle = '#f2f2ee'; x.fillRect(px(-3.7) - 5, 0, 10, H); x.fillRect(px(3.7) - 5, 0, 10, H);
    x.fillStyle = '#e0b21a'; x.fillRect(px(-5.3) - 4, 0, 8, H); x.fillRect(px(5.3) - 4, 0, 8, H);
    save('road_highway', c);
  }
  // -------------------------------------------------- Sa Aming Nayon: unpaved farm-to-market road, packed earth and gravel, no paint.
  // Two lanes one each way (x = -1.8 / +1.8): two worn wheel ruts per lane, grass on the crown and the edges, loose stones; 12 m per tile
  {
    const W = 512, H = 512, roadW = 11.2;
    const [c, x] = cv(W, H);
    const px = (m) => W / 2 + (m / roadW) * W;
    x.fillStyle = '#a2815a'; x.fillRect(0, 0, W, H);
    for (let i = 0; i < 9000; i++) { const v = Math.random(); x.fillStyle = `rgba(${120 + v * 80},${95 + v * 60},${62 + v * 42},0.75)`; const s = 1 + Math.random() * 3.5; x.fillRect(Math.random() * W, Math.random() * H, s, s); }
    // wheel ruts: darker, smoother bands where the tyres run
    for (const lx of [-1.8, 1.8]) for (const off of [-0.8, 0.8]) {
      const cxr = px(lx + off), g = x.createLinearGradient(cxr - 16, 0, cxr + 16, 0);
      g.addColorStop(0, 'rgba(112,84,54,0)'); g.addColorStop(0.5, 'rgba(112,84,54,0.7)'); g.addColorStop(1, 'rgba(112,84,54,0)'); x.fillStyle = g; x.fillRect(cxr - 16, 0, 32, H);
    }
    // gravel and stones (wrap-safe: kept away from the top and bottom edges)
    for (let i = 0; i < 260; i++) { const r = 1.5 + Math.random() * Math.random() * 7, sx = px((Math.random() - 0.5) * 9.6), sy = 10 + Math.random() * (H - 20), v = Math.random();
      x.fillStyle = `rgb(${130 + v * 60},${124 + v * 56},${114 + v * 50})`; x.beginPath(); x.ellipse(sx, sy, r, r * 0.75, Math.random() * 3, 0, Math.PI * 2); x.fill();
      x.fillStyle = 'rgba(60,45,30,0.35)'; x.beginPath(); x.ellipse(sx + r * 0.3, sy + r * 0.4, r, r * 0.5, 0, 0, Math.PI * 2); x.fill(); }
    // potholes ("lubak") with a little water
    for (let i = 0; i < 4; i++) { const hx = px((Math.random() - 0.5) * 6.4), hy = 40 + Math.random() * (H - 80); x.fillStyle = 'rgba(78,58,38,0.8)'; x.beginPath(); x.ellipse(hx, hy, 12 + Math.random() * 10, 7 + Math.random() * 6, Math.random(), 0, Math.PI * 2); x.fill(); x.fillStyle = 'rgba(120,130,125,0.45)'; x.beginPath(); x.ellipse(hx - 2, hy - 1, 6, 3, 0, 0, Math.PI * 2); x.fill(); }
    // grass on the crown between the lanes and along both edges
    const tuft = (cx0, spread, n) => { for (let i = 0; i < n; i++) { const v = Math.random(); x.fillStyle = `rgba(${78 + v * 50},${120 + v * 50},${44 + v * 26},0.8)`; x.fillRect(cx0 + (Math.random() - 0.5) * spread, Math.random() * H, 2 + Math.random() * 3, 5 + Math.random() * 12); } };
    tuft(px(0), 22, 260); tuft(px(-4.9), 70, 900); tuft(px(4.9), 70, 900);
    x.fillStyle = 'rgba(86,120,52,0.5)'; x.fillRect(0, 0, px(-5.0), H); x.fillRect(px(5.0), 0, W - px(5.0), H);
    save('road_nayon', c);
  }
  // -------------------------------------------------- Sa Aming Nayon: running water (the river, and the film over the spillway slab).
  // Seamless both ways; scrolled sideways in the game (u = across the road) so the water visibly runs downstream.
  {
    const flow = (key, base, deep, streak, foam) => {
      const W = 256, H = 256; const [c, x] = cv(W, H);
      x.fillStyle = base; x.fillRect(0, 0, W, H);
      const wrap = (f) => { for (const ox of [-W, 0, W]) for (const oy of [-H, 0, H]) f(ox, oy); };
      for (let i = 0; i < 60; i++) { const cx = Math.random() * W, cy = Math.random() * H, rw = 20 + Math.random() * 60, rh = 6 + Math.random() * 14;
        wrap((ox, oy) => { x.fillStyle = deep; x.beginPath(); x.ellipse(cx + ox, cy + oy, rw, rh, 0, 0, Math.PI * 2); x.fill(); }); }
      // streaks along the flow (x): long thin ripples, a few bright crests
      for (let i = 0; i < 70; i++) { const cx = Math.random() * W, cy = Math.random() * H, len = 18 + Math.random() * 60, th = 1 + Math.random() * 2.2, a = 0.25 + Math.random() * 0.45;
        wrap((ox, oy) => { x.strokeStyle = streak.replace('A', a.toFixed(2)); x.lineWidth = th; x.beginPath(); x.moveTo(cx + ox, cy + oy); x.quadraticCurveTo(cx + ox + len / 2, cy + oy + (Math.random() - 0.5) * 6, cx + ox + len, cy + oy); x.stroke(); }); }
      for (let i = 0; i < 26; i++) { const cx = Math.random() * W, cy = Math.random() * H, len = 6 + Math.random() * 18;
        wrap((ox, oy) => { x.strokeStyle = foam; x.lineWidth = 2.5; x.beginPath(); x.moveTo(cx + ox, cy + oy); x.lineTo(cx + ox + len, cy + oy + 1); x.stroke(); }); }
      save(key, c);
    };
    flow('river_flow', '#3f7f7a', 'rgba(36,92,88,0.35)', 'rgba(190,230,224,A)', 'rgba(250,255,255,0.8)');
    flow('spillway_flow', '#8fbab3', 'rgba(150,140,120,0.25)', 'rgba(235,250,248,A)', 'rgba(255,255,255,0.9)');
  }
  // -------------------------------------------------- TALYER liveries: airbrushed artwork for both side panels (1024 × 256,
  // the front of the jeepney is on the left). The top band (y ≈ 15–75) stays calm: the operator's name is painted there.
  {
    const liv = (key, draw) => { const [c, x] = cv(1024, 256); draw(x); gloss(x, 1024, 256); save('liv_' + key, c); };
    const band = (x, y, h, col) => { x.fillStyle = col; x.fillRect(0, y, 1024, h); };
    liv('sunburst', (x) => {
      x.fillStyle = '#FFF3D6'; x.fillRect(0, 0, 1024, 256);
      const cols = ['#E63946', '#F77F00', '#FCBF49', '#C8102E', '#FFB703'];
      for (let i = 0; i < 16; i++) { x.fillStyle = cols[i % cols.length]; x.beginPath(); x.moveTo(512, 300); const a0 = Math.PI + i * (Math.PI / 16), a1 = a0 + Math.PI / 32; x.lineTo(512 + Math.cos(a0) * 900, 300 + Math.sin(a0) * 900); x.lineTo(512 + Math.cos(a1) * 900, 300 + Math.sin(a1) * 900); x.fill(); }
      x.fillStyle = 'rgba(255,243,214,0.9)'; x.fillRect(0, 0, 1024, 82);
      sun(x, 512, 236, 60, '#FCD116');
      band(x, 82, 8, '#7B1E3A'); band(x, 226, 10, '#7B1E3A'); band(x, 240, 6, '#FCD116');
    });
    liv('alon', (x) => {
      const g = x.createLinearGradient(0, 0, 0, 256); g.addColorStop(0, '#E8F7FA'); g.addColorStop(0.35, '#7FD1E6'); g.addColorStop(1, '#0B4F6C'); x.fillStyle = g; x.fillRect(0, 0, 1024, 256);
      for (let k = 0; k < 5; k++) { const y0 = 110 + k * 30; x.fillStyle = ['#2EC4B6', '#118AB2', '#0B6E99', '#08506F', '#063A52'][k]; x.beginPath(); x.moveTo(0, 256); for (let px = 0; px <= 1024; px += 16) x.lineTo(px, y0 + Math.sin(px / 70 + k * 1.3) * 12); x.lineTo(1024, 256); x.fill();
        x.strokeStyle = 'rgba(255,255,255,0.8)'; x.lineWidth = 4; x.beginPath(); for (let px = 0; px <= 1024; px += 16) x.lineTo(px, y0 + Math.sin(px / 70 + k * 1.3) * 12); x.stroke(); }
      for (const [cx, cy] of [[140, 90], [880, 96]]) { x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(cx - 30, cy); x.quadraticCurveTo(cx, cy - 28, cx + 30, cy); x.quadraticCurveTo(cx, cy - 12, cx - 30, cy); x.fill(); } // gulls
    });
    liv('bulaklak', (x) => {
      x.fillStyle = '#FFF0F5'; x.fillRect(0, 0, 1024, 256);
      // a garland of gumamela (hibiscus) and sampaguita along the lower body, leaves between
      x.strokeStyle = '#2D6A4F'; x.lineWidth = 8; x.beginPath(); for (let px = -20; px <= 1044; px += 10) x.lineTo(px, 170 + Math.sin(px / 60) * 26); x.stroke();
      for (let k = 0; k < 18; k++) { const px = k * 60 + 10, py = 170 + Math.sin(px / 60) * 26;
        x.fillStyle = '#3F8F4A'; x.beginPath(); x.ellipse(px + 22, py - 18, 20, 9, -0.6, 0, Math.PI * 2); x.fill();
        if (k % 2 === 0) { x.fillStyle = k % 4 === 0 ? '#E63946' : '#FF6FA0'; for (let i = 0; i < 5; i++) { const a = i / 5 * Math.PI * 2; x.beginPath(); x.ellipse(px + Math.cos(a) * 16, py + Math.sin(a) * 16, 17, 11, a, 0, Math.PI * 2); x.fill(); } x.fillStyle = '#FFD23F'; x.fillRect(px - 2, py - 22, 4, 22); }
        else flower(x, px, py, 22); }
      band(x, 228, 10, '#B5179E'); band(x, 242, 6, '#2D6A4F');
    });
    liv('apoy', (x) => {
      x.fillStyle = '#121214'; x.fillRect(0, 0, 1024, 256);
      // flames licking back from the front (left), yellow core to red tips
      for (const [col, sc] of [['#C1121F', 1], ['#F77F00', 0.78], ['#FFD23F', 0.55]]) {
        x.fillStyle = col; x.beginPath(); x.moveTo(0, 250 - 200 * sc);
        for (let k = 0; k < 7; k++) { const tx = 120 + k * 120 * sc + 60, ty = 150 + (k % 2) * 40 - 60 * sc; x.quadraticCurveTo(tx - 50, 250 - 160 * sc, tx + 40 * sc + 70, ty); x.quadraticCurveTo(tx, 230 - 60 * sc, tx + 10, 240); }
        x.lineTo(0, 256); x.fill(); }
      x.strokeStyle = '#E6EBF2'; x.lineWidth = 3; x.beginPath(); x.moveTo(0, 92); x.lineTo(1024, 92); x.stroke();
      band(x, 236, 8, '#C9CED6');
    });
    liv('pinoy', (x) => {
      x.fillStyle = '#FFFFFF'; x.fillRect(0, 0, 1024, 256);
      x.fillStyle = '#0038A8'; x.beginPath(); x.moveTo(0, 96); x.bezierCurveTo(300, 60, 650, 150, 1024, 100); x.lineTo(1024, 170); x.bezierCurveTo(650, 220, 300, 130, 0, 166); x.fill();
      x.fillStyle = '#CE1126'; x.beginPath(); x.moveTo(0, 166); x.bezierCurveTo(300, 130, 650, 220, 1024, 170); x.lineTo(1024, 256); x.lineTo(0, 256); x.fill();
      x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(0, 80); x.lineTo(250, 168); x.lineTo(0, 256); x.fill();
      sun(x, 86, 168, 30, '#FCD116'); star(x, 22, 102, 13, '#FCD116'); star(x, 22, 236, 13, '#FCD116'); star(x, 214, 168, 13, '#FCD116');
      for (let k = 0; k < 8; k++) star(x, 380 + k * 80, 196 + Math.sin(k) * 10, 9, '#FCD116');
    });
    liv('kabayo', (x) => {
      const g = x.createLinearGradient(0, 0, 0, 256); g.addColorStop(0, '#1B263B'); g.addColorStop(1, '#0D1B2A'); x.fillStyle = g; x.fillRect(0, 0, 1024, 256);
      // galloping chrome horses (the classic hood horses, painted big) between chrome speed lines
      const horse = (cx, cy, s) => { x.save(); x.translate(cx, cy); x.scale(s, s); const cg = x.createLinearGradient(0, -60, 0, 60); cg.addColorStop(0, '#FFFFFF'); cg.addColorStop(0.5, '#AEB8C4'); cg.addColorStop(1, '#E6EBF2'); x.fillStyle = cg;
        x.beginPath(); x.moveTo(-70, 0); x.quadraticCurveTo(-60, -30, -20, -28); x.lineTo(20, -30); x.quadraticCurveTo(40, -60, 70, -64); x.lineTo(84, -54); x.lineTo(62, -40); x.quadraticCurveTo(56, -20, 50, -6); x.lineTo(76, 30); x.lineTo(64, 34); x.lineTo(36, 4); x.lineTo(-10, 6); x.lineTo(-40, 40); x.lineTo(-52, 36); x.lineTo(-34, 4); x.quadraticCurveTo(-70, 20, -92, 8); x.quadraticCurveTo(-80, 4, -70, 0); x.fill(); x.restore(); };
      x.strokeStyle = '#C9CED6'; x.lineWidth = 4; for (let k = 0; k < 4; k++) { x.beginPath(); x.moveTo(0, 196 + k * 12); x.lineTo(1024, 186 + k * 12); x.stroke(); }
      horse(260, 150, 1.0); horse(520, 150, 1.05); horse(780, 150, 1.0);
      band(x, 90, 4, '#C9A227');
    });
    liv('karera', (x) => {
      x.fillStyle = '#F4F4F0'; x.fillRect(0, 0, 1024, 256);
      x.fillStyle = '#E63946'; x.beginPath(); x.moveTo(0, 230); x.lineTo(1024, 100); x.lineTo(1024, 160); x.lineTo(0, 256); x.fill();
      x.fillStyle = '#1D3557'; x.beginPath(); x.moveTo(0, 190); x.lineTo(1024, 80); x.lineTo(1024, 96); x.lineTo(0, 210); x.fill();
      for (let k = 0; k < 64; k++) { x.fillStyle = (k + (k >> 4)) % 2 ? '#111111' : '#FFFFFF'; x.fillRect(16 + (k % 16) * 20, 100 + (k >> 4) * 20, 20, 20); }
      x.fillStyle = '#111111'; x.beginPath(); x.arc(860, 170, 46, 0, Math.PI * 2); x.fill(); x.fillStyle = '#FFFFFF'; x.beginPath(); x.arc(860, 170, 38, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#111111'; x.font = `900 46px ${B}`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('77', 860, 172);
    });
    liv('mural', (x) => {
      // a Sarao-style painted landscape in a scroll frame: sunset, Mayon, rice terraces, a nipa hut and a carabao
      const sky = x.createLinearGradient(0, 0, 0, 200); sky.addColorStop(0, '#FFB4A2'); sky.addColorStop(0.5, '#FFD6A5'); sky.addColorStop(1, '#FDFFB6'); x.fillStyle = sky; x.fillRect(0, 0, 1024, 256);
      x.fillStyle = '#FF7B54'; x.beginPath(); x.arc(760, 120, 44, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#6C757D'; x.beginPath(); x.moveTo(380, 190); x.lineTo(540, 70); x.quadraticCurveTo(550, 64, 560, 70); x.lineTo(720, 190); x.fill(); // Mayon
      x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(520, 86); x.lineTo(540, 70); x.quadraticCurveTo(550, 64, 560, 70); x.lineTo(580, 86); x.lineTo(565, 82); x.lineTo(550, 90); x.lineTo(535, 82); x.fill();
      for (let k = 0; k < 6; k++) { x.fillStyle = k % 2 ? '#52B788' : '#74C69D'; x.beginPath(); x.moveTo(0, 150 + k * 18); for (let px = 0; px <= 1024; px += 32) x.lineTo(px, 150 + k * 18 + Math.sin(px / 120 + k) * 10); x.lineTo(1024, 256); x.lineTo(0, 256); x.fill(); }
      x.fillStyle = '#8B5A2B'; x.fillRect(170, 150, 60, 36); x.fillStyle = '#C9A66B'; x.beginPath(); x.moveTo(160, 152); x.lineTo(200, 118); x.lineTo(240, 152); x.fill(); // nipa hut
      x.fillStyle = '#4A4A4F'; x.beginPath(); x.ellipse(330, 196, 30, 14, 0, 0, Math.PI * 2); x.fill(); x.fillRect(352, 180, 18, 14); x.fillRect(310, 204, 6, 14); x.fillRect(344, 204, 6, 14); // carabao
      x.strokeStyle = '#7A4E2D'; x.lineWidth = 14; x.strokeRect(7, 7, 1010, 242); x.strokeStyle = '#C9A227'; x.lineWidth = 4; x.strokeRect(16, 16, 992, 224);
    });
    liv('ginto', (x) => {
      x.fillStyle = '#1A1A1A'; x.fillRect(0, 0, 1024, 256);
      const gg = x.createLinearGradient(0, 0, 0, 256); gg.addColorStop(0, '#FFF3B0'); gg.addColorStop(0.5, '#FFD700'); gg.addColorStop(1, '#B8860B');
      x.strokeStyle = gg; x.lineWidth = 5;
      for (let k = 0; k < 14; k++) { const cx = 40 + k * 73; x.beginPath(); x.arc(cx, 170, 26, Math.PI, 0); x.stroke(); x.beginPath(); x.arc(cx, 170, 12, 0, Math.PI); x.stroke(); } // scrollwork
      x.lineWidth = 6; x.strokeRect(10, 100, 1004, 140); x.lineWidth = 2; x.strokeRect(20, 108, 984, 124);
      for (const cx of [140, 512, 884]) { x.fillStyle = gg; x.beginPath(); for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2, r = i % 2 ? 14 : 34; x.lineTo(cx + Math.cos(a) * r, 170 + Math.sin(a) * r); } x.fill(); }
      x.fillStyle = gg; x.fillRect(0, 88, 1024, 5);
    });
  }
  // -------------------------------------------------- Intramuros: cobblestone, two lanes the same way (3.6 m lanes at x = -1.8 / +1.8),
  // a dashed white centre line, worn granite setts, stone gutters; 12 m per tile
  {
    const W = 512, H = 512, roadW = 11.2;
    const [c, x] = cv(W, H);
    const px = (m) => W / 2 + (m / roadW) * W;
    x.fillStyle = '#6d655c'; x.fillRect(0, 0, W, H);
    const sw = 22, sh = 15;
    for (let row = 0, y = 0; y < H; row++, y += sh) {
      for (let xx = (row % 2) * -sw / 2; xx < W; xx += sw) {
        const v = 92 + Math.floor(Math.random() * 46), t = Math.floor(Math.random() * 10);
        x.fillStyle = `rgb(${v + t},${v - 4 + t},${v - 12})`;
        x.beginPath(); x.roundRect(xx + 1.5, y + 1.5, sw - 3, sh - 3, 4); x.fill();
        x.fillStyle = 'rgba(255,255,255,0.08)'; x.fillRect(xx + 3, y + 2.5, sw - 8, 2);
      }
    }
    noise(x, W, H, 2600, 0.1);
    for (const lx of [-1.8, 1.8]) for (const off of [-0.8, 0.8]) { x.fillStyle = 'rgba(30,26,22,0.14)'; x.fillRect(px(lx + off) - 12, 0, 24, H); } // worn wheel tracks
    x.fillStyle = '#8d877c'; x.fillRect(0, 0, px(-5.0), H); x.fillRect(px(5.0), 0, W - px(5.0), H); // stone gutters
    x.fillStyle = 'rgba(50,46,40,0.55)'; for (let r = 0; r < 8; r++) { x.fillRect(0, r * H / 8, px(-5.0), 2); x.fillRect(px(5.0), r * H / 8, W - px(5.0), 2); }
    x.fillStyle = 'rgba(240,238,230,0.85)'; for (let k = 0; k < 4; k++) x.fillRect(px(0) - 5, k * H / 4 + 10, 10, H / 8);  // dashed centre (same direction)
    x.fillStyle = 'rgba(240,238,230,0.75)'; x.fillRect(px(-3.7) - 4, 0, 8, H); x.fillRect(px(3.7) - 4, 0, 8, H);
    save('road_cobble', c);
    // plain concrete kerb (Baguio)
    const [k, kx] = cv(256, 32);
    kx.fillStyle = '#b4b0a6'; kx.fillRect(0, 0, 256, 32); noise(kx, 256, 32, 400, 0.22);
    kx.fillStyle = 'rgba(70,66,60,0.6)'; for (let i = 0; i < 4; i++) kx.fillRect(i * 64, 0, 2, 32);
    save('curb_concrete', k);
  }

  // -------------------------------------------------- mountain highway: concrete slabs (Halsema style), a true two-lane road
  // (one lane each way, 3.6 m lanes at x = -1.8 / +1.8), double yellow centre line, white edge lines
  // at +-3.7 m and wide paved shoulders out to the tile edge; 12 m per tile
  {
    const W = 512, H = 512, roadW = 11.2;
    const [c, x] = cv(W, H);
    const px = (m) => W / 2 + (m / roadW) * W;
    x.fillStyle = '#a3a29c'; x.fillRect(0, 0, W, H);
    // each slab (one lane or shoulder wide, 4 m long) is poured separately: slightly different shade
    const edges = [-5.6, -3.7, 0, 3.7, 5.6];
    for (let i = 0; i < 4; i++) for (let r = 0; r < 3; r++) { const sh = i === 0 || i === 3; const g = (sh ? 140 : 150) + Math.random() * 22 | 0; x.fillStyle = `rgba(${g},${g - 2},${g - 8},0.55)`; x.fillRect(px(edges[i]), r * H / 3, px(edges[i + 1]) - px(edges[i]), H / 3); }
    noise(x, W, H, 4200, 0.16); noise(x, W, H, 1400, 0.1, true);
    // oil and tyre grime down the middle of each lane
    for (const lx of [-1.8, 1.8]) for (const off of [-0.8, 0.8]) { x.fillStyle = 'rgba(60,58,55,0.13)'; x.fillRect(px(lx + off) - 12, 0, 24, H); }
    // joints: transverse every 4 m, longitudinal at the centre and along the shoulders
    x.fillStyle = 'rgba(55,52,48,0.75)';
    for (let r = 0; r < 3; r++) x.fillRect(0, r * H / 3, W, 3);
    for (const lx of [-3.7, 3.7]) x.fillRect(px(lx) - 1, 0, 2, H);
    // hairline cracks
    for (let i = 0; i < 6; i++) { let cx = Math.random() * W, cy = Math.random() * H; x.beginPath(); x.moveTo(cx, cy); for (let k = 0; k < 6; k++) { cx += (Math.random() - 0.5) * 30; cy += Math.random() * 18; x.lineTo(cx, cy); } x.strokeStyle = 'rgba(50,46,42,0.45)'; x.lineWidth = 1.5; x.stroke(); }
    // dried mud and gravel washed onto the shoulders
    for (const side of [-1, 1]) for (let i = 0; i < 220; i++) { x.fillStyle = `rgba(${95 + Math.random() * 30 | 0},${70 + Math.random() * 20 | 0},45,${0.25 + Math.random() * 0.2})`; x.fillRect(px(side * (4.0 + Math.random() * 1.6)), Math.random() * H, 3 + Math.random() * 5, 3 + Math.random() * 8); }
    // paint: solid double yellow centre line (no overtaking on the bends) and solid white edge lines
    x.fillStyle = '#f5c518'; x.fillRect(px(0) - 12, 0, 9, H); x.fillRect(px(0) + 3, 0, 9, H);
    x.fillStyle = '#f2f2ee'; x.fillRect(px(-3.7) - 5, 0, 10, H); x.fillRect(px(3.7) - 5, 0, 10, H);
    save('road_concrete', c);
  }
  {
    const [c, x] = cv(256, 256);
    x.fillStyle = '#bdb6aa'; x.fillRect(0, 0, 256, 256); noise(x, 256, 256, 1200, 0.12);
    x.strokeStyle = 'rgba(80,70,60,0.45)'; x.lineWidth = 3;
    for (let i = 0; i <= 2; i++) { x.beginPath(); x.moveTo(0, i * 128); x.lineTo(256, i * 128); x.moveTo(i * 128, 0); x.lineTo(i * 128, 256); x.stroke(); }
    save('sidewalk', c);
  }
  {
    const [c, x] = cv(256, 32);
    for (let i = 0; i < 4; i++) { x.fillStyle = i % 2 ? '#1d1d1f' : '#f2c21b'; x.fillRect(i * 64, 0, 64, 32); }
    noise(x, 256, 32, 300, 0.3);
    save('curb', c);
  }
  // -------------------------------------------------- facade (white, tinted per building), 2x2 window variants
  {
    const S = 256; const [c, x] = cv(S * 2, S * 2);
    x.fillStyle = '#fff'; x.fillRect(0, 0, S * 2, S * 2); noise(x, S * 2, S * 2, 4000, 0.12);
    for (let gx = 0; gx < 2; gx++) for (let gy = 0; gy < 2; gy++) {
      const ox = gx * S, oy = gy * S, v = gx + gy * 2;
      x.fillStyle = '#d9d9d9'; x.fillRect(ox + 40, oy + 50, S - 80, S - 90);
      if (v === 3) { x.fillStyle = '#8f949a'; x.fillRect(ox + 48, oy + 58, S - 96, S - 106); x.fillStyle = 'rgba(0,0,0,0.25)'; for (let y = oy + 60; y < oy + S - 50; y += 8) x.fillRect(ox + 48, y, S - 96, 2); }
      else {
        const g = x.createLinearGradient(0, oy + 58, 0, oy + S - 48); g.addColorStop(0, '#2b3d55'); g.addColorStop(1, '#5a7898'); x.fillStyle = g; x.fillRect(ox + 48, oy + 58, S - 96, S - 106);
        x.fillStyle = 'rgba(255,255,255,0.25)'; x.fillRect(ox + S / 2 - 3, oy + 58, 6, S - 106); x.fillRect(ox + 48, oy + 110, S - 96, 5);
        x.strokeStyle = 'rgba(30,30,30,0.55)'; x.lineWidth = 3; for (let xx = ox + 60; xx < ox + S - 48; xx += 18) { x.beginPath(); x.moveTo(xx, oy + 58); x.lineTo(xx, oy + S - 48); x.stroke(); }
      }
      if (v === 1) { x.fillStyle = '#e8e8e8'; x.fillRect(ox + 150, oy + 170, 60, 40); x.fillStyle = '#9a9a9a'; for (let y = oy + 176; y < oy + 206; y += 6) x.fillRect(ox + 156, y, 48, 2); }
      if (v === 2) { x.strokeStyle = '#444'; x.lineWidth = 2; x.beginPath(); x.moveTo(ox + 40, oy + 215); x.lineTo(ox + S - 40, oy + 215); x.stroke(); ['#e63946', '#2a9d8f', '#f4a261', '#457b9d', '#ffd166'].forEach((col, i) => { x.fillStyle = col; x.fillRect(ox + 55 + i * 30, oy + 215, 20, 26); }); }
      x.fillStyle = 'rgba(0,0,0,0.18)'; x.fillRect(ox, oy + S - 14, S, 14);
    }
    save('facade', c);
  }
  // -------------------------------------------------- shop sign atlas (4 x 4 cells of 256 x 96)
  {
    const signs = [
      ['SARI-SARI STORE', 'Ice • Load • Softdrinks', '#e63946', '#fff', '#ffd166'], ['CARINDERIA', 'Lutong Bahay', '#ffd166', '#7a1f1f', '#e63946'],
      ['LOAD NA DITO!', 'E-Load • Pasaload', '#06d6a0', '#073b4c', '#fff'], ['PANADERIA', 'Mainit na Pandesal', '#f4a261', '#3d1f00', '#fff3d6'],
      ['VULCANIZING', '24 Hours', '#1d3557', '#ffd166', '#e63946'], ['BOTIKA', 'Generics • Vitamins', '#2a9d8f', '#fff', '#e9f5db'],
      ['LECHON MANOK', 'Inasal • Liempo', '#9d0208', '#ffba08', '#ffba08'], ['HALO-HALO', 'Mais con Yelo', '#9b5de5', '#fff', '#fee440'],
      ['BARBERSHOP', 'Gupit P80', '#f1faee', '#1d3557', '#e63946'], ['KAIN NA!', 'Silog Meals P99', '#ff7b00', '#fff', '#ffd000'],
      ['PANSITAN', 'Canton • Bihon', '#ffbe0b', '#3a0ca3', '#fb5607'], ['TERMINAL', 'Jeepney Terminal', '#264653', '#e9c46a', '#e76f51'],
      ['FIESTA SALE!', 'Lahat Mura!', '#ef476f', '#fff', '#ffd166'], ['TAHO', 'Arnibal • Sago', '#bc6c25', '#fefae0', '#dda15e'],
      ['MERIENDA', 'Turon • Banana Cue', '#ffd60a', '#003566', '#ffc300'], ['INTERNET CAFE', 'P15 / hour', '#3a86ff', '#fff', '#8338ec'],
    ];
    const CW = 256, CH = 96; const [c, x] = cv(CW * 4, CH * 4);
    signs.forEach(([t, s, bg, fg, ac], i) => {
      const ox = (i % 4) * CW, oy = Math.floor(i / 4) * CH;
      x.fillStyle = bg; x.fillRect(ox, oy, CW, CH); x.strokeStyle = ac; x.lineWidth = 6; x.strokeRect(ox + 5, oy + 5, CW - 10, CH - 10);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillStyle = fg; fit(x, t, 0, 0, CW - 30, 40, (z) => `${z}px ${D}`); x.fillText(t, ox + CW / 2, oy + CH * 0.42);
      x.fillStyle = ac; fit(x, s, 0, 0, CW - 40, 17, (z) => `800 ${z}px ${B}`); x.fillText(s, ox + CW / 2, oy + CH * 0.78);
    });
    save('shop_signs', c);
  }
  // -------------------------------------------------- stop name signs (4 x 23 cells of 256 x 128)
  {
    // must match StopNames.All in Environments.cs (Manila 0-19, Provincial 20-31, Beach 32-43, Mountain 44-55)
    const names = ['QUIAPO', 'CUBAO', 'DIVISORIA', 'RECTO', 'LAWTON', 'ESPANA', 'TAFT', 'MONUMENTO', 'BACLARAN', 'BLUMENTRITT', 'KALAW', 'PACO', 'STA. MESA', 'PEDRO GIL', 'VITO CRUZ', 'LIBERTAD', 'SAMPALOC', 'ERMITA', 'MALATE', 'TONDO',
      'POBLACION', 'SAN ISIDRO', 'PALENGKE', 'SIMBAHAN', 'MUNISIPYO', 'BRGY. MALIGAYA', 'BAYAN', 'PLAZA', 'CROSSING', 'SAN ROQUE', 'KAPITOLYO', 'TERMINAL',
      'WHITE BEACH', 'PUERTO', 'BAYBAYIN', 'PIER', 'LIGHTHOUSE', 'RESORT', 'DAUNGAN', 'FISHPORT', 'BOULEVARD', 'COVE', 'LAGUNDI', 'DIVE SHOP',
      'BONTOC', 'SAGADA', 'BESAO', 'SABANGAN', 'TADIAN', 'BAUKO', 'SADANGA', 'BARLIG', 'NATONIN', 'ECHO VALLEY', 'RICE TERRACES', 'VIEWDECK',
      'MONUMENTO', 'BALINTAWAK', 'NORTH AVE', 'QUEZON AVE', 'KAMUNING', 'CUBAO', 'ORTIGAS', 'SHAW', 'GUADALUPE', 'BUENDIA', 'AYALA', 'TAFT AVE',
      'COLON', 'CARBON', 'FUENTE OSMENA', 'IT PARK', 'AYALA CEBU', 'SM CEBU', 'MANDAUE', 'MABOLO', 'LAHUG', 'TALAMBAN', 'PIER 1', 'CAPITOL',
      'SESSION RD', 'BURNHAM PARK', 'MINES VIEW', 'CAMP JOHN HAY', 'WRIGHT PARK', 'TEACHERS CAMP', 'LA TRINIDAD', 'PUBLIC MARKET', 'CATHEDRAL', 'LOURDES GROTTO', 'BOTANICAL', 'MARCOS HWY',
      'PLAZUELA', 'SIMBAHAN', 'PATIO', 'PERYAHAN', 'KUMBENTO', 'MUNISIPYO', 'COVERED COURT', 'PALENGKE', 'STA. CRUZ', 'SAN JOSE', 'BRGY. HALL', 'KAPILYA',
      'FORT SANTIAGO', 'CATHEDRAL', 'SAN AGUSTIN', 'PLAZA ROMA', 'PUERTA REAL', 'LETRAN', 'BINONDO CHURCH', 'ONGPIN', 'ESCOLTA', 'JONES BRIDGE', 'CHINATOWN', 'SALAZAR',
      'CRISOLOGO', 'PLAZA SALCEDO', 'BANTAY', 'SAN JUAN', 'LAOAG', 'PAOAY CHURCH', 'SAND DUNES', 'BATAC', 'BURGOS', 'BANGUI', 'PAGUDPUD', 'KAPURPURAWAN',
      'QUIAPO CHURCH', 'PLAZA MIRANDA', 'CARRIEDO', 'HIDALGO', 'ARLEGUI', 'QUINTA', 'TUTUBAN', '168 MALL', 'ILAYA', 'TABORA', 'RECTO AVE', 'SOLER',
      'LEGAZPI', 'DARAGA', 'CAGSAWA', 'CAMALIG', 'GUINOBATAN', 'LIGAO', 'TABACO', 'STO. DOMINGO', 'SAN ROQUE', 'LIGNON HILL', 'EMBARCADERO', 'BICOL UNIV',
      'SITIO MALIGAYA', 'KAPILYA', 'BRGY. HALL', 'PUROK 3', 'BUKID', 'SPILLWAY', 'TINDAHAN', 'ESKWELAHAN', 'KISKISAN', 'HEALTH CENTER', 'SITIO BATO', 'CROSSING',
      'TACLOBAN', 'STO. NINO', 'ASTRODOME', 'MAGSAYSAY BLVD', 'MARASBARAS', 'ABUCAY', 'DIIT', 'CABALAWAN', 'STA. RITA', 'BASEY', 'SOHOTON', 'STA. RITA PLAZA',
      'SAN PEDRO', 'PEOPLES PARK', 'BANKEROHAN', 'AGDAO', 'BAJADA', 'LANANG', 'MATINA', 'ECOLAND', 'TORIL', 'BUHANGIN', 'CITY HALL', 'ROXAS AVE'];
    const CW = 256, CH = 128; const [c, x] = cv(CW * 4, CH * 47);
    names.forEach((n, i) => {
      const ox = (i % 4) * CW, oy = Math.floor(i / 4) * CH;
      x.fillStyle = i < 20 ? '#0b6e4f' : i < 32 ? '#7a4e2d' : i < 44 ? '#0077b6' : i < 56 ? '#3f3326' : i < 68 ? '#1d3fa0' : i < 80 ? '#b5651d' : i < 92 ? '#1f5c45' : i < 104 ? '#9b1d64'
        : i < 116 ? '#6b4423' : i < 128 ? '#8a3b12' : i < 140 ? '#5a189a' : i < 152 ? '#2d6a4f' : i < 164 ? '#7a5230' : i < 176 ? '#1f4e8c' : '#0b5d3b'; x.fillRect(ox, oy, CW, CH);
      if (i >= 152 && i < 164) { x.fillStyle = 'rgba(0,0,0,0.13)'; for (let k = 0; k < 5; k++) x.fillRect(ox, oy + 14 + k * 24, CW, 3); } // hand-painted plank board x.strokeStyle = '#fff'; x.lineWidth = 6; x.strokeRect(ox + 6, oy + 6, CW - 12, CH - 12);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillStyle = '#ffd100'; fit(x, 'SAKAYAN', 0, 0, CW - 30, 24, (z) => `900 ${z}px ${B}`); x.fillText('SAKAYAN', ox + CW / 2, oy + CH * 0.27);
      x.fillStyle = '#fff'; fit(x, n, 0, 0, CW - 30, 52, (z) => `${z}px ${D}`); x.fillText(n, ox + CW / 2, oy + CH * 0.65);
    });
    // (drawn as a scratch atlas only: each stop gets its own texture below)
    // one sign per stop, named after the stop (must match StopNames.SignTexture)
    names.forEach((n, i) => {
      const [c1, x1] = cv(CW, CH);
      x1.drawImage(c, (i % 4) * CW, Math.floor(i / 4) * CH, CW, CH, 0, 0, CW, CH);
      const route = i < 20 ? 'mnl' : i < 32 ? 'prov' : i < 44 ? 'beach' : i < 56 ? 'mtn' : i < 68 ? 'edsa' : i < 80 ? 'cebu' : i < 92 ? 'bgo' : i < 104 ? 'fiesta'
        : i < 116 ? 'intra' : i < 128 ? 'ilocos' : i < 140 ? 'quiapo' : i < 152 ? 'bicol' : i < 164 ? 'nayon' : i < 176 ? 'samar' : 'davao';
      const slug = ('stop_' + route + '_' + n.toLowerCase().replace(/[^a-z0-9]/g, '_')).replace(/__/g, '_').replace(/_+$/, '');
      save(slug, c1);
    });
  }
  // -------------------------------------------------- mountain road warning sign: ZIGZAG / MENOR LANG
  {
    const [c, x] = cv(512, 256);
    x.fillStyle = '#1b1b1b'; x.fillRect(0, 0, 512, 256);
    x.fillStyle = '#FFC400'; x.fillRect(10, 10, 492, 236);
    x.strokeStyle = '#1b1b1b'; x.lineWidth = 8; x.strokeRect(22, 22, 468, 212);
    // zigzag arrow on the left
    x.strokeStyle = '#1b1b1b'; x.lineWidth = 16; x.lineJoin = 'miter'; x.beginPath();
    x.moveTo(60, 210); x.lineTo(110, 160); x.lineTo(60, 120); x.lineTo(110, 80); x.lineTo(85, 52); x.stroke();
    x.beginPath(); x.moveTo(62, 58); x.lineTo(100, 32); x.lineTo(108, 72); x.closePath(); x.fillStyle = '#1b1b1b'; x.fill();
    x.fillStyle = '#1b1b1b'; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.font = '900 86px Arial Black, Arial, sans-serif'; x.fillText('ZIGZAG', 305, 100);
    x.font = '900 46px Arial Black, Arial, sans-serif'; x.fillText('MENOR LANG', 305, 182);
    save('sign_zigzag', c);
  }
  // -------------------------------------------------- PARA zone road decal ("SAKAYAN" box)
  // canvas top = far end of the box (+z). Bold enough to read at a grazing angle, in rain and at night.
  {
    const [c, x] = cv(256, 1024);
    x.fillStyle = 'rgba(255,209,0,0.50)'; x.fillRect(0, 0, 256, 1024);
    x.save(); x.beginPath(); x.rect(26, 70, 204, 928); x.clip();
    x.strokeStyle = 'rgba(255,209,0,0.95)'; x.lineWidth = 16;
    for (let y = -256; y < 1100; y += 72) { x.beginPath(); x.moveTo(0, y); x.lineTo(256, y + 256); x.stroke(); }
    x.restore();
    // solid border with a thin dark edge so it stays crisp on light concrete too
    x.strokeStyle = '#3a2500'; x.lineWidth = 30; x.strokeRect(13, 13, 230, 998);
    x.strokeStyle = '#FFD100'; x.lineWidth = 22; x.strokeRect(13, 13, 230, 998);
    // HINTO line across the far end: red and white blocks
    for (let i = 0; i < 8; i++) { x.fillStyle = i % 2 ? '#FFFFFF' : '#E01E2B'; x.fillRect(i * 32, 0, 32, 58); }
    // SAKAYAN, upright for the approaching driver and stretched along the road (reads right in perspective)
    x.save(); x.translate(128, 560); x.scale(1, 2.6); x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'SAKAYAN', 0, 0, 220, 60, '#FFFFFF', '#5a3a00', 8); x.restore();
    x.save(); x.translate(128, 860); x.scale(1, 2.2); x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'PARA', 0, 0, 170, 54, '#FFFFFF', '#5a3a00', 8); x.restore();
    save('para_zone', c);
  }
  // -------------------------------------------------- PABILI zone road decal (teal, a bayong; not the yellow SAKAYAN box)
  {
    const [c, x] = cv(256, 1024);
    x.fillStyle = 'rgba(15,157,138,0.55)'; x.fillRect(0, 0, 256, 1024);
    // a polka-dot fill instead of the PARA box's diagonal hatching
    x.fillStyle = 'rgba(255,255,255,0.28)';
    for (let y = 90; y < 1000; y += 56) for (let i = 0; i < 4; i++) { x.beginPath(); x.arc(44 + i * 56 + ((y / 56) % 2) * 28, y, 9, 0, Math.PI * 2); x.fill(); }
    // dashed border, orange and white
    x.strokeStyle = '#0b3d3a'; x.lineWidth = 30; x.strokeRect(13, 13, 230, 998);
    x.lineWidth = 22; x.setLineDash([60, 36]); x.strokeStyle = '#ff9f1c'; x.strokeRect(13, 13, 230, 998);
    x.lineDashOffset = 48; x.strokeStyle = '#ffffff'; x.setLineDash([36, 60]); x.strokeRect(13, 13, 230, 998); x.setLineDash([]);
    // far end: orange and teal blocks
    for (let i = 0; i < 8; i++) { x.fillStyle = i % 2 ? '#ffffff' : '#ff9f1c'; x.fillRect(i * 32, 0, 32, 58); }
    // the bayong, stretched along the road like the lettering
    x.save(); x.translate(128, 330); x.scale(1, 2.4); bayong(x, 0, 0, 1.25); x.restore();
    x.save(); x.translate(128, 640); x.scale(1, 2.6); x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'PABILI', 0, 0, 220, 62, '#ffffff', '#0b3d3a', 8); x.restore();
    x.save(); x.translate(128, 890); x.scale(1, 2.2); x.textAlign = 'center'; x.textBaseline = 'middle';
    outlined(x, 'TINDAHAN', 0, 0, 200, 40, '#ffd166', '#0b3d3a', 7); x.restore();
    save('pabili_zone', c);
  }
  // -------------------------------------------------- home screen: sunburst behind the logo + banderitas bunting
  {
    let [c, x] = cv(512, 512);
    const g = x.createRadialGradient(256, 256, 20, 256, 256, 256);
    g.addColorStop(0, 'rgba(255,236,150,0.85)'); g.addColorStop(0.55, 'rgba(255,190,60,0.35)'); g.addColorStop(1, 'rgba(255,160,40,0)');
    x.fillStyle = g;
    for (let i = 0; i < 18; i++) {
      const a0 = (i / 18) * Math.PI * 2, a1 = a0 + Math.PI / 18;
      x.beginPath(); x.moveTo(256, 256); x.arc(256, 256, 256, a0, a1); x.closePath(); x.fill();
    }
    x.fillStyle = 'rgba(255,245,200,0.6)'; x.beginPath(); x.arc(256, 256, 70, 0, Math.PI * 2); x.fill();
    save('ui_sunburst', c);
    [c, x] = cv(1024, 112);
    const cols = ['#CE1126', '#FCD116', '#0038A8', '#FFFFFF', '#2A9D8F', '#F77F00'];
    const sag = (t) => 14 + Math.sin(t * Math.PI) * 26; // the string droops in the middle
    x.strokeStyle = '#3b2a1a'; x.lineWidth = 4; x.beginPath();
    for (let px = 0; px <= 1024; px += 8) { const y = sag(px / 1024); px === 0 ? x.moveTo(px, y) : x.lineTo(px, y); } x.stroke();
    for (let i = 0; i < 22; i++) {
      const cx = 12 + i * 46.5, t = cx / 1024, y = sag(t);
      x.fillStyle = cols[i % cols.length];
      x.beginPath(); x.moveTo(cx - 18, y); x.lineTo(cx + 18, y); x.lineTo(cx, y + 50); x.closePath(); x.fill();
      x.strokeStyle = 'rgba(0,0,0,0.25)'; x.lineWidth = 2; x.stroke();
    }
    save('ui_banderitas', c);
  }
  // -------------------------------------------------- UI logo
  {
    const [c, x] = cv(1024, 520);
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineJoin = 'round';
    x.font = `190px ${D}`;
    x.lineWidth = 34; x.strokeStyle = '#1b1033'; x.strokeText('JEEPNEY', 512, 160);
    x.fillStyle = '#ce1126'; x.fillText('JEEPNEY', 512, 172);
    x.lineWidth = 16; x.strokeStyle = '#1b1033'; x.strokeText('JEEPNEY', 512, 160);
    x.fillStyle = '#fcd116'; x.fillText('JEEPNEY', 512, 160);
    x.save(); x.translate(512, 360); x.rotate(-0.05); x.font = `250px ${D}`;
    x.lineWidth = 38; x.strokeStyle = '#1b1033'; x.strokeText('RUSH', 0, 0);
    x.fillStyle = '#0038a8'; x.fillText('RUSH', 0, 14);
    x.lineWidth = 18; x.strokeStyle = '#1b1033'; x.strokeText('RUSH', 0, 0);
    x.fillStyle = '#ffffff'; x.fillText('RUSH', 0, 0); x.restore();
    save('logo', c);
  }
  // -------------------------------------------------- UI icons & backgrounds
  {
    const icon = (name, w, h, draw) => { const [c, x] = cv(w, h); draw(x, w, h); save(name, c); };
    const heart = (x, w, fill) => { x.save(); x.translate(w / 2, w / 2 + 6); x.scale(w / 128, w / 128); x.beginPath(); x.moveTo(0, 38); x.bezierCurveTo(-70, -10, -40, -70, 0, -32); x.bezierCurveTo(40, -70, 70, -10, 0, 38); x.closePath(); x.lineWidth = 12; x.strokeStyle = '#1b1033'; x.lineJoin = 'round'; x.stroke(); x.fillStyle = fill; x.fill(); x.fillStyle = 'rgba(255,255,255,0.45)'; x.beginPath(); x.ellipse(-22, -24, 12, 8, -0.6, 0, Math.PI * 2); x.fill(); x.restore(); };
    icon('ui_heart', 128, 128, (x, w) => heart(x, w, '#ff3b4f'));
    icon('ui_heart_empty', 128, 128, (x, w) => heart(x, w, '#5b5470'));
    // good / bad marks for messages in colour-blind mode (the fonts have no check-mark glyphs)
    icon('ui_mark_ok', 96, 96, (x) => { x.fillStyle = '#FFFFFF'; x.strokeStyle = '#1b1033'; x.lineWidth = 6; x.beginPath(); x.arc(48, 48, 42, 0, Math.PI * 2); x.fill(); x.stroke(); x.strokeStyle = '#1b1033'; x.lineWidth = 14; x.lineCap = 'round'; x.lineJoin = 'round'; x.beginPath(); x.moveTo(26, 50); x.lineTo(42, 66); x.lineTo(70, 32); x.stroke(); });
    icon('ui_mark_bad', 96, 96, (x) => { x.fillStyle = '#1b1033'; x.beginPath(); x.moveTo(48, 4); x.lineTo(92, 48); x.lineTo(48, 92); x.lineTo(4, 48); x.closePath(); x.fill(); x.strokeStyle = '#FFFFFF'; x.lineWidth = 13; x.lineCap = 'round'; x.beginPath(); x.moveTo(32, 32); x.lineTo(64, 64); x.moveTo(64, 32); x.lineTo(32, 64); x.stroke(); });
    // Mang Kanor: the old jeepney driver who teaches the first ride (cap, grey moustache, towel on the shoulder)
    icon('ui_kanor', 256, 256, (x) => {
      x.lineJoin = 'round'; x.lineCap = 'round';
      x.fillStyle = '#FCD116'; x.beginPath(); x.arc(128, 128, 124, 0, Math.PI * 2); x.fill();
      x.save(); x.beginPath(); x.arc(128, 128, 120, 0, Math.PI * 2); x.clip();
      x.fillStyle = '#0038A8'; x.beginPath(); x.ellipse(128, 262, 112, 70, 0, 0, Math.PI * 2); x.fill();               // shirt
      x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(52, 214); x.quadraticCurveTo(84, 188, 104, 206); x.lineTo(92, 256); x.lineTo(40, 256); x.closePath(); x.fill(); // towel
      x.strokeStyle = '#D8D2C4'; x.lineWidth = 4; x.beginPath(); x.moveTo(62, 222); x.lineTo(56, 250); x.moveTo(78, 214); x.lineTo(72, 250); x.stroke();
      x.fillStyle = '#A86B45'; x.fillRect(108, 168, 40, 36);                                                         // neck
      x.beginPath(); x.ellipse(128, 128, 58, 66, 0, 0, Math.PI * 2); x.fill();                                        // face
      x.beginPath(); x.ellipse(70, 132, 12, 18, 0, 0, Math.PI * 2); x.ellipse(186, 132, 12, 18, 0, 0, Math.PI * 2); x.fill(); // ears
      x.fillStyle = '#CE1126'; x.beginPath(); x.ellipse(128, 82, 66, 34, 0, Math.PI, 0); x.fill();                  // cap
      x.fillRect(62, 78, 132, 12); x.beginPath(); x.ellipse(150, 90, 70, 14, 0, 0, Math.PI); x.fill();
      x.fillStyle = '#FCD116'; x.beginPath(); x.arc(128, 64, 9, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#1b1033'; x.beginPath(); x.ellipse(106, 130, 7, 8, 0, 0, Math.PI * 2); x.ellipse(150, 130, 7, 8, 0, 0, Math.PI * 2); x.fill(); // eyes
      x.strokeStyle = '#E8E8E8'; x.lineWidth = 7; x.beginPath(); x.moveTo(94, 114); x.lineTo(116, 112); x.moveTo(140, 112); x.lineTo(162, 114); x.stroke(); // grey brows
      x.fillStyle = '#8E5636'; x.beginPath(); x.ellipse(128, 148, 10, 13, 0, 0, Math.PI * 2); x.fill();             // nose
      x.fillStyle = '#E8E8E8'; x.beginPath(); x.moveTo(96, 166); x.quadraticCurveTo(128, 152, 160, 166); x.quadraticCurveTo(128, 178, 96, 166); x.fill(); // moustache
      x.strokeStyle = '#5A2A1A'; x.lineWidth = 5; x.beginPath(); x.arc(128, 172, 18, 0.2 * Math.PI, 0.8 * Math.PI); x.stroke(); // smile
      x.strokeStyle = 'rgba(90,42,26,0.45)'; x.lineWidth = 3; x.beginPath(); x.moveTo(88, 140); x.lineTo(80, 136); x.moveTo(168, 140); x.lineTo(176, 136); x.stroke(); // laugh lines
      x.restore();
      x.strokeStyle = '#1b1033'; x.lineWidth = 8; x.beginPath(); x.arc(128, 128, 122, 0, Math.PI * 2); x.stroke();
    });
    icon('ui_coin', 128, 128, (x) => { const g = x.createRadialGradient(48, 44, 6, 64, 64, 60); g.addColorStop(0, '#fff6b0'); g.addColorStop(0.45, '#ffc928'); g.addColorStop(1, '#c98a00'); x.fillStyle = g; x.beginPath(); x.arc(64, 64, 56, 0, Math.PI * 2); x.fill(); x.lineWidth = 8; x.strokeStyle = '#8a5a00'; x.stroke(); x.fillStyle = '#8a5a00'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = `64px ${D}`; x.fillText('1', 64, 70); });
    icon('ui_person', 128, 128, (x) => { x.fillStyle = '#ffd23f'; x.strokeStyle = '#1b1033'; x.lineWidth = 8; x.beginPath(); x.arc(64, 36, 22, 0, Math.PI * 2); x.fill(); x.stroke(); x.beginPath(); x.roundRect(30, 64, 68, 56, 22); x.fill(); x.stroke(); });
    icon('ui_pause', 128, 128, (x) => { x.fillStyle = '#1b1033'; x.beginPath(); x.roundRect(34, 26, 22, 76, 6); x.roundRect(72, 26, 22, 76, 6); x.fill(); });
    icon('ui_camera', 128, 128, (x) => { x.fillStyle = '#1b1033'; x.beginPath(); x.roundRect(14, 38, 100, 70, 14); x.fill(); x.beginPath(); x.roundRect(42, 24, 44, 22, 6); x.fill(); x.fillStyle = '#ffffff'; x.beginPath(); x.arc(64, 73, 24, 0, Math.PI * 2); x.fill(); x.fillStyle = '#1b1033'; x.beginPath(); x.arc(64, 73, 15, 0, Math.PI * 2); x.fill(); x.fillStyle = '#ffd23f'; x.beginPath(); x.arc(98, 52, 6, 0, Math.PI * 2); x.fill(); });
    // camera VIEW switch (HUD): a video camera with a swap arrow around it (white on the dark HUD button)
    icon('ui_view', 128, 128, (x) => {
      x.fillStyle = '#ffffff'; x.beginPath(); x.roundRect(22, 46, 60, 40, 9); x.fill();
      x.beginPath(); x.moveTo(82, 58); x.lineTo(104, 46); x.lineTo(104, 86); x.lineTo(82, 74); x.fill();
      x.fillStyle = '#1b1033'; x.beginPath(); x.arc(46, 66, 9, 0, Math.PI * 2); x.fill();
      x.strokeStyle = '#ffd23f'; x.lineWidth = 9; x.lineCap = 'round';
      x.beginPath(); x.arc(64, 66, 54, Math.PI * 1.08, Math.PI * 1.62); x.stroke();
      x.beginPath(); x.arc(64, 66, 54, Math.PI * 0.08, Math.PI * 0.62); x.stroke();
      const head = (ax, ay, ang) => { x.save(); x.translate(ax, ay); x.rotate(ang); x.fillStyle = '#ffd23f'; x.beginPath(); x.moveTo(12, 0); x.lineTo(-8, -11); x.lineTo(-8, 11); x.fill(); x.restore(); };
      head(64 + 54 * Math.cos(Math.PI * 1.62), 66 + 54 * Math.sin(Math.PI * 1.62), Math.PI * 1.62 + Math.PI / 2);
      head(64 + 54 * Math.cos(Math.PI * 0.62), 66 + 54 * Math.sin(Math.PI * 0.62), Math.PI * 0.62 + Math.PI / 2);
    });
    icon('ui_horn', 128, 128, (x) => { x.fillStyle = '#ffd23f'; x.strokeStyle = '#1b1033'; x.lineWidth = 8; x.lineJoin = 'round'; x.beginPath(); x.moveTo(18, 52); x.lineTo(46, 52); x.lineTo(100, 22); x.lineTo(100, 106); x.lineTo(46, 76); x.lineTo(18, 76); x.closePath(); x.fill(); x.stroke(); x.strokeStyle = '#1b1033'; x.lineWidth = 7; x.beginPath(); x.arc(100, 64, 18, -0.9, 0.9); x.stroke(); });
    const arrow = (x, dir) => { x.save(); x.translate(64, 64); x.scale(dir, 1); x.fillStyle = '#ffd23f'; x.strokeStyle = '#1b1033'; x.lineWidth = 10; x.lineJoin = 'round'; x.beginPath(); x.moveTo(-40, 0); x.lineTo(10, -42); x.lineTo(10, -16); x.lineTo(42, -16); x.lineTo(42, 16); x.lineTo(10, 16); x.lineTo(10, 42); x.closePath(); x.stroke(); x.fill(); x.restore(); };
    icon('ui_arrow_left', 128, 128, (x) => arrow(x, 1));
    icon('ui_arrow_right', 128, 128, (x) => arrow(x, -1));
    icon('ui_splash_bg', 512, 1024, (x, w, h) => {
      const g = x.createRadialGradient(w / 2, h * 0.35, 20, w / 2, h * 0.4, h * 0.8); g.addColorStop(0, '#ffb347'); g.addColorStop(0.35, '#ff6a3d'); g.addColorStop(0.75, '#b5179e'); g.addColorStop(1, '#3a0ca3'); x.fillStyle = g; x.fillRect(0, 0, w, h);
      x.save(); x.translate(w / 2, h * 0.35); for (let i = 0; i < 18; i++) { x.rotate(Math.PI / 9); x.fillStyle = 'rgba(255,255,255,0.09)'; x.beginPath(); x.moveTo(0, 0); x.lineTo(-90, -1200); x.lineTo(90, -1200); x.fill(); } x.restore();
    });
    icon('ui_jeepney', 440, 220, (x) => {
      x.scale(2, 2);
      x.fillStyle = 'rgba(0,0,0,0.35)'; x.fillRect(8, 88, 200, 6);
      x.fillStyle = '#d7dbe2'; x.fillRect(60, 28, 120, 54);
      x.fillStyle = '#ce1126'; x.fillRect(60, 62, 120, 6); x.fillStyle = '#fcd116'; x.fillRect(60, 69, 120, 4); x.fillStyle = '#0038a8'; x.fillRect(60, 74, 120, 4);
      x.fillStyle = '#0038a8'; x.fillRect(56, 20, 132, 9); x.fillStyle = '#1d2a3a'; x.fillRect(66, 33, 108, 18);
      x.fillStyle = '#fcd116'; for (const px of [80, 100, 120, 140, 160]) x.fillRect(px, 33, 4, 18);
      x.fillStyle = '#ce1126'; x.fillRect(22, 50, 40, 22); x.fillStyle = '#e9edf2'; x.fillRect(14, 56, 10, 20); x.fillRect(8, 74, 20, 6);
      x.fillStyle = '#fff7d6'; x.beginPath(); x.arc(20, 60, 4, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#1b1033'; x.font = `9px ${D}`; x.textAlign = 'center'; x.fillText('PILIPINAS', 120, 61);
      x.fillStyle = '#ff2a2a'; x.fillRect(176, 40, 5, 16);
      for (const cx of [45, 160]) { x.fillStyle = '#17171a'; x.beginPath(); x.arc(cx, 84, 11, 0, Math.PI * 2); x.fill(); x.fillStyle = '#e9edf2'; x.beginPath(); x.arc(cx, 84, 5, 0, Math.PI * 2); x.fill(); }
    });
  }
  // -------------------------------------------------- Phase 2 jeepney liveries (match JeepneyCatalog.cs)
  {
    const L = [
      { id: 'manila', body: '#D7DBE2', a1: '#C1121F', a2: '#1D3557', motif: 'manila', slogan: 'Hari ng Kalsada', route: 'DIVISORIA - BACLARAN', rear: 'BAWAL ANG SIMANGOT', plate: 'MNL 1953', sign: 'DIVISORIA', signBg: '#FFFFFF', signFg: '#C1121F' },
      { id: 'modern', body: '#F8F9FA', a1: '#00A6A6', a2: '#F4A261', motif: 'waves', slogan: 'Modern PUV', route: 'BGC - AYALA', rear: 'PLEASE PAY EXACT FARE', plate: 'MPUJ 01', sign: 'BGC - AYALA', signBg: '#0A0A0A', signFg: '#FFB000', led: true },
      { id: 'cebu', body: '#0077B6', a1: '#F77F00', a2: '#FFFFFF', motif: 'waves', slogan: 'Sugbo', route: 'COLON - IT PARK', rear: 'PIT SENYOR!', plate: 'CEB 2024', sign: 'CEBU CITY', signBg: '#FCBF49', signFg: '#0077B6' },
      { id: 'baguio', body: '#2D6A4F', a1: '#95D5B2', a2: '#FFFFFF', motif: 'mountains', slogan: 'City of Pines', route: 'SESSION RD - MINES VIEW', rear: 'INGAT SA PAGMAMANEHO', plate: 'BAG 1909', sign: 'BAGUIO', signBg: '#D8F3DC', signFg: '#1B4332' },
      { id: 'davao', body: '#FFB703', a1: '#6B4226', a2: '#FFFFFF', motif: 'eagle', slogan: 'Davao Explorer', route: 'BANGKAL - ROXAS', rear: 'LIFE IS HERE', plate: 'DVO 1937', sign: 'DAVAO', signBg: '#6B4226', signFg: '#FFB703' },
      { id: 'fiesta', body: '#EF476F', a1: '#FFD166', a2: '#118AB2', motif: 'fiesta', slogan: 'Fiesta!', route: 'PISTA SA NAYON', rear: 'MABUHAY!', plate: 'PISTA 7', sign: 'FIESTA!', signBg: '#FFD166', signFg: '#EF476F' },
      { id: 'neon', body: '#14112B', a1: '#00F5D4', a2: '#F15BB5', motif: 'neon', slogan: 'Neon Rush', route: 'MIDNIGHT RUN', rear: 'CATCH ME IF YOU CAN', plate: 'NEON 88', sign: 'NEON', signBg: '#14112B', signFg: '#00F5D4' },
      { id: 'flag', body: '#FFFFFF', a1: '#CE1126', a2: '#FCD116', motif: 'flag', slogan: 'Mabuhay!', route: 'LUZON - VISAYAS - MINDANAO', rear: 'PILIPINAS KONG MAHAL', plate: 'PH 1898', sign: 'MABUHAY', signBg: '#0038A8', signFg: '#FFFFFF' },
      { id: 'cogeo', body: '#0E0E12', a1: '#FF2E4D', a2: '#FFC300', motif: 'patok', slogan: 'Sound Trip!', route: 'COGEO - CUBAO', rear: 'PATOK PA RIN, INGAT LANG!', plate: 'PTK 143', sign: 'COGEO', signBg: '#0A0A0A', signFg: '#FF2E4D', led: true },
      { id: 'antipolo', body: '#EEF1F6', a1: '#7B2FF7', a2: '#00E5FF', motif: 'patok', slogan: 'Byaheng Langit', route: 'ANTIPOLO - CUBAO', rear: 'SAKAY NA, SOUNDTRIP NA!', plate: 'ANT 1591', sign: 'ANTIPOLO', signBg: '#0A0A0A', signFg: '#00E5FF', led: true },
      { id: 'gold', body: '#1A1A1A', a1: '#FFD700', a2: '#FFF3B0', motif: 'gold', slogan: 'VIP', route: 'VIP EXPRESS', rear: 'VERY IMPORTANT PASAHERO', plate: 'VIP 1', sign: 'VIP', signBg: '#1A1A1A', signFg: '#FFD700' },
      // new-generation modern PUVs (Aircon PUJ, E-Jeepney, Minibus, Retro-Modern Sarao, Airport Express, Night Owl)
      { id: 'aircon', body: '#F8F9FA', a1: '#1F3FBF', a2: '#00A6E0', motif: 'stripes', slogan: 'Transport Coop', route: 'CUBAO - FAIRVIEW', rear: 'AIRCON - CLOSE THE DOOR', plate: 'MPUJ 22', sign: 'CUBAO - FAIRVIEW', signBg: '#0A0A0A', signFg: '#FFB000', led: true },
      { id: 'ejeep', body: '#F1F8E9', a1: '#7CC142', a2: '#1B5E20', motif: 'eco', slogan: '100% Electric', route: 'MAKATI LOOP', rear: 'ZERO EMISSION', plate: 'EJP 100', sign: 'MAKATI LOOP', signBg: '#0A0A0A', signFg: '#9CFF57', led: true },
      { id: 'minibus', body: '#FFFFFF', a1: '#E63946', a2: '#F4A261', motif: 'stripes', slogan: 'PITX Express', route: 'QUIAPO - PITX', rear: 'STANDING ROOM ONLY', plate: 'PUV 4040', sign: 'QUIAPO - PITX', signBg: '#0A0A0A', signFg: '#FFB000', led: true },
      { id: 'sarao', body: '#C8102E', a1: '#1F3FBF', a2: '#FCD116', motif: 'heritage', slogan: 'Hari ng Kalsada', route: 'BACLARAN - DIVISORIA', rear: 'TRADISYON AT MODERNO', plate: 'SAR 1953', sign: 'BACLARAN', signBg: '#FFFFFF', signFg: '#C8102E' },
      { id: 'airport', body: '#FFFFFF', a1: '#F77F00', a2: '#D62828', motif: 'speed', slogan: 'NAIA Express', route: 'NAIA LOOP', rear: 'WELCOME HOME, KABAYAN!', plate: 'NAIA 3', sign: 'NAIA LOOP', signBg: '#0A0A0A', signFg: '#FFB000', led: true },
      // premium e-jeepneys
      { id: 'eloop', rearFg: '#7FE0D6', body: '#F7F9FC', a1: '#2438A6', a2: '#7FE0D6', motif: 'eloop', slogan: 'ECO-LOOP', route: 'CAMPUS LOOP', rear: 'SALAMAT SA PAGSAKAY!', plate: 'ELP 360', sign: 'CAMPUS LOOP', signBg: '#0A0A0A', signFg: '#7CFF6B', led: true },
      { id: 'edilaw', rearFg: '#F4A814', body: '#F4A814', a1: '#FFFFFF', a2: '#111111', motif: 'edilaw', slogan: 'ELECTRIC', route: 'QUIAPO · CUBAO', rear: 'TAHIMIK PERO MABILIS', plate: 'DLW 2026', sign: 'QUIAPO · CUBAO', signBg: '#0A0A0A', signFg: '#FF8A00', led: true },
      { id: 'ekalikasan', rearFg: '#F8D21C', body: '#1E9E4A', a1: '#F8D21C', a2: '#0038A8', motif: 'kalikasan', slogan: 'SAVE OUR PLANET', route: 'BAYAN - BUKID', rear: 'ALAGAAN ANG KALIKASAN', plate: 'KLK 108', sign: 'SAVE OUR PLANET', signBg: '#F8D21C', signFg: '#1E9E4A' },
      { id: 'ebus', rearFg: '#FFFFFF', body: '#FFFFFF', a1: '#1E88E5', a2: '#9AA5B1', motif: 'ebus', slogan: '#GoElectric', route: 'ORTIGAS - BGC', rear: 'ZERO EMISSION BUS', plate: 'MEB 4040', sign: 'ORTIGAS', signBg: '#0A0A0A', signFg: '#5CFF7A', led: true },
      { id: 'ebarangay', rearFg: '#7CFF9B', body: '#F2F4F5', a1: '#2E9D5B', a2: '#2E9D5B', motif: 'ebarangay', slogan: 'Barangay E-Loop', route: 'PLAZA · PALENGKE · MUNISIPYO', rear: 'INGAT PO SA PAGBABA', plate: 'BEL 1806', sign: 'TS-LOOP · PLAZA', signBg: '#0A0A0A', signFg: '#5CFF7A', led: true },
      { id: 'eheritage', rearFg: '#F6E27A', body: '#F6E27A', a1: '#173E8C', a2: '#173E8C', motif: 'evigan', slogan: 'E - JEEPNEY', route: 'ILOCOS SUR', rear: 'LOCATION: VIGAN', plate: 'TXC 11', sign: 'VIGAN', signBg: '#F6E27A', signFg: '#173E8C' },
      { id: 'pasko', body: '#B3001B', a1: '#FCD116', a2: '#1E7B45', motif: 'pasko', slogan: 'Maligayang Pasko!', route: 'SIMBANG GABI', rear: 'MANIGONG BAGONG TAON', plate: 'XMAS 25', sign: 'MALIGAYANG PASKO', signBg: '#1E7B45', signFg: '#FCD116' },
      { id: 'nightowl', body: '#22223B', a1: '#00F5D4', a2: '#F15BB5', motif: 'neon', slogan: 'Night Owl', route: '24/7 PASADA', rear: 'GISING PA KAMI', plate: 'OWL 247', sign: '24/7 PASADA', signBg: '#0A0A0A', signFg: '#00F5D4', led: true },
    ];
    const goldGrad = (x, y0, y1) => { const g = x.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, '#FFF3B0'); g.addColorStop(0.5, '#FFD700'); g.addColorStop(1, '#B8860B'); return g; };
    for (const j of L) {
      // ---- side art 1024x256
      let [c, x] = cv(1024, 256);
      x.fillStyle = j.body; x.fillRect(0, 0, 1024, 256);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      switch (j.motif) {
        case 'manila':
          x.strokeStyle = j.a1; x.lineWidth = 6;
          for (const cx of [140, 884]) for (let k = 0; k < 3; k++) { x.beginPath(); x.arc(cx, 128, 30 + k * 22, 0.3 + k, 4.5 + k); x.stroke(); }
          x.fillStyle = j.a2; x.fillRect(0, 205, 1024, 12); x.fillStyle = j.a1; x.fillRect(0, 222, 1024, 8);
          break;
        case 'waves':
          for (let k = 0; k < 4; k++) { x.fillStyle = k % 2 ? j.a2 : j.a1; x.beginPath(); x.moveTo(0, 256); for (let px = 0; px <= 1024; px += 16) x.lineTo(px, 170 + k * 18 + Math.sin(px / 60 + k) * 10); x.lineTo(1024, 256); x.fill(); }
          break;
        case 'mountains':
          for (let k = 0; k < 7; k++) { x.fillStyle = k % 2 ? '#1B4332' : j.a1; x.beginPath(); const mx = k * 160 - 40; x.moveTo(mx, 230); x.lineTo(mx + 110, 120 + (k % 3) * 15); x.lineTo(mx + 220, 230); x.fill(); }
          x.fillStyle = '#FFFFFF'; for (let k = 0; k < 7; k++) { const mx = k * 160 - 40 + 110; x.beginPath(); x.moveTo(mx - 18, 150 + (k % 3) * 15); x.lineTo(mx, 120 + (k % 3) * 15); x.lineTo(mx + 18, 150 + (k % 3) * 15); x.fill(); }
          x.fillStyle = j.a2; x.fillRect(0, 230, 1024, 10);
          break;
        case 'eagle':
          for (const cx of [170, 854]) { x.save(); x.translate(cx, 110); x.fillStyle = j.a1; x.beginPath(); x.moveTo(-110, -10); x.quadraticCurveTo(-40, -60, 0, 0); x.quadraticCurveTo(40, -60, 110, -10); x.quadraticCurveTo(40, 10, 0, 40); x.quadraticCurveTo(-40, 10, -110, -10); x.fill(); x.fillStyle = '#FFFFFF'; x.beginPath(); x.arc(0, -8, 16, 0, Math.PI * 2); x.fill(); x.fillStyle = '#FFB703'; x.beginPath(); x.moveTo(10, -10); x.lineTo(28, -2); x.lineTo(10, 2); x.fill(); x.restore(); }
          x.fillStyle = j.a1; x.fillRect(0, 210, 1024, 16);
          break;
        case 'fiesta':
          for (let k = 0; k < 220; k++) { x.fillStyle = ['#FFD166', '#06D6A0', '#118AB2', '#FFFFFF', '#F78C6B'][k % 5]; x.beginPath(); x.arc(Math.random() * 1024, Math.random() * 256, 3 + Math.random() * 5, 0, Math.PI * 2); x.fill(); }
          for (let k = 0; k < 26; k++) { x.fillStyle = ['#FFD166', '#06D6A0', '#118AB2', '#FFFFFF'][k % 4]; x.beginPath(); x.moveTo(k * 40, 0); x.lineTo(k * 40 + 40, 0); x.lineTo(k * 40 + 20, 36); x.fill(); }
          break;
        case 'neon':
          x.strokeStyle = 'rgba(0,245,212,0.25)'; x.lineWidth = 2; for (let px = 0; px < 1024; px += 32) { x.beginPath(); x.moveTo(px, 140); x.lineTo(px * 1.3 - 150, 256); x.stroke(); }
          x.shadowBlur = 18; for (const [col, y] of [[j.a1, 190], [j.a2, 212]]) { x.shadowColor = col; x.strokeStyle = col; x.lineWidth = 6; x.beginPath(); x.moveTo(0, y); x.lineTo(1024, y - 40); x.stroke(); }
          x.shadowBlur = 0;
          break;
        case 'flag': {
          x.fillStyle = '#0038A8'; x.fillRect(0, 0, 1024, 128); x.fillStyle = '#CE1126'; x.fillRect(0, 128, 1024, 128);
          x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(0, 0); x.lineTo(300, 128); x.lineTo(0, 256); x.fill();
          sun(x, 90, 128, 30, '#FCD116'); star(x, 22, 26, 14, '#FCD116'); star(x, 22, 230, 14, '#FCD116'); star(x, 250, 128, 14, '#FCD116');
          break;
        }
        case 'patok': {
          // racing stripes, checkered flag band, speaker + music-note stickers and an LED glow line
          const dark = j.body !== '#EEF1F6';
          x.fillStyle = j.a1; x.beginPath(); x.moveTo(0, 150); x.lineTo(1024, 40); x.lineTo(1024, 90); x.lineTo(0, 200); x.fill();
          x.fillStyle = j.a2; x.beginPath(); x.moveTo(0, 210); x.lineTo(1024, 100); x.lineTo(1024, 116); x.lineTo(0, 226); x.fill();
          for (let k = 0; k < 64; k++) { x.fillStyle = (k + (k >> 5)) % 2 ? (dark ? '#FFFFFF' : '#111111') : (dark ? '#111111' : '#FFFFFF'); x.fillRect((k % 32) * 32, 232 + (k >> 5) * 12, 32, 12); }
          const speaker = (cx, cy, r) => { x.fillStyle = '#111114'; x.beginPath(); x.roundRect(cx - r, cy - r * 1.3, r * 2, r * 2.6, 8); x.fill(); x.fillStyle = '#2A2A30'; x.beginPath(); x.arc(cx, cy + r * 0.35, r * 0.75, 0, Math.PI * 2); x.fill(); x.fillStyle = '#C9CED6'; x.beginPath(); x.arc(cx, cy + r * 0.35, r * 0.25, 0, Math.PI * 2); x.fill(); x.beginPath(); x.arc(cx, cy - r * 0.75, r * 0.28, 0, Math.PI * 2); x.fill(); };
          speaker(110, 100, 46); speaker(914, 100, 46);
          const note = (nx, ny, col) => { x.fillStyle = col; x.beginPath(); x.ellipse(nx, ny, 12, 9, -0.4, 0, Math.PI * 2); x.fill(); x.fillRect(nx + 8, ny - 46, 5, 46); x.fillRect(nx + 8, ny - 46, 22, 7); };
          note(200, 70, j.a2); note(830, 60, j.a1); note(250, 190, j.a1); note(780, 200, j.a2);
          x.shadowColor = j.a2; x.shadowBlur = 16; x.strokeStyle = j.a2; x.lineWidth = 5; x.beginPath(); x.moveTo(0, 18); x.lineTo(1024, 18); x.stroke(); x.shadowBlur = 0;
          break;
        }
        case 'stripes':
          // modern cooperative livery: two clean bands with a swoosh
          x.fillStyle = j.a1; x.beginPath(); x.moveTo(0, 196); x.bezierCurveTo(340, 176, 680, 214, 1024, 190); x.lineTo(1024, 222); x.bezierCurveTo(680, 246, 340, 208, 0, 228); x.fill();
          x.fillStyle = j.a2; x.fillRect(0, 234, 1024, 10);
          break;
        case 'eco': {
          x.fillStyle = j.a1; x.beginPath(); x.moveTo(0, 186); x.bezierCurveTo(300, 150, 700, 226, 1024, 180); x.lineTo(1024, 220); x.bezierCurveTo(700, 256, 300, 196, 0, 226); x.fill();
          x.fillStyle = j.a2; x.fillRect(0, 236, 1024, 8);
          const leaf = (lx, ly, sc) => { x.save(); x.translate(lx, ly); x.scale(sc, sc); x.fillStyle = j.a1; x.beginPath(); x.moveTo(0, 0); x.quadraticCurveTo(40, -50, 90, -30); x.quadraticCurveTo(60, 20, 0, 0); x.fill(); x.strokeStyle = j.a2; x.lineWidth = 3; x.beginPath(); x.moveTo(0, 0); x.lineTo(70, -26); x.stroke(); x.restore(); };
          leaf(120, 120, 1.2); leaf(880, 120, 1.2);
          break;
        }
        case 'heritage': {
          // modern body, classic soul: hand-painted art panel with the sun and stars and silver horses
          x.fillStyle = j.a1; x.beginPath(); x.roundRect(30, 120, 964, 92, 14); x.fill();
          for (let k = 0; k < 9; k++) { const cx = 80 + k * 108; sun(x, cx, 166, 16, k % 2 ? '#FFFFFF' : j.a2); }
          for (const cx of [60, 964]) star(x, cx, 52, 20, j.a2);
          x.fillStyle = j.a2; x.fillRect(0, 226, 1024, 10);
          break;
        }
        case 'pasko': {
          // Christmas: green band, a row of parols and a string of lights
          x.fillStyle = j.a2; x.fillRect(0, 196, 1024, 40); x.fillStyle = j.a1; x.fillRect(0, 192, 1024, 6); x.fillRect(0, 236, 1024, 6);
          const cols = ['#FCD116', '#FFFFFF', '#80ED99', '#4CC9F0'];
          for (let k = 0; k < 6; k++) { const cx = 60 + k * 180; star(x, cx, 60, 30, cols[k % 4]); star(x, cx, 60, 15, '#C8102E'); x.strokeStyle = cols[k % 4]; x.lineWidth = 4; for (const dx of [-9, 0, 9]) { x.beginPath(); x.moveTo(cx + dx, 80); x.lineTo(cx + dx, 108); x.stroke(); } }
          for (let k = 0; k < 40; k++) { x.fillStyle = ['#FF4D6D', '#FFD23F', '#4CC9F0', '#80ED99'][k % 4]; x.beginPath(); x.arc(k * 26 + 13, 216 + Math.sin(k) * 6, 6, 0, Math.PI * 2); x.fill(); }
          break;
        }
        case 'eloop': {
          // blue skirt with a teal pinstripe and a multicolour pinwheel logo
          x.fillStyle = j.a1; x.fillRect(0, 200, 1024, 56); x.fillStyle = j.a2; x.fillRect(0, 192, 1024, 8);
          const wheel = (cx, cy, r) => { const cols = ['#E63946', '#F4A261', '#FFD23F', '#2A9D8F', '#2438A6', '#7B2FF7']; for (let k = 0; k < 6; k++) { x.fillStyle = cols[k]; x.beginPath(); x.moveTo(cx, cy); x.arc(cx, cy, r, k * Math.PI / 3, k * Math.PI / 3 + 0.8); x.closePath(); x.fill(); } x.fillStyle = '#FFFFFF'; x.beginPath(); x.arc(cx, cy, r * 0.25, 0, Math.PI * 2); x.fill(); };
          wheel(120, 100, 56); wheel(904, 100, 56);
          break;
        }
        case 'edilaw': {
          // retro yellow: a white stripe and a black rocker band, bolts by the name
          x.fillStyle = j.a1; x.fillRect(0, 168, 1024, 14); x.fillStyle = j.a2; x.fillRect(0, 214, 1024, 42);
          const bolt = (bx, by, sc) => { x.save(); x.translate(bx, by); x.scale(sc, sc); x.fillStyle = '#111111'; x.beginPath(); x.moveTo(10, -40); x.lineTo(-14, 6); x.lineTo(2, 6); x.lineTo(-8, 40); x.lineTo(18, -8); x.lineTo(2, -8); x.lineTo(14, -40); x.closePath(); x.fill(); x.restore(); };
          bolt(250, 100, 1.4); bolt(950, 100, 1.4);
          break;
        }
        case 'kalikasan': {
          // green top, yellow lower half with sun, mountains and sea, a blue/red flag stripe
          x.fillStyle = j.a1; x.fillRect(0, 128, 1024, 128);
          x.fillStyle = '#0038A8'; x.fillRect(0, 120, 1024, 8); x.fillStyle = '#CE1126'; x.fillRect(0, 128, 1024, 6);
          sun(x, 120, 70, 34, j.a1);
          for (let k = 0; k < 4; k++) { x.fillStyle = k % 2 ? '#2D6A4F' : '#40916C'; const mx = 830 + k * 65; x.beginPath(); x.moveTo(mx - 90, 230); x.lineTo(mx, 150); x.lineTo(mx + 90, 230); x.fill(); }
          for (let k = 0; k < 3; k++) { x.fillStyle = k % 2 ? '#48CAE4' : '#0077B6'; x.beginPath(); x.moveTo(0, 256); for (let px = 0; px <= 1024; px += 16) x.lineTo(px, 222 + k * 10 + Math.sin(px / 40 + k) * 6); x.lineTo(1024, 256); x.fill(); }
          break;
        }
        case 'ebus': {
          // white bus: a blue and grey swoosh rising to the rear
          x.fillStyle = j.a2; x.beginPath(); x.moveTo(0, 30); x.bezierCurveTo(200, 60, 360, 200, 640, 256); x.lineTo(0, 256); x.fill();
          x.fillStyle = j.a1; x.beginPath(); x.moveTo(0, 90); x.bezierCurveTo(160, 120, 300, 220, 480, 256); x.lineTo(0, 256); x.fill();
          x.fillStyle = j.a1; x.fillRect(0, 240, 1024, 16);
          break;
        }
        case 'ebarangay': {
          // clean white town shuttle: one green stripe and the loop number
          x.fillStyle = j.a1; x.fillRect(0, 206, 1024, 22); x.fillRect(0, 234, 1024, 6);
          x.fillStyle = j.a1; x.beginPath(); x.arc(110, 100, 58, 0, Math.PI * 2); x.fill();
          x.fillStyle = '#FFFFFF'; x.font = `96px ${D}`; x.fillText('13', 110, 108);
          break;
        }
        case 'evigan': {
          // pale yellow with royal blue bands and fine pinstripes, a sun on each end
          x.fillStyle = j.a1; x.fillRect(0, 0, 1024, 22); x.fillRect(0, 204, 1024, 36);
          x.strokeStyle = j.a1; x.lineWidth = 3; for (const y of [32, 194]) { x.beginPath(); x.moveTo(0, y); x.lineTo(1024, y); x.stroke(); }
          x.lineWidth = 2; x.beginPath(); x.roundRect(36, 44, 952, 140, 20); x.stroke();
          sun(x, 120, 114, 30, j.a1); sun(x, 904, 114, 30, j.a1);
          break;
        }
        case 'speed':
          for (const [col, y, h] of [[j.a1, 150, 26], ['#FCBF49', 184, 14], [j.a2, 204, 10]]) { x.fillStyle = col; x.beginPath(); x.moveTo(0, y + 60); x.lineTo(1024, y - 30); x.lineTo(1024, y - 30 + h); x.lineTo(0, y + 60 + h); x.fill(); }
          break;
        case 'gold':
          x.strokeStyle = goldGrad(x, 0, 256); x.lineWidth = 4;
          for (let k = 0; k < 6; k++) { x.beginPath(); for (let px = 0; px <= 1024; px += 12) x.lineTo(px, 30 + k * 40 + Math.sin(px / 40 + k) * 8); x.stroke(); }
          x.fillStyle = 'rgba(26,26,26,0.75)'; x.fillRect(250, 50, 524, 140);
          break;
      }
      const pale = ['eloop', 'ebus', 'ebarangay', 'evigan'].includes(j.motif);
      const fill = j.motif === 'gold' ? goldGrad(x, 60, 170) : j.motif === 'neon' ? j.a1 : j.motif === 'patok' ? j.a2 : pale ? j.a1 : j.motif === 'edilaw' ? '#111111' : '#FFFFFF';
      const stroke = pale || j.motif === 'edilaw' ? '#FFFFFF' : j.motif === 'kalikasan' ? '#0B4F25' : j.motif === 'flag' || j.motif === 'gold' || j.motif === 'neon' || j.motif === 'patok' ? '#000000' : j.a1 === '#FFFFFF' ? '#1B1033' : Palette(j.a1);
      if (j.motif === 'neon' || j.motif === 'patok') { x.shadowColor = j.motif === 'patok' ? j.a1 : j.a1; x.shadowBlur = 20; }
      outlined(x, j.slogan, 600, 110, pale || j.motif === 'edilaw' ? 440 : 560, 110, fill, stroke, 12);
      x.shadowBlur = 0;
      x.fillStyle = j.motif === 'neon' ? j.a2 : j.motif === 'patok' ? (j.body === '#EEF1F6' ? j.a1 : '#FFFFFF') : pale ? (j.motif === 'ebus' ? j.a1 : '#1B1033') : j.motif === 'edilaw' ? '#111111' : j.motif === 'kalikasan' ? '#0B4F25' : '#FFFFFF'; fit(x, j.route, 0, 0, 520, 24, (z) => `900 ${z}px ${B}`); x.fillText(j.route, 600, j.motif === 'evigan' || j.motif === 'ebarangay' ? 172 : 190);
      gloss(x, 1024, 256);
      save('jeepney_side_' + j.id, c);
      // ---- rear 512x416
      [c, x] = cv(512, 416);
      x.fillStyle = j.body; x.fillRect(0, 0, 512, 416);
      if (j.motif === 'flag') { x.fillStyle = '#0038A8'; x.fillRect(0, 0, 512, 208); x.fillStyle = '#CE1126'; x.fillRect(0, 208, 512, 208); }
      x.fillStyle = j.motif === 'gold' ? '#000000' : '#1B1033'; x.fillRect(0, 0, 512, 70);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillStyle = j.rearFg ?? (j.motif === 'gold' ? '#FFD700' : j.a2 === '#FFFFFF' ? '#FFD23F' : j.a2);
      fit(x, j.rear, 0, 0, 480, 44, (z) => `${z}px ${D}`); x.fillText(j.rear, 256, 38);
      x.fillStyle = '#140F1A'; x.fillRect(150, 80, 212, 336);
      x.fillStyle = '#8B1E2D'; x.fillRect(150, 250, 40, 166); x.fillRect(322, 250, 40, 166);
      x.fillStyle = '#ffe9a8'; x.fillRect(200, 84, 112, 6);
      x.fillStyle = j.a1; x.fillRect(0, 370, 150, 12); x.fillRect(362, 370, 150, 12);
      x.fillStyle = '#fff'; x.fillRect(20, 300, 120, 44); x.strokeStyle = '#0A7B3E'; x.lineWidth = 4; x.strokeRect(20, 300, 120, 44);
      x.fillStyle = '#0A7B3E'; fit(x, j.plate, 0, 0, 108, 28, (z) => `900 ${z}px ${B}`); x.fillText(j.plate, 80, 323);
      gloss(x, 512, 416);
      save('jeepney_rear_' + j.id, c);
      // ---- roof sign 512x128
      [c, x] = cv(512, 128);
      x.fillStyle = j.signBg; x.fillRect(0, 0, 512, 128);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      if (j.led) {
        x.fillStyle = j.signFg; x.shadowColor = j.signFg; x.shadowBlur = 12;
        fit(x, j.sign, 0, 0, 470, 64, (z) => `900 ${z}px ${B}`); x.fillText(j.sign, 256, 66); x.shadowBlur = 0;
        x.fillStyle = 'rgba(0,0,0,0.45)'; for (let yy = 0; yy < 128; yy += 6) x.fillRect(0, yy, 512, 2); for (let xx = 0; xx < 512; xx += 6) x.fillRect(xx, 0, 2, 128);
      } else {
        x.fillStyle = j.a1; x.fillRect(0, 0, 512, 10); x.fillRect(0, 118, 512, 10);
        if (j.motif === 'gold') x.fillStyle = goldGrad(x, 20, 110); else x.fillStyle = j.signFg;
        fit(x, j.sign, 0, 0, 470, 84, (z) => `${z}px ${D}`); x.fillText(j.sign, 256, 70);
      }
      save('jeepney_sign_' + j.id, c);
    }
    function Palette(hex) { // darker outline colour
      const n = parseInt(hex.slice(1), 16); const r = (n >> 16) * 0.45, g = ((n >> 8) & 255) * 0.45, b = (n & 255) * 0.45;
      return `rgb(${r | 0},${g | 0},${b | 0})`;
    }
  }
  // -------------------------------------------------- ground surfaces for the new routes
  {
    let [c, x] = cv(256, 256);
    x.fillStyle = '#6A994E'; x.fillRect(0, 0, 256, 256);
    for (let i = 0; i < 2600; i++) { x.fillStyle = ['#7FB069', '#5A8A3F', '#8DBF6A', '#4F7A36'][i % 4]; x.fillRect(Math.random() * 256, Math.random() * 256, 2, 4 + Math.random() * 5); }
    save('grass', c);
    [c, x] = cv(256, 256);
    x.fillStyle = '#E9D8A6'; x.fillRect(0, 0, 256, 256);
    noise(x, 256, 256, 2200, 0.14, true); noise(x, 256, 256, 800, 0.08);
    for (let i = 0; i < 14; i++) { x.fillStyle = 'rgba(255,255,255,0.7)'; x.beginPath(); x.arc(Math.random() * 256, Math.random() * 256, 2, 0, Math.PI * 2); x.fill(); }
    save('sand', c);
  }
  // -------------------------------------------------- Mountain Province: unpaved, muddy, rutted road
  {
    const W = 512, H = 512, roadW = 11.2;
    let [c, x] = cv(W, H);
    const px = (m) => W / 2 + (m / roadW) * W;
    x.fillStyle = '#7A5A3A'; x.fillRect(0, 0, W, H);
    noise(x, W, H, 5000, 0.22); noise(x, W, H, 1600, 0.12, true);
    // darker damp patches and dried lighter crust
    for (let i = 0; i < 26; i++) { x.fillStyle = Math.random() < 0.6 ? 'rgba(60,40,24,0.35)' : 'rgba(160,130,95,0.25)'; x.beginPath(); x.ellipse(Math.random() * W, Math.random() * H, 14 + Math.random() * 46, 20 + Math.random() * 70, Math.random() * 3, 0, Math.PI * 2); x.fill(); }
    // wheel ruts: two per lane, wet and dark, slightly wavy
    for (const lx of [-3.2, 0, 3.2]) for (const off of [-0.85, 0.85]) {
      x.beginPath();
      for (let y = 0; y <= H; y += 8) { const wob = Math.sin((y / H) * Math.PI * 2 + lx * 3 + off) * 7 + Math.sin((y / H) * Math.PI * 6 + off) * 2; y === 0 ? x.moveTo(px(lx + off) + wob, y) : x.lineTo(px(lx + off) + wob, y); }
      x.strokeStyle = 'rgba(70,48,28,0.28)'; x.lineWidth = 30; x.stroke();   // soft trough
      x.strokeStyle = 'rgba(45,30,16,0.35)'; x.lineWidth = 12; x.stroke();   // packed wheel track
      x.strokeStyle = 'rgba(120,140,150,0.10)'; x.lineWidth = 4; x.stroke(); // damp glint
    }
    // muddy puddles
    for (let i = 0; i < 5; i++) { const cx = px(-4.5 + Math.random() * 9), cy = Math.random() * H; x.fillStyle = 'rgba(52,40,30,0.75)'; x.beginPath(); x.ellipse(cx, cy, 16 + Math.random() * 22, 26 + Math.random() * 34, Math.random(), 0, Math.PI * 2); x.fill(); x.fillStyle = 'rgba(150,170,180,0.25)'; x.beginPath(); x.ellipse(cx - 4, cy - 6, 8, 12, 0.3, 0, Math.PI * 2); x.fill(); }
    // gravel and stones
    for (let i = 0; i < 700; i++) { const g = 95 + Math.random() * 45 | 0; x.fillStyle = `rgb(${g},${g - 14},${g - 32})`; x.fillRect(Math.random() * W, Math.random() * H, 2 + Math.random() * 3, 2 + Math.random() * 3); }
    // grassy edges
    for (const side of [-1, 1]) for (let i = 0; i < 260; i++) { x.fillStyle = ['#5A7F3A', '#4F7334', '#6B8F45'][i % 3]; x.fillRect(px(side * (5.0 + Math.random() * 0.6)), Math.random() * H, 2, 5 + Math.random() * 7); }
    save('road_dirt', c);
    // shoulder: red-brown soil with grass tufts and stones
    [c, x] = cv(256, 256);
    x.fillStyle = '#6E5236'; x.fillRect(0, 0, 256, 256); noise(x, 256, 256, 2400, 0.18);
    for (let i = 0; i < 900; i++) { x.fillStyle = ['#557A35', '#4A6B2E', '#6A8F43'][i % 3]; x.fillRect(Math.random() * 256, Math.random() * 256, 2, 4 + Math.random() * 6); }
    for (let i = 0; i < 40; i++) { const g = 110 + Math.random() * 60 | 0; x.fillStyle = `rgb(${g},${g - 6},${g - 18})`; x.beginPath(); x.ellipse(Math.random() * 256, Math.random() * 256, 3 + Math.random() * 5, 2 + Math.random() * 4, Math.random() * 3, 0, Math.PI * 2); x.fill(); }
    save('dirt', c);
    // edge: rough earth bank with rocks (replaces the painted curb)
    [c, x] = cv(256, 32);
    x.fillStyle = '#5E4430'; x.fillRect(0, 0, 256, 32); noise(x, 256, 32, 500, 0.3);
    for (let i = 0; i < 24; i++) { const g = 100 + Math.random() * 70 | 0; x.fillStyle = `rgb(${g},${g - 8},${g - 20})`; x.beginPath(); x.ellipse(Math.random() * 256, 8 + Math.random() * 18, 4 + Math.random() * 7, 3 + Math.random() * 5, 0, 0, Math.PI * 2); x.fill(); }
    save('curb_dirt', c);
  }
  // -------------------------------------------------- Phase 2 UI icons
  {
    const icon = (name, w, h, draw) => { const [c, x] = cv(w, h); draw(x, w, h); save(name, c); };
    const disc = (x, col) => { x.fillStyle = col; x.strokeStyle = '#1b1033'; x.lineWidth = 8; x.beginPath(); x.arc(64, 64, 56, 0, Math.PI * 2); x.fill(); x.stroke(); };
    icon('ui_pu_Magnet', 128, 128, (x) => { disc(x, '#FFE3E8'); x.lineWidth = 22; x.strokeStyle = '#E63946'; x.beginPath(); x.arc(64, 58, 26, Math.PI, 0); x.stroke(); x.fillStyle = '#E63946'; x.fillRect(27, 58, 22, 22); x.fillRect(79, 58, 22, 22); x.fillStyle = '#ddd'; x.fillRect(27, 80, 22, 14); x.fillRect(79, 80, 22, 14); });
    icon('ui_pu_Shield', 128, 128, (x) => { disc(x, '#DFF6FF'); x.fillStyle = '#4CC9F0'; x.strokeStyle = '#1b1033'; x.lineWidth = 6; x.beginPath(); x.moveTo(64, 22); x.lineTo(98, 36); x.quadraticCurveTo(98, 86, 64, 106); x.quadraticCurveTo(30, 86, 30, 36); x.closePath(); x.fill(); x.stroke(); x.fillStyle = '#fff'; x.fillRect(58, 42, 12, 44); x.fillRect(44, 56, 40, 12); });
    icon('ui_pu_Turbo', 128, 128, (x) => { disc(x, '#FFF1DB'); x.fillStyle = '#FF9F1C'; x.strokeStyle = '#1b1033'; x.lineWidth = 6; x.beginPath(); x.moveTo(72, 18); x.lineTo(36, 70); x.lineTo(60, 70); x.lineTo(52, 110); x.lineTo(92, 54); x.lineTo(68, 54); x.closePath(); x.fill(); x.stroke(); });
    icon('ui_pu_DoubleCoins', 128, 128, (x) => { disc(x, '#FFF6CC'); x.fillStyle = '#FFC928'; x.strokeStyle = '#8a5a00'; x.lineWidth = 6; x.beginPath(); x.arc(54, 70, 28, 0, Math.PI * 2); x.fill(); x.stroke(); x.beginPath(); x.arc(76, 54, 28, 0, Math.PI * 2); x.fill(); x.stroke(); x.fillStyle = '#1b1033'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = `44px ${D}`; x.fillText('x2', 76, 58); });
    icon('ui_pu_PassengerBonus', 128, 128, (x) => { disc(x, '#DDFBEA'); x.fillStyle = '#2A9D8F'; x.beginPath(); x.arc(56, 44, 16, 0, Math.PI * 2); x.fill(); x.beginPath(); x.roundRect(32, 64, 48, 40, 14); x.fill(); x.fillStyle = '#18C06A'; x.fillRect(86, 46, 12, 36); x.fillRect(74, 58, 36, 12); });
    icon('ui_pu_RepairKit', 128, 128, (x) => { disc(x, '#FFE0DE'); x.fillStyle = '#D62828'; x.strokeStyle = '#1b1033'; x.lineWidth = 6; x.beginPath(); x.roundRect(26, 38, 76, 56, 10); x.fill(); x.stroke(); x.fillStyle = '#fff'; x.fillRect(56, 46, 16, 40); x.fillRect(44, 58, 40, 16); });
    icon('ui_gas', 128, 128, (x) => { x.fillStyle = '#1b1033'; x.beginPath(); x.moveTo(64, 14); x.lineTo(104, 64); x.lineTo(80, 64); x.lineTo(80, 112); x.lineTo(48, 112); x.lineTo(48, 64); x.lineTo(24, 64); x.closePath(); x.fill(); });
    // garage: tarpaulin sign and a no-smoking sign
    icon('garage_tarp', 1024, 256, (x, w, h) => { const g = x.createLinearGradient(0, 0, w, 0); g.addColorStop(0, '#0038a8'); g.addColorStop(1, '#0b5ed7'); x.fillStyle = g; x.fillRect(0, 0, w, h);
      x.fillStyle = '#fcd116'; x.fillRect(0, 0, w, 14); x.fillRect(0, h - 14, w, 14); x.fillStyle = '#ce1126'; x.fillRect(0, 14, w, 8); x.fillRect(0, h - 22, w, 8);
      x.textAlign = 'center'; x.textBaseline = 'middle'; outlined(x, 'TALYER NI MANG KANOR', w / 2, 98, 960, 92, '#fcd116', '#1b1033', 10);
      x.fillStyle = '#ffffff'; fit(x, 'KAHA · MAKINA · PINTURA · VULCANIZING · CHROME', 0, 0, 900, 40, (z) => `800 ${z}px ${B}`); x.fillText('KAHA · MAKINA · PINTURA · VULCANIZING · CHROME', w / 2, 178);
      x.fillStyle = 'rgba(255,255,255,0.8)'; fit(x, 'JEEPNEY SPECIALIST · BUKAS ARAW-ARAW', 0, 0, 640, 26, (z) => `700 ${z}px ${B}`); x.fillText('JEEPNEY SPECIALIST · BUKAS ARAW-ARAW', w / 2, 216); });
    icon('garage_nosmoking', 256, 128, (x, w, h) => { x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, h); x.strokeStyle = '#d62828'; x.lineWidth = 8; x.strokeRect(4, 4, w - 8, h - 8);
      x.beginPath(); x.arc(52, 64, 34, 0, Math.PI * 2); x.stroke(); x.fillStyle = '#333'; x.fillRect(30, 60, 40, 9); x.beginPath(); x.moveTo(28, 40); x.lineTo(76, 88); x.stroke();
      x.fillStyle = '#d62828'; x.textAlign = 'center'; x.textBaseline = 'middle'; fit(x, 'BAWAL', 0, 0, 150, 34, (z) => `900 ${z}px ${B}`); x.fillText('BAWAL', 170, 46); fit(x, 'MANIGARILYO', 0, 0, 150, 22, (z) => `900 ${z}px ${B}`); x.fillText('MANIGARILYO', 170, 84); });
    // on-screen steering wheel: chunky jeepney wheel – wrapped rim, three chrome spokes, a sun-and-stars
    // horn pad, and a yellow marker at the top so the rotation is always readable
    icon('ui_wheel', 512, 512, (x, w, h) => {
      const c = 256, R = 236;
      x.save(); x.translate(c, c);
      x.fillStyle = 'rgba(0,0,0,0.28)'; x.beginPath(); x.arc(6, 10, R, 0, Math.PI * 2); x.arc(6, 10, R - 52, 0, Math.PI * 2, true); x.fill(); // shadow under the rim only
      const rim = x.createRadialGradient(0, 0, R - 50, 0, 0, R); rim.addColorStop(0, '#2b2d42'); rim.addColorStop(0.5, '#3d405b'); rim.addColorStop(1, '#1b1033');
      x.fillStyle = rim; x.beginPath(); x.arc(0, 0, R, 0, Math.PI * 2); x.arc(0, 0, R - 52, 0, Math.PI * 2, true); x.fill();
      x.strokeStyle = 'rgba(255,255,255,0.18)'; x.lineWidth = 6; for (let a = 0; a < Math.PI * 2; a += Math.PI / 18) { x.beginPath(); x.arc(0, 0, R - 26, a, a + 0.08); x.stroke(); } // wrap stitching
      x.strokeStyle = '#c9ced6'; x.lineWidth = 8; x.beginPath(); x.arc(0, 0, R - 54, 0, Math.PI * 2); x.stroke(); // chrome inner ring
      x.fillStyle = '#fcd116'; x.strokeStyle = '#1b1033'; x.lineWidth = 6; x.beginPath(); x.roundRect(-16, -R - 2, 32, 56, 10); x.fill(); x.stroke(); // top marker
      for (const a of [Math.PI / 2, Math.PI / 2 + 2.2, Math.PI / 2 - 2.2]) { x.save(); x.rotate(a); const g = x.createLinearGradient(0, -22, 0, 22); g.addColorStop(0, '#e9ecef'); g.addColorStop(0.5, '#9aa0a6'); g.addColorStop(1, '#e9ecef'); x.fillStyle = g; x.strokeStyle = '#1b1033'; x.lineWidth = 5; x.beginPath(); x.roundRect(50, -22, R - 110, 44, 14); x.fill(); x.stroke(); x.restore(); }
      x.fillStyle = '#1b1033'; x.beginPath(); x.arc(0, 0, 92, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#ce1126'; x.beginPath(); x.arc(0, 0, 80, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#0038a8'; x.beginPath(); x.arc(0, 0, 80, Math.PI, Math.PI * 2); x.fill();
      x.fillStyle = '#fcd116'; x.beginPath(); for (let i = 0; i < 16; i++) { const a = i * Math.PI / 8, r = i % 2 ? 30 : 52; x.lineTo(Math.cos(a) * r, Math.sin(a) * r); } x.closePath(); x.fill();
      x.restore();
    });
        // steering buttons: bold white arrows (the button itself is slate grey)
    for (const [name, dir] of [['ui_steer_left', -1], ['ui_steer_right', 1]]) icon(name, 128, 128, (x) => { x.save(); x.translate(64, 64); x.scale(dir, 1); x.strokeStyle = '#ffffff'; x.lineWidth = 15; x.lineCap = 'round'; x.lineJoin = 'round'; x.beginPath(); x.moveTo(-40, 0); x.lineTo(40, 0); x.moveTo(8, -32); x.lineTo(40, 0); x.lineTo(8, 32); x.stroke(); x.restore(); });
    icon('ui_brake', 128, 128, (x) => { x.fillStyle = '#1b1033'; x.beginPath(); for (let i = 0; i < 8; i++) { const a = Math.PI / 8 + i * Math.PI / 4; x.lineTo(64 + Math.cos(a) * 54, 64 + Math.sin(a) * 54); } x.fill(); x.fillStyle = '#fff'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = `34px ${D}`; x.fillText('STOP', 64, 68); });
    icon('ui_lock', 128, 128, (x) => { x.strokeStyle = '#1b1033'; x.lineWidth = 14; x.beginPath(); x.arc(64, 52, 24, Math.PI, 0); x.stroke(); x.fillStyle = '#1b1033'; x.beginPath(); x.roundRect(28, 52, 72, 56, 10); x.fill(); x.fillStyle = '#FCD116'; x.beginPath(); x.arc(64, 78, 9, 0, Math.PI * 2); x.fill(); });
    icon('ui_check', 128, 128, (x) => { disc(x, '#18C06A'); x.strokeStyle = '#fff'; x.lineWidth = 16; x.lineCap = 'round'; x.beginPath(); x.moveTo(38, 66); x.lineTo(56, 86); x.lineTo(92, 44); x.stroke(); });
    icon('ui_trophy', 128, 128, (x) => { x.fillStyle = '#FFC928'; x.strokeStyle = '#1b1033'; x.lineWidth = 6; x.beginPath(); x.moveTo(34, 20); x.lineTo(94, 20); x.lineTo(90, 60); x.quadraticCurveTo(64, 84, 38, 60); x.closePath(); x.fill(); x.stroke(); x.fillRect(56, 76, 16, 20); x.beginPath(); x.roundRect(36, 96, 56, 16, 4); x.fill(); x.stroke(); x.beginPath(); x.arc(28, 36, 12, 0.5 * Math.PI, 1.6 * Math.PI); x.stroke(); x.beginPath(); x.arc(100, 36, 12, 1.4 * Math.PI, 0.5 * Math.PI); x.stroke(); });
    icon('ui_star', 128, 128, (x) => { star(x, 64, 66, 54, '#1b1033'); star(x, 64, 66, 44, '#FFD23F'); });
    // ---- menu button icons (white with ink outline, sit on coloured buttons)
    const ink = '#1b1033';
    const pen = (x, w = 10) => { x.strokeStyle = ink; x.lineWidth = w; x.lineJoin = 'round'; x.lineCap = 'round'; };
    icon('ui_m_play', 128, 128, (x) => { pen(x, 10); x.fillStyle = '#fff'; x.beginPath(); x.moveTo(36, 20); x.lineTo(108, 64); x.lineTo(36, 108); x.closePath(); x.stroke(); x.fill(); });
    icon('ui_m_garage', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.moveTo(10, 56); x.lineTo(64, 16); x.lineTo(118, 56); x.lineTo(118, 112); x.lineTo(10, 112); x.closePath(); x.stroke(); x.fill(); x.fillStyle = '#FFD23F'; x.beginPath(); x.roundRect(30, 62, 68, 50, 4); x.fill(); x.stroke(); x.lineWidth = 5; for (const y of [76, 90]) { x.beginPath(); x.moveTo(32, y); x.lineTo(96, y); x.stroke(); } });
    icon('ui_m_missions', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.roundRect(22, 18, 84, 100, 12); x.fill(); x.stroke(); x.fillStyle = '#FFD23F'; x.beginPath(); x.roundRect(44, 8, 40, 20, 6); x.fill(); x.stroke(); x.strokeStyle = '#18C06A'; x.lineWidth = 9; for (const y of [52, 84]) { x.beginPath(); x.moveTo(36, y); x.lineTo(46, y + 10); x.lineTo(62, y - 8); x.stroke(); } pen(x, 7); for (const y of [56, 88]) { x.beginPath(); x.moveTo(72, y); x.lineTo(92, y); x.stroke(); } });
    icon('ui_m_routes', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.moveTo(64, 118); x.bezierCurveTo(20, 70, 20, 14, 64, 12); x.bezierCurveTo(108, 14, 108, 70, 64, 118); x.closePath(); x.fill(); x.stroke(); x.fillStyle = '#FF5A5F'; x.beginPath(); x.arc(64, 50, 16, 0, Math.PI * 2); x.fill(); x.stroke(); });
    icon('ui_m_shop', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.moveTo(18, 42); x.lineTo(110, 42); x.lineTo(100, 116); x.lineTo(28, 116); x.closePath(); x.fill(); x.stroke(); x.beginPath(); x.arc(64, 42, 22, Math.PI, 0); x.stroke(); x.fillStyle = '#B565F2'; x.save(); x.translate(64, 80); x.rotate(Math.PI / 4); x.fillRect(-13, -13, 26, 26); x.strokeRect(-13, -13, 26, 26); x.restore(); });
    icon('ui_m_settings', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2; const r = i % 2 ? 42 : 56; x.lineTo(64 + Math.cos(a) * r, 64 + Math.sin(a) * r); } x.closePath(); x.fill(); x.stroke(); x.fillStyle = '#8A8199'; x.beginPath(); x.arc(64, 64, 16, 0, Math.PI * 2); x.fill(); x.stroke(); });
    icon('ui_m_daily', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.roundRect(14, 24, 100, 92, 12); x.fill(); x.stroke(); x.fillStyle = '#FF5A5F'; x.beginPath(); x.roundRect(14, 24, 100, 28, [12, 12, 0, 0]); x.fill(); x.stroke(); x.fillStyle = ink; x.fillRect(36, 12, 10, 24); x.fillRect(82, 12, 10, 24); x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = `52px ${D}`; x.fillText('1', 64, 92); });
    icon('ui_m_rank', 128, 128, (x) => { pen(x, 7); const bar = (bx, h, col) => { x.fillStyle = col; x.beginPath(); x.roundRect(bx, 116 - h, 34, h, 4); x.fill(); x.stroke(); }; bar(10, 50, '#C0C7D1'); bar(47, 80, '#FFD23F'); bar(84, 36, '#E59866'); star(x, 64, 22, 18, ink); star(x, 64, 22, 13, '#fff'); });
    // career: a driver's license card with a star
    icon('ui_m_career', 128, 128, (x) => { pen(x, 7); x.fillStyle = '#fff'; x.beginPath(); x.roundRect(8, 26, 112, 78, 12); x.fill(); x.stroke(); x.fillStyle = '#3A86FF'; x.beginPath(); x.roundRect(8, 26, 112, 20, [12, 12, 0, 0]); x.fill(); x.stroke(); x.fillStyle = '#FFD23F'; x.beginPath(); x.roundRect(18, 54, 34, 40, 6); x.fill(); x.stroke(); pen(x, 6); for (const y of [62, 76, 90]) { x.beginPath(); x.moveTo(62, y); x.lineTo(y === 90 ? 86 : 106, y); x.stroke(); } star(x, 104, 92, 20, ink); star(x, 104, 92, 14, '#FFD23F'); });
    // game modes: a stopwatch with a crescent moon
    icon('ui_m_modes', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.arc(58, 70, 44, 0, Math.PI * 2); x.fill(); x.stroke(); x.fillStyle = ink; x.fillRect(50, 14, 16, 14); x.fillRect(42, 8, 32, 8); pen(x, 8); x.beginPath(); x.moveTo(58, 70); x.lineTo(58, 42); x.moveTo(58, 70); x.lineTo(78, 82); x.stroke(); x.fillStyle = '#FFD23F'; x.beginPath(); x.arc(100, 36, 22, 0, Math.PI * 2); x.fill(); x.stroke(); x.fillStyle = '#2E3A87'; x.beginPath(); x.arc(110, 30, 18, 0, Math.PI * 2); x.fill(); });
    icon('ui_m_account', 128, 128, (x) => { pen(x, 8); x.fillStyle = '#fff'; x.beginPath(); x.arc(64, 40, 24, 0, Math.PI * 2); x.fill(); x.stroke(); x.beginPath(); x.moveTo(18, 118); x.bezierCurveTo(18, 70, 110, 70, 110, 118); x.closePath(); x.fill(); x.stroke(); });
    // route thumbnails 360x200
    icon('ui_route_manila', 360, 200, (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#9fd3f7'); g.addColorStop(1, '#ffe3b8'); x.fillStyle = g; x.fillRect(0, 0, w, h); const cols = ['#F6BD60', '#F28482', '#BDE0FE', '#CDB4DB', '#84A59D']; for (let i = 0; i < 9; i++) { x.fillStyle = cols[i % 5]; const bh = 60 + (i * 37) % 90; x.fillRect(i * 40, h - 40 - bh, 38, bh); x.fillStyle = 'rgba(30,50,80,0.6)'; for (let r = 0; r < bh / 22 - 1; r++) x.fillRect(i * 40 + 8, h - 40 - bh + 10 + r * 22, 22, 10); } x.fillStyle = '#45474e'; x.fillRect(0, h - 40, w, 40); x.fillStyle = '#fff'; for (let i = 0; i < 9; i++) x.fillRect(i * 44 + 10, h - 22, 22, 4); });
    icon('ui_route_provincial', 360, 200, (x, w, h) => { x.fillStyle = '#b8e0f6'; x.fillRect(0, 0, w, h); x.fillStyle = '#6C9A8B'; for (const [mx, mh] of [[60, 90], [170, 120], [290, 80]]) { x.beginPath(); x.moveTo(mx - 90, 130); x.lineTo(mx, 130 - mh); x.lineTo(mx + 90, 130); x.fill(); } x.fillStyle = '#7CB518'; x.fillRect(0, 120, w, 80); x.strokeStyle = '#5C9E1F'; x.lineWidth = 3; for (let i = 0; i < 12; i++) { x.beginPath(); x.moveTo(0, 130 + i * 6); x.lineTo(w, 126 + i * 6); x.stroke(); } x.fillStyle = '#8D6E4F'; x.fillRect(270, 70, 8, 70); x.fillStyle = '#2D6A4F'; for (let i = 0; i < 6; i++) { x.save(); x.translate(274, 70); x.rotate(i * 1.05); x.fillRect(0, -4, 40, 8); x.restore(); } x.fillStyle = '#D4A373'; x.fillRect(60, 100, 50, 30); x.fillStyle = '#9C7A3C'; x.beginPath(); x.moveTo(50, 102); x.lineTo(85, 75); x.lineTo(120, 102); x.fill(); });
    icon('ui_route_mountain', 360, 200, (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#9bb7c9'); g.addColorStop(1, '#dfe8e4'); x.fillStyle = g; x.fillRect(0, 0, w, h); x.fillStyle = '#5E7F74'; for (const [mx, mh] of [[40, 110], [150, 150], [270, 125], [350, 95]]) { x.beginPath(); x.moveTo(mx - 110, 150); x.lineTo(mx, 150 - mh); x.lineTo(mx + 110, 150); x.fill(); } x.fillStyle = 'rgba(255,255,255,0.45)'; x.fillRect(0, 95, w, 18); x.fillStyle = '#4F7A3A'; x.fillRect(0, 115, w, h - 115); x.fillStyle = '#6A994E'; for (let i = 0; i < 5; i++) x.fillRect(0, 118 + i * 8, w, 6); x.fillStyle = '#7A5A3A'; x.beginPath(); x.moveTo(140, h); x.lineTo(175, 150); x.lineTo(195, 150); x.lineTo(240, h); x.fill(); x.strokeStyle = '#4A3420'; x.lineWidth = 3; x.beginPath(); x.moveTo(160, h); x.lineTo(181, 150); x.moveTo(220, h); x.lineTo(190, 150); x.stroke(); x.fillStyle = '#1F4D3A'; for (const [tx, th] of [[40, 70], [70, 55], [300, 75], [330, 58], [110, 45], [265, 50]]) { x.beginPath(); x.moveTo(tx - 14, h - 10); x.lineTo(tx, h - 10 - th); x.lineTo(tx + 14, h - 10); x.fill(); } });
    icon('ui_route_edsa', 360, 200, (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#1b2a55'); g.addColorStop(0.55, '#ff8a5b'); g.addColorStop(1, '#ffd29d'); x.fillStyle = g; x.fillRect(0, 0, w, h);
      for (let i = 0; i < 8; i++) { const bh = 60 + (i * 53) % 90; x.fillStyle = i % 2 ? '#2b3a67' : '#394b7d'; x.fillRect(i * 46, 140 - bh, 42, bh); x.fillStyle = '#ffd98a'; for (let r = 0; r < bh / 14 - 1; r++) for (let c2 = 0; c2 < 3; c2++) if ((r + c2 + i) % 3) x.fillRect(i * 46 + 5 + c2 * 12, 140 - bh + 6 + r * 14, 7, 6); }
      x.fillStyle = '#8d939c'; x.fillRect(0, 96, w, 14); for (let i = 0; i < 5; i++) x.fillRect(20 + i * 80, 110, 12, 40); x.fillStyle = '#e9edf2'; x.fillRect(60, 84, 150, 12); x.fillStyle = '#2b6cb0'; x.fillRect(60, 90, 150, 4);
      x.fillStyle = '#3a3d44'; x.fillRect(0, 150, w, 50); for (let i = 0; i < 9; i++) { x.fillStyle = ['#e63946', '#f1faee', '#ffd60a', '#457b9d'][i % 4]; x.fillRect(i * 42 + 4, 158 + (i % 2) * 16, 30, 12); x.fillStyle = '#ff2a2a'; x.fillRect(i * 42 + 4, 166 + (i % 2) * 16, 6, 4); x.fillRect(i * 42 + 28, 166 + (i % 2) * 16, 6, 4); } });
    icon('ui_route_cebu', 360, 200, (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#7fc8f8'); g.addColorStop(1, '#e8f6ff'); x.fillStyle = g; x.fillRect(0, 0, w, h);
      x.fillStyle = '#5f8f6a'; x.beginPath(); x.moveTo(0, 110); x.quadraticCurveTo(90, 40, 180, 100); x.quadraticCurveTo(270, 50, 360, 105); x.lineTo(360, 130); x.lineTo(0, 130); x.fill();
      const cols = ['#f4d35e', '#ee964b', '#f95738', '#faf0ca', '#0d3b66']; for (let i = 0; i < 7; i++) { const bh = 40 + (i * 37) % 70; x.fillStyle = cols[i % 5]; x.fillRect(150 + i * 30, 140 - bh, 28, bh); x.fillStyle = 'rgba(20,40,70,0.5)'; for (let r = 0; r < bh / 12 - 1; r++) x.fillRect(150 + i * 30 + 6, 140 - bh + 6 + r * 12, 16, 5); }
      x.fillStyle = '#1f7ea1'; x.fillRect(0, 130, 150, 30); x.fillStyle = '#4cc9f0'; x.fillRect(0, 150, 150, 10); x.fillStyle = '#45474e'; x.fillRect(0, 160, w, 40); x.fillStyle = '#fff'; for (let i = 0; i < 9; i++) x.fillRect(i * 44 + 10, 178, 22, 4);
      x.fillStyle = '#8D6E4F'; x.fillRect(40, 96, 6, 40); x.fillStyle = '#40916C'; for (let i = 0; i < 6; i++) { x.save(); x.translate(43, 96); x.rotate(i * 1.05); x.fillRect(0, -3, 28, 6); x.restore(); } });
    icon('ui_route_baguio', 360, 200, (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#b9c9d6'); g.addColorStop(1, '#e7eef0'); x.fillStyle = g; x.fillRect(0, 0, w, h);
      x.fillStyle = '#5b7b6f'; x.beginPath(); x.moveTo(0, 120); x.lineTo(80, 50); x.lineTo(170, 110); x.lineTo(260, 40); x.lineTo(360, 100); x.lineTo(360, 200); x.lineTo(0, 200); x.fill();
      const houses = ['#e76f51', '#f4a261', '#e9c46a', '#2a9d8f', '#ffffff', '#d62828', '#8ecae6']; for (let i = 0; i < 16; i++) { const hx = 150 + (i % 6) * 34 + (i * 7) % 12, hy = 70 + Math.floor(i / 6) * 26 + (i % 3) * 6; x.fillStyle = houses[i % houses.length]; x.fillRect(hx, hy, 24, 18); x.fillStyle = '#5a3e36'; x.beginPath(); x.moveTo(hx - 3, hy); x.lineTo(hx + 12, hy - 9); x.lineTo(hx + 27, hy); x.fill(); }
      x.fillStyle = '#1f4d3a'; for (const [tx, th] of [[20, 80], [50, 64], [85, 90], [115, 70], [330, 76], [300, 60]]) { x.beginPath(); x.moveTo(tx - 14, 170); x.lineTo(tx, 170 - th); x.lineTo(tx + 14, 170); x.fill(); }
      x.fillStyle = 'rgba(255,255,255,0.45)'; x.fillRect(0, 120, w, 16); x.fillStyle = '#45474e'; x.beginPath(); x.moveTo(140, h); x.lineTo(175, 150); x.lineTo(205, 150); x.lineTo(250, h); x.fill(); });
    icon('ui_route_fiesta', 360, 200, (x, w, h) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#5fb8f0'); g.addColorStop(1, '#ffe7b3'); x.fillStyle = g; x.fillRect(0, 0, w, h);
      // church facade, bahay na bato rows, banderitas, a parade float and the road
      x.fillStyle = '#efe3c8'; x.fillRect(140, 40, 80, 110); x.beginPath(); x.moveTo(132, 44); x.lineTo(180, 10); x.lineTo(228, 44); x.fill(); x.fillStyle = '#8a5a3c'; x.fillRect(168, 105, 24, 45); x.beginPath(); x.arc(180, 105, 12, Math.PI, 0); x.fill(); x.fillStyle = '#c9a227'; x.fillRect(176, 52, 8, 22); x.fillRect(170, 58, 20, 6);
      for (const [hx, col] of [[0, '#e9c46a'], [62, '#f4a261'], [242, '#a8dadc'], [300, '#e76f51']]) { x.fillStyle = '#6b4f35'; x.fillRect(hx, 95, 58, 60); x.fillStyle = col; x.fillRect(hx, 70, 58, 30); x.fillStyle = '#fff6e0'; for (let k = 0; k < 3; k++) x.fillRect(hx + 6 + k * 18, 76, 12, 16); x.fillStyle = '#7a2e1a'; x.fillRect(hx - 3, 64, 64, 8); }
      const fl = ['#d62828', '#fcd116', '#0038a8', '#2a9d8f', '#ffffff', '#f77f00']; for (let row = 0; row < 3; row++) { const y0 = 18 + row * 22; x.strokeStyle = '#555'; x.lineWidth = 1; x.beginPath(); x.moveTo(0, y0); x.quadraticCurveTo(180, y0 + 18, 360, y0); x.stroke(); for (let i = 0; i < 24; i++) { const fx = i * 15 + 4, fy = y0 + Math.sin((fx / 360) * Math.PI) * 9; x.fillStyle = fl[(i + row) % fl.length]; x.beginPath(); x.moveTo(fx, fy); x.lineTo(fx + 10, fy); x.lineTo(fx + 5, fy + 10); x.fill(); } }
      x.fillStyle = '#45474e'; x.fillRect(0, 155, w, 45); x.fillStyle = '#fff'; for (let i = 0; i < 9; i++) x.fillRect(i * 44 + 10, 176, 22, 4);
      x.fillStyle = '#ff5d8f'; x.fillRect(220, 132, 90, 30); x.fillStyle = '#fcd116'; x.beginPath(); x.arc(265, 128, 20, Math.PI, 0); x.fill(); x.fillStyle = '#2a9d8f'; x.fillRect(214, 158, 102, 6); x.fillStyle = '#222'; for (const wx of [232, 298]) { x.beginPath(); x.arc(wx, 166, 6, 0, Math.PI * 2); x.fill(); } });
    // fiesta arch over the road: "MALIGAYANG PIYESTA!" on a bright painted board
    icon('fiesta_arch', 1024, 256, (x, w, h) => { x.fillStyle = '#9b1d64'; x.fillRect(0, 0, w, h); x.fillStyle = '#fcd116'; x.fillRect(0, 0, w, 18); x.fillRect(0, h - 18, w, 18);
      const fl = ['#d62828', '#fcd116', '#0038a8', '#2a9d8f', '#ffffff']; for (let i = 0; i < 40; i++) { x.fillStyle = fl[i % 5]; x.beginPath(); x.moveTo(i * 26, 18); x.lineTo(i * 26 + 22, 18); x.lineTo(i * 26 + 11, 40); x.fill(); }
      x.textAlign = 'center'; x.textBaseline = 'middle'; outlined(x, 'MALIGAYANG PIYESTA!', w / 2, 128, 940, 110, '#fcd116', '#3a0a24', 10);
      x.fillStyle = '#ffffff'; fit(x, 'BRGY. SAN ISIDRO · MABUHAY!', 0, 0, 700, 30, (z) => `800 ${z}px ${B}`); x.fillText('BRGY. SAN ISIDRO · MABUHAY!', w / 2, 205); });
    icon('light_pool', 128, 128, (x, w, h) => { const g = x.createRadialGradient(64, 64, 2, 64, 64, 63); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.35, 'rgba(255,255,255,0.65)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, w, h); });
    icon('light_beam', 128, 256, (x, w, h) => { const g = x.createLinearGradient(0, h, 0, 0); g.addColorStop(0, 'rgba(255,255,255,0.95)'); g.addColorStop(0.6, 'rgba(255,255,255,0.45)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.beginPath(); x.moveTo(52, h); x.lineTo(76, h); x.lineTo(124, 0); x.lineTo(4, 0); x.closePath(); x.fill(); x.globalCompositeOperation = 'destination-in'; const s = x.createLinearGradient(0, 0, w, 0); s.addColorStop(0, 'rgba(0,0,0,0)'); s.addColorStop(0.3, 'rgba(0,0,0,1)'); s.addColorStop(0.7, 'rgba(0,0,0,1)'); s.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = s; x.fillRect(0, 0, w, h); x.globalCompositeOperation = 'source-over'; });
    icon('ui_route_beach', 360, 200, (x, w, h) => { x.fillStyle = '#7fd6f7'; x.fillRect(0, 0, w, h); x.fillStyle = '#FFF3B0'; x.beginPath(); x.arc(290, 50, 26, 0, Math.PI * 2); x.fill(); x.fillStyle = '#1F7EA1'; x.fillRect(0, 100, w, 60); x.fillStyle = '#4CC9F0'; x.fillRect(0, 140, w, 20); x.fillStyle = '#E9D8A6'; x.fillRect(0, 160, w, 40); x.fillStyle = '#fff'; x.fillRect(90, 120, 60, 10); x.fillStyle = '#EF476F'; x.fillRect(95, 112, 50, 10); x.fillStyle = '#8D6E4F'; x.fillRect(40, 90, 8, 80); x.fillStyle = '#40916C'; for (let i = 0; i < 6; i++) { x.save(); x.translate(44, 90); x.rotate(i * 1.05); x.fillRect(0, -4, 38, 8); x.restore(); } });
  }
  // -------------------------------------------------- soft particle dot + MMDA sign + speech bubble
  {
    let [c, x] = cv(64, 64);
    const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.45, 'rgba(255,255,255,0.75)'); g.addColorStop(1, 'rgba(255,255,255,0)');
    x.fillStyle = g; x.fillRect(0, 0, 64, 64);
    save('particle_dot', c);
    [c, x] = cv(64, 64);
    x.translate(32, 32); x.fillStyle = '#fff'; x.beginPath(); for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4, r = i % 2 ? 9 : 31; x.lineTo(Math.cos(a) * r, Math.sin(a) * r); } x.fill();
    save('particle_star', c);
    [c, x] = cv(512, 256);
    x.fillStyle = '#0038A8'; x.fillRect(0, 0, 512, 256); x.strokeStyle = '#FFFFFF'; x.lineWidth = 10; x.strokeRect(8, 8, 496, 240);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillStyle = '#FFFFFF'; fit(x, 'MMDA', 0, 0, 440, 110, (z) => `${z}px ${D}`); x.fillText('MMDA', 256, 96);
    x.fillStyle = '#FCD116'; fit(x, 'CHECKPOINT', 0, 0, 460, 64, (z) => `${z}px ${D}`); x.fillText('CHECKPOINT', 256, 186);
    save('mmda_sign', c);
    // police / city traffic enforcer checkpoint signs (MMDA only in Metro Manila)
    for (const [name, bg, border, t1, t2, c1, c2] of [['police_sign', '#14213D', '#FFFFFF', 'POLICE', 'CHECKPOINT', '#FFFFFF', '#FCD116'], ['enforcer_sign', '#F77F00', '#1B1033', 'TRAFFIC', 'ENFORCER', '#1B1033', '#FFFFFF'], ['tanod_sign', '#7B1E3A', '#FCD116', 'BARANGAY', 'CHECKPOINT', '#FFFFFF', '#FCD116']]) {
      [c, x] = cv(512, 256);
      x.fillStyle = bg; x.fillRect(0, 0, 512, 256); x.strokeStyle = border; x.lineWidth = 10; x.strokeRect(8, 8, 496, 240);
      x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillStyle = c1; fit(x, t1, 0, 0, 440, 104, (z) => `${z}px ${D}`); x.fillText(t1, 256, 96);
      x.fillStyle = c2; fit(x, t2, 0, 0, 460, 64, (z) => `${z}px ${D}`); x.fillText(t2, 256, 186);
      save(name, c);
    }
    // gas station: tall pylon sign with the name and (expensive!) LED prices
    [c, x] = cv(512, 640);
    x.fillStyle = '#0E7C86'; x.fillRect(0, 0, 512, 640); x.fillStyle = '#FF8C1A'; x.fillRect(0, 0, 512, 22); x.fillRect(0, 250, 512, 14);
    x.textAlign = 'center'; x.textBaseline = 'middle';
    // pump icon
    x.fillStyle = '#FFFFFF'; x.beginPath(); x.roundRect(40, 60, 90, 150, 12); x.fill(); x.fillStyle = '#0E7C86'; x.fillRect(56, 80, 58, 40);
    x.strokeStyle = '#FFFFFF'; x.lineWidth = 12; x.beginPath(); x.moveTo(130, 100); x.lineTo(160, 100); x.lineTo(160, 190); x.stroke();
    x.fillStyle = '#FFFFFF'; fit(x, 'GASOLINAHAN', 0, 0, 300, 76, (z) => `${z}px ${D}`); x.fillText('GASOLINAHAN', 335, 112);
    x.fillStyle = '#FFD166'; fit(x, 'DIESEL · GAS · 24 ORAS', 0, 0, 300, 34, (z) => `900 ${z}px ${B}`); x.fillText('DIESEL · GAS · 24 ORAS', 335, 190);
    x.fillStyle = '#111111'; x.fillRect(28, 284, 456, 330);
    const prices = [['DIESEL', '78.50', '#FF5A3C'], ['GASOLINA', '84.30', '#FFE066'], ['PREMIUM', '91.75', '#FFE066']];
    prices.forEach(([n, p, col], i) => {
      const y = 340 + i * 100;
      x.textAlign = 'left'; x.fillStyle = '#FFFFFF'; fit(x, n, 0, 0, 200, 40, (z) => `900 ${z}px ${B}`); x.fillText(n, 50, y);
      x.textAlign = 'right'; x.fillStyle = col; x.shadowColor = col; x.shadowBlur = 14; fit(x, '₱' + p, 0, 0, 230, 70, (z) => `${z}px ${D}`); x.fillText('₱' + p, 466, y + 4); x.shadowBlur = 0;
    });
    x.textAlign = 'center'; x.fillStyle = '#FF8C1A'; fit(x, 'PER LITRO', 0, 0, 200, 24, (z) => `900 ${z}px ${B}`); x.fillText('PER LITRO', 256, 600);
    save('gas_sign', c);
    // canopy fascia lettering
    [c, x] = cv(1024, 128);
    x.fillStyle = '#0E7C86'; x.fillRect(0, 0, 1024, 128); x.fillStyle = '#FF8C1A'; x.fillRect(0, 108, 1024, 20);
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#FFFFFF';
    fit(x, 'GASOLINAHAN · DIESEL · GASOLINA', 0, 0, 960, 78, (z) => `${z}px ${D}`); x.fillText('GASOLINAHAN · DIESEL · GASOLINA', 512, 58);
    save('gas_fascia', c);
    // floating marker label above the refuelling pad
    [c, x] = cv(256, 128);
    x.fillStyle = '#FF8C1A'; x.beginPath(); x.roundRect(4, 4, 248, 120, 26); x.fill(); x.strokeStyle = '#FFFFFF'; x.lineWidth = 8; x.stroke();
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#FFFFFF'; fit(x, 'GAS', 0, 0, 200, 90, (z) => `${z}px ${D}`); x.fillText('GAS', 128, 70);
    save('gas_label', c);
    // E-Jeepney: green CHARGE label (pad lettering + floating marker) and the EV panel under the pylon
    [c, x] = cv(256, 128);
    x.fillStyle = '#22D065'; x.beginPath(); x.roundRect(4, 4, 248, 120, 26); x.fill(); x.strokeStyle = '#FFFFFF'; x.lineWidth = 8; x.stroke();
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#FFFFFF';
    x.beginPath(); x.moveTo(44, 22); x.lineTo(22, 70); x.lineTo(40, 70); x.lineTo(30, 108); x.lineTo(60, 54); x.lineTo(42, 54); x.lineTo(54, 22); x.closePath(); x.fill();
    fit(x, 'CHARGE', 0, 0, 170, 80, (z) => `${z}px ${D}`); x.fillText('CHARGE', 150, 70);
    save('ev_label', c);
    [c, x] = cv(512, 144);
    x.fillStyle = '#22D065'; x.fillRect(0, 0, 512, 144); x.fillStyle = '#0B3D22'; x.fillRect(0, 128, 512, 16);
    x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(62, 14); x.lineTo(30, 78); x.lineTo(56, 78); x.lineTo(42, 130); x.lineTo(88, 58); x.lineTo(62, 58); x.lineTo(78, 14); x.closePath(); x.fill();
    x.textAlign = 'center'; x.textBaseline = 'middle';
    fit(x, 'EV CHARGING', 0, 0, 380, 64, (z) => `${z}px ${D}`); x.fillText('EV CHARGING', 300, 54);
    x.fillStyle = '#0B3D22'; fit(x, 'PARA SA E-JEEPNEY · 24 ORAS', 0, 0, 380, 28, (z) => `900 ${z}px ${B}`); x.fillText('PARA SA E-JEEPNEY · 24 ORAS', 300, 106);
    save('ev_sign', c);
    // Baguio viewpoint lay-by board (brown park-style sign facing the road)
    [c, x] = cv(512, 192);
    x.fillStyle = '#6B4226'; x.fillRect(0, 0, 512, 192); x.strokeStyle = '#F2E2C4'; x.lineWidth = 8; x.strokeRect(10, 10, 492, 172);
    x.fillStyle = 'rgba(0,0,0,0.12)'; for (let yy = 22; yy < 180; yy += 22) x.fillRect(14, yy, 484, 3);
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#FCEBC8';
    fit(x, 'MINES VIEW', 0, 0, 440, 84, (z) => `${z}px ${D}`); x.fillText('MINES VIEW', 256, 78);
    fit(x, 'VIEWPOINT · TANAWAN', 0, 0, 420, 34, (z) => `900 ${z}px ${B}`); x.fillText('VIEWPOINT · TANAWAN', 256, 146);
    save('viewpoint_sign', c);
    // colour-blind stop markers: SAKAY = orange square, BABA = blue diamond (shape + word, not only colour)
    [c, x] = cv(256, 128);
    x.fillStyle = '#FF9F1C'; x.beginPath(); x.roundRect(4, 4, 248, 120, 10); x.fill(); x.strokeStyle = '#1b1033'; x.lineWidth = 8; x.stroke();
    x.fillStyle = '#1b1033'; x.fillRect(20, 40, 46, 46);
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#1b1033'; fit(x, 'SAKAY', 0, 0, 160, 80, (z) => `${z}px ${D}`); x.fillText('SAKAY', 158, 70);
    save('lbl_sakay', c);
    [c, x] = cv(256, 128);
    x.fillStyle = '#2B7BFF'; x.beginPath(); x.roundRect(4, 4, 248, 120, 60); x.fill(); x.strokeStyle = '#FFFFFF'; x.lineWidth = 8; x.stroke();
    x.fillStyle = '#FFFFFF'; x.beginPath(); x.moveTo(44, 36); x.lineTo(70, 64); x.lineTo(44, 92); x.lineTo(18, 64); x.closePath(); x.fill();
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#FFFFFF'; fit(x, 'BABA', 0, 0, 150, 80, (z) => `${z}px ${D}`); x.fillText('BABA', 160, 70);
    save('lbl_baba', c);
    // corner tricycle terminal sign (generic TODA, no real association name)
    [c, x] = cv(512, 212);
    x.fillStyle = '#1B263B'; x.fillRect(0, 0, 512, 212); x.fillStyle = '#FCD116'; x.fillRect(0, 0, 512, 16); x.fillRect(0, 196, 512, 16);
    x.fillStyle = '#C8102E'; x.fillRect(0, 16, 512, 10); x.fillRect(0, 186, 512, 10);
    // little tricycle icon
    x.fillStyle = '#FFFFFF'; x.fillRect(40, 48, 84, 44); x.fillRect(32, 40, 100, 9); x.fillRect(120, 66, 44, 11);
    x.beginPath(); x.arc(60, 104, 14, 0, Math.PI * 2); x.arc(150, 104, 14, 0, Math.PI * 2); x.fill();
    x.fillStyle = '#1B263B'; x.beginPath(); x.arc(60, 104, 6, 0, Math.PI * 2); x.arc(150, 104, 6, 0, Math.PI * 2); x.fill();
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillStyle = '#FCD116'; fit(x, 'TODA', 0, 0, 300, 92, (z) => `${z}px ${D}`); x.fillText('TODA', 340, 80);
    x.fillStyle = '#FFFFFF'; fit(x, 'PARADAHAN NG TRICYCLE', 0, 0, 440, 32, (z) => `900 ${z}px ${B}`); x.fillText('PARADAHAN NG TRICYCLE', 256, 160);
    save('toda_sign', c);
    // patok jeepney: "pull the cord if you're getting off" (the music drowns out "PARA!")
    [c, x] = cv(512, 128);
    x.fillStyle = '#111114'; x.fillRect(0, 0, 512, 128); x.strokeStyle = '#FFC300'; x.lineWidth = 6; x.strokeRect(5, 5, 502, 118);
    x.fillStyle = '#FFC300'; x.beginPath(); x.arc(58, 70, 30, Math.PI, 0); x.lineTo(88, 82); x.lineTo(28, 82); x.closePath(); x.fill(); x.fillRect(54, 30, 8, 12); x.beginPath(); x.arc(58, 90, 7, 0, Math.PI * 2); x.fill();
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#FFFFFF'; x.shadowColor = '#FF2E4D'; x.shadowBlur = 12;
    fit(x, 'HILA KUNG BABABA', 0, 0, 390, 60, (z) => `${z}px ${D}`); x.fillText('HILA KUNG BABABA', 295, 70); x.shadowBlur = 0;
    save('hila_sign', c);
    // old jeepney speedometer: dial (no needle) and the needle on its own (pointing up, pivot at the centre)
    [c, x] = cv(512, 512);
    {
      const cx = 256, cy = 256, R = 226;
      let g = x.createRadialGradient(cx - R * 0.3, cy - R * 0.4, R * 0.1, cx, cy, R * 1.12);
      g.addColorStop(0, '#ffffff'); g.addColorStop(0.45, '#b9bec6'); g.addColorStop(0.75, '#6c727c'); g.addColorStop(1, '#e6e9ee');
      x.fillStyle = g; x.beginPath(); x.arc(cx, cy, 254, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#2a2a2a'; x.beginPath(); x.arc(cx, cy, R, 0, Math.PI * 2); x.fill();
      g = x.createRadialGradient(cx, cy - R * 0.2, R * 0.1, cx, cy, R * 0.97); g.addColorStop(0, '#f8efd8'); g.addColorStop(0.8, '#eadcb8'); g.addColorStop(1, '#c9b68b');
      x.fillStyle = g; x.beginPath(); x.arc(cx, cy, R * 0.96, 0, Math.PI * 2); x.fill();
      const a0 = Math.PI * 0.75, a1 = Math.PI * 2.25, max = 120, ang = (v) => a0 + (a1 - a0) * v / max;
      x.strokeStyle = '#c8102e'; x.lineWidth = R * 0.07; x.beginPath(); x.arc(cx, cy, R * 0.83, ang(100), ang(120)); x.stroke();
      x.textAlign = 'center'; x.textBaseline = 'middle';
      for (let v = 0; v <= max; v += 5) {
        const a = ang(v), big = v % 20 === 0, mid = v % 10 === 0;
        const r0 = R * (big ? 0.72 : mid ? 0.77 : 0.8), r1 = R * 0.88;
        x.strokeStyle = '#1b1b1b'; x.lineWidth = big ? R * 0.03 : R * 0.014;
        x.beginPath(); x.moveTo(cx + Math.cos(a) * r0, cy + Math.sin(a) * r0); x.lineTo(cx + Math.cos(a) * r1, cy + Math.sin(a) * r1); x.stroke();
        if (big) { x.fillStyle = '#1b1b1b'; x.font = `italic 700 ${R * 0.16}px Georgia, serif`; x.fillText(v, cx + Math.cos(a) * R * 0.57, cy + Math.sin(a) * R * 0.57); }
      }
      x.fillStyle = '#3a3a3a'; x.font = `italic 700 ${R * 0.11}px Georgia, serif`; x.fillText('km/h', cx, cy + R * 0.3);
      // odometer window (digits are drawn by the game)
      x.fillStyle = '#111'; x.fillRect(cx - R * 0.31, cy + R * 0.43, R * 0.62, R * 0.15);
      x.fillStyle = 'rgba(255,255,255,0.16)'; x.beginPath(); x.ellipse(cx - R * 0.25, cy - R * 0.45, R * 0.55, R * 0.22, -0.5, 0, Math.PI * 2); x.fill();
    }
    save('gauge_face', c);
    [c, x] = cv(512, 512);
    x.strokeStyle = '#d62828'; x.lineWidth = 11; x.lineCap = 'round';
    x.beginPath(); x.moveTo(256, 256 + 34); x.lineTo(256, 256 - 186); x.stroke();
    x.fillStyle = '#111'; x.beginPath(); x.arc(256, 256, 21, 0, Math.PI * 2); x.fill(); x.fillStyle = '#888'; x.beginPath(); x.arc(252, 252, 8, 0, Math.PI * 2); x.fill();
    save('gauge_needle', c);
    // rear-view mirror: the riders behind the driver (small drawn faces)
    [c, x] = cv(256, 96);
    { const g = x.createLinearGradient(0, 0, 0, 96); g.addColorStop(0, '#4a3b45'); g.addColorStop(1, '#7a6a5c'); x.fillStyle = g; x.fillRect(0, 0, 256, 96);
      x.fillStyle = 'rgba(255,241,193,0.35)'; x.fillRect(0, 6, 256, 6);
      for (let i = 0; i < 7; i++) { const px = 22 + i * 35, py = 44 + (i % 2) * 10; x.fillStyle = ['#e63946', '#2a9d8f', '#f4a261', '#457b9d', '#ffd166'][i % 5]; x.fillRect(px - 12, py + 12, 24, 40); x.fillStyle = ['#8D5524', '#C68642', '#A86B3C', '#7A4A26'][i % 4]; x.beginPath(); x.arc(px, py, 12, 0, Math.PI * 2); x.fill(); x.fillStyle = '#1b1b1b'; x.beginPath(); x.arc(px, py - 6, 12, Math.PI, 0); x.fill(); }
      x.fillStyle = 'rgba(255,255,255,0.18)'; x.beginPath(); x.moveTo(0, 0); x.lineTo(90, 0); x.lineTo(40, 96); x.lineTo(0, 96); x.fill(); }
    save('mirror_pax', c);
    // realistic rear-view mirror: looking back down the aisle to the open rear doorway, benches on both
    // sides converging, ceiling lights and grab rails, and as many riders as are aboard (0..10)
    for (let n = 0; n <= 10; n++) {
      [c, x] = cv(512, 168);
      const W = 512, H = 168, vx = W / 2, vy = H * 0.46;
      // ceiling, walls, floor in perspective
      const quad = (pts, col) => { x.fillStyle = col; x.beginPath(); pts.forEach(([a, b], i) => i ? x.lineTo(a, b) : x.moveTo(a, b)); x.closePath(); x.fill(); };
      const dw = 70, dh = 62; // rear doorway at the vanishing point
      const d0 = [vx - dw / 2, vy - dh / 2], d1 = [vx + dw / 2, vy + dh / 2];
      quad([[0, 0], [W, 0], [d1[0], d0[1]], [d0[0], d0[1]]], '#e8e1d0');                // ceiling
      quad([[0, 0], [d0[0], d0[1]], [d0[0], d1[1]], [0, H]], '#5a3d48');                 // left wall
      quad([[W, 0], [d1[0], d0[1]], [d1[0], d1[1]], [W, H]], '#5a3d48');                 // right wall
      quad([[0, H], [d0[0], d1[1]], [d1[0], d1[1]], [W, H]], '#3a2e36');                 // floor
      // the road behind, seen through the doorway (bright, with a car following)
      let g = x.createLinearGradient(0, d0[1], 0, d1[1]); g.addColorStop(0, '#bfe3f7'); g.addColorStop(0.55, '#f4e6d0'); g.addColorStop(0.56, '#6b6d72'); g.addColorStop(1, '#55575c');
      x.fillStyle = g; x.fillRect(d0[0], d0[1], dw, dh);
      x.fillStyle = '#1D4ED8'; x.fillRect(vx - 14, vy + 8, 28, 12); x.fillStyle = '#ffe9a8'; x.fillRect(vx - 12, vy + 16, 5, 3); x.fillRect(vx + 7, vy + 16, 5, 3);
      // ceiling lights + grab rails
      for (const t of [0.25, 0.55, 0.8]) { const y = vy - dh / 2 - (vy - dh / 2) * (1 - t); const hw = 18 + (1 - t) * 40; x.fillStyle = '#fff4c8'; x.fillRect(vx - hw / 2, y - 3, hw, 5); }
      x.strokeStyle = '#c9ced6'; x.lineWidth = 3; for (const s of [-1, 1]) { x.beginPath(); x.moveTo(vx + s * W * 0.32, 6); x.lineTo(vx + s * dw * 0.32, d0[1] + 4); x.stroke(); }
      // benches along both walls
      for (const s of [-1, 1]) quad([[vx + s * W / 2, H * 0.86], [vx + s * dw / 2, vy + 10], [vx + s * dw / 2, vy + 18], [vx + s * W / 2, H]], '#8B1E2D');
      // riders: nearest first, alternating sides; nearer = bigger and lower
      const shirts = ['#e63946', '#2a9d8f', '#f4a261', '#457b9d', '#ffd166', '#8338ec', '#06d6a0', '#ef476f', '#118ab2', '#f77f00'];
      const skins = ['#8D5524', '#C68642', '#A86B3C', '#7A4A26', '#B5835A'];
      const slots = []; for (let k = 0; k < 5; k++) for (const s of [-1, 1]) slots.push([s, k]);
      for (let i = n - 1; i >= 0; i--) {                                                // far ones first (painter's order)
        const [s, k] = slots[i]; const t = 1 - k / 5.2;                                  // t: 1 near .. small far
        const px = vx + s * (dw / 2 + (W / 2 - dw / 2) * t * 0.86), py = vy + 6 + (H * 0.5) * t * 0.62, r = 7 + 22 * t;
        x.fillStyle = shirts[(i * 3) % 10]; x.beginPath(); x.ellipse(px, py + r * 1.3, r * 1.05, r * 1.1, 0, 0, Math.PI * 2); x.fill();
        x.fillStyle = skins[i % 5]; x.beginPath(); x.arc(px, py, r * 0.62, 0, Math.PI * 2); x.fill();
        x.fillStyle = '#1b1414'; x.beginPath(); x.arc(px, py - r * 0.18, r * 0.64, Math.PI * 1.02, Math.PI * 1.98); x.fill();
      }
      // a little haze, the glass reflection and a dark vignette at the mirror's edge
      x.fillStyle = 'rgba(255,255,255,0.06)'; x.fillRect(0, 0, W, H);
      g = x.createLinearGradient(0, 0, W, H); g.addColorStop(0, 'rgba(255,255,255,0)'); g.addColorStop(0.42, 'rgba(255,255,255,0)'); g.addColorStop(0.47, 'rgba(255,255,255,0.22)'); g.addColorStop(0.55, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      g = x.createRadialGradient(W / 2, H / 2, H * 0.4, W / 2, H / 2, W * 0.6); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,0.45)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      save('mirror_view_' + n, c);
    }
    // dashboard sign
    [c, x] = cv(512, 96);
    x.fillStyle = '#FCD116'; x.beginPath(); x.roundRect(2, 2, 508, 92, 16); x.fill(); x.strokeStyle = '#c8102e'; x.lineWidth = 6; x.stroke();
    x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#c8102e'; fit(x, 'GOD BLESS OUR TRIP', 0, 0, 470, 54, (z) => `${z}px ${D}`); x.fillText('GOD BLESS OUR TRIP', 256, 52);
    save('dash_sign', c);
    // raindrops on the windshield (two variations so the left and right halves differ); transparent
    for (const [name, seed] of [['windshield_drops_a', 7], ['windshield_drops_b', 19]]) {
      [c, x] = cv(512, 512);
      let r = seed; const rnd = () => { r = (r * 16807) % 2147483647; return r / 2147483647; };
      const drop = (px, py, rad, stretch) => {
        // refracted body (lighter top, darker bottom), dark rim, bright highlight
        let g = x.createRadialGradient(px - rad * 0.3, py - rad * 0.35, rad * 0.1, px, py, rad);
        g.addColorStop(0, 'rgba(235,245,255,0.55)'); g.addColorStop(0.6, 'rgba(170,195,220,0.32)'); g.addColorStop(1, 'rgba(40,55,75,0.45)');
        x.fillStyle = g; x.beginPath(); x.ellipse(px, py, rad, rad * stretch, 0, 0, Math.PI * 2); x.fill();
        x.fillStyle = 'rgba(255,255,255,0.85)'; x.beginPath(); x.ellipse(px - rad * 0.35, py - rad * 0.4 * stretch, rad * 0.22, rad * 0.16, -0.5, 0, Math.PI * 2); x.fill();
      };
      // trails left by sliding drops
      for (let i = 0; i < 14; i++) {
        const px = rnd() * 512, py0 = rnd() * 300, len = 60 + rnd() * 200, w = 1.5 + rnd() * 3;
        const g = x.createLinearGradient(0, py0, 0, py0 + len); g.addColorStop(0, 'rgba(210,228,245,0)'); g.addColorStop(1, 'rgba(210,228,245,0.28)');
        x.strokeStyle = g; x.lineWidth = w; x.lineCap = 'round'; x.beginPath(); x.moveTo(px, py0); x.bezierCurveTo(px + (rnd() - 0.5) * 12, py0 + len * 0.4, px + (rnd() - 0.5) * 12, py0 + len * 0.7, px, py0 + len); x.stroke();
        drop(px, py0 + len, w * 2.2, 1.25);
      }
      // scattered drops of many sizes (wrap around the edges so the texture can tile)
      for (let i = 0; i < 260; i++) {
        const rad = rnd() < 0.8 ? 1.5 + rnd() * 4 : 5 + rnd() * 8, px = rnd() * 512, py = rnd() * 512;
        for (const ox of [-512, 0, 512]) for (const oy of [-512, 0, 512]) if (px + ox > -20 && px + ox < 532 && py + oy > -20 && py + oy < 532) drop(px + ox, py + oy, rad, 1 + rnd() * 0.25);
      }
      save(name, c);
    }
    [c, x] = cv(256, 128);
    x.fillStyle = '#FFFFFF'; x.strokeStyle = '#1b1033'; x.lineWidth = 8; x.beginPath(); x.roundRect(6, 6, 244, 96, 36); x.fill(); x.stroke();
    x.beginPath(); x.moveTo(60, 98); x.lineTo(48, 124); x.lineTo(92, 98); x.closePath(); x.fill(); x.stroke();
    x.fillStyle = '#FFFFFF'; x.fillRect(56, 92, 32, 9);
    save('ui_bubble', c);
  }

  // -------------------------------------------------- newer routes: route thumbnails, PABILI signs, arch and road signs
  {
    const icon = (name, w, h, draw) => { const [c, x] = cv(w, h); draw(x, w, h); save(name, c); };
    const sky = (x, w, h, a, b) => { const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, a); g.addColorStop(1, b); x.fillStyle = g; x.fillRect(0, 0, w, h); };
    const road = (x, w, h, col = '#6d655c', y = 160) => { x.fillStyle = col; x.fillRect(0, y, w, h - y); x.fillStyle = '#f2f2ee'; for (let i = 0; i < 9; i++) x.fillRect(i * 44 + 10, y + (h - y) / 2, 22, 4); };
    icon('ui_route_intramuros', 360, 200, (x, w, h) => { sky(x, w, h, '#8fc9f2', '#ffe3b8');
      x.fillStyle = '#8e7a5e'; x.fillRect(0, 70, 150, 90); for (let i = 0; i < 8; i++) x.fillRect(i * 20, 58, 12, 14);
      x.fillRect(150, 40, 70, 120); x.fillStyle = '#3a2f24'; x.beginPath(); x.arc(185, 120, 22, Math.PI, 0); x.lineTo(207, 160); x.lineTo(163, 160); x.fill(); x.fillStyle = '#6f5e47'; x.fillRect(146, 34, 78, 10);
      x.fillStyle = '#7fa37a'; x.beginPath(); x.arc(290, 70, 30, Math.PI, 0); x.fill(); x.fillStyle = '#d9cbb0'; x.fillRect(255, 70, 70, 90); x.fillStyle = '#c9a227'; x.fillRect(287, 26, 6, 18); x.fillRect(282, 31, 16, 5);
      const lan = ['#e0262b']; for (let i = 0; i < 9; i++) { x.fillStyle = lan[0]; x.beginPath(); x.ellipse(20 + i * 40, 22 + Math.sin(i / 8 * Math.PI) * 10, 9, 11, 0, 0, Math.PI * 2); x.fill(); }
      road(x, w, h, '#6d655c'); x.fillStyle = '#1e3a5f'; x.fillRect(40, 145, 50, 22); x.fillStyle = '#7b4a2a'; x.fillRect(92, 140, 26, 16); x.fillStyle = '#222'; x.beginPath(); x.arc(60, 168, 10, 0, Math.PI * 2); x.fill(); });
    icon('ui_route_ilocos', 360, 200, (x, w, h) => { sky(x, w, h, '#7fc3ef', '#fdebc8');
      x.fillStyle = '#1c6e8c'; x.fillRect(0, 110, 160, 50); x.fillStyle = '#e3c993'; x.beginPath(); x.moveTo(140, 160); x.quadraticCurveTo(220, 90, 300, 160); x.fill();
      x.strokeStyle = '#f4f6f8'; x.lineWidth = 4; for (const [wx, wy] of [[40, 50], [95, 62], [140, 74]]) { x.beginPath(); x.moveTo(wx, 140); x.lineTo(wx, wy); x.stroke(); for (let k = 0; k < 3; k++) { x.save(); x.translate(wx, wy); x.rotate(k * 2.09 + 0.3); x.fillStyle = '#fff'; x.fillRect(-2, -34, 4, 34); x.restore(); } }
      x.fillStyle = '#b9895b'; x.fillRect(250, 80, 90, 80); x.beginPath(); x.moveTo(246, 82); x.lineTo(295, 50); x.lineTo(344, 82); x.fill(); x.fillStyle = '#9a6f47'; for (let i = 0; i < 4; i++) { x.beginPath(); x.moveTo(250 + i * 28, 160); x.lineTo(250 + i * 28 - 14, 160); x.lineTo(250 + i * 28, 110); x.fill(); }
      road(x, w, h, '#45474d'); x.fillStyle = '#f5c518'; x.fillRect(0, 178, w, 3); });
    icon('ui_route_quiapo', 360, 200, (x, w, h) => { sky(x, w, h, '#a8d4f2', '#ffe9c4');
      x.fillStyle = '#ede3c8'; x.fillRect(120, 50, 120, 110); x.fillRect(110, 20, 26, 140); x.fillRect(224, 20, 26, 140); x.fillStyle = '#d8c69d'; x.beginPath(); x.moveTo(112, 22); x.lineTo(123, 2); x.lineTo(134, 22); x.fill(); x.beginPath(); x.moveTo(226, 22); x.lineTo(237, 2); x.lineTo(248, 22); x.fill();
      x.fillStyle = '#5a3a22'; x.beginPath(); x.arc(180, 125, 16, Math.PI, 0); x.lineTo(196, 160); x.lineTo(164, 160); x.fill();
      const um = ['#e63946', '#457b9d', '#f4a261', '#2a9d8f', '#ffb703']; for (let i = 0; i < 7; i++) { x.fillStyle = um[i % 5]; x.beginPath(); x.arc(20 + i * 52, 150, 18, Math.PI, 0); x.fill(); }
      road(x, w, h, '#45474e'); for (let i = 0; i < 14; i++) { x.fillStyle = ['#d62828', '#264653', '#e9c46a', '#2a9d8f'][i % 4]; x.fillRect(10 + i * 25, 164 + (i % 3) * 4, 8, 16); x.fillStyle = '#f1c27d'; x.beginPath(); x.arc(14 + i * 25, 160 + (i % 3) * 4, 4, 0, Math.PI * 2); x.fill(); } });
    icon('ui_route_bicol', 360, 200, (x, w, h) => { sky(x, w, h, '#8fd0f5', '#e8f6ff');
      x.fillStyle = '#7d8a5a'; x.beginPath(); x.moveTo(40, 140); x.quadraticCurveTo(150, 120, 175, 25); x.quadraticCurveTo(200, 120, 310, 140); x.fill();
      x.fillStyle = '#8d8073'; x.beginPath(); x.moveTo(150, 70); x.quadraticCurveTo(170, 50, 175, 25); x.quadraticCurveTo(180, 50, 200, 70); x.fill();
      x.fillStyle = 'rgba(255,255,255,0.85)'; x.beginPath(); x.ellipse(195, 28, 26, 8, 0, 0, Math.PI * 2); x.fill();
      x.fillStyle = '#7cb518'; x.fillRect(0, 135, w, 30); x.fillStyle = '#6e9e8c'; for (let i = 0; i < 5; i++) x.fillRect(i * 74, 140, 66, 6);
      x.fillStyle = '#7d6e5d'; x.fillRect(300, 80, 26, 60); x.fillStyle = '#2b2d42'; x.fillRect(306, 92, 14, 14);
      road(x, w, h, '#45474e', 165); });
    icon('ui_route_samarleyte', 360, 200, (x, w, h) => { sky(x, w, h, '#6fb6ec', '#dff1fb');
      x.fillStyle = '#4f8f5a'; for (const [mx, mh] of [[40, 50], [130, 70], [300, 60]]) { x.beginPath(); x.moveTo(mx - 90, 118); x.quadraticCurveTo(mx, 118 - mh * 1.6, mx + 90, 118); x.fill(); }
      x.fillStyle = '#2f8fa6'; x.fillRect(0, 112, w, 88); x.fillStyle = 'rgba(255,255,255,0.25)'; for (let i = 0; i < 8; i++) x.fillRect(i * 48 + 6, 150 + (i % 3) * 12, 26, 3);
      x.fillStyle = '#4f8f3c'; for (const [ix, ir] of [[60, 16], [250, 12], [320, 20]]) { x.beginPath(); x.ellipse(ix, 132, ir * 1.6, ir * 0.6, 0, Math.PI, 0); x.fill(); }
      // the deck on its piers, and the steel arch
      x.fillStyle = '#d8d3c8'; x.beginPath(); x.moveTo(0, 104); x.quadraticCurveTo(180, 92, 360, 100); x.lineTo(360, 108); x.quadraticCurveTo(180, 100, 0, 112); x.fill();
      x.fillStyle = '#b5b0a4'; for (let i = 0; i < 9; i++) x.fillRect(i * 42 + 8, 106 - i * 0.4, 6, 40);
      x.strokeStyle = '#8ea3b6'; x.lineWidth = 4; x.beginPath(); x.moveTo(170, 98); x.quadraticCurveTo(225, 40, 280, 97); x.stroke();
      x.lineWidth = 2; for (let k = 1; k < 8; k++) { const t = k / 8, px = 170 + 110 * t, py = 98 - 4 * (1 - (2 * t - 1) ** 2) * 14.5; x.beginPath(); x.moveTo(px, 97); x.lineTo(px, py); x.stroke(); }
      x.fillStyle = '#e9e2cf'; x.fillRect(110, 170, 34, 7); x.fillStyle = '#5a4a32'; x.fillRect(100, 175, 54, 2); });
    icon('ui_route_davao', 360, 200, (x, w, h) => { sky(x, w, h, '#62acec', '#dceef9');
      // Mount Apo over the city
      x.fillStyle = '#7f9fb6'; x.beginPath(); x.moveTo(60, 130); x.quadraticCurveTo(170, 110, 200, 30); x.quadraticCurveTo(232, 110, 350, 130); x.fill();
      x.fillStyle = '#9ab3c6'; x.beginPath(); x.moveTo(180, 58); x.quadraticCurveTo(196, 42, 200, 30); x.quadraticCurveTo(206, 44, 222, 58); x.fill();
      const cols = ['#f1ede4', '#d9d3c6', '#e8c9a0', '#cfd8dc', '#f6bd60'];
      for (let i = 0; i < 9; i++) { const bh = 40 + (i * 29) % 60; x.fillStyle = cols[i % 5]; x.fillRect(i * 40 + 2, 160 - bh, 36, bh); x.fillStyle = 'rgba(40,60,90,0.55)'; for (let r = 0; r < bh / 16 - 1; r++) x.fillRect(i * 40 + 8, 160 - bh + 6 + r * 16, 24, 7); }
      // a durian on a fruit stand
      x.fillStyle = '#7d8c3a'; x.beginPath(); x.arc(60, 172, 14, 0, Math.PI * 2); x.fill(); x.fillStyle = '#5e6b2a'; for (let k = 0; k < 10; k++) { const a = k * 0.63; x.beginPath(); x.moveTo(60 + Math.cos(a) * 12, 172 + Math.sin(a) * 12); x.lineTo(60 + Math.cos(a + 0.2) * 19, 172 + Math.sin(a + 0.2) * 19); x.lineTo(60 + Math.cos(a + 0.4) * 12, 172 + Math.sin(a + 0.4) * 12); x.fill(); }
      road(x, w, h, '#45474e', 160); x.fillStyle = '#7d8c3a'; x.beginPath(); x.arc(60, 172, 14, 0, Math.PI * 2); x.fill(); });
    icon('ui_route_nayon', 360, 200, (x, w, h) => { sky(x, w, h, '#7ec4f0', '#e6f4f8');
      x.fillStyle = '#5f8f4a'; x.beginPath(); x.moveTo(0, 120); x.quadraticCurveTo(90, 70, 180, 110); x.quadraticCurveTo(270, 60, 360, 105); x.lineTo(360, 160); x.lineTo(0, 160); x.fill();
      x.fillStyle = '#86b84a'; x.fillRect(0, 130, w, 35); x.fillStyle = '#6fa13c'; for (let i = 0; i < 9; i++) x.fillRect(i * 42, 136, 34, 5);
      // nipa hut
      x.fillStyle = '#6b5034'; for (const hx of [40, 92]) x.fillRect(hx, 112, 5, 26); x.fillStyle = '#c9a66b'; x.fillRect(36, 90, 64, 26); x.fillStyle = '#8a6a3a'; x.beginPath(); x.moveTo(28, 92); x.lineTo(68, 62); x.lineTo(108, 92); x.fill();
      // palm
      x.strokeStyle = '#7a6248'; x.lineWidth = 6; x.beginPath(); x.moveTo(300, 150); x.quadraticCurveTo(292, 100, 306, 54); x.stroke(); x.fillStyle = '#4f8f3a'; for (let k = 0; k < 7; k++) { x.save(); x.translate(306, 54); x.rotate(k * 0.9); x.beginPath(); x.ellipse(22, 0, 24, 6, 0, 0, Math.PI * 2); x.fill(); x.restore(); }
      // carabao
      x.fillStyle = '#4a4a52'; x.beginPath(); x.ellipse(200, 132, 30, 14, 0, 0, Math.PI * 2); x.fill(); x.fillRect(176, 138, 6, 16); x.fillRect(218, 138, 6, 16); x.beginPath(); x.ellipse(232, 124, 11, 9, 0, 0, Math.PI * 2); x.fill();
      x.strokeStyle = '#d9d2c4'; x.lineWidth = 4; x.beginPath(); x.arc(232, 112, 12, Math.PI * 1.05, Math.PI * 1.95); x.stroke();
      // dirt road
      x.fillStyle = '#7aa940'; x.fillRect(0, 160, w, h - 160);
      x.fillStyle = '#a2815a'; x.beginPath(); x.moveTo(0, h); x.lineTo(130, 160); x.lineTo(230, 160); x.lineTo(w, h); x.fill(); x.fillStyle = '#86b84a'; x.fillRect(176, 166, 8, 34); });
    // Sa Aming Nayon: the bamboo waiting shed's hand-painted board, the sari-sari store, bottled gasoline, the spillway warning
    icon('nayon_sakayan', 512, 160, (x, w, h) => { x.fillStyle = '#7a5230'; x.fillRect(0, 0, w, h); for (let i = 0; i < 6; i++) { x.fillStyle = 'rgba(0,0,0,0.12)'; x.fillRect(0, i * 27 + 10, w, 3); }
      x.strokeStyle = '#fff6d8'; x.lineWidth = 4; x.strokeRect(10, 10, w - 20, h - 20); x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#fff6d8'; fit(x, 'SAKAYAN', 0, 0, w - 60, 96, (z) => `900 ${z}px ${B}`); x.fillText('SAKAYAN', w / 2, h / 2 + 4); });
    icon('nayon_store', 512, 128, (x, w, h) => { x.fillStyle = '#e63946'; x.fillRect(0, 0, w, h); x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, 8); x.fillRect(0, h - 8, w, 8);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#ffffff'; fit(x, 'SARI-SARI STORE', 0, 0, w - 40, 64, (z) => `900 ${z}px ${B}`); x.fillText('SARI-SARI STORE', w / 2, h / 2 + 3); });
    icon('nayon_gasolina', 256, 128, (x, w, h) => { x.fillStyle = '#fff6d8'; x.fillRect(0, 0, w, h); x.strokeStyle = '#c8102e'; x.lineWidth = 6; x.strokeRect(6, 6, w - 12, h - 12);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#c8102e'; fit(x, 'GASOLINA', 0, 0, w - 30, 52, (z) => `900 ${z}px ${B}`); x.fillText('GASOLINA', w / 2, 50);
      x.fillStyle = '#3a2a1a'; fit(x, 'SA BOTE · ₱80/L', 0, 0, w - 30, 26, (z) => `800 ${z}px ${B}`); x.fillText('SA BOTE · ₱80/L', w / 2, 96); });
    icon('spillway_sign', 512, 312, (x, w, h) => { x.fillStyle = '#ffc400'; x.fillRect(0, 0, w, h); x.strokeStyle = '#1b1b1b'; x.lineWidth = 14; x.strokeRect(10, 10, w - 20, h - 20);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#1b1b1b'; fit(x, 'BABALA · SPILLWAY', 0, 0, 440, 36, (z) => `900 ${z}px ${B}`); x.fillText('BABALA · SPILLWAY', w / 2, 56);
      outlined(x, 'DAHAN-DAHAN', w / 2, 130, 460, 66, '#1b1b1b', '#ffc400', 2);
      x.fillStyle = '#0b6e99'; x.beginPath(); x.roundRect(50, 190, w - 100, 86, 14); x.fill(); x.fillStyle = '#ffffff'; fit(x, 'BAWAL KAPAG BAHA', 0, 0, w - 140, 50, (z) => `${z}px ${D}`); x.fillText('BAWAL KAPAG BAHA', w / 2, 234); });
    // Samar-Leyte: the San Juanico Bridge welcome sign; Davao City: the speed-limit zone and the famous durian rule
    icon('sanjuanico_sign', 520, 320, (x, w, h) => { x.fillStyle = '#1f4e8c'; x.fillRect(0, 0, w, h); x.strokeStyle = '#ffffff'; x.lineWidth = 12; x.strokeRect(10, 10, w - 20, h - 20);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#ffffff'; fit(x, 'SAN JUANICO BRIDGE', 0, 0, 460, 52, (z) => `900 ${z}px ${B}`); x.fillText('SAN JUANICO BRIDGE', w / 2, 70);
      fit(x, '2.16 KM · LEYTE – SAMAR', 0, 0, 440, 30, (z) => `${z}px ${D}`); x.fillText('2.16 KM · LEYTE – SAMAR', w / 2, 128);
      x.fillStyle = '#ffc400'; x.beginPath(); x.roundRect(40, 172, w - 80, 110, 14); x.fill(); x.fillStyle = '#1b1b1b';
      fit(x, 'BAWAL MAG-OVERTAKE', 0, 0, w - 120, 42, (z) => `900 ${z}px ${B}`); x.fillText('BAWAL MAG-OVERTAKE', w / 2, 206);
      fit(x, 'BAWAL HUMINTO', 0, 0, w - 120, 36, (z) => `900 ${z}px ${B}`); x.fillText('BAWAL HUMINTO', w / 2, 252); });
    icon('speed_limit_sign', 320, 400, (x, w, h) => { x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, h); x.strokeStyle = '#1b1b1b'; x.lineWidth = 10; x.strokeRect(8, 8, w - 16, h - 16);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#1b1b1b'; fit(x, 'SPEED LIMIT', 0, 0, 270, 44, (z) => `900 ${z}px ${B}`); x.fillText('SPEED LIMIT', w / 2, 60);
      x.strokeStyle = '#c8102e'; x.lineWidth = 22; x.beginPath(); x.arc(w / 2, 210, 96, 0, Math.PI * 2); x.stroke();
      x.fillStyle = '#1b1b1b'; x.font = `900 110px ${B}`; x.fillText('40', w / 2, 214);
      fit(x, 'KM/H · DAVAO CITY', 0, 0, 270, 28, (z) => `${z}px ${D}`); x.fillText('KM/H · DAVAO CITY', w / 2, 352); });
    icon('speed_end_sign', 320, 400, (x, w, h) => { x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, h); x.strokeStyle = '#1b1b1b'; x.lineWidth = 10; x.strokeRect(8, 8, w - 16, h - 16);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#1b1b1b'; fit(x, 'END', 0, 0, 270, 54, (z) => `900 ${z}px ${B}`); x.fillText('END', w / 2, 60);
      x.strokeStyle = '#8a8a8a'; x.lineWidth = 16; x.beginPath(); x.arc(w / 2, 210, 96, 0, Math.PI * 2); x.stroke();
      x.fillStyle = '#8a8a8a'; x.font = `900 110px ${B}`; x.fillText('40', w / 2, 214);
      x.strokeStyle = '#1b1b1b'; x.lineWidth = 14; x.beginPath(); x.moveTo(w / 2 - 80, 290); x.lineTo(w / 2 + 80, 130); x.stroke();
      fit(x, 'SPEED LIMIT ZONE', 0, 0, 270, 28, (z) => `${z}px ${D}`); x.fillText('SPEED LIMIT ZONE', w / 2, 352); });
    icon('durian_sign', 480, 260, (x, w, h) => { x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, h); x.strokeStyle = '#0b5d3b'; x.lineWidth = 12; x.strokeRect(8, 8, w - 16, h - 16);
      x.fillStyle = '#7d8c3a'; x.beginPath(); x.arc(110, 130, 56, 0, Math.PI * 2); x.fill(); x.fillStyle = '#5e6b2a';
      for (let k = 0; k < 14; k++) { const a = k * 0.449; x.beginPath(); x.moveTo(110 + Math.cos(a) * 50, 130 + Math.sin(a) * 50); x.lineTo(110 + Math.cos(a + 0.22) * 72, 130 + Math.sin(a + 0.22) * 72); x.lineTo(110 + Math.cos(a + 0.44) * 50, 130 + Math.sin(a + 0.44) * 50); x.fill(); }
      x.strokeStyle = '#c8102e'; x.lineWidth = 14; x.beginPath(); x.arc(110, 130, 80, 0, Math.PI * 2); x.stroke(); x.beginPath(); x.moveTo(53, 73); x.lineTo(167, 187); x.stroke();
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#1b1b1b';
      fit(x, 'BAWAL ANG', 0, 0, 250, 40, (z) => `900 ${z}px ${B}`); x.fillText('BAWAL ANG', 330, 84);
      fit(x, 'DURIAN', 0, 0, 250, 60, (z) => `900 ${z}px ${B}`); x.fillText('DURIAN', 330, 136);
      fit(x, 'SA LOOB NG JEEP', 0, 0, 250, 28, (z) => `${z}px ${D}`); x.fillText('SA LOOB NG JEEP', 330, 186); });
    // Sa Aming Nayon: the one-lane wooden bridge
    icon('bridge_sign', 512, 328, (x, w, h) => { x.fillStyle = '#ffc400'; x.fillRect(0, 0, w, h); x.strokeStyle = '#1b1b1b'; x.lineWidth = 14; x.strokeRect(10, 10, w - 20, h - 20);
      x.textAlign = 'center'; x.textBaseline = 'middle'; outlined(x, 'ISA-ISA LANG', w / 2, 72, 400, 64, '#1b1b1b', '#ffc400', 2);
      x.fillStyle = '#1b1b1b'; fit(x, 'ONE LANE BRIDGE', 0, 0, 440, 40, (z) => `900 ${z}px ${B}`); x.fillText('ONE LANE BRIDGE', w / 2, 140);
      x.fillStyle = '#ffffff'; x.beginPath(); x.arc(w / 2, 238, 64, 0, Math.PI * 2); x.fill(); x.strokeStyle = '#c8102e'; x.lineWidth = 16; x.stroke();
      x.fillStyle = '#1b1b1b'; fit(x, '20', 0, 0, 90, 64, (z) => `900 ${z}px ${B}`); x.fillText('20', w / 2, 232); x.font = `800 18px ${B}`; x.fillText('km/h', w / 2, 270);
      x.fillStyle = '#1b1b1b'; fit(x, 'MAX', 0, 0, 120, 44, (z) => `900 ${z}px ${B}`); x.fillText('MAX', 120, 238); x.fillText('TULAY', w - 120, 238); });
    // PABILI signs (stall boards facing the jeepney) and the floating marker
    const pabili = (key, item, bg, fg) => icon('pabili_' + key, 512, 192, (x, w, h) => { x.fillStyle = bg; x.fillRect(0, 0, w, h); x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, 10); x.fillRect(0, h - 10, w, 10);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#ffe9a8'; fit(x, 'PABILI · TINDAHAN', 0, 0, 460, 34, (z) => `900 ${z}px ${B}`); x.fillText('PABILI · TINDAHAN', w / 2, 42);
      outlined(x, item, w / 2, 122, 470, 84, fg, '#1b1033', 8); });
    pabili('hopia', 'HOPIA', '#b5121b', '#ffd166');
    pabili('turon', 'TURON', '#8a5a2b', '#ffe08a');
    pabili('empanada', 'EMPANADA', '#e07a1f', '#ffffff');
    pabili('sampaguita', 'SAMPAGUITA', '#2e7d4f', '#ffffff');
    pabili('pili', 'PILI NUTS', '#6b4423', '#ffe08a');
    pabili('bicol_express', 'BICOL EXPRESS', '#b3261e', '#ffd166');
    pabili('bagnet', 'BAGNET', '#9c4a1a', '#ffe08a');
    pabili('chichacorn', 'CHICHACORN', '#d9a21b', '#ffffff');
    pabili('face_mask', 'FACE MASK', '#2b6cb0', '#ffffff');
    pabili('suman', 'SUMAN', '#4e7d3a', '#ffe08a');
    pabili('buko', 'BUKO JUICE', '#6b8e23', '#ffffff');
    pabili('binagol', 'BINAGOL', '#6a3d8f', '#ffe08a');
    pabili('banig', 'BANIG', '#c8102e', '#ffd166');
    pabili('tinapa', 'TINAPA', '#8c5a2b', '#ffe08a');
    pabili('pomelo', 'POMELO', '#d68c1b', '#ffffff');
    pabili('durian', 'DURIAN', '#4f6b2a', '#ffe08a');
    // the floating marker: teal board, bayong + PABILI! (SAKAYAN / PARA stay yellow arrows)
    icon('pabili_marker', 512, 208, (x, w, h) => { x.fillStyle = '#ffffff'; x.fillRect(0, 0, w, h); x.fillStyle = '#0f9d8a'; x.beginPath(); x.roundRect(10, 10, w - 20, h - 20, 26); x.fill();
      x.setLineDash([18, 12]); x.strokeStyle = '#ffd166'; x.lineWidth = 6; x.beginPath(); x.roundRect(24, 24, w - 48, h - 48, 18); x.stroke(); x.setLineDash([]);
      bayong(x, 104, h / 2 + 10, 0.95);
      x.textAlign = 'center'; x.textBaseline = 'middle'; outlined(x, 'PABILI!', 330, h / 2 + 4, 300, 104, '#ffffff', '#0b3d3a', 10); });
    // Binondo: Filipino-Chinese Friendship Arch board
    icon('binondo_arch', 1024, 256, (x, w, h) => { x.fillStyle = '#b5121b'; x.fillRect(0, 0, w, h); x.fillStyle = '#f2b705'; x.fillRect(0, 0, w, 16); x.fillRect(0, h - 16, w, 16);
      for (let i = 0; i < 2; i++) { const cx = i ? w - 90 : 90; x.strokeStyle = '#f2b705'; x.lineWidth = 8; x.beginPath(); x.arc(cx, h / 2, 56, 0, Math.PI * 2); x.stroke(); x.fillStyle = '#f2b705'; x.font = `900 64px ${B}`; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('福', cx, h / 2 + 4); }
      x.textAlign = 'center'; x.textBaseline = 'middle'; outlined(x, 'BINONDO', w / 2, 104, 700, 104, '#f2b705', '#3a0a0a', 10);
      x.fillStyle = '#ffffff'; fit(x, 'FILIPINO-CHINESE FRIENDSHIP ARCH · MABUHAY!', 0, 0, 720, 34, (z) => `800 ${z}px ${B}`); x.fillText('FILIPINO-CHINESE FRIENDSHIP ARCH · MABUHAY!', w / 2, 196); });
    // Vigan: heritage zone sign
    icon('vigan_heritage', 512, 288, (x, w, h) => { x.fillStyle = '#5a3a22'; x.fillRect(0, 0, w, h); x.fillStyle = '#f4ead2'; x.fillRect(12, 12, w - 24, h - 24);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#5a3a22'; fit(x, 'CIUDAD FERNANDINA DE VIGAN', 0, 0, 450, 30, (z) => `800 ${z}px ${B}`); x.fillText('CIUDAD FERNANDINA DE VIGAN', w / 2, 52);
      outlined(x, 'HERITAGE ZONE', w / 2, 124, 460, 64, '#8a3b12', '#f4ead2', 2);
      x.fillStyle = '#c8102e'; x.beginPath(); x.roundRect(60, 178, w - 120, 74, 14); x.fill(); x.fillStyle = '#ffffff'; fit(x, 'BAWAL BUSINA', 0, 0, w - 160, 48, (z) => `${z}px ${D}`); x.fillText('BAWAL BUSINA', w / 2, 217); });
    // Bicol: lahar channel warning
    icon('lahar_sign', 512, 312, (x, w, h) => { x.fillStyle = '#ffc400'; x.fillRect(0, 0, w, h); x.strokeStyle = '#1b1b1b'; x.lineWidth = 14; x.strokeRect(10, 10, w - 20, h - 20);
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#1b1b1b'; fit(x, 'BABALA · WARNING', 0, 0, 440, 36, (z) => `900 ${z}px ${B}`); x.fillText('BABALA · WARNING', w / 2, 56);
      outlined(x, 'LAHAR CHANNEL', w / 2, 130, 460, 66, '#1b1b1b', '#ffc400', 2);
      x.fillStyle = '#c8102e'; x.beginPath(); x.roundRect(50, 190, w - 100, 86, 14); x.fill(); x.fillStyle = '#ffffff'; fit(x, 'BAWAL HUMINTO', 0, 0, w - 140, 54, (z) => `${z}px ${D}`); x.fillText('BAWAL HUMINTO', w / 2, 234); });
  }
  // -------------------------------------------------- digital dashboards (e-jeepneys, modern PUVs).
  // Slot positions match DashCluster.cs (pixels of the face, y down). Digits / frames are separate
  // atlases the game slides through; everything here is printed once.
  {
    // seven-segment digits 0-9, blank, dash (16 cells of 64 × 112, white on transparent: the game tints them)
    const SEG = { 0: 'abcdef', 1: 'bc', 2: 'abged', 3: 'abgcd', 4: 'fgbc', 5: 'afgcd', 6: 'afgedc', 7: 'abc', 8: 'abcdefg', 9: 'abcdfg', 11: 'g' };
    const seg7 = (x, ox, oy, w, h, on) => {
      const t = w * 0.16, g = t * 0.25, sk = 0.1; // thickness, gap, italic skew
      const P = (px, py) => [ox + px + (h - py) * sk, oy + py];
      const hseg = (y) => { const L = t / 2 + g, R = w - t / 2 - g; return [P(L, y), P(L + t / 2, y - t / 2), P(R - t / 2, y - t / 2), P(R, y), P(R - t / 2, y + t / 2), P(L + t / 2, y + t / 2)]; };
      const vseg = (xx, y0, y1) => { const T = y0 + t / 2 + g, B = y1 - t / 2 - g; return [P(xx, T), P(xx + t / 2, T + t / 2), P(xx + t / 2, B - t / 2), P(xx, B), P(xx - t / 2, B - t / 2), P(xx - t / 2, T + t / 2)]; };
      const l = t / 2, r = w - t / 2, top = t / 2, mid = h / 2, bot = h - t / 2;
      const segs = { a: hseg(top), g: hseg(mid), d: hseg(bot), f: vseg(l, top, mid), b: vseg(r, top, mid), e: vseg(l, mid, bot), c: vseg(r, mid, bot) };
      for (const [k, pts] of Object.entries(segs)) {
        const lit = on.includes(k);
        x.fillStyle = lit ? '#FFFFFF' : 'rgba(255,255,255,0.07)';
        x.beginPath(); pts.forEach(([px, py], i) => (i ? x.lineTo(px, py) : x.moveTo(px, py))); x.closePath(); x.fill();
      }
    };
    let [c, x] = cv(1024, 112);
    for (let i = 0; i < 16; i++) { if (i > 11) continue; x.save(); x.shadowColor = 'rgba(255,255,255,0.8)'; x.shadowBlur = 6; seg7(x, i * 64 + 8, 8, 46, 96, i === 10 ? '' : SEG[i]); x.restore(); }
    save('dash_digits', c);

    // 25-frame atlases (5 × 5 cells): n segments lit
    const atlas = (name, cell, draw) => { const [c2, x2] = cv(cell * 5, cell * 5); for (let f = 0; f < 25; f++) { x2.save(); x2.translate((f % 5) * cell, Math.floor(f / 5) * cell); draw(x2, f, cell); x2.restore(); } save(name, c2); };
    const ringSegs = (x2, f, cell, colour) => {
      const cx = cell / 2, cy = cell / 2, r0 = cell * 0.4, r1 = cell * 0.47, a0 = Math.PI * 0.75, span = Math.PI * 1.5;
      for (let k = 0; k < 24; k++) {
        const s0 = a0 + span * k / 24 + 0.02, s1 = a0 + span * (k + 1) / 24 - 0.02;
        x2.fillStyle = k < f ? colour(k) : 'rgba(255,255,255,0.12)';
        x2.beginPath(); x2.arc(cx, cy, r1, s0, s1); x2.arc(cx, cy, r0, s1, s0, true); x2.closePath(); x2.fill();
      }
    };
    atlas('dash_ring', 160, (x2, f, cell) => ringSegs(x2, f, cell, () => '#FFFFFF'));
    atlas('dash_rpm', 160, (x2, f, cell) => ringSegs(x2, f, cell, (k) => (k >= 21 ? '#FF3B30' : k >= 17 ? '#FFB000' : '#FFFFFF')));
    const barSegs = (x2, f, cell, colour) => {
      const w = cell * 5, h = cell; // a bar cell is 5 times wider than tall
      for (let k = 0; k < 24; k++) { x2.fillStyle = colour(k, f) ?? 'rgba(255,255,255,0.12)'; x2.fillRect(k * w / 24 + 2, h * 0.2, w / 24 - 4, h * 0.6); }
    };
    // bars: 5 × 5 frames of 400 × 80 (the quad is 5:1 too… the game stretches to the slot)
    const barAtlas = (name, colour) => { const cw = 400, ch = 80; const [c2, x2] = cv(cw * 5, ch * 5); for (let f = 0; f < 25; f++) { x2.save(); x2.translate((f % 5) * cw, Math.floor(f / 5) * ch); for (let k = 0; k < 24; k++) { x2.fillStyle = colour(k, f) ?? 'rgba(255,255,255,0.12)'; x2.fillRect(k * cw / 24 + 2, ch * 0.18, cw / 24 - 4, ch * 0.64); } x2.restore(); } save(name, c2); };
    // POWER / REGEN: centre frame 12; regen fills left in green, power fills right in blue
    barAtlas('dash_bar', (k, f) => (f < 12 && k >= f && k < 12 ? '#5CFF7A' : f > 12 && k >= 12 && k < f ? '#4FC3F7' : null));
    barAtlas('dash_level', (k, f) => (k < f ? '#FFFFFF' : null));
    barAtlas('dash_temp', (k, f) => (k < f ? (k >= 19 ? '#FF3B30' : k < 6 ? '#4FC3F7' : '#FFFFFF') : null));
    // P R N D strip: 4 frames stacked (one letter lit each)
    [c, x] = cv(440, 352);
    for (let f = 0; f < 4; f++) {
      x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = `900 60px ${B}`;
      ['P', 'R', 'N', 'D'].forEach((L, i) => { const lit = i === f; x.fillStyle = lit ? (L === 'R' ? '#FF8A65' : '#5CFF7A') : 'rgba(255,255,255,0.28)'; x.fillText(L, 55 + i * 110, f * 88 + 46); if (lit) { x.fillRect(25 + i * 110, f * 88 + 80, 60, 5); } });
    }
    save('dash_prnd', c);

    // faces (1024 × 416): dark glass, printed labels; rings left 45..305, right 719..979
    const glass = (x2, w, h) => {
      const g = x2.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#11161D'); g.addColorStop(1, '#05070A'); x2.fillStyle = g; x2.fillRect(0, 0, w, h);
      x2.strokeStyle = 'rgba(120,190,255,0.25)'; x2.lineWidth = 3; x2.beginPath(); x2.roundRect(6, 6, w - 12, h - 12, 26); x2.stroke();
    };
    const label = (x2, t, px, py, size, col = 'rgba(220,235,255,0.75)', weight = 800) => { x2.fillStyle = col; x2.font = `${weight} ${size}px ${B}`; x2.textAlign = 'center'; x2.textBaseline = 'middle'; x2.fillText(t, px, py); };
    const leaf = (x2, lx, ly, sc, col) => { x2.save(); x2.translate(lx, ly); x2.scale(sc, sc); x2.fillStyle = col; x2.beginPath(); x2.moveTo(0, 12); x2.quadraticCurveTo(-4, -14, 22, -20); x2.quadraticCurveTo(24, 6, 0, 12); x2.fill(); x2.restore(); };
    const odoRow = (x2) => {
      label(x2, 'ODO', 438 - 6 * 11 - 34, 362, 22); label(x2, 'km', 438 + 6 * 11 + 22, 362, 20);
      label(x2, 'TRIP', 642 - 4 * 11 - 38, 362, 22); label(x2, 'km', 642 + 4 * 11 + 22, 362, 20);
      x2.fillStyle = '#FFFFFF'; x2.beginPath(); x2.arc(642 + 11, 378, 3, 0, Math.PI * 2); x2.fill(); // trip tenths dot
    };
    [c, x] = cv(1024, 416); glass(x, 1024, 416);
    label(x, 'BATT', 175, 120, 24); label(x, '%', 175 + 70, 182, 34, '#FFFFFF', 900); label(x, 'km left', 175, 300, 22);
    label(x, 'POWER', 849, 120, 24); label(x, 'kW', 849, 245, 26, '#FFFFFF', 900);
    label(x, 'REGEN', 512 - 230, 34, 18, '#5CFF7A'); label(x, 'POWER', 512 + 232, 34, 18, '#4FC3F7');
    label(x, 'km/h', 512, 238, 30, '#FFFFFF', 900);
    leaf(x, 356, 300, 1.4, '#5CFF7A'); label(x, 'ECO', 400, 300, 22, '#5CFF7A', 900);
    x.fillStyle = '#5CFF7A'; x.beginPath(); x.moveTo(676, 282); x.lineTo(660, 304); x.lineTo(672, 304); x.lineTo(664, 322); x.lineTo(684, 296); x.lineTo(672, 296); x.lineTo(682, 282); x.fill(); // ready bolt
    label(x, 'READY', 720, 300, 20, '#5CFF7A', 900);
    odoRow(x);
    save('dash_ev_face', c);
    [c, x] = cv(1024, 416); glass(x, 1024, 416);
    label(x, 'x1000 rpm', 175, 300, 22); label(x, 'GEAR', 175, 120, 22);
    for (let k = 0; k <= 3; k++) { const a = Math.PI * 0.75 + Math.PI * 1.5 * k / 3; label(x, String(k), 175 + Math.cos(a) * 92, 200 + Math.sin(a) * 92, 20); }
    label(x, 'GAS', 849, 120, 24); label(x, '%', 849 + 70, 190, 34, '#FFFFFF', 900);
    x.fillStyle = 'rgba(220,235,255,0.75)'; x.fillRect(830, 240, 30, 40); x.fillRect(860, 248, 10, 6); // pump icon
    label(x, 'C', 512 - 214, 34, 18, '#4FC3F7'); label(x, 'H', 512 + 214, 34, 18, '#FF3B30');
    label(x, 'km/h', 512, 238, 30, '#FFFFFF', 900);
    odoRow(x);
    save('dash_puv_face', c);
    // centre screens (512 × 320)
    const screen = (name, stationWord, levelWord) => {
      const [c2, x2] = cv(512, 320); glass(x2, 512, 320);
      x2.fillStyle = 'rgba(255,255,255,0.9)'; x2.beginPath(); x2.arc(430, 34, 3, 0, Math.PI * 2); x2.arc(430, 46, 3, 0, Math.PI * 2); x2.fill(); // clock colon
      label(x2, 'JEEPNEY RUSH', 120, 34, 22, 'rgba(255,214,10,0.9)', 900);
      x2.font = `900 26px ${B}`; fit(x2, 'SUSUNOD NA SAKAYAN', 0, 0, 220, 26, (z) => `900 ${z}px ${B}`); x2.fillStyle = '#FFFFFF'; x2.textAlign = 'center'; x2.fillText('SUSUNOD NA SAKAYAN', 136, 112); label(x2, 'm', 330 + 2 * 34 + 22, 124, 26);
      label(x2, 'PASAHERO', 215, 160, 20); label(x2, '/', 215, 200, 40, '#FFFFFF', 900);
      label(x2, stationWord, 400, 160, 20); label(x2, 'm', 400 + 2 * 30 + 16, 212, 22);
      label(x2, levelWord, 46, 250, 18);
      save(name, c2);
    };
    screen('dash_ev_screen', 'CHARGING', 'BATT');
    screen('dash_puv_screen', 'GAS STATION', 'GAS');
  }
  return out;
});

// ONLY=regex writes just the matching textures (others contain random noise and would change)
const only = process.env.ONLY ? new RegExp(process.env.ONLY) : null;
for (const [name, url] of Object.entries(textures)) {
  if (only && !only.test(name)) continue;
  writeFileSync(join(out, name + '.png'), Buffer.from(url.split(',')[1], 'base64'));
  console.log('wrote', name + '.png');
}
await browser.close();
