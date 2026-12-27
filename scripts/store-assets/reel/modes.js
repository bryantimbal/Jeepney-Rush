  // ---------------------------------------------------------------- promo reel scenes (injected by reel/render.mjs)
  case 'r_livery': { // showroom: three liveries side by side with the owner's name painted on, camera orbits
    document.documentElement.style.background = 'radial-gradient(circle at 50% 35%, #ff9e3d, #b5179e 55%, #2a0a4a 90%)';
    hemi.intensity = 1.5; sun.position.set(-12, 30, 20);
    const floor = new THREE.Mesh(new THREE.CircleGeometry(40, 64), new THREE.MeshStandardMaterial({ color: '#3a1a5a', roughness: 0.35, metalness: 0.2 }));
    floor.rotation.x = -Math.PI / 2; floor.receiveShadow = true; scene.add(floor);
    const spot = new THREE.SpotLight('#fff3d6', 260, 50, 0.7, 0.5, 1.2); spot.position.set(0, 16, 8); spot.target.position.set(0, 0, 0); scene.add(spot, spot.target);
    add('livery_' + (q.get('l') || 'sunburst'), 0, 0, 0.3, 0);
    cam.fov = 46; cam.position.set(-15.5, 3.0, -3.4); cam.lookAt(0, 0.9, 0.3);
    break;
  }
  case 'r_nayon': { // Sa Aming Nayon: barrio road with a carabao cart, chickens, a dog and farm trucks
    sky('#5aaef0', '#d6ecf6', 80, 260);
    const surf = (name, rx, ry) => { const m = new THREE.MeshStandardMaterial({ roughness: 0.9 }); tex(name).then(t => { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rx, ry); m.map = t; m.needsUpdate = true; }); return m; };
    const strip = (w, len, m, x, y) => { const p = new THREE.Mesh(new THREE.PlaneGeometry(w, len), m); p.rotation.x = -Math.PI / 2; p.position.set(x, y, -len / 2 + 30); p.receiveShadow = true; scene.add(p); };
    strip(11.2, 400, surf('road_nayon', 1, 400 / 12), 0, 0);
    for (const sx of [-1, 1]) strip(3.4, 400, surf('grass', 1.7, 200), sx * 7.3, 0.2);
    strip(240, 400, new THREE.MeshStandardMaterial({ color: '#66944d', roughness: 1 }), 0, -0.05);
    [0, 1, 8, 9, 2, 3, 4, 0].forEach((v, i) => add('chunk_nayon_' + v, 0, 0, -10 + i * 40));
    traffic([['carabao_cart1', 1.8, 30, 0], ['farm_truck1', -1.8, 40, Math.PI], ['chickens', -1.8, 18, 0], ['farm_truck0', -1.8, 110, Math.PI], ['ev_dog', 1.8, 70, 0], ['farm_truck3', -1.8, 160, Math.PI]]);
    jeepney(q.get('liv') || 'pilipinas', 1.8, 0);
    chase(); cam.fov = 60; cam.position.set(0.9, 6.4, 10.5); cam.lookAt(0.6, 1.0, -30);
    break;
  }
  case 'r_route': { // one of the section routes, from the game's own scenery slices
    const env = q.get('env');
    const cfg = {
      bicol: { road: 'road_highway', side: 'grass', ground: '#6f9a4c', sky: ['#7fbff0', '#e3f0f6'], seq: [0, 1, 2, 3, 4, 0, 1, 2], liv: 'sanjuan', lane: 1.8,
               traffic: [['tricycle', 1.8, 34, 0], ['bus', -1.8, 46, Math.PI], ['truck', -1.8, 110, Math.PI], ['sedan', 1.8, 80, 0]] },
      intramuros: { road: 'road_cobble', side: 'sidewalk', ground: '#8c8172', sky: ['#f2a65a', '#ffe3b8'], seq: [0, 1, 3, 2, 4, 8, 9, 10], liv: 'manila', lane: 1.6,
               traffic: [['tricycle', -1.6, 26, 0], ['taxi', 1.6, 44, 0], ['jeepney_fiesta', -1.6, 62, 0], ['sedan', 4.8, 50, 0]] },
      ilocos: { road: 'road_baguio', side: 'sand', ground: '#d9c08a', sky: ['#5fb0f0', '#dcefff'], seq: [16, 17, 18, 19, 16, 17, 18, 19], liv: 'flag', lane: 1.8,
               traffic: [['tricycle', 1.8, 40, 0], ['bus', -1.8, 60, Math.PI], ['motorcycle', 1.8, 90, 0]] },
      quiapo: { road: 'road_concrete', side: 'sidewalk', ground: '#7d7f84', sky: ['#78b8ee', '#d8ebf7'], seq: [0, 1, 2, 3, 4, 8, 9, 10], liv: 'cogeo', lane: 1.6,
               traffic: [['tricycle', -1.6, 22, 0], ['jeepney_manila', 1.6, 34, 0], ['taxi', -1.6, 50, 0], ['motorcycle', 4.8, 30, 0], ['bus', 1.6, 70, 0]] },
    }[env];
    sky(cfg.sky[0], cfg.sky[1], 90, 420); cam.far = 1600;
    const surf = (name, rx, ry) => { const m = new THREE.MeshStandardMaterial({ roughness: 0.85 }); tex(name).then(t => { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rx, ry); t.anisotropy = 16; m.map = t; m.needsUpdate = true; }); return m; };
    const strip = (w, len, m, x, y) => { const p = new THREE.Mesh(new THREE.PlaneGeometry(w, len), m); p.rotation.x = -Math.PI / 2; p.position.set(x, y, -len / 2 + 30); p.receiveShadow = true; scene.add(p); };
    strip(11.2, 400, surf(cfg.road, 1, 400 / 12), 0, 0);
    for (const sx of [-1, 1]) strip(3.4, 400, surf(cfg.side, 1.7, 200), sx * 7.3, 0.2);
    strip(800, 900, new THREE.MeshStandardMaterial({ color: cfg.ground, roughness: 1 }), 0, -0.05);
    const names = Object.keys(data.models).filter(n => n.startsWith('chunk_' + env + '_'));
    cfg.seq.forEach((v, i) => { const n = names.find(k => k.startsWith('chunk_' + env + '_' + v + '_')); if (n) add(n, 0, 0, -10 + i * 40); });
    if (env === 'bicol') { const m = add('mayon', -40, -6, 420, 0); m.scale.setScalar(1.8); m.castShadow = false; scene.fog = new THREE.Fog(cfg.sky[1], 250, 1600); }
    traffic(cfg.traffic);
    jeepney(q.get('liv') || cfg.liv, cfg.lane, 0);
    chase(); cam.fov = 60; cam.position.set(0.6, 6.6, 10.5); cam.lookAt(0.8, env === 'bicol' ? 4.5 : 1.2, -30);
    break;
  }
  case 'r_driver': { // the driver's seat in the rain: drops on the windshield, the wipers sweep them away
    sky('#8d99a6', '#c9d1d8', 40, 200); hemi.intensity = 1.1; sun.intensity = 0.9;
    road(); for (let i = 0; i < 7; i++) add('chunk', 0, 0, -10 + i * 40);
    const liv = 'pilipinas';
    add('cockpit_shell_' + liv, 0, 0, 0); add('cockpit_' + liv, 0, 0, 0);
    add('steering_wheel', -0.5, 1.5, 0.9, 0, 30 * Math.PI / 180, -20 * Math.PI / 180);
    add('dash_gauge', -0.34, 1.69, 1.0, 0, 18 * Math.PI / 180); add('dash_needle', -0.34, 1.69, 1.0, 0, 18 * Math.PI / 180, -40 * Math.PI / 180);
    add('rosary', -0.41, 1.96, 1.13, 0, 0, 8 * Math.PI / 180);
    const drops = add('windshield_drops_classic', 0, 0, 0); players.push(drops);
    // wipers: pivots at the bottom of the windshield (CockpitBuilder.WiperPivot), lying along +X, sweep up to 112°
    const wipers = [[-0.62, 1.49, 1.23], [0.28, 1.49, 1.23]].map(([px, py, pz]) => { const w = add('wiper', px, py, pz); players.push(w); return w; });
    traffic([['sedan', 1.6, 18], ['tricycle', -1.6, 26], ['taxi', 1.6, 40], ['bus', -1.6, 55]]);
    const ez = 0.72; cam.position.set(-0.45, 1.93, -ez); cam.near = 0.04;
    cam.lookAt(new THREE.Vector3(-0.45 + Math.sin(2 * Math.PI / 180) * 40, 1.93 - Math.tan(11 * Math.PI / 180) * 40, -ez - 40));
    cam.fov = Math.min(108, 2 * Math.atan(Math.tan(42 * Math.PI / 180) / (W / H)) * 180 / Math.PI);
    // sector alphas, as PlayerController.UpdateRainAndWipers drives them (10 sectors + the never-wiped rest)
    const N = 10, SW = 112, alpha = [new Array(N + 1).fill(0.9), new Array(N + 1).fill(0.9)];
    let last = 0, lastT = 0;
    window.tick = (t) => {
      const dt = Math.max(0, t - lastT); lastT = t;
      const k = (t / 0.95) % 1, ang = SW * (0.5 - 0.5 * Math.cos(k * Math.PI * 2));
      wipers.forEach(w => { w.rotation.z = ang * Math.PI / 180; });
      const lo = Math.min(last, ang) - 1, hi = Math.max(last, ang) + 1; last = ang;
      for (let h = 0; h < 2; h++) for (let i = 0; i <= N; i++) {
        let a = Math.min(0.95, alpha[h][i] + 1.3 * dt * (i < N ? 0.8 : 1));
        if (i < N) { const c = (i + 0.5) * SW / N; if (c >= lo && c <= hi) a = 0; }
        alpha[h][i] = a;
        const m = mats[(h === 0 ? 'utexa:windshield_drops_a#' : 'utexa:windshield_drops_b#') + i]; if (m) { m.opacity = a; m.transparent = true; }
      }
    };
    break;
  }
