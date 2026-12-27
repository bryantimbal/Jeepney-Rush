// Renders the raw 3D frames of the promo reel (1080x1920, 30 fps) from the game's own models.
//   dotnet run --project unity/Tools.Preview -- unity/Tools.Preview/bin/pv --promo   (models.json + the promo scenery)
//   node scripts/store-assets/reel/render.mjs [segment ...]                     (frames → scripts/store-assets/.raw/reel/)
//   dotnet run --project unity/tools/ExportAudio -- scripts/store-assets/.raw/audio   (the game's music + sfx as WAV)
//   python3 scripts/store-assets/reel/soundtrack.py                              (mix: Sound Trip budots + sfx on the cuts)
//   python3 scripts/store-assets/reel/compose.py                                 (titles, reviews, logo, audio → store/promo/)
import { createRequire } from 'node:module';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '../../..');
const raw = path.join(root, 'scripts/store-assets/.raw');
fs.mkdirSync(raw, { recursive: true });

// scene.html + the reel modes + a per-frame hook (window.tick) before each render
let html = fs.readFileSync(path.join(root, 'scripts/store-assets/scene.html'), 'utf8');
html = html.replace('switch (mode) {', 'switch (mode) {\n' + fs.readFileSync(path.join(here, 'modes.js'), 'utf8'));
html = html.replace(/(\n    r\.render\(scene, cam\);\n  \};)/, '\n    if (window.tick) window.tick(t);$1');
if (!html.includes('window.tick(t)')) throw new Error('frame hook not injected');
fs.writeFileSync(path.join(raw, 'reel_scene.html'), html);

export const FPS = 30, W = 1080, H = 1920;
// name, query, seconds (keep in step with compose.py)
export const segments = [
  ['hook', 'mode=edsa&anim=1&v=14&tv=7', 3.2],
  ['reviews', 'mode=stop&anim=1&v=6&tv=3', 6.0],
  ['livery1', 'mode=r_livery&anim=1&v=0&orbit=0.22&l=sunburst', 1.3],
  ['livery2', 'mode=r_livery&anim=1&v=0&orbit=0.22&l=kabayo', 1.2],
  ['livery3', 'mode=r_livery&anim=1&v=0&orbit=0.22&l=pinoy', 1.3],
  ['nayon', 'mode=r_nayon&anim=1&v=9&tv=4', 3.2],
  ['bicol', 'mode=r_route&env=bicol&anim=1&v=13&tv=7', 2.0],
  ['intramuros', 'mode=r_route&env=intramuros&anim=1&v=10&tv=6', 2.0],
  ['ilocos', 'mode=r_route&env=ilocos&anim=1&v=14&tv=8', 2.0],
  ['quiapo', 'mode=r_route&env=quiapo&anim=1&v=9&tv=5', 2.0],
  ['baguio', 'mode=baguio&anim=1&v=11&tv=6&k=0.00001&g=0', 2.0],
  ['driver', 'mode=r_driver&anim=1&v=10&tv=5&rain=1&hud=0', 3.4],
  ['outro', 'mode=garage&anim=1&v=0&orbit=0.12', 4.6],
];

const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.png': 'image/png', '.ttf': 'font/ttf' };
const server = http.createServer((req, res) => {
  const p = path.join(root, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!p.startsWith(root) || !fs.existsSync(p) || fs.statSync(p).isDirectory()) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { 'Content-Type': types[path.extname(p)] || 'application/octet-stream' }); fs.createReadStream(p).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const base = `http://127.0.0.1:${server.address().port}/scripts/store-assets/.raw/reel_scene.html`;

const only = process.argv.slice(2);
const b = await chromium.launch({ args: ['--ignore-gpu-blocklist', '--use-gl=angle', '--use-angle=swiftshader'] });
for (const [name, query, secs] of segments) {
  if (only.length && !only.includes(name)) continue;
  const dir = path.join(raw, 'reel', name);
  fs.mkdirSync(path.join(raw, 'reel'), { recursive: true });
  if (!process.env.CHECK) { fs.rmSync(dir, { recursive: true, force: true }); fs.mkdirSync(dir, { recursive: true }); }
  const page = await b.newPage({ viewport: { width: W, height: H }, deviceScaleFactor: 1 });
  page.on('pageerror', e => console.log(name, 'error', e.message));
  page.on('console', m => { if (m.text().startsWith('missing')) console.log(name, m.text()); });
  await page.goto(`${base}?${query}&hud=0`);
  await page.waitForFunction(() => document.title === 'ready', null, { timeout: 180000 });
  if (process.env.CHECK) { // one frame from the middle of each segment, for a quick look
    await page.evaluate((t) => window.frame(t), secs / 2);
    await page.screenshot({ path: path.join(raw, 'reel', `check_${name}.jpg`), type: 'jpeg', quality: 85 });
    console.log('check', name); await page.close(); continue;
  }
  const n = Math.round(secs * FPS), t0 = Date.now();
  for (let i = 0; i < n; i++) {
    await page.evaluate((t) => window.frame(t), i / FPS);
    await page.screenshot({ path: path.join(dir, `f${String(i).padStart(4, '0')}.jpg`), type: 'jpeg', quality: 92 });
  }
  console.log(`${name}: ${n} frames in ${((Date.now() - t0) / 1000).toFixed(0)} s`);
  await page.close();
}
await b.close(); server.close();
