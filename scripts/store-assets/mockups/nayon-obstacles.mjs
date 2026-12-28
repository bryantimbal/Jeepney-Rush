// Design mockups for five planned Sa Aming Nayon road obstacles (not in the game yet):
// videoke party, bayanihan, street basketball, palay drying on the road, and a one-lane wooden bridge.
// The barrio road, scenery, villagers, farm trucks and jeepney are the game's own models; the new
// obstacle props are sketched here in three.js and would be rebuilt as game models.
//   dotnet run --project unity/Tools.Preview -- unity/Tools.Preview/bin/pv --promo
//   node scripts/store-assets/mockups/nayon-obstacles.mjs [outDir] [shot ...]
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
  case 'n_ob': { // Sa Aming Nayon barrio road + one planned obstacle (q: ob)
    const ob = q.get('ob');
    await document.fonts.load('900 20px Nunito'); await document.fonts.load('800 20px Nunito'); // sign and screen textures use the game font
    if (ob === 'bridge') sky('#4f9fe8', '#d9ecf7', 70, 240); else sky('#5aaef0', '#d6ecf6', 80, 260);
    // ---- helpers in game coordinates (+z ahead of the jeepney, metres)
    const M = (c, o = {}) => new THREE.MeshStandardMaterial(Object.assign({ color: c, roughness: 0.85 }, o));
    const put = (mesh, x, y, z, ry = 0, rx = 0, rz = 0) => { mesh.position.set(x, y, -z); mesh.rotation.order = 'YXZ'; mesh.rotation.set(-rx, ry, rz); mesh.castShadow = true; mesh.receiveShadow = true; scene.add(mesh); return mesh; };
    const box = (w, h, d, c, x, y, z, ry = 0, rx = 0, rz = 0, o) => put(new THREE.Mesh(new THREE.BoxGeometry(w, h, d), typeof c === 'string' ? M(c, o) : c), x, y, z, ry, rx, rz);
    const cyl = (r0, r1, h, c, x, y, z, rx = 0, ry = 0, rz = 0, seg = 12) => put(new THREE.Mesh(new THREE.CylinderGeometry(r0, r1, h, seg), typeof c === 'string' ? M(c) : c), x, y, z, ry, rx, rz);
    const ball = (r, c, x, y, z) => put(new THREE.Mesh(new THREE.SphereGeometry(r, 16, 12), typeof c === 'string' ? M(c) : c), x, y, z);
    const pole = (ax, ay, az, bx, by, bz, r, c) => { const a = new THREE.Vector3(ax, ay, -az), b = new THREE.Vector3(bx, by, -bz); const m = new THREE.Mesh(new THREE.CylinderGeometry(r, r, a.distanceTo(b), 10), typeof c === 'string' ? M(c) : c); m.position.copy(a).add(b).multiplyScalar(0.5); m.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.clone().sub(a).normalize()); m.castShadow = true; scene.add(m); return m; };
    const canvasTex = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };
    const panel = (w, h, t, x, y, z, ry = 0, rx = 0, o = {}) => put(new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshStandardMaterial(Object.assign({ map: t, roughness: 0.8, side: THREE.DoubleSide }, o))), x, y, z, ry, rx);
    const groundPatch = (w, l, t, x, z, y = 0.025, o = {}) => { const p = new THREE.Mesh(new THREE.PlaneGeometry(w, l), new THREE.MeshStandardMaterial(Object.assign({ map: t, roughness: 0.95 }, o))); p.rotation.x = -Math.PI / 2; p.position.set(x, y, -z); p.receiveShadow = true; scene.add(p); return p; };
    // a villager (game model), optionally leaning / tilted for dancing
    const PEOPLE = ['person', 'rider_lola', 'rider_student', 'rider_vendor', 'rider_chismosa', 'rider_drunk', 'rider_hurry', 'rider_dodger', 'rider_balikbayan'];
    const who = (i) => PEOPLE[((i % PEOPLE.length) + PEOPLE.length) % PEOPLE.length];
    const villager = (i, x, z, yaw, lean = 0, tilt = 0, y = 0) => add(who(i), x, y, z, yaw, lean, tilt);
    const salakot = (x, z, y = 1.68) => { const c = new THREE.Mesh(new THREE.ConeGeometry(0.42, 0.22, 20), M('#d8b56a')); put(c, x, y, z); const r = new THREE.Mesh(new THREE.TorusGeometry(0.4, 0.02, 6, 24), M('#8a6a2e')); r.rotation.x = Math.PI / 2; r.position.set(x, y - 0.1, -z); scene.add(r); };

    // ---- the barrio road (as in the game: two-lane farm road, grass shoulders, fields)
    const surf = (name, rx, ry) => { const m = new THREE.MeshStandardMaterial({ roughness: 0.9 }); tex(name).then(t => { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rx, ry); m.map = t; m.needsUpdate = true; }); return m; };
    const strip = (w, z0, z1, m, x, y) => { const len = z1 - z0; const p = new THREE.Mesh(new THREE.PlaneGeometry(w, len), m); p.rotation.x = -Math.PI / 2; p.position.set(x, y, -(z0 + len / 2)); p.receiveShadow = true; scene.add(p); };
    const creek = ob === 'bridge' ? [12, 28] : null;
    const spans = creek ? [[-40, creek[0]], [creek[1], 360]] : [[-40, 360]];
    for (const [z0, z1] of spans) {
      strip(11.2, z0, z1, surf('road_nayon', 1, (z1 - z0) / 12), 0, 0);
      for (const sx of [-1, 1]) strip(3.4, z0, z1, surf('grass', 1.7, (z1 - z0) / 2), sx * 7.3, 0.2);
      strip(240, z0, z1, M('#66944d', { roughness: 1 }), 0, -0.05);
    }
    const seq = [0, 1, 8, 9, 2, 3, 4, 0];
    seq.forEach((v, i) => { if (creek && i === 1) return; add('chunk_nayon_' + v, 0, 0, -10 + i * 40); });
    jeepney(q.get('liv') || 'pilipinas', ob === 'bridge' ? 0 : 1.8, 0);
    let banner = null;

    // =============================================================== 1. VIDEOKE PARTY
    if (ob === 'videoke') {
      const Z = 15.5;
      // tolda (party tent): bamboo posts, blue tarp, banderitas
      for (const [px, pz] of [[6.2, Z - 3], [11.5, Z - 3], [6.2, Z + 3.5], [11.5, Z + 3.5]]) cyl(0.07, 0.08, 3.0, '#b8915a', px, 1.5, pz);
      const tarp = box(6.0, 0.06, 7.2, M('#2f6fd6', { roughness: 0.6 }), 8.85, 3.1, Z + 0.25, 0, 0, 0.12);
      // banderitas strung from the tent to a bamboo pole across the road
      cyl(0.06, 0.07, 4.2, '#b8915a', -6.4, 2.1, Z + 1);
      const flagCols = ['#e63946', '#fcd116', '#2a9d8f', '#ffffff', '#0038a8', '#f77f00'];
      for (let line = 0; line < 3; line++) {
        const zz = Z - 2.5 + line * 3, ax = 6.2, bx = -6.4, ay = 3.05, by = 4.05;
        pole(ax, ay, zz, (ax + bx) / 2, (ay + by) / 2 - 0.9, zz, 0.01, '#222'); pole((ax + bx) / 2, (ay + by) / 2 - 0.9, zz, bx, by, zz, 0.01, '#222');
        for (let k = 0; k <= 28; k++) {
          const f = k / 28, x = ax + (bx - ax) * f, y = ay + (by - ay) * f - Math.sin(Math.PI * f) * 0.9;
          const tri = new THREE.Mesh(new THREE.ConeGeometry(0.16, 0.34, 3), M(flagCols[(k + line) % flagCols.length], { side: THREE.DoubleSide }));
          tri.scale.z = 0.08; put(tri, x, y - 0.16, zz, 0, 0, Math.PI);
        }
      }
      // videoke machine with the lyrics on screen, two big speakers
      box(0.8, 1.25, 0.55, '#3a2a1a', 6.6, 0.82, Z + 2.2, -0.5);
      const scr = canvasTex(512, 320, (g, w, h) => { const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, '#1d2b8f'); gr.addColorStop(1, '#6a1b9a'); g.fillStyle = gr; g.fillRect(0, 0, w, h);
        g.font = '900 54px Nunito'; g.textAlign = 'center'; g.fillStyle = '#fcd116'; g.fillText('♪ MY WAY ♪', w / 2, 90); g.fillStyle = '#fff'; g.font = '800 40px Nunito'; g.fillText('And now, the end is near', w / 2, 170); g.fillStyle = '#7cff9e'; g.fillText('and so I face...', w / 2, 230); g.fillStyle = '#ff6b6b'; g.font = '900 44px Nunito'; g.fillText('SCORE: 100!', w / 2, 295); });
      panel(0.66, 0.42, scr, 6.43, 1.15, Z + 1.95, -0.5 + Math.PI, 0, { emissive: '#ffffff', emissiveMap: scr, emissiveIntensity: 0.6 });
      for (const sz of [Z - 1.2, Z + 4.2]) { box(0.6, 1.4, 0.55, '#151515', 6.5, 0.9, sz, -0.3); for (const [cy, r] of [[1.2, 0.18], [0.65, 0.24]]) { const c = new THREE.Mesh(new THREE.CircleGeometry(r, 20), M('#555')); put(c, 6.19, cy, sz - 0.09, -0.3 - Math.PI / 2); } }
      // table, monobloc chairs, bottles, a cooler
      box(1.6, 0.06, 0.9, '#f2f2f2', 9.2, 0.75, Z + 0.5); for (const [lx, lz] of [[-0.7, -0.38], [0.7, -0.38], [-0.7, 0.38], [0.7, 0.38]]) box(0.05, 0.75, 0.05, '#e6e6e6', 9.2 + lx, 0.37, Z + 0.5 + lz);
      for (let k = 0; k < 6; k++) cyl(0.04, 0.045, 0.3, '#1f7a3a', 8.7 + k * 0.2, 0.93, Z + 0.4 + (k % 2) * 0.2);
      for (const [cx, cz, r] of [[10.4, Z - 1, 0.4], [10.6, Z + 2, -0.6], [8.0, Z + 3.4, 2.6]]) { box(0.5, 0.05, 0.5, '#ffffff', cx, 0.45, cz, r); box(0.5, 0.55, 0.05, '#ffffff', cx + Math.sin(r) * 0.25, 0.72, cz + Math.cos(r) * 0.25, r); }
      box(0.7, 0.45, 0.45, '#e63946', 10.2, 0.25, Z + 3.2); box(0.72, 0.08, 0.47, '#ffffff', 10.2, 0.5, Z + 3.2);
      // the party: dancers on the shoulder, the singer (with the mic) has wandered onto the lane edge
      [[6.8, Z - 0.6, 2.6, 0.12, 0.18], [7.6, Z + 0.4, 3.6, -0.1, -0.22], [8.4, Z - 1.6, 2.2, 0.15, 0.25], [7.2, Z + 2.0, 3.0, 0, -0.2], [5.4, Z + 0.9, 4.2, 0.08, 0.22], [9.4, Z + 1.8, 1.6, 0, 0], [10.3, Z - 0.9, 3.9, 0, 0]]
        .forEach(([vx, vz, yaw, lean, tilt], i) => villager(i, vx, vz, yaw, lean, tilt));
      const singer = villager(5, 3.55, Z - 2.2, Math.PI + 0.5, 0.1, 0.3); // rider_drunk, swaying into the lane
      cyl(0.025, 0.035, 0.24, '#222', 3.35, 1.42, Z - 2.45, 0.6, 0, 0.3); ball(0.045, '#555', 3.3, 1.55, Z - 2.55);
      // floating music notes
      const note = (s, col) => canvasTex(128, 128, (g) => { g.font = '900 110px sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.lineWidth = 10; g.strokeStyle = '#1b1033'; g.strokeText(s, 64, 70); g.fillStyle = col; g.fillText(s, 64, 70); });
      [[5.6, 3.4, Z - 1, '♪', '#fcd116'], [7.4, 4.3, Z + 0.5, '♫', '#ff6b6b'], [4.2, 2.9, Z - 2.6, '♪', '#7cff9e'], [9.0, 4.0, Z - 2, '♫', '#ffffff'], [3.2, 3.4, Z - 3.4, '♫', '#fcd116']]
        .forEach(([nx, ny, nz, s, c]) => { const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: note(s, c), transparent: true })); sp.scale.set(0.9, 0.9, 1); sp.position.set(nx, ny, -nz); scene.add(sp); });
      traffic([['farm_truck1', -1.8, 70, Math.PI], ['chickens', -2.6, 40, 0]]);
      banner = ['VIDEOKE PARTY!', 'Dahan-dahan: may sumasayaw sa gilid'];
      chase(); cam.fov = 55; cam.position.set(0.8, 8.2, 8.6); cam.lookAt(2.6, 0.2, -15);
    }

    // =============================================================== 2. BAYANIHAN
    if (ob === 'bayanihan') {
      const Z = 14, X = 0.4;
      // a big narra aparador (wardrobe) on two bamboo poles, carried across the road
      const wood = M('#7a4a26', { roughness: 0.7 }), dark = M('#5a3418', { roughness: 0.7 });
      box(2.3, 2.1, 0.75, wood, X, 1.25 + 1.05, Z, 0.06);
      box(2.42, 0.16, 0.85, dark, X, 3.42, Z, 0.06); box(2.36, 0.12, 0.8, dark, X, 1.28, Z, 0.06);
      const mirror = canvasTex(256, 512, (g, w, h) => { const gr = g.createLinearGradient(0, 0, w, h); gr.addColorStop(0, '#dff3ff'); gr.addColorStop(0.5, '#9ec9e6'); gr.addColorStop(1, '#eaf6ff'); g.fillStyle = gr; g.fillRect(0, 0, w, h); g.strokeStyle = '#c9a227'; g.lineWidth = 18; g.strokeRect(9, 9, w - 18, h - 18); });
      panel(0.62, 1.55, mirror, X - 0.02, 2.33, Z - 0.39, 0.06 + Math.PI, 0, { roughness: 0.1, metalness: 0.3 });
      for (const dx of [-0.72, 0.68]) { box(0.06, 1.75, 0.02, dark, X + dx, 2.33, Z - 0.39, 0.06); box(0.08, 0.2, 0.06, '#d4af37', X + dx * 0.55, 2.3, Z - 0.41, 0.06); }
      // carved crown on top
      box(1.4, 0.32, 0.1, dark, X, 3.66, Z - 0.3, 0.06);
      for (const pz of [Z - 0.75, Z + 0.75]) pole(X - 3.4, 1.22, pz, X + 3.4, 1.22, pz, 0.06, '#c9a35f');
      // the carriers: three on each pole, shoulders under the bamboo, walking right to left
      [[-2.7, -0.95], [0.1, -1.05], [2.7, -0.95], [-2.4, 0.95], [-0.2, 1.0], [2.5, 0.95]].forEach(([dx, dz], i) => villager(i + 2, X + dx, Z + dz, -Math.PI / 2, 0.06, 0));
      // a barangay tanod waving traffic to a stop, neighbours cheering from the roadside
      villager(1, 4.1, Z - 3.2, Math.PI, 0, 0); box(0.04, 0.55, 0.04, '#fcd116', 4.45, 1.55, Z - 3.25, 0, 0, -0.5);
      const flag = canvasTex(64, 64, (g) => { g.fillStyle = '#e63946'; g.fillRect(0, 0, 64, 64); }); panel(0.42, 0.3, flag, 4.75, 1.86, Z - 3.25, 0);
      [[6.6, Z + 1.5, 3.9], [7.2, Z - 0.6, 3.6], [6.4, Z - 2.2, 3.4], [-6.8, Z + 1.0, 1.9], [-6.3, Z - 1.4, 1.3]].forEach(([vx, vz, yaw], i) => villager(i + 4, vx, vz, yaw, 0, 0));
      // the house they're moving to, on the left, door open
      add('shed_bamboo', -9.5, 0.2, Z + 8, Math.PI / 2);
      traffic([['farm_truck2', -1.8, 34, Math.PI]]);
      banner = ['BAYANIHAN!', 'Huminto: may tumatawid na aparador'];
      chase(); cam.fov = 55; cam.position.set(0.9, 8.2, 8.6); cam.lookAt(1.0, 0.2, -15);
    }

    // =============================================================== 3. STREET BASKETBALL
    if (ob === 'basketball') {
      const Z = 17;
      // half court on the roadside: cracked concrete, painted lines
      const court = canvasTex(512, 640, (g, w, h) => { g.fillStyle = '#9a9a94'; g.fillRect(0, 0, w, h); for (let i = 0; i < 900; i++) { g.fillStyle = Math.random() < 0.5 ? 'rgba(0,0,0,0.05)' : 'rgba(255,255,255,0.05)'; g.fillRect(Math.random() * w, Math.random() * h, 6, 6); }
        g.strokeStyle = '#ffffff'; g.lineWidth = 7; g.strokeRect(14, 14, w - 28, h - 28); g.strokeRect(w * 0.64, h * 0.3, w * 0.36 - 14, h * 0.4); g.beginPath(); g.arc(w * 0.64, h / 2, h * 0.2, Math.PI / 2, Math.PI * 1.5); g.stroke(); g.beginPath(); g.arc(w - 14, h / 2, h * 0.42, Math.PI * 0.62, Math.PI * 1.38); g.stroke();
        g.fillStyle = '#c1121f'; g.beginPath(); g.arc(w * 0.3, h / 2, 46, 0, Math.PI * 2); g.fill(); });
      groundPatch(8.5, 11, court, 9.4, Z + 1, 0.22).rotation.z = Math.PI / 2;
      // ring: pole, backboard with "PAG-ASA" painted, orange hoop, net
      cyl(0.08, 0.09, 3.6, '#2b59c3', 9.4, 1.8, Z + 5.6); box(0.08, 0.08, 0.9, '#2b59c3', 9.4, 3.5, Z + 5.2, 0);
      const bb = canvasTex(256, 160, (g, w, h) => { g.fillStyle = '#ffffff'; g.fillRect(0, 0, w, h); g.strokeStyle = '#c1121f'; g.lineWidth = 10; g.strokeRect(6, 6, w - 12, h - 12); g.strokeRect(w * 0.33, h * 0.42, w * 0.34, h * 0.46); g.fillStyle = '#0038a8'; g.font = '900 34px Nunito'; g.textAlign = 'center'; g.fillText('PAG-ASA', w / 2, 46); });
      panel(1.6, 1.0, bb, 9.4, 3.75, Z + 4.75, 0);
      const hoop = new THREE.Mesh(new THREE.TorusGeometry(0.23, 0.025, 8, 24), M('#ff6a00')); hoop.rotation.x = Math.PI / 2; hoop.position.set(9.4, 3.3, -(Z + 4.45)); scene.add(hoop);
      const net = new THREE.Mesh(new THREE.CylinderGeometry(0.23, 0.15, 0.4, 12, 3, true), new THREE.MeshBasicMaterial({ color: '#ffffff', wireframe: true })); net.position.set(9.4, 3.08, -(Z + 4.45)); scene.add(net);
      // players: a game in progress, one going up for a shot; a kid sprints into the road after the loose ball
      [[10.2, Z + 2.4, 0.3, 0, 0.1], [8.4, Z + 1.6, 0.6, 0.1, 0], [9.6, Z + 0.2, 0.1, 0, -0.1], [11.6, Z - 1.4, -0.4, 0, 0.1], [7.4, Z - 0.4, 2.4, 0, 0]]
        .forEach(([vx, vz, yaw, lean, tilt], i) => villager(i + 1, vx, vz, yaw, lean, tilt));
      villager(3, 9.0, Z + 3.4, 0.1, -0.1, 0, 0.35); // jump shot
      const kid = add('rider_student', 4.0, 0, Z - 6.0, -1.9, 0.35, 0); kid.scale.setScalar(0.82); // leaning into a sprint
      const b = add('ev_ball', 1.9, 0, Z - 8.5, 0); b.scale.setScalar(1.25);
      // motion streak behind the ball
      for (let k = 1; k <= 4; k++) { const s = new THREE.Mesh(new THREE.SphereGeometry(0.17, 12, 8), new THREE.MeshBasicMaterial({ color: '#E8742A', transparent: true, opacity: 0.32 - k * 0.07 })); s.position.set(1.9 + k * 0.42, 0.18, -(Z - 8.5 - k * 0.1)); scene.add(s); }
      // sari-sari store beside the court, spectators on a bench
      box(2.2, 0.08, 0.45, '#8a5a2b', 7.0, 0.62, Z + 3.5); [0, 1].forEach(k => add('person_seated', 6.4 + k * 1.1, 0.2, Z + 3.5, -Math.PI / 2));
      traffic([['carabao_cart1', -1.8, 60, Math.PI], ['farm_truck3', -1.8, 120, Math.PI]]);
      banner = ['BOLA SA DAAN!', 'Preno: hinahabol ng bata ang bola'];
      chase(); cam.fov = 55; cam.position.set(1.6, 8.2, 8.6); cam.lookAt(4.4, 0.6, -15);
    }

    // =============================================================== 4. PALAY DRYING ON THE ROAD
    if (ob === 'palay') {
      const Z0 = 8, Z1 = 40;
      const palayTex = (seed) => canvasTex(512, 1024, (g, w, h) => {
        g.fillStyle = '#d9a72f'; g.fillRect(0, 0, w, h);
        let s = seed; const r = () => (s = (s * 16807) % 2147483647) / 2147483647;
        for (let i = 0; i < 26000; i++) { const v = r(); g.fillStyle = v < 0.33 ? '#f0c64a' : v < 0.66 ? '#b98a1f' : '#e6b93c'; g.fillRect(r() * w, r() * h, 3, 5); }
        g.strokeStyle = 'rgba(120,80,10,0.35)'; g.lineWidth = 5; // rake furrows
        for (let x = 20; x < w; x += 34) { g.beginPath(); for (let y = 0; y <= h; y += 16) g.lineTo(x + Math.sin(y * 0.03 + x) * 6, y); g.stroke(); }
      });
      // green and blue nets under the grain, sticking out at the edges
      groundPatch(3.6, Z1 - Z0 + 0.6, null, 1.8, (Z0 + Z1) / 2, 0.02).material.color.set('#2a7fd4');
      groundPatch(3.3, (Z1 - Z0) / 2 - 0.2, palayTex(7), 1.8, Z0 + (Z1 - Z0) / 4, 0.035);
      groundPatch(3.3, (Z1 - Z0) / 2 - 0.2, palayTex(11), 1.8, Z0 + 3 * (Z1 - Z0) / 4, 0.035);
      groundPatch(2.2, 12, null, 5.2, Z0 + 8, 0.22).material.color.set('#2fa36b'); groundPatch(2.0, 11.6, palayTex(3), 5.2, Z0 + 8, 0.235);
      // stones and a branch along the lane line: the farmers' "don't drive here" marker
      for (let z = Z0; z <= Z1; z += 2.4) { const st = new THREE.Mesh(new THREE.DodecahedronGeometry(0.16), M('#8d8a82')); put(st, -0.1, 0.1, z); }
      pole(0.2, 0.25, Z0 - 1.2, 1.6, 0.6, Z0 - 1.6, 0.05, '#5d4a2a'); for (let k = 0; k < 5; k++) ball(0.26, '#3f8f3a', 0.4 + k * 0.3, 0.55 + (k % 2) * 0.15, Z0 - 1.4);
      // farmers with salakot raking the palay; sacks waiting on the shoulder
      [[1.2, Z0 + 6, Math.PI + 0.4], [2.6, Z0 + 15, -0.6], [5.0, Z0 + 4, Math.PI - 0.8]].forEach(([fx, fz, yaw], i) => {
        villager(i, fx, fz, yaw, 0.25, 0); salakot(fx + Math.sin(yaw) * 0.12, fz + Math.cos(yaw) * 0.12, 1.62);
        const hx = fx + Math.sin(yaw) * 0.9, hz = fz + Math.cos(yaw) * 0.9;
        pole(fx + Math.sin(yaw) * 0.25, 1.05, fz + Math.cos(yaw) * 0.25, hx, 0.05, hz, 0.025, '#a07a42'); // kalaykay (wooden rake)
        box(0.9, 0.08, 0.06, '#8a6a32', hx, 0.06, hz, yaw + Math.PI / 2);
      });
      for (let k = 0; k < 6; k++) { const sack = new THREE.Mesh(new THREE.CylinderGeometry(0.28, 0.32, 0.75, 12), M(k % 2 ? '#e9e2cc' : '#d7cfb4')); put(sack, 6.5 + (k % 3) * 0.62, 0.58, Z0 + 18 + Math.floor(k / 3) * 0.7); }
      // the way around: the oncoming lane is clear for now; a farm truck far ahead
      traffic([['farm_truck0', -1.8, 105, Math.PI]]);
      banner = ['PALAY SA KALSADA!', 'Lumipat ng lane: huwag sagasaan'];
      chase(); cam.fov = 55; cam.position.set(1.0, 8.2, 8.6); cam.lookAt(0.8, 0.2, -15);
    }

    // =============================================================== 5. ONE-LANE WOODEN BRIDGE OVER A RAVINE
    // (reference photos: weathered plank deck with lengthwise wheel tracks; timber rails, or rusty steel truss rails)
    if (ob === 'bridge') {
      const [ZA, ZB] = creek, BW = 3.7, D = 7, L = ZB - ZA;
      // the ravine: steep vegetated walls down to a rocky creek
      const slopeTex = canvasTex(512, 512, (g, w, h) => { g.fillStyle = '#4f7a35'; g.fillRect(0, 0, w, h); let sd = 5; const r = () => (sd = (sd * 16807) % 2147483647) / 2147483647;
        for (let i = 0; i < 2600; i++) { const v = r(); g.fillStyle = v < 0.35 ? '#3d6b2a' : v < 0.6 ? '#6a9a3e' : v < 0.8 ? '#7d6a48' : '#2f5520'; g.beginPath(); g.arc(r() * w, r() * h, 3 + r() * 9, 0, 7); g.fill(); } });
      slopeTex.wrapS = slopeTex.wrapT = THREE.RepeatWrapping; slopeTex.repeat.set(30, 2);
      const run = 4.2, len = Math.hypot(D, run);
      for (const near of [true, false]) {
        const w = new THREE.Mesh(new THREE.PlaneGeometry(240, len), new THREE.MeshStandardMaterial({ map: slopeTex, roughness: 1, side: THREE.DoubleSide }));
        w.position.set(0, -D / 2, -(near ? ZA + run / 2 : ZB - run / 2)); w.rotation.x = near ? Math.atan2(-run / len, -D / len) : Math.atan2(-run / len, D / len); w.receiveShadow = true; scene.add(w);
        // bushes and young trees clinging to the walls
        for (let k = 0; k < 46; k++) { const f = 0.15 + ((k * 0.37) % 0.8), x = ((k * 53) % 70) - 35; if (Math.abs(x) < BW / 2 + 1) continue;
          const y = -D * f, z = near ? ZA + run * f : ZB - run * f; const bsh = new THREE.Mesh(new THREE.IcosahedronGeometry(0.7 + (k % 4) * 0.35, 0), M(k % 3 ? '#3f7a2c' : '#5b8f36')); bsh.position.set(x, y + 0.4, -z); bsh.castShadow = true; scene.add(bsh); }
      }
      const bottom = new THREE.Mesh(new THREE.PlaneGeometry(240, L - 2 * run + 0.6), M('#6d6a5c')); bottom.rotation.x = -Math.PI / 2; bottom.position.set(0, -D, -(ZA + L / 2)); scene.add(bottom);
      const water = new THREE.Mesh(new THREE.PlaneGeometry(240, 2.2), new THREE.MeshStandardMaterial({ color: '#5d8f8a', roughness: 0.1, metalness: 0.15 })); water.rotation.x = -Math.PI / 2; water.position.set(0, -D + 0.08, -(ZA + L / 2)); scene.add(water);
      for (let k = 0; k < 50; k++) { const st = new THREE.Mesh(new THREE.DodecahedronGeometry(0.3 + (k % 4) * 0.2), M(k % 2 ? '#8d8a82' : '#a29f95')); st.position.set(((k * 41) % 60) - 30, -D + 0.15, -(ZA + run + ((k * 17) % 100) / 100 * (L - 2 * run))); scene.add(st); }
      // concrete abutments the bridge sits on
      for (const z of [ZA, ZB]) box(BW + 1.4, 3.2, 1.6, '#a8a59c', 0, -1.7, z + (z === ZA ? 0.4 : -0.4));
      // the deck (reference photos): weathered crosswise planks with gaps, and long planks laid lengthwise
      // as wheel tracks; a few loose, crooked or patched
      const grain = (base, seed) => canvasTex(256, 64, (g, w, h) => { g.fillStyle = base; g.fillRect(0, 0, w, h); let sd = seed; const r = () => (sd = (sd * 16807) % 2147483647) / 2147483647;
        for (let i = 0; i < 26; i++) { g.strokeStyle = r() < 0.5 ? 'rgba(40,30,20,0.25)' : 'rgba(255,255,255,0.12)'; g.lineWidth = 1 + r() * 2; g.beginPath(); const y = r() * h; g.moveTo(0, y); for (let x = 0; x <= w; x += 32) g.lineTo(x, y + Math.sin(x * 0.05 + i) * 3); g.stroke(); }
        g.fillStyle = 'rgba(30,20,10,0.35)'; for (let i = 0; i < 4; i++) { g.beginPath(); g.ellipse(r() * w, r() * h, 4, 2, 0, 0, 7); g.fill(); } });
      const woods = ['#8f8574', '#9c9180', '#7d7364', '#a59a86', '#86796a'].map((c, k) => new THREE.MeshStandardMaterial({ map: grain(c, 11 + k * 7), roughness: 0.95 }));
      let rs = 3; const rnd = () => (rs = (rs * 16807) % 2147483647) / 2147483647;
      for (let z = ZA - 0.6, k = 0; z < ZB + 0.6; z += 0.3, k++) {
        if (k % 17 === 9) continue; // a missing slat: you can see the beams below
        box(BW + (rnd() - 0.5) * 0.3, 0.07, 0.22, woods[k % 5], (rnd() - 0.5) * 0.12, 0.05, z, (rnd() - 0.5) * 0.05);
      }
      for (const tx of [-0.95, 0.95]) for (const lane of [-0.17, 0.17]) // two runner planks per wheel track
        for (let z = ZA - 0.6 + (lane > 0 ? 1.1 : 0), k = 0; z < ZB + 0.5; k++) {
          const len = 2.0 + rnd() * 1.2, l2 = Math.min(len, ZB + 0.6 - z);
          box(0.3, 0.06, l2 - 0.05, woods[(k + (tx > 0 ? 2 : 0)) % 5], tx + lane + (rnd() - 0.5) * 0.06, 0.12, z + l2 / 2, (rnd() - 0.5) * 0.05, 0, (rnd() - 0.5) * 0.04);
          z += len;
        }
      // a loose plank lying crooked across a track, and a log patch, as in the photos
      box(0.28, 0.06, 1.7, woods[3], 0.6, 0.18, ZA + 6.2, 0.45); cyl(0.12, 0.13, 1.5, '#6b5a45', -0.95, 0.2, ZA + 9.5, Math.PI / 2);
      // timber stringers and cross beams under the deck
      for (let z = ZA - 0.3; z <= ZB + 0.3; z += 1.5) box(BW + 0.7, 0.24, 0.22, '#4a3a2a', 0, -0.17, z);
      for (const sx of [-1.4, -0.45, 0.45, 1.4]) box(0.24, 0.38, L + 1.2, '#4a3a2a', sx, -0.45, ZA + L / 2);
      // timber piers down into the ravine (wood rails) / steel girders (steel rails)
      if ((q.get('rail') || 'wood') === 'steel') {
      // the side trusses: rusty red, verticals + X bracing, top rail, bottom chord
        const rust = M('#8a3f2d', { roughness: 0.8, metalness: 0.3 }), rustD = M('#6e3324', { roughness: 0.85, metalness: 0.3 });
        for (const sx of [-1, 1]) {
          const x = sx * (BW / 2 + 0.12);
          box(0.16, 0.3, L + 1.2, rustD, x, 0.05, ZA + L / 2);
          box(0.18, 0.12, L + 1.2, rust, x, 1.15, ZA + L / 2);
          for (let z = ZA - 0.6; z <= ZB + 0.61; z += 1.5) {
            box(0.12, 1.1, 0.12, rust, x, 0.62, z);
            if (z + 1.5 <= ZB + 0.61) { pole(x, 0.2, z, x, 1.1, z + 1.5, 0.035, rust); pole(x, 1.1, z, x, 0.2, z + 1.5, 0.035, rust); }
          }
          // end posts, a bit taller, and the white guard pipe of the approach
          for (const z of [ZA - 0.6, ZB + 0.6]) box(0.2, 1.45, 0.2, rust, x, 0.75, z);
        }
      } else { // weathered timber rails: square posts, a top rail plank, a mid rail and the odd diagonal brace
        const tw = M('#8a8173', { roughness: 0.95 }), tw2 = M('#776e61', { roughness: 0.95 });
        for (const sx of [-1, 1]) {
          const x = sx * (BW / 2 + 0.1);
          box(0.2, 0.22, L + 1.2, tw2, x, 0.06, ZA + L / 2);
          for (let z = ZA - 0.6, k = 0; z <= ZB + 0.61; z += 1.8, k++) { box(0.14, 1.15, 0.14, k % 2 ? tw : tw2, x, 0.6, z, 0, (k % 3 - 1) * 0.03); if (k % 2 === 0 && z + 1.8 <= ZB + 0.61) pole(x, 0.2, z, x, 0.95, z + 1.8, 0.035, tw2); }
          box(0.1, 0.14, L + 1.3, tw, x, 1.12, ZA + L / 2, 0, 0, sx * 0.02);
          box(0.06, 0.1, L + 1.3, tw2, x, 0.68, ZA + L / 2);
        }
        for (let z = ZA + 3; z < ZB - 2; z += 5) for (const sx of [-1, 1]) pole(sx * 1.4, -0.5, z, sx * 1.6, -6.5, z, 0.16, '#4a3a2a');
      }
      // muddy approaches, as in the reference photo
      const mud = canvasTex(256, 256, (g, w, h) => { g.fillStyle = '#7d705e'; g.fillRect(0, 0, w, h); for (let i = 0; i < 900; i++) { g.fillStyle = ['#6a5d4c', '#8f826f', '#5c5142', '#9a8f7c'][i % 4]; g.beginPath(); g.ellipse(Math.random() * w, Math.random() * h, 3 + Math.random() * 8, 2 + Math.random() * 4, Math.random() * 3, 0, 7); g.fill(); } });
      groundPatch(5.4, 6, mud, 0, ZA - 3.2, 0.02); groundPatch(5.4, 5, mud, 0, ZB + 2.8, 0.02);
      // approach posts narrowing the road, ONE LANE sign; chevron where the road bends on the far side, stone wall
      for (const sx of [-1, 1]) for (let k = 0; k < 4; k++) box(0.14, 0.9, 0.14, k % 2 ? '#ffffff' : '#e63946', sx * (BW / 2 + 0.6 + k * 0.9), 0.45, ZA - 1.4 - k * 1.6);
      const sign = canvasTex(512, 384, (g, w, h) => { g.fillStyle = '#fcd116'; g.fillRect(0, 0, w, h); g.strokeStyle = '#1b1033'; g.lineWidth = 18; g.strokeRect(9, 9, w - 18, h - 18);
        g.fillStyle = '#1b1033'; g.textAlign = 'center'; g.font = '900 78px Nunito'; g.fillText('ISA-ISA', w / 2, 112); g.fillText('LANG', w / 2, 192); g.font = '800 44px Nunito'; g.fillText('ONE LANE BRIDGE', w / 2, 262); g.fillText('MAX 20 km/h', w / 2, 330); });
      cyl(0.05, 0.05, 2.4, '#777', 3.6, 1.2, ZA - 6.5); panel(1.6, 1.2, sign, 3.6, 2.6, ZA - 6.55, 0);
      const chev = canvasTex(256, 256, (g, w, h) => { g.fillStyle = '#e63946'; g.fillRect(0, 0, w, h); g.fillStyle = '#fff'; g.beginPath(); g.moveTo(70, 40); g.lineTo(150, 128); g.lineTo(70, 216); g.lineTo(110, 216); g.lineTo(190, 128); g.lineTo(110, 40); g.fill(); });
      cyl(0.04, 0.04, 1.8, '#ddd', -2.6, 0.9, ZB + 6); panel(0.75, 0.75, chev, -2.6, 1.9, ZB + 5.97, 0);
      const stoneTex = canvasTex(512, 256, (g, w, h) => { g.fillStyle = '#6f6a5e'; g.fillRect(0, 0, w, h); for (let y = 0; y < h; y += 34) for (let x = (y / 34 % 2) * 30; x < w; x += 62) { g.fillStyle = ['#8a857a', '#7a756a', '#958f82'][(x + y) % 3]; g.beginPath(); g.roundRect(x + 3, y + 3, 56, 28, 8); g.fill(); } g.fillStyle = 'rgba(70,110,50,0.5)'; g.fillRect(0, 0, w, 26); });
      panel(30, 3.2, stoneTex, 6.0, 1.6, ZB + 18, -Math.PI / 2); panel(30, 3.2, stoneTex, -6.0, 1.6, ZB + 18, Math.PI / 2);
      // an oncoming farm truck already on the far approach, flashing its lights: your turn to wait
      traffic([['tricycle', 0.25, ZB - 3.5, Math.PI], ['farm_truck1', -1.8, ZB + 14, Math.PI]]);
      // coconut palms and banana on the rims of the ravine
      const palm = (px, pz, h) => { pole(px, 0, pz, px + 0.6, h, pz + 0.3, 0.16, '#8b7355'); for (let k = 0; k < 8; k++) { const a = k / 8 * Math.PI * 2, lf = new THREE.Mesh(new THREE.BoxGeometry(0.35, 0.04, 2.6), M(k % 2 ? '#3f8a2e' : '#5a9e36')); lf.position.set(px + 0.6 + Math.cos(a) * 1.1, h - 0.3, -(pz + 0.3 + Math.sin(a) * 1.1)); lf.rotation.order = 'YXZ'; lf.rotation.set(0.55, -a + Math.PI / 2, 0); scene.add(lf); } };
      for (const [px, pz, h] of [[-6.5, ZA - 3, 7.5], [7.5, ZA - 4, 8.5], [-9, ZB + 4, 8], [6.8, ZB + 3, 7], [-14, ZA - 1.5, 9], [13, ZB + 6, 8.5]]) palm(px, pz, h);
      banner = ['TULAY NA KAHOY!', 'Isa-isa lang · max 20 km/h'];
      if (q.get('view') === 'eye') { // standing at the bridge entrance, like the reference photo
        players.forEach(o => o.visible = false); banner = null; cam.fov = 62; cam.position.set(-0.3, 1.75, -(ZA - 4.5)); cam.lookAt(0.3, 0.2, -(ZB + 6));
      } else if (q.get('view') === 'side') { // from the ravine edge: how deep it drops under the bridge
        banner = null; cam.fov = 58; cam.position.set(-24, -2.5, -(ZA + L / 2 - 1.5)); cam.lookAt(0, -1.6, -(ZA + L / 2));
      } else { chase(); cam.fov = 55; cam.position.set(-0.3, 8.2, 8.6); cam.lookAt(0, 0.2, -15); }
    }
    window.__banner = banner;
    break;
  }
`;

// event announcement banner, in the game's HUD style
const HUD = String.raw`
if (window.__banner) {
  const [t1, t2] = window.__banner, P = (v) => v * U, cx = W / 2;
  x.font = '900 ' + P(32) + 'px Nunito'; const w1 = x.measureText(t1).width; x.font = '800 ' + P(18) + 'px Nunito'; const tw = Math.max(w1, x.measureText(t2).width, P(300)) + P(130);
  const y0 = P(150), bh = P(92);
  x.save(); x.shadowColor = 'rgba(0,0,0,0.35)'; x.shadowBlur = P(10); x.shadowOffsetY = P(5);
  x.beginPath(); x.roundRect(cx - tw / 2, y0, tw, bh, P(22)); x.fillStyle = '#FCD116'; x.fill(); x.restore();
  x.beginPath(); x.roundRect(cx - tw / 2, y0, tw, bh, P(22)); x.lineWidth = P(5); x.strokeStyle = '#1b1033'; x.stroke();
  // warning triangle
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
fs.writeFileSync(path.join(raw, 'nayon_obstacles_scene.html'), html);

const shots = ['videoke', 'bayanihan', 'basketball', 'palay', 'bridge'].map(ob => [ob, `mode=n_ob&ob=${ob}&ctl=wheel`]);
shots.push(['bridge_eye', 'mode=n_ob&ob=bridge&view=eye&hud=0'], ['bridge_eye_steel', 'mode=n_ob&ob=bridge&view=eye&hud=0&rail=steel'], ['bridge_side', 'mode=n_ob&ob=bridge&view=side&hud=0']);
const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.png': 'image/png', '.ttf': 'font/ttf' };
const server = http.createServer((req, res) => {
  const p = path.join(root, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!p.startsWith(root) || !fs.existsSync(p) || fs.statSync(p).isDirectory()) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { 'Content-Type': types[path.extname(p)] || 'application/octet-stream' }); fs.createReadStream(p).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const base = `http://127.0.0.1:${server.address().port}/scripts/store-assets/.raw/nayon_obstacles_scene.html`;
const only = process.argv.slice(3);
const b = await chromium.launch({ args: ['--ignore-gpu-blocklist', '--use-gl=angle', '--use-angle=swiftshader'] });
for (const [name, query] of shots) {
  if (only.length && !only.includes(name)) continue;
  const page = await b.newPage({ viewport: { width: 1080, height: 1920 }, deviceScaleFactor: 1 });
  page.on('pageerror', e => console.log(name, 'error', e.message));
  page.on('console', m => { if (m.text().startsWith('missing')) console.log(name, m.text()); });
  await page.goto(`${base}?${query}`);
  await page.waitForFunction(() => document.title === 'ready', null, { timeout: 180000 });
  await page.screenshot({ path: path.join(out, `nayon_${name}.png`) });
  console.log('wrote', name); await page.close();
}
await b.close(); server.close();
