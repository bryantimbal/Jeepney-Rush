// Design mockups for two proposed routes (not in the game yet):
//   Samar–Leyte: across the San Juanico Bridge (the longest bridge in the Philippines) from Tacloban to Samar.
//   Davao City: the big city of Mindanao, under Mount Apo.
// Roads, traffic, people and jeepneys are the game's own models; bridge, landmarks and stalls are
// sketched here in three.js and would be rebuilt as game models.
//   dotnet run --project unity/Tools.Preview -- unity/Tools.Preview/bin/pv --promo
//   node scripts/store-assets/mockups/new-routes.mjs [outDir] [shot ...]
//   BOARD=samar|davao python3 scripts/store-assets/mockups/manual-board.py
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

const MODES = String.raw`
  case 'nr': {
    const route = q.get('route'), shot = q.get('shot');
    await document.fonts.load('900 20px Nunito'); await document.fonts.load('800 20px Nunito');
    const M = (c, o = {}) => new THREE.MeshStandardMaterial(Object.assign({ color: c, roughness: 0.85 }, o));
    const put = (mesh, x, y, z, ry = 0, rx = 0, rz = 0) => { mesh.position.set(x, y, -z); mesh.rotation.order = 'YXZ'; mesh.rotation.set(-rx, ry, rz); mesh.castShadow = true; mesh.receiveShadow = true; scene.add(mesh); return mesh; };
    const box = (w, h, d, c, x, y, z, ry = 0, rx = 0, rz = 0, seg = 1) => put(new THREE.Mesh(new THREE.BoxGeometry(w, h, d, 1, 1, seg), typeof c === 'string' ? M(c) : c), x, y, z, ry, rx, rz);
    const cyl = (r0, r1, h, c, x, y, z, rx = 0, ry = 0, rz = 0, s = 12) => put(new THREE.Mesh(new THREE.CylinderGeometry(r0, r1, h, s), typeof c === 'string' ? M(c) : c), x, y, z, ry, rx, rz);
    const ball = (r, c, x, y, z, sy = 1) => { const m = put(new THREE.Mesh(new THREE.SphereGeometry(r, 18, 12), typeof c === 'string' ? M(c) : c), x, y, z); m.scale.y = sy; return m; };
    const pole = (ax, ay, az, bx, by, bz, r, c) => { const a = new THREE.Vector3(ax, ay, -az), b = new THREE.Vector3(bx, by, -bz); const m = new THREE.Mesh(new THREE.CylinderGeometry(r, r, a.distanceTo(b), 8, Math.max(1, Math.round(a.distanceTo(b) / 3))), typeof c === 'string' ? M(c) : c); m.position.copy(a).add(b).multiplyScalar(0.5); m.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.clone().sub(a).normalize()); m.castShadow = true; scene.add(m); return m; };
    const canvasTex = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };
    const panel = (w, h, t, x, y, z, ry = 0, o = {}) => put(new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshStandardMaterial(Object.assign({ map: t, roughness: 0.8, side: THREE.DoubleSide }, o))), x, y, z, ry);
    const signTex = (lines, bg, fg, border = '#1b1033', w = 512, h = 256) => canvasTex(w, h, (g) => { g.fillStyle = bg; g.fillRect(0, 0, w, h); g.strokeStyle = border; g.lineWidth = 14; g.strokeRect(7, 7, w - 14, h - 14); g.fillStyle = fg; g.textAlign = 'center'; g.textBaseline = 'middle';
      lines.forEach(([t, size], i) => { g.font = '900 ' + size + 'px Nunito'; g.fillText(t, w / 2, h * (i + 1) / (lines.length + 1)); }); });
    const surf = (name, rx, ry) => { const m = new THREE.MeshStandardMaterial({ roughness: 0.9 }); tex(name).then(t => { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rx, ry); t.anisotropy = 16; m.map = t; m.needsUpdate = true; }); return m; };
    const strip = (w, z0, z1, m, x, y, seg = 4) => { const len = z1 - z0; const p = new THREE.Mesh(new THREE.PlaneGeometry(w, len, 1, Math.max(1, Math.round(len / seg))), m); p.rotation.x = -Math.PI / 2; p.position.set(x, y, -(z0 + len / 2)); p.receiveShadow = true; scene.add(p); return p; };
    const PEOPLE = ['person', 'rider_lola', 'rider_student', 'rider_vendor', 'rider_chismosa', 'rider_hurry', 'rider_balikbayan', 'rider_dodger'];
    const who = (i) => PEOPLE[((i % PEOPLE.length) + PEOPLE.length) % PEOPLE.length];
    const palm = (px, pz, h, y = 0) => { pole(px, y, pz, px + 0.6, y + h, pz + 0.3, 0.18, '#8b7355'); for (let k = 0; k < 8; k++) { const a = k / 8 * Math.PI * 2, lf = new THREE.Mesh(new THREE.BoxGeometry(0.4, 0.05, 2.8), M(k % 2 ? '#3f8a2e' : '#5a9e36')); lf.position.set(px + 0.6 + Math.cos(a) * 1.2, y + h - 0.3, -(pz + 0.3 + Math.sin(a) * 1.2)); lf.rotation.order = 'YXZ'; lf.rotation.set(0.55, -a + Math.PI / 2, 0); scene.add(lf); } };
    let banner = null;

    // =================================================================== SAMAR – LEYTE
    if (route === 'sj') {
      const aerial = shot === 'aerial', low = shot === 'low';
      if (shot === 'samar') sky('#56b0ee', '#d8f1fb', 70, 300);
      else if (low) { sky('#f3954a', '#ffd8a8', 120, 900); sun.color.set('#ffc890'); sun.position.set(60, 14, -80); hemi.color.set('#ffe0c0'); }
      else sky('#4aa8ec', '#d4eef9', aerial ? 300 : 120, aerial ? 1600 : 700);
      if (aerial || low) { sun.shadow.camera.left = sun.shadow.camera.bottom = -400; sun.shadow.camera.right = sun.shadow.camera.top = 400; sun.shadow.camera.far = 900; sun.position.multiplyScalar(6); }
      if (shot !== 'samar') {
        // ---------------- the bridge: concrete approach spans on tall piers, one steel arch-truss main span
        const D = 41, Z0 = -80, Z1 = 2160, T0 = aerial ? 1000 : low ? 40 : 34, TL = 137;
        const deckW = 11.2, steel = M('#a9bccd', { roughness: 0.5, metalness: 0.45 }), steelD = M('#8ea3b6', { roughness: 0.55, metalness: 0.45 });
        strip(deckW, Z0, Z1, surf('road_twoway', 1, (Z1 - Z0) / 12), 0, 0.02);
        for (const sx of [-1, 1]) strip(1.4, Z0, Z1, M('#c9c5bb'), sx * (deckW / 2 + 0.7), 0.18);                // walkways
        box(deckW + 3.4, 1.8, Z1 - Z0, M('#bdb8ad'), 0, -0.9, (Z0 + Z1) / 2, 0, 0, 0, Math.round((Z1 - Z0) / 4)); // deck slab
        for (const sx of [-1, 1]) {
          box(0.25, 0.9, Z1 - Z0, M('#d9d5cc'), sx * (deckW / 2 + 1.55), 0.6, (Z0 + Z1) / 2, 0, 0, 0, Math.round((Z1 - Z0) / 4)); // parapet
          box(0.12, 0.12, Z1 - Z0, steelD, sx * (deckW / 2 + 1.55), 1.25, (Z0 + Z1) / 2, 0, 0, 0, Math.round((Z1 - Z0) / 4));     // rail on top
        }
        // lamp posts
        for (let z = Z0 + 10, k = 0; z < Z1; z += 32, k++) { if (z > T0 - 4 && z < T0 + TL + 4) continue; const sx = k % 2 ? 1 : -1; cyl(0.1, 0.13, 9, M('#c8cdd3', { metalness: 0.4 }), sx * (deckW / 2 + 1.6), 4.5, z); box(1.8, 0.14, 0.3, '#c8cdd3', sx * (deckW / 2 + 0.8), 8.9, z); box(0.6, 0.12, 0.35, M('#fff6d8', { emissive: '#fff2c0', emissiveIntensity: 0.4 }), sx * (deckW / 2), 8.8, z); }
        // piers: pairs of tall columns with a cap beam, every 40 m; taller and heavier at the main span
        for (let z = Z0 + 20; z < Z1; z += 40) {
          if (z > T0 + 4 && z < T0 + TL - 4) continue;
          const main = Math.abs(z - T0) < 25 || Math.abs(z - T0 - TL) < 25, cw = main ? 3.2 : 2.0;
          for (const sx of [-1, 1]) box(cw, D, cw, '#b5b0a4', sx * 4.2, -D / 2 - 1.8, z);
          box(deckW + 2.4, 1.6, cw + 0.6, '#aaa596', 0, -2.4, z);
          if (main) box(deckW + 2.4, 1.2, 2.4, '#aaa596', 0, -D * 0.55, z);
        }
        // the steel arch truss over the main span: arched top chords, verticals, diagonals, top bracing, portals
        const topY = (u) => 6.5 + 13.5 * Math.sin(Math.PI * Math.min(1, Math.max(0, u)));
        const N = 16, sxs = [-1, 1], X = deckW / 2 + 1.1;
        for (const sx of sxs) {
          const x = sx * X;
          box(0.7, 0.9, TL, steel, x, 0.45, T0 + TL / 2, 0, 0, 0, 30);                                     // bottom chord
          for (let i = 0; i < N; i++) { const z0 = T0 + TL * i / N, z1 = T0 + TL * (i + 1) / N; pole(x, topY(i / N), z0, x, topY((i + 1) / N), z1, 0.42, steel); }
          for (let i = 0; i <= N; i++) { const z = T0 + TL * i / N; pole(x, 0.8, z, x, topY(i / N), z, 0.22, steelD); if (i < N) pole(x, 0.8, z + (i < N / 2 ? TL / N : 0), x, topY((i + (i < N / 2 ? 0 : 1)) / N), z + (i < N / 2 ? 0 : TL / N), 0.18, steelD); }
        }
        for (let i = 2; i <= N - 2; i++) { const z = T0 + TL * i / N, y = topY(i / N); pole(-X, y, z, X, y, z, 0.2, steelD); if (i < N - 2) { const y2 = topY((i + 1) / N), z2 = T0 + TL * (i + 1) / N; pole(-X, y, z, X, y2, z2, 0.12, steelD); pole(X, y, z, -X, y2, z2, 0.12, steelD); } }
        for (const z of [T0 + TL * 2 / N, T0 + TL * (N - 2) / N]) {
          const t = signTex([['SAN JUANICO BRIDGE', 56], ['LEYTE  ·  SAMAR', 34]], '#1f4e8c', '#ffffff', '#f2f2f2', 1024, 220);
          panel(9.6, 2.06, t, 0, topY(2 / N) - 1.7, z, z > T0 + TL / 2 ? Math.PI : 0);
        }
        for (const sx of sxs) box(0.5, 1.4, TL, steelD, sx * X * 0.62, -0.2, T0 + TL / 2, 0, 0, 0, 30); // floor beams under the deck
        // the strait: water, green islets, the hills of Samar beyond (never bent with the road)
        const n0 = scene.children.length;
        const water = new THREE.Mesh(new THREE.PlaneGeometry(6000, 6000, 1, 300), M(low ? '#3d7f95' : '#2f8fa6', { roughness: 0.15, metalness: 0.25 }));
        water.rotation.x = -Math.PI / 2; water.position.set(0, -D, -800); scene.add(water);
        let s = 7; const rnd = () => (s = (s * 16807) % 2147483647) / 2147483647;
        for (let k = 0; k < 60; k++) {
          const side = rnd() < 0.5 ? -1 : 1, x = side * (40 + rnd() * 380), z = -100 + rnd() * 2300, r = 12 + rnd() * (aerial ? 25 : 40);
          const isl = ball(r, M(rnd() < 0.5 ? '#3b7a33' : '#4f8f3c'), x, -D - r * 0.35, z, 0.55 + rnd() * 0.4); isl.castShadow = false;
          for (let p = 0; p < 4; p++) palm(x + (rnd() - 0.5) * r, z + (rnd() - 0.5) * r, 8 + rnd() * 5, -D + r * 0.12);
        }
        for (let k = 0; k < 14; k++) { const sx = k % 2 ? 1 : -1, h = 120 + (k * 37) % 140; const m = new THREE.Mesh(new THREE.ConeGeometry(h * 1.8, h, 7), M('#4d7d55')); m.position.set(sx * ((aerial ? 1100 : 500) + (k * 71) % 500), -D + h / 2 - 5, -(300 + k * 180)); scene.add(m); }
        // the bangka fishermen below
        for (let k = 0; k < 6; k++) { const bx = (k % 2 ? 1 : -1) * (30 + k * 25), bz = 60 + k * 70; box(1.2, 0.5, 7, '#e9e2cf', bx, -D + 0.3, bz); for (const sx of [-1, 1]) pole(bx, -D + 0.6, bz, bx + sx * 3.2, -D + 0.1, bz, 0.06, '#5a4a32'); }
        const strait = new THREE.Group(); scene.children.slice(n0).forEach(c => strait.add(c));
        if (aerial) { jeepney(q.get('liv') || 'pilipinas', 1.6, 980); traffic([['bus', -1.6, 1040, Math.PI], ['truck', 1.6, 900], ['motorcycle', -1.6, 1110, Math.PI], ['sedan', 1.6, 700], ['bus', -1.6, 760, Math.PI]]); }
        // the S-curve: right, then left, as the bridge snakes across the strait
        if (aerial) bake(300, 1 / 700, 0, -1 / 700, 1150);
        else if (low) bake(120, 1 / 500);
        scene.add(strait);
        if (aerial) {
          // where the bent road runs (same integration as bake): look at its middle from high up, off to the side
          const at = (d) => { let hx = 0, hz = 0, th = 0; for (let t = 0; t < d; t += 0.5) { const k = t < 300 ? 0 : t < 1150 ? 1 / 700 : -1 / 700; th += k * 0.5; hx += Math.sin(th) * 0.5; hz += Math.cos(th) * 0.5; } return [hx, hz]; };
          const [mx, mz] = at(1000), [fx, fz] = at(1700);
          scene.fog.far = 3200; scene.fog.near = 900; cam.fov = 44; cam.far = 5000; cam.position.set(mx - 520, 300, -(mz - 420)); cam.lookAt((mx + fx) / 2 - 60, -D, -((mz + fz) / 2 - 300));
        } else if (low) {
          players.length = 0; jeepney(q.get('liv') || 'pilipinas', 1.6, 70);
          traffic([['bus', -1.6, 110, Math.PI], ['sedan', 1.6, 30]]);
          cam.fov = 50; cam.position.set(-75, -D + 6, -(10)); cam.lookAt(10, -6, -(110));
        } else {
          jeepney(q.get('liv') || 'pilipinas', 1.6, 0);
          traffic([['bus', -1.6, 46, Math.PI], ['motorcycle', -1.6, 22, Math.PI], ['truck', 1.6, 64], ['sedan', -1.6, 92, Math.PI]]);
          chase(); cam.fov = 58; cam.position.set(-0.6, 6.6, 10.5); cam.lookAt(0.4, 3.0, -20);
          banner = ['SAN JUANICO BRIDGE!', 'Leyte → Samar · 2.16 km · bawal mag-overtake'];
        }
      } else {
        // ---------------- the Samar side: coastal highway, coconut groves and pasalubong stalls
        road(500, '#e9d8a6', true);
        for (let i = 0; i < 8; i++) add('chunk_beach', 0, 0, -10 + i * 40);
        jeepney(q.get('liv') || 'pilipinas', 1.6, 0);
        const Z = 20;
        const items = [['BINAGOL', '#6a3d8f', '#8b5a2b'], ['MORON', '#7a4a2a', '#5c3a1e'], ['BANIG', '#c8102e', '#d4a373'], ['TINAPA', '#1f7a43', '#b8923a']];
        items.forEach(([name, col, goods], i) => {
          const z = Z + i * 4.2, x = 7.6;
          for (const [px, pz] of [[x - 1.3, z - 1.6], [x + 1.3, z - 1.6], [x - 1.3, z + 1.6], [x + 1.3, z + 1.6]]) cyl(0.06, 0.07, 2.6, '#b8915a', px, 1.5, pz);
          box(3.2, 0.12, 3.8, '#9c7a3c', x, 2.85, z, 0, 0, -0.12);                                                     // nipa roof
          box(2.6, 0.9, 1.0, '#b08455', x - 0.6, 0.65, z);                                                              // counter
          for (let k = 0; k < 6; k++) {
            if (name === 'BANIG') box(0.9, 0.04, 0.9, k % 2 ? '#c8102e' : '#2f6fd6', x - 0.6, 1.12 + k * 0.05, z - 0.2 + (k % 3) * 0.05, k * 0.3);
            else if (name === 'BINAGOL') { const c = ball(0.13, '#8b5a2b', x - 1.2 + k * 0.25, 1.22, z); }
            else box(0.34, 0.1, 0.12, goods, x - 1.2 + (k % 3) * 0.4, 1.16 + Math.floor(k / 3) * 0.11, z - 0.1);
          }
          if (name === 'BANIG') for (let k = 0; k < 3; k++) box(0.05, 1.8, 1.2, k % 2 ? '#e9c46a' : '#c8102e', x + 1.35, 1.4, z - 1 + k * 1.0); // rolled-out mats hanging up
          panel(2.6, 0.7, signTex([[name, 92]], col, '#ffffff', '#1b1033', 512, 140), x - 0.2, 3.25, z - 1.95, 0);
          add(who(i + 2), x + 0.2, 0.2, z + 0.4, -Math.PI / 2);
        });
        add('person', 5.9, 0.2, Z + 6, Math.PI / 2); add('rider_student', 5.9, 0.2, Z + 6.8, Math.PI / 2);
        panel(3.2, 1.6, signTex([['WELCOME TO', 40], ['SAMAR', 96]], '#1f7a43', '#fcd116', '#ffffff', 512, 256), -7.2, 3.4, 48, 0);
        cyl(0.07, 0.07, 3.4, '#777', -7.2, 1.7, 48.1);
        traffic([['tricycle', 4.8, 32], ['bus', -1.6, 58, Math.PI], ['motorcycle', -1.6, 30, Math.PI]]);
        chase(); cam.position.set(-0.4, 6.4, 10); cam.lookAt(2.2, 1.4, -18);
        banner = ['PABILI: BINAGOL!', 'Pasalubong ng Samar at Leyte'];
      }
    }

    // =================================================================== DAVAO CITY
    if (route === 'dv') {
      sky('#57aef0', '#d6ecf8', 90, 420);
      // Mount Apo: the country's highest peak, blue with distance, over the city
      const apo = new THREE.Mesh(new THREE.ConeGeometry(700, 300, 9), new THREE.MeshBasicMaterial({ color: '#7190a8', fog: false }));
      apo.position.set(shot === 'park' ? -120 : 30, 40, -1400); scene.add(apo);
      const apo2 = new THREE.Mesh(new THREE.ConeGeometry(380, 300, 8), new THREE.MeshBasicMaterial({ color: '#9fbdcd', fog: false })); apo2.position.set(apo.position.x - 520, 0, -1350); scene.add(apo2);
      const cap = new THREE.Mesh(new THREE.ConeGeometry(140, 60, 9), new THREE.MeshBasicMaterial({ color: '#8aa5b8', fog: false })); cap.position.set(apo.position.x, 40 + 121, -1399); scene.add(cap);
      road(500, '#c9c2b4');
      const chunks = shot === 'park' ? [null, null, null, 'chunk_cebu', 'chunk_cebu', 'chunk_cebu'] : ['chunk_cebu', 'chunk', 'chunk_cebu', 'chunk', 'chunk_cebu', 'chunk', 'chunk_cebu', 'chunk'];
      chunks.forEach((c, i) => { if (c) add(c, 0, 0, -10 + i * 40); });
      const liv = q.get('liv') || 'davao';
      // a durian: a big green-brown ball with stubby spikes
      const durian = (x, y, z, r = 0.16) => { const b0 = ball(r, '#7d8c3a', x, y, z, 1.15); for (let k = 0; k < 16; k++) { const a = k * 2.4, e = Math.acos(1 - 2 * (k + 0.5) / 16); const sp = new THREE.Mesh(new THREE.ConeGeometry(r * 0.22, r * 0.4, 5), M('#5e6b2a')); const d = new THREE.Vector3(Math.sin(e) * Math.cos(a), Math.cos(e), Math.sin(e) * Math.sin(a)); sp.position.set(x + d.x * r, y + d.y * r * 1.15, -z + d.z * r); sp.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), d); scene.add(sp); } };

      if (shot === 'city') {
        jeepney(liv, 1.6, 0);
        // the speed limit Davao is known for, and an enforcer with a speed gun
        cyl(0.07, 0.07, 3.0, '#777', 6.0, 1.7, 26);
        const lim = canvasTex(256, 320, (g, w, h) => { g.fillStyle = '#fff'; g.fillRect(0, 0, w, h); g.strokeStyle = '#111'; g.lineWidth = 10; g.strokeRect(5, 5, w - 10, h - 10); g.fillStyle = '#111'; g.textAlign = 'center'; g.font = '900 40px Nunito'; g.fillText('SPEED', w / 2, 58); g.fillText('LIMIT', w / 2, 100);
          g.beginPath(); g.arc(w / 2, 200, 82, 0, 7); g.lineWidth = 18; g.strokeStyle = '#d62828'; g.stroke(); g.font = '900 92px Nunito'; g.fillText('40', w / 2, 232); });
        panel(1.0, 1.25, lim, 6.0, 3.6, 25.95, 0);
        add('person', 6.6, 0.2, 31, Math.PI / 2 + 0.3); box(0.12, 0.12, 0.3, '#222', 6.3, 1.35, 30.8); box(0.5, 0.06, 0.36, '#d9ff3a', 6.6, 1.25, 31); // vest + speed gun
        panel(3.6, 1.1, signTex([['DAVAO CITY', 64], ['LIFE IS HERE', 34]], '#0b5d3b', '#ffffff', '#fcd116', 640, 200), -7.2, 4.6, 40, 0);
        cyl(0.08, 0.08, 4.2, '#777', -7.2, 2.1, 40.1);
        traffic([['taxi', -1.6, 18], ['tricycle', 4.8, 34], ['sedan', 1.6, 30], ['bus', -4.8, 46], ['motorcycle', -1.6, 40], ['suv', 1.6, 58]]);
        chase(); cam.position.set(-0.4, 6.4, 10.5); cam.lookAt(1.2, 2.2, -20);
        banner = ['SPEED LIMIT 40!', 'Davao: mahigpit ang speed gun'];
      }
      if (shot === 'fruit') {
        jeepney(liv, 1.6, 0);
        // fruit stands along the sidewalk: durian, pomelo, marang, mangosteen, lanzones
        const stands = [['DURIAN', '#2f6f2a'], ['POMELO', '#d68c1b'], ['MANGOSTEEN', '#6a2c70'], ['LANZONES', '#a57c1b'], ['MARANG', '#2f6f2a']];
        stands.forEach(([name, col], i) => {
          const z = 16 + i * 4.6, x = 7.6;
          for (const [px, pz] of [[x - 1.4, z - 1.7], [x + 1.4, z - 1.7], [x - 1.4, z + 1.7], [x + 1.4, z + 1.7]]) cyl(0.05, 0.05, 2.8, '#5e636e', px, 1.6, pz);
          box(3.4, 0.08, 4.0, i % 2 ? '#e76f51' : '#2a86b8', x, 3.0, z, 0, 0, -0.1);
          box(2.8, 0.85, 1.2, '#8b5a2b', x - 0.4, 0.62, z);
          for (let k = 0; k < 9; k++) {
            const fx = x - 1.5 + (k % 3) * 0.5, fy = 1.2 + Math.floor(k / 3) * 0.05, fz = z - 0.4 + Math.floor(k / 3) * 0.35;
            if (name === 'DURIAN' || name === 'MARANG') durian(fx, fy + 0.1, fz, name === 'MARANG' ? 0.12 : 0.17);
            else if (name === 'POMELO') ball(0.16, '#b5c74a', fx, fy + 0.12, fz);
            else if (name === 'MANGOSTEEN') for (let m = 0; m < 3; m++) ball(0.06, '#4a1d4f', fx + m * 0.12, fy + 0.05, fz);
            else for (let m = 0; m < 5; m++) ball(0.045, '#d8c47a', fx + (m % 2) * 0.08, fy + 0.04 + m * 0.03, fz);
          }
          panel(2.8, 0.66, signTex([[name, name.length > 8 ? 64 : 84]], col, '#ffffff', '#1b1033', 512, 120), x - 0.3, 3.4, z - 2.05, 0);
          add(who(i + 3), x + 0.5, 0.2, z + 0.3, -Math.PI / 2);
        });
        const nod = signTex([['NO DURIAN', 54], ['SA LOOB NG JEEP', 30]], '#ffffff', '#d62828', '#d62828', 512, 200);
        cyl(0.06, 0.06, 2.6, '#777', 5.9, 1.5, 12); panel(1.4, 0.55, nod, 5.9, 2.9, 11.95, 0);
        for (let k = 0; k < 4; k++) add(who(k), 6.2 + (k % 2) * 0.5, 0.2, 12.5 + k * 0.9, Math.PI - 0.5);
        traffic([['taxi', -1.6, 22], ['sedan', 1.6, 36], ['motorcycle', 4.8, 28], ['bus', -4.8, 54]]);
        chase(); cam.position.set(0.6, 6.2, 10); cam.lookAt(3.0, 1.4, -17);
        banner = ['PABILI: DURIAN!', 'Amoy-durian ang pasahero? Rating check!'];
      }
      if (shot === 'kadayawan') {
        jeepney(liv, 1.6, 0);
        // street dancers in tribal colours, a float covered in flowers and fruit, the crowd behind ropes
        const cols = ['#e63946', '#fcd116', '#f77f00', '#2a9d8f', '#6a4c93', '#ffffff'];
        for (let k = 0; k < 14; k++) {
          const x = -4.2 + (k % 5) * 1.6 + (Math.floor(k / 5) % 2) * 0.8, z = 18 + Math.floor(k / 5) * 2.6;
          add(who(k), x, 0, z, Math.PI + Math.sin(k) * 0.6, 0, Math.sin(k * 1.7) * 0.15);
          const hd = new THREE.Mesh(new THREE.ConeGeometry(0.42, 0.7, 10), M(cols[k % cols.length])); put(hd, x, 2.0, z);
          for (let f = 0; f < 5; f++) { const fe = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.6, 0.02), M(cols[(k + f + 1) % cols.length])); put(fe, x + (f - 2) * 0.12, 2.35, z, 0, 0, (f - 2) * 0.35); }
          box(0.9, 0.04, 0.5, cols[(k + 2) % cols.length], x + 0.4, 1.3, z, 0, 0, 0.8); // a fan / shield held up
        }
        // the float
        box(5.4, 1.0, 7.0, '#2f6f2a', -1.0, 0.8, 34); box(4.6, 1.4, 5.0, '#3f8a2e', -1.0, 2.0, 34);
        let s = 3; const rnd = () => (s = (s * 16807) % 2147483647) / 2147483647;
        for (let k = 0; k < 90; k++) ball(0.22, ['#e63946', '#fcd116', '#ff8fab', '#ffffff', '#f77f00', '#c77dff'][k % 6], -1.0 + (rnd() - 0.5) * 4.6, 1.4 + rnd() * 1.4, 34 + (rnd() - 0.5) * 6);
        for (let k = 0; k < 5; k++) durian(-2.6 + k * 0.8, 2.85, 32, 0.3);
        panel(4.6, 1.0, signTex([['KADAYAWAN', 96]], '#c8102e', '#fcd116', '#fcd116', 640, 140), -1.0, 3.6, 30.4, 0);
        // the crowd on both sidewalks behind a rope
        for (const sx of [-1, 1]) { box(0.04, 0.04, 40, '#e63946', sx * 5.4, 0.95, 30); for (let k = 0; k < 18; k++) add(who(k + (sx > 0 ? 3 : 0)), sx * (6.0 + (k % 2) * 0.6), 0.2, 12 + k * 2.1, sx > 0 ? -Math.PI / 2 : Math.PI / 2); }
        // banderitas
        for (let line = 0; line < 3; line++) { const zz = 14 + line * 9; for (let k = 0; k <= 30; k++) { const f = k / 30, xx = -7 + 14 * f, yy = 6 - Math.sin(Math.PI * f) * 1.2; const tri = new THREE.Mesh(new THREE.ConeGeometry(0.18, 0.36, 3), M(cols[(k + line) % cols.length], { side: THREE.DoubleSide })); tri.scale.z = 0.08; put(tri, xx, yy - 0.18, zz, 0, 0, Math.PI); } }
        chase(); cam.position.set(1.6, 6.8, 10.5); cam.lookAt(-0.6, 1.8, -20);
        banner = ['KADAYAWAN FESTIVAL!', 'Parada: sundan nang dahan-dahan'];
      }
      if (shot === 'park') {
        // People's Park: the durian-shaped dome by the road, the I ♥ DAVAO letters, a jeepney passing
        const DX = 18, DZ = 30, R = 9;
        const dome = ball(R, '#8c9a44', DX, 0, DZ, 1.1);
        for (let k = 0; k < 150; k++) { const a = k * 2.399, e = Math.acos(1 - (k + 0.5) / 150); const d = new THREE.Vector3(Math.sin(e) * Math.cos(a), Math.cos(e), Math.sin(e) * Math.sin(a)); const sp = new THREE.Mesh(new THREE.ConeGeometry(0.55, 1.3, 5), M('#6d7a33')); sp.position.set(DX + d.x * R, d.y * R * 1.1, -DZ + d.z * R); sp.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), d); scene.add(sp); }
        box(34, 0.25, 110, '#9fbf6a', DX + 3, 0.12, DZ); box(30, 0.25, 110, '#9fbf6a', -21, 0.12, DZ);
        for (let k = 0; k < 8; k++) palm(DX - 12 + (k % 4) * 8, DZ - 12 + Math.floor(k / 4) * 24, 9);
        const letters = ['I', '♥', 'D', 'A', 'V', 'A', 'O'];
        letters.forEach((c, i) => { const t = canvasTex(160, 200, (g, w, h) => { g.fillStyle = c === '♥' ? '#e63946' : ['#fcd116', '#2a9d8f', '#f77f00', '#6a4c93', '#1d4ed8'][i % 5]; g.font = '900 190px Nunito'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(c, w / 2, h / 2 + 10); });
          panel(1.2, 1.5, t, 8.6, 1.0, DZ - 13 - i * 1.3, -Math.PI / 2, { transparent: true, alphaTest: 0.3 }); });
        for (let k = 0; k < 6; k++) add(who(k), 10 + (k % 3) * 1.2, 0.2, DZ - 6 + k * 1.6, -Math.PI / 2 + (k % 2 ? 0.6 : -0.4));
        jeepney(liv, 1.6, 17, 0); traffic([['taxi', -1.6, 40, 0]]);
        cam.fov = 58; cam.position.set(-4.5, 2.4, -(-2)); cam.lookAt(9, 3.6, -(24));
      }
    }
    if (route === 'dv') { cam.far = 4000; cam.updateProjectionMatrix(); }
    window.__banner = banner;
    break;
  }
`;

const HUD = String.raw`
if (window.__banner) {
  const [t1, t2] = window.__banner, P = (v) => v * U, cx = W / 2;
  x.font = '900 ' + P(32) + 'px Nunito'; const w1 = x.measureText(t1).width; x.font = '800 ' + P(18) + 'px Nunito'; const tw = Math.max(w1, x.measureText(t2).width, P(300)) + P(130);
  const y0 = P(150), bh = P(92);
  x.save(); x.shadowColor = 'rgba(0,0,0,0.35)'; x.shadowBlur = P(10); x.shadowOffsetY = P(5);
  x.beginPath(); x.roundRect(cx - tw / 2, y0, tw, bh, P(22)); x.fillStyle = '#FCD116'; x.fill(); x.restore();
  x.beginPath(); x.roundRect(cx - tw / 2, y0, tw, bh, P(22)); x.lineWidth = P(5); x.strokeStyle = '#1b1033'; x.stroke();
  const ix = cx - tw / 2 + P(48), iy = y0 + bh / 2;
  x.beginPath(); x.moveTo(ix, iy - P(24)); x.lineTo(ix + P(26), iy + P(20)); x.lineTo(ix - P(26), iy + P(20)); x.closePath(); x.fillStyle = '#E63946'; x.fill(); x.lineWidth = P(3); x.strokeStyle = '#1b1033'; x.stroke();
  x.fillStyle = '#fff'; x.font = '900 ' + P(26) + 'px Nunito'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('!', ix, iy + P(3));
  x.fillStyle = '#1b1033'; x.textAlign = 'center'; x.font = '900 ' + P(32) + 'px Nunito'; x.fillText(t1, cx + P(26), y0 + P(32));
  x.font = '800 ' + P(18) + 'px Nunito'; x.fillText(t2, cx + P(26), y0 + P(68));
}
`;

let html = fs.readFileSync(path.join(root, 'scripts/store-assets/scene.html'), 'utf8');
const inject = (find, repl) => { if (!html.includes(find)) throw new Error('anchor not found: ' + find); html = html.replace(find, repl); };
inject('switch (mode) {', 'switch (mode) {\n' + MODES);
inject("document.title = 'ready';", HUD + "\ndocument.title = 'ready';");
fs.writeFileSync(path.join(raw, 'new_routes_scene.html'), html);

const shots = [
  ['sj_aerial', 'mode=nr&route=sj&shot=aerial&hud=0'], ['sj_chase', 'mode=nr&route=sj&shot=chase&ctl=wheel'],
  ['sj_low', 'mode=nr&route=sj&shot=low&hud=0'], ['sj_samar', 'mode=nr&route=sj&shot=samar&ctl=wheel'],
  ['dv_city', 'mode=nr&route=dv&shot=city&ctl=wheel'], ['dv_fruit', 'mode=nr&route=dv&shot=fruit&ctl=wheel'],
  ['dv_kadayawan', 'mode=nr&route=dv&shot=kadayawan&ctl=wheel'], ['dv_park', 'mode=nr&route=dv&shot=park&hud=0'],
];
const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.png': 'image/png', '.ttf': 'font/ttf' };
const server = http.createServer((req, res) => {
  const p = path.join(root, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!p.startsWith(root) || !fs.existsSync(p) || fs.statSync(p).isDirectory()) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { 'Content-Type': types[path.extname(p)] || 'application/octet-stream' }); fs.createReadStream(p).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const base = `http://127.0.0.1:${server.address().port}/scripts/store-assets/.raw/new_routes_scene.html`;
const only = process.argv.slice(3);
const b = await chromium.launch({ args: ['--ignore-gpu-blocklist', '--use-gl=angle', '--use-angle=swiftshader'] });
for (const [name, query] of shots) {
  if (only.length && !only.includes(name)) continue;
  const page = await b.newPage({ viewport: { width: 1080, height: 1920 }, deviceScaleFactor: 1 });
  page.on('pageerror', e => console.log(name, 'error', e.message));
  page.on('console', m => { if (m.text().startsWith('missing')) console.log(name, m.text()); });
  await page.goto(`${base}?${query}`);
  await page.waitForFunction(() => document.title === 'ready', null, { timeout: 300000 });
  await page.screenshot({ path: path.join(out, `nr_${name}.png`) });
  console.log('wrote', name); await page.close();
}
await b.close(); server.close();
