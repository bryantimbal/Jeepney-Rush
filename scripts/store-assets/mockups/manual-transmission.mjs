// Design mockups for the planned MANUAL transmission option (not in the game yet):
// the chase-view HUD (rev gauge + shift buttons), the driver's cockpit (gear stick + tachometer),
// a stall at a PARA stop, and the Settings section.  Rendered from the game's own models.
//   dotnet run --project unity/Tools.Preview -- unity/Tools.Preview/bin/pv --promo
//   node scripts/store-assets/mockups/manual-transmission.mjs [outDir]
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
const out = path.resolve(process.argv[2] || path.join(raw, 'mockups'));
fs.mkdirSync(out, { recursive: true });

// ---------------------------------------------------------------- injected into scene.html
const MODES = String.raw`
  case 'm_driver': { // driver's seat with the manual gear stick and a tachometer beside the speedometer
    sky('#6fb7f0', '#d7ecf7'); road(); for (let i = 0; i < 7; i++) add('chunk', 0, 0, -10 + i * 40);
    const liv = q.get('liv') || 'cogeo';
    add('cockpit_shell_' + liv, 0, 0, 0); add('cockpit_' + liv, 0, 0, 0);
    add('steering_wheel', -0.5, 1.5, 0.9, 0, 30 * Math.PI / 180, -20 * Math.PI / 180);
    add('dash_gauge', -0.34, 1.69, 1.0, 0, 18 * Math.PI / 180); add('dash_needle', -0.34, 1.69, 1.0, 0, 18 * Math.PI / 180, -40 * Math.PI / 180);
    add('rosary', -0.41, 1.96, 1.13, 0, 0, 8 * Math.PI / 180);
    // tachometer: same tilt as the speedometer, to its right
    const tc = document.createElement('canvas'); tc.width = tc.height = 512; tachFace(tc.getContext('2d'), 256, 256, 240, +(q.get('rpm') || 2500), q.get('gear') || '3', true);
    const tex = new THREE.CanvasTexture(tc); tex.colorSpace = THREE.SRGBColorSpace;
    const tach = new THREE.Mesh(new THREE.CircleGeometry(0.058, 48), new THREE.MeshBasicMaterial({ map: tex }));
    tach.position.set(+(q.get('tx') || -0.47), +(q.get('ty') || 1.745), -1.0); tach.rotation.x = -18 * Math.PI / 180; scene.add(tach);
    const bezel = new THREE.Mesh(new THREE.TorusGeometry(0.06, 0.006, 10, 48), new THREE.MeshStandardMaterial({ color: '#c9ced6', metalness: 0.5, roughness: 0.3 }));
    bezel.position.copy(tach.position); bezel.rotation.copy(tach.rotation); scene.add(bezel);
    // the long jeepney gear stick rising from the floor between the seats, leaning back toward the driver
    const chrome = new THREE.MeshStandardMaterial({ color: '#d9dde3', metalness: 0.55, roughness: 0.22 });
    const base = new THREE.Vector3(-0.27, 0.78, -0.9), top = new THREE.Vector3(+(q.get('kx') || -0.33), +(q.get('ky') || 1.63), -(+(q.get('kz') || 1.0)));
    const len = base.distanceTo(top), mid = base.clone().add(top).multiplyScalar(0.5);
    const rod = new THREE.Mesh(new THREE.CylinderGeometry(0.008, 0.012, len, 16), chrome);
    rod.position.copy(mid); rod.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), top.clone().sub(base).normalize()); scene.add(rod);
    const boot = new THREE.Mesh(new THREE.ConeGeometry(0.075, 0.16, 18, 1, true), new THREE.MeshStandardMaterial({ color: '#1c1c22', roughness: 0.95 }));
    boot.position.copy(base).add(new THREE.Vector3(0, 0.06, 0)); scene.add(boot);
    // knob: a clear crystal ball with a gold ring and the shift pattern on top (a favourite jeepney accessory)
    const kc = document.createElement('canvas'); kc.width = 512; kc.height = 256; const k = kc.getContext('2d');
    const gk = k.createLinearGradient(0, 0, 0, 256); gk.addColorStop(0, '#e63946'); gk.addColorStop(1, '#9d0208'); k.fillStyle = gk; k.fillRect(0, 0, 512, 256);
    k.fillStyle = '#fff'; k.font = '900 44px Nunito'; k.textAlign = 'center'; k.textBaseline = 'middle';
    [['1', 0, 0], ['3', 1, 0], ['5', 2, 0], ['2', 0, 1], ['4', 1, 1], ['R', 2, 1]].forEach(([s, i, j]) => k.fillText(s, 196 + i * 60, 52 + j * 60));
    k.strokeStyle = '#fff'; k.lineWidth = 6; k.beginPath(); for (let i = 0; i < 3; i++) { k.moveTo(196 + i * 60, 74); k.lineTo(196 + i * 60, 90); } k.moveTo(196, 82); k.lineTo(316, 82); k.stroke();
    const ktex = new THREE.CanvasTexture(kc); ktex.colorSpace = THREE.SRGBColorSpace;
    const knob = new THREE.Mesh(new THREE.SphereGeometry(0.03, 32, 20), new THREE.MeshStandardMaterial({ map: ktex, roughness: 0.18, metalness: 0.1 }));
    knob.position.copy(top).add(new THREE.Vector3(0, 0.02, 0)); knob.rotation.set(+(q.get('krx') || -0.2), +(q.get('kry') || -1.9), 0); scene.add(knob);
    const ring = new THREE.Mesh(new THREE.TorusGeometry(0.02, 0.005, 10, 32), new THREE.MeshStandardMaterial({ color: '#f4c430', metalness: 0.7, roughness: 0.25 }));
    ring.position.copy(top).add(new THREE.Vector3(0, -0.006, 0)); ring.rotation.x = Math.PI / 2 - 0.35; scene.add(ring);
    traffic([['sedan', 1.6, 18], ['tricycle', -1.6, 26], ['taxi', 1.6, 40], ['bus', -1.6, 55]]);
    const ez = 0.72; cam.position.set(-0.45, 1.93, -ez); cam.near = 0.01;
    cam.lookAt(new THREE.Vector3(-0.45 + Math.sin(2 * Math.PI / 180) * 40, 1.93 - Math.tan(11 * Math.PI / 180) * 40, -ez - 40));
    cam.fov = Math.min(108, 2 * Math.atan(Math.tan(42 * Math.PI / 180) / (W / H)) * 180 / Math.PI);
    if (q.get('close')) { cam.position.set(top.x - 0.2, top.y + 0.16, top.z + 0.3); cam.fov = 50; cam.lookAt(top.x + 0.02, top.y - 0.16, top.z); }
    break;
  }
`;

// tachometer face, shared by the 3D dash dial and the HUD gauge. rpm 0..3500, shift zone 2300-2800, red line 3100
const TACH = String.raw`
function tachFace(g, cx, cy, r, rpm, gear, dash, flash) {
  const A0 = Math.PI * 0.75, A1 = Math.PI * 2.25, MAX = 3500, ang = (v) => A0 + (A1 - A0) * Math.min(1, v / MAX);
  g.save();
  g.fillStyle = dash ? '#14101f' : 'rgba(20,14,36,0.88)'; g.beginPath(); g.arc(cx, cy, r, 0, Math.PI * 2); g.fill();
  if (!dash) { g.lineWidth = r * 0.06; g.strokeStyle = '#ffffff'; g.stroke(); }
  const band = (a, b, col) => { g.strokeStyle = col; g.lineWidth = r * 0.12; g.beginPath(); g.arc(cx, cy, r * 0.8, ang(a), ang(b)); g.stroke(); };
  band(2300, 2800, '#22D065'); band(3100, 3500, '#FF3B3B');
  for (let v = 0; v <= MAX; v += 250) {
    const a = ang(v), big = v % 500 === 0, r0 = r * (big ? 0.64 : 0.7), r1 = r * 0.86;
    g.strokeStyle = v >= 3100 ? '#FF6B6B' : '#ffffff'; g.lineWidth = r * (big ? 0.035 : 0.018);
    g.beginPath(); g.moveTo(cx + Math.cos(a) * r0, cy + Math.sin(a) * r0); g.lineTo(cx + Math.cos(a) * r1, cy + Math.sin(a) * r1); g.stroke();
    if (big) { g.fillStyle = '#fff'; g.font = '900 ' + (r * 0.15) + 'px Nunito'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(String(v / 100), cx + Math.cos(a) * r * 0.5, cy + Math.sin(a) * r * 0.5); }
  }
  g.fillStyle = '#9aa3b5'; g.font = '800 ' + (r * 0.1) + 'px Nunito'; g.textAlign = 'center'; g.fillText('x100 RPM', cx, cy + r * 0.62);
  // gear number in the middle
  g.font = '900 ' + (r * 0.52) + 'px Nunito'; g.textBaseline = 'middle';
  g.lineWidth = r * 0.06; g.strokeStyle = '#1b1033'; g.strokeText(gear, cx, cy + r * 0.04);
  g.fillStyle = flash ? '#FF4D4D' : rpm >= 2300 && rpm <= 2800 ? '#7CFF9E' : '#FCD116'; g.fillText(gear, cx, cy + r * 0.04);
  // needle
  const a = ang(rpm); g.strokeStyle = '#FF8A00'; g.lineWidth = r * 0.05; g.lineCap = 'round';
  g.beginPath(); g.moveTo(cx - Math.cos(a) * r * 0.12, cy - Math.sin(a) * r * 0.12); g.lineTo(cx + Math.cos(a) * r * 0.84, cy + Math.sin(a) * r * 0.84); g.stroke();
  g.fillStyle = '#FF8A00'; g.beginPath(); g.arc(cx, cy, r * 0.07, 0, Math.PI * 2); g.fill();
  g.restore();
}
`;

// manual-transmission HUD layer (same layout units as controls(): 1 = one point on a 540-wide phone)
const HUD = String.raw`
if (q.get('manual')) {
  const st = q.get('manual'), gear = q.get('gear') || '3', rpm = +(q.get('rpm') || 2550), hint = q.get('hint') || '';
  const P = (v) => v * U, w = 150, h = 90, gap = 8, x1 = W / U - 15 - w, yB = H / U - (15 + h), yT = yB - (h + gap);
  const sw = 96, sx = x1 - gap - sw, alpha = st === 'driver' ? 0.8 : 0.95;
  const txt = (s, px, py, size, fill, stroke = '#1b1033', sw2 = 0.2, align = 'center', font = 'Nunito') => {
    x.font = '900 ' + P(size) + 'px ' + font; x.textAlign = align; x.textBaseline = 'middle'; x.lineJoin = 'round';
    if (stroke) { x.lineWidth = P(size) * sw2; x.strokeStyle = stroke; x.strokeText(s, P(px), P(py)); }
    x.fillStyle = fill; x.fillText(s, P(px), P(py));
  };
  const rr = (bx, by, bw, bh, rad, fill, line = '#1b1033', lw = 5) => { x.beginPath(); x.roundRect(P(bx), P(by), P(bw), P(bh), P(rad)); x.fillStyle = fill; x.fill(); if (line) { x.lineWidth = P(lw); x.strokeStyle = line; x.stroke(); } };
  if (st !== 'settings') {
    x.globalAlpha = alpha;
    // ▲ / ▼ shift buttons, left of GAS / BRAKE (thumb slides across)
    const shiftBtn = (by, up, lit) => {
      if (lit) { x.save(); x.shadowColor = '#FCD116'; x.shadowBlur = P(26); rr(sx, by, sw, h, 22, '#FCD116', '#FCD116', 2); x.restore(); }
      rr(sx, by, sw, h, 22, lit ? '#FFE680' : '#2B2F45', lit ? '#1b1033' : '#1b1033');
      const cx = sx + sw / 2, cy = by + 34, d = up ? -1 : 1;
      x.fillStyle = lit ? '#1b1033' : '#ffffff'; x.beginPath(); x.moveTo(P(cx - 20), P(cy - 10 * d)); x.lineTo(P(cx + 20), P(cy - 10 * d)); x.lineTo(P(cx), P(cy + 14 * d)); x.closePath(); x.fill();
      txt('SHIFT', cx, by + 66, 15, lit ? '#1b1033' : '#cfd5e6', null);
      txt(up ? 'UP' : 'DOWN', cx, by + 81, 12, lit ? '#1b1033' : '#cfd5e6', null);
    };
    const hgate = q.get('shifter') === 'h';
    // H-pattern gate: drag the knob through neutral into a slot (1 3 5 on top, 2 4 R below)
    const gw = 172, gx = x1 - gap - gw, gy = yT, gh = 2 * h + gap, cols = [gx + 34, gx + gw / 2, gx + gw - 34], top = gy + 34, bot = gy + gh - 34, mid = gy + gh / 2;
    const slot = { '1': [0, top], '2': [0, bot], '3': [1, top], '4': [1, bot], '5': [2, top], 'R': [2, bot], 'N': [1, mid] };
    const at = (g) => [cols[slot[g][0]], slot[g][1]];
    const big = st === 'hgate';
    if (big) { x.globalAlpha = 1; x.fillStyle = 'rgba(10,6,24,0.7)'; x.fillRect(0, 0, W, H); x.save(); x.translate(P(270), P(430)); x.scale(2.3, 2.3); x.translate(-P(gx + gw / 2), -P(gy + gh / 2)); }
    if (hgate) {
      const target = q.get('to') || '', drag = +(q.get('drag') || 0); // 0..1 of the way from the gear to the target
      rr(gx, gy, gw, gh, 26, '#2B2F45');
      rr(gx + 7, gy + 7, gw - 14, gh - 14, 20, '#232638', null);
      // slot channels
      x.lineCap = 'round'; x.strokeStyle = '#0f0d1a'; x.lineWidth = P(24);
      x.beginPath(); for (const c of cols) { x.moveTo(P(c), P(top)); x.lineTo(P(c), P(bot)); } x.moveTo(P(cols[0]), P(mid)); x.lineTo(P(cols[2]), P(mid)); x.stroke();
      x.strokeStyle = '#3d4160'; x.lineWidth = P(2); x.stroke();
      // target slot glow + the path through neutral
      if (target) {
        const [tx, ty] = at(target);
        x.save(); x.shadowColor = '#22D065'; x.shadowBlur = P(22); x.beginPath(); x.arc(P(tx), P(ty), P(20), 0, Math.PI * 2); x.fillStyle = 'rgba(34,208,101,0.55)'; x.fill(); x.restore();
        const [fx, fy] = at(gear); x.setLineDash([P(7), P(7)]); x.strokeStyle = '#7CFF9E'; x.lineWidth = P(4);
        x.beginPath(); x.moveTo(P(fx), P(fy)); x.lineTo(P(fx), P(mid)); x.lineTo(P(tx), P(mid)); x.lineTo(P(tx), P(ty)); x.stroke(); x.setLineDash([]);
      }
      // gear labels at the slot ends
      for (const g of ['1', '2', '3', '4', '5', 'R']) {
        const [lx, ly] = at(g), on = g === gear && !drag;
        txt(g, lx, ly + (slot[g][1] === top ? -1 : 1) * 0, 22, g === 'R' ? '#FF6B6B' : on ? '#1b1033' : g === target ? '#ffffff' : '#9aa3c7', null);
      }
      // the knob (top view of the red ball), partway along the path while dragging
      let [kx, ky] = at(gear);
      if (drag && target) { // gear → neutral → across → target, by path length
        const [tx, ty] = at(target), seg = [Math.abs(mid - ky), Math.abs(tx - kx), Math.abs(ty - mid)], L = seg[0] + seg[1] + seg[2]; let d = drag * L;
        if (d <= seg[0]) ky += Math.sign(mid - ky) * d; else if ((d -= seg[0]) <= seg[1]) { ky = mid; kx += Math.sign(tx - kx) * d; } else { d -= seg[1]; kx = tx; ky = mid + Math.sign(ty - mid) * d; }
      }
      x.save(); x.shadowColor = 'rgba(0,0,0,0.6)'; x.shadowBlur = P(10); x.shadowOffsetY = P(4);
      const gr = x.createRadialGradient(P(kx - 8), P(ky - 9), P(3), P(kx), P(ky), P(25)); gr.addColorStop(0, '#ff8f8f'); gr.addColorStop(0.45, '#e63946'); gr.addColorStop(1, '#8d0610');
      x.beginPath(); x.arc(P(kx), P(ky), P(25), 0, Math.PI * 2); x.fillStyle = gr; x.fill(); x.restore();
      x.beginPath(); x.arc(P(kx), P(ky), P(25), 0, Math.PI * 2); x.lineWidth = P(4); x.strokeStyle = '#F4C430'; x.stroke();
      if (!drag) txt(gear, kx, ky + 1, 24, '#ffffff', '#1b1033', 0.25);
      if (drag) { // fingertip on the knob
        x.beginPath(); x.ellipse(P(kx + 10), P(ky + 16), P(22), P(28), -0.4, 0, Math.PI * 2); x.fillStyle = 'rgba(255,224,200,0.55)'; x.fill(); x.lineWidth = P(2); x.strokeStyle = 'rgba(255,255,255,0.8)'; x.stroke();
      }
    } else { shiftBtn(yT, true, hint === 'up'); shiftBtn(yB, false, hint === 'down'); }
    if (big) {
      x.restore();
      txt('H-PATTERN SHIFTER', 270, 120, 40, '#FCD116', '#1b1033', 0.22);
      txt('Parang tunay na kambyo ng jeep', 270, 168, 22, '#ffffff', null);
      txt('Lock: R only when stopped', 270, 680, 18, '#FF8A8A', null);
      const notes = ['Drag the knob through the middle bar (neutral)', '    and into the next gear', 'Green slot = the gear to shift to now (hints on)', 'Let go early: it snaps back to your gear', 'Click + vibration when it drops into a slot', 'Too low a gear at speed: grind, refused', 'Works with Buttons, Tilt and Wheel steering'];
      notes.forEach((n, i) => txt('•  ' + n, 50, 740 + i * 34, 19, '#ffffff', null, 0, 'left'));
    }
    // rev gauge above the shift buttons, with the shift light (5 LEDs) on top
    const tr = 62, tcx = hgate ? gx + gw / 2 : sx + sw / 2 - 6, tcy = yT - gap - tr - 26;
    if (st !== 'driver' && st !== 'hgate') tachFace(x, P(tcx), P(tcy), P(tr), rpm, gear, false, st === 'stall');
    const lit = rpm < 1800 ? 0 : Math.min(5, Math.floor((rpm - 1800) / 220) + 1);
    for (let i = 0; i < (st === 'hgate' ? 0 : 5); i++) {
      const lx = tcx - 44 + i * 22, ly = st === 'driver' ? yT - 22 : tcy - tr - 16, col = i < 2 ? '#22D065' : i < 4 ? '#FCD116' : '#FF3B3B';
      x.beginPath(); x.arc(P(lx), P(ly), P(7.5), 0, Math.PI * 2); x.fillStyle = i < lit ? col : '#3a3550'; x.fill(); x.lineWidth = P(2.5); x.strokeStyle = '#1b1033'; x.stroke();
      if (i < lit) { x.save(); x.shadowColor = col; x.shadowBlur = P(14); x.fill(); x.restore(); }
    }
    x.globalAlpha = 1;
  }
  if (st === 'hdrive') {
    rr(150, 290, 240, 54, 27, '#22D065');
    txt('KAMBYO: 3 → 4', 270, 318, 26, '#1b1033', null);
  }
  if (st === 'drive') { // perfect shift callout
    txt('SAKTONG KAMBYO!', 270, 300, 46, '#FCD116', '#1b1033', 0.22);
    txt('PERFECT SHIFT  +50', 270, 345, 24, '#7CFF9E', '#1b1033', 0.22);
  }
  if (st === 'stall') { // engine stalled pulling away in a high gear
    rr(95, 250, 350, 56, 28, '#E63946');
    txt('NAMATAY ANG MAKINA!', 270, 279, 26, '#ffffff', null);
    txt('1st gear muna bago umarangkada', 270, 330, 19, '#ffffff', '#1b1033', 0.25);
    const cx = 270, cy = 470;
    x.save(); x.shadowColor = '#FF8A00'; x.shadowBlur = P(30);
    x.beginPath(); x.arc(P(cx), P(cy), P(62), 0, Math.PI * 2); x.fillStyle = '#FF8A00'; x.fill(); x.restore();
    x.beginPath(); x.arc(P(cx), P(cy), P(62), 0, Math.PI * 2); x.lineWidth = P(6); x.strokeStyle = '#1b1033'; x.stroke();
    x.beginPath(); x.arc(P(cx), P(cy), P(50), 0, Math.PI * 2); x.lineWidth = P(3); x.strokeStyle = 'rgba(255,255,255,0.7)'; x.stroke();
    // ignition key
    x.save(); x.translate(P(cx - 2), P(cy - 14)); x.rotate(-0.6); x.fillStyle = '#1b1033';
    x.beginPath(); x.arc(P(-16), 0, P(11), 0, Math.PI * 2); x.fill(); x.fillRect(P(-6), P(-4), P(34), P(8)); x.fillRect(P(18), P(4), P(5), P(7)); x.fillRect(P(26), P(4), P(5), P(9));
    x.fillStyle = '#FF8A00'; x.beginPath(); x.arc(P(-16), 0, P(4.5), 0, Math.PI * 2); x.fill(); x.restore();
    txt('START', cx, cy + 26, 24, '#1b1033', null);
    txt('TAP', cx + 0, cy + 82, 16, '#ffffff', '#1b1033', 0.3);
  }
  if (st === 'settings') { // Settings ▸ Controls ▸ TRANSMISSION
    x.fillStyle = 'rgba(10,6,24,0.62)'; x.fillRect(0, 0, W, H);
    const cx0 = 30, cw = 480, cy0 = 200, ch = 600;
    rr(cx0, cy0, cw, ch, 30, '#ffffff', '#1b1033', 6);
    txt('CONTROLS', 270, cy0 + 42, 30, '#1b1033', null);
    const head = (s, yy) => { txt(s, cx0 + 28, yy, 20, '#E63946', null, 0, 'left'); x.fillStyle = '#ece8f4'; x.fillRect(P(cx0 + 28), P(yy + 16), P(cw - 56), P(2)); };
    const seg = (label, opts, sel, yy, note) => {
      txt(label, cx0 + 28, yy, 17, '#1b1033', null, 0, 'left');
      const n = opts.length, bw = (cw - 56) / n, by = yy + 18;
      rr(cx0 + 28, by, cw - 56, 46, 23, '#f1eef7', '#d8d2e6', 2);
      opts.forEach((o, i) => { if (i === sel) rr(cx0 + 28 + i * bw + 3, by + 3, bw - 6, 40, 20, '#FCD116', '#1b1033', 3); txt(o, cx0 + 28 + i * bw + bw / 2, by + 23, 17, '#1b1033', null); });
      if (note) txt(note, cx0 + 28, by + 64, 14, '#6b6880', null, 0, 'left');
    };
    head('STEERING', cy0 + 90);
    seg('Steering mode', ['Buttons', 'Tilt', 'Wheel'], 2, cy0 + 125);
    head('TRANSMISSION  · BAGO!', cy0 + 215);
    seg('Transmission', ['Automatic', 'Manual'], 1, cy0 + 250, 'Ikaw ang magkakambyo: 5 gears + R. +10% score bonus.');
    seg('Shifter', ['▲▼ Buttons', 'H-pattern'], 0, cy0 + 360);
    seg('Shift hints', ['On', 'Off'], 0, cy0 + 445, 'E-Jeepney: single-speed ⚡ (always automatic)');
    rr(170, cy0 + ch - 20, 200, 60, 30, '#22D065', '#1b1033', 5); txt('BACK', 270, cy0 + ch + 10, 22, '#1b1033', null);
  }
}
`;

let html = fs.readFileSync(path.join(root, 'scripts/store-assets/scene.html'), 'utf8');
const inject = (find, repl) => { if (!html.includes(find)) throw new Error('anchor not found: ' + find); html = html.replace(find, repl); };
inject('switch (mode) {', 'switch (mode) {\n' + MODES);
inject('function hudTop() {', TACH + '\nfunction hudTop() {');
inject("document.title = 'ready';", HUD + "\ndocument.title = 'ready';");
fs.writeFileSync(path.join(raw, 'manual_scene.html'), html);

const shots = [
  ['1_hud_chase', 'mode=edsa&ctl=wheel&manual=drive&gear=3&rpm=2600&hint=up'],
  ['2_cockpit', 'mode=m_driver&ctl=wheel&manual=driver&gear=2&rpm=2450&hint=up'],
  ['3_stall', 'mode=stop&cam=1.4,7,12.5,3.2,1.2,-16,55&ctl=wheel&manual=stall&gear=4&rpm=0'],
  ['4_settings', 'mode=garage&manual=settings&hud=1'],
  ['h1_chase', 'mode=edsa&ctl=wheel&manual=hdrive&shifter=h&gear=3&rpm=2620&to=4&drag=0.55'],
  ['h2_cockpit', 'mode=m_driver&ctl=wheel&manual=driver&shifter=h&gear=2&rpm=2500&to=3'],
  ['h3_gate', 'mode=garage&manual=hgate&shifter=h&gear=3&to=4'],
];
const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.png': 'image/png', '.ttf': 'font/ttf' };
const server = http.createServer((req, res) => {
  const p = path.join(root, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!p.startsWith(root) || !fs.existsSync(p) || fs.statSync(p).isDirectory()) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { 'Content-Type': types[path.extname(p)] || 'application/octet-stream' }); fs.createReadStream(p).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const base = `http://127.0.0.1:${server.address().port}/scripts/store-assets/.raw/manual_scene.html`;
const only = process.argv.slice(3);
const b = await chromium.launch({ args: ['--ignore-gpu-blocklist', '--use-gl=angle', '--use-angle=swiftshader'] });
for (const [name, query] of shots) {
  if (only.length && !only.includes(name)) continue;
  const page = await b.newPage({ viewport: { width: 1080, height: 1920 }, deviceScaleFactor: 1 });
  page.on('pageerror', e => console.log(name, 'error', e.message));
  await page.goto(`${base}?${query}`);
  await page.waitForFunction(() => document.title === 'ready', null, { timeout: 180000 });
  await page.screenshot({ path: path.join(out, `manual_${name}.png`) });
  console.log('wrote', name); await page.close();
}
await b.close(); server.close();
