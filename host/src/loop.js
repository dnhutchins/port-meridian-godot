// One step of the game, called by the host: input in, state out.
import { type, boxOf, happen, press, padWords, fire, hearWorkers, pad, runTimers } from './page.js';
import { tidy } from './canvas.js';
import { soundSend, soundStep } from './audio.js';
import { HOURS, place, PLACES } from './places.js';
import { beginStep, layerBegin, layerEnd, LIGHT_FLOATS, loose, looseFrom, LOOSE_FLOATS, out, puff, rigBegin, rigEnd, showLayer } from './renderer.js';
globalThis.__host = { layerBegin, layerEnd, looseFrom, showLayer, rigBegin, rigEnd, puff };
const HIDE = 128, HEAD = 109 + 1 + HIDE + 2 + 6, head = new Float64Array(HEAD), MOST = host.FarLights || 48, lights = new Float32Array(MOST * LIGHT_FLOATS); let mapWas = [], radarAt = -1, marked = false; let game = null, steps = 0, held = null;
const API = {
  start() { __start(); game = globalThis.__game; if (host.Direct !== false) document.getElementById('startButton').click(); document.pointerLockElement = document.getElementById('game'); return true; },
  key(code, down) { fire(down ? 'keydown' : 'keyup', { code, key: code }); },
  look(dx, dy) { for (const el of [document.pointerLockElement]) if (el) fire('pointerlockchange'); fire('mousemove', { movementX: dx, movementY: dy }); },
  pad(on, buttons, axes) { pad.connected = on; for (let i = 0; i < 17; i++) { const v = buttons[i] || 0; pad.buttons[i].value = v; pad.buttons[i].pressed = v > .5; } for (let i = 0; i < 4; i++) pad.axes[i] = axes[i]; },
  // the map, and what else is a page of its own: the mouse on an element, a press on one of its buttons, how big it is
  mouse(id, type, x, y, button, delta) { const e = { button, deltaY: delta, offsetX: x, offsetY: y, clientX: x, clientY: y, movementX: 0, movementY: 0 }; if (type === 'mousemove' || type === 'mouseup') fire(type, e); else happen(id, type, e); },
  // the title and the pause: a city's seed typed in (and played at once), the game saved, the window left alone, a browser's saves
  seed(text, go) { type('seedInput', text); happen('seedInput', 'change'); if (go) press('startButton', -1); }, save() { game.save(); return true; }, blur() { fire('blur'); }, bring(text) { game.bring(text); },
  radio(v) { happen('radioVolume', 'input', { target: { value: v } }); }, radioSays: () => game.radio(), sound(name, ...a) { game.sfx[name](...a); },
  say(text) { game.toast(text); }, padGone() { pad.connected = false; },
  mapSays() { const b = game.bm, p = game.gps; return [game.mapOpen ? 1 : 0, b.x, b.y, b.s, b.sel ? b.sel.x : 1e9, p ? p.x : 1e9].join(' '); },
  mapAt(x, y, s) { Object.assign(game.bm, { x, y, s }); }, press(id, n) { press(id, n); }, box(id, w, h) { boxOf(id, w, h); },
  resize(w, h) { innerWidth = w; innerHeight = h; fire('resize'); },
  drive: s => game.driveStart(s), journey: (km, kmh) => game.journeyStart(km, kmh), walk: s => game.walkStart(s), walked: () => game.walkSaid, clock(m) { game.clock = m; }, weather(k) { __pm.weather(k); }, state: () => ({ made: out.made, held: out.held, todo: game.todo, models: game.models(), drive: game.drive, view: game.view, part: game.part, tiles: game.tiles, perf: game.perf, layers: game.layers }),
  // where the pictures are taken from: high up, or in the street of the nearest downtown
  cam(what) {
    if (!what) { __pm.cam(); return; } const m = game.view.me, W = __pm.W;
    // the world's own places (--part=world): the nearest of a kind, seen from so far off and so high
    const near = l => l.filter(Boolean).sort((a, b) => Math.hypot(a.x - m.x, a.y - m.y) - Math.hypot(b.x - m.x, b.y - m.y))[0], model = k => () => near(W.buildings.filter(b => k(b)).map(b => ({ x: b.x + b.w / 2, y: b.y + b.h / 2, r: Math.max(b.w, b.h) }))), roads = W.roadPaths.filter(Boolean);
    const SPOTS = { factory: [model(b => b.model === 'factory'), 900, 330, 2.6], homes: [model(b => b.model === 'shed'), 260, 70], church: [model(b => b.model === 'church'), 450, 80], deck: [model(b => b.deck), 800, 520], station: [model(b => b.model === 'stationHall'), 900, 260],
      tunnel: [() => near(roads.flatMap(r => (r.tunnels || []).map(F => ({ x: F.pts[Math.max(0, F.ka - 14)].x, y: F.pts[Math.max(0, F.ka - 14)].y })))), 120, 60], stack: [() => near(roads.filter(r => r.turn).map(r => r.pts[r.pts.length >> 1])), 1500, 700],
      airport: [() => near([...W.layouts().values()].filter(L => L.airport?.w > 0).map(L => ({ x: L.airport.x + L.airport.w / 2, y: L.airport.y + L.airport.h / 2 }))), 2600, 700], lake: [() => near(W.lakesNear({ x: m.x - 60000, y: m.y - 60000, w: 120000, h: 120000 }).filter(l => !l.dry)), 3500, 900] };
    if (SPOTS[what]) { const [find, d, up, a = .8] = SPOTS[what], t = find(); if (!t) return 'none'; __pm.cam(t.x - Math.cos(a) * d, t.y - Math.sin(a) * d, W.terrainHeight(t.x - Math.cos(a) * d, t.y - Math.sin(a) * d) + up, a, -Math.atan2(up * .8, d)); return `${Math.round(t.x)}, ${Math.round(t.y)}`; }
    if (what === 'tree' || what === 'pine' || what === 'wood') {   // the nearest single one close up, or into the thickest wood about
      const T = W.trees.filter(t => Math.hypot(t.x - m.x, t.y - m.y) < 9000 && t.kind !== undefined), n = t => T.reduce((a, q) => a + (Math.abs(q.x - t.x) < 500 && Math.abs(q.y - t.y) < 500), 0);
      const t = what === 'wood' ? T.filter((_, i) => i % 9 === 0).map(t => [n(t), t]).sort((a, b) => b[0] - a[0])[0][1] : T.filter(t => (what === 'pine') === !!t.kind && !W.hitBuilding(t.x - 130, t.y, 30, 30)).sort((a, b) => Math.hypot(a.x - m.x, a.y - m.y) - Math.hypot(b.x - m.x, b.y - m.y))[0];
      const d = what === 'wood' ? 700 : 130; __pm.cam(t.x - d, t.y, W.terrainHeight(t.x - d, t.y) + (what === 'wood' ? 60 : 20), 0, what === 'wood' ? 0 : .22); return;
    }
    if (what === 'air') { __pm.cam(m.x, m.y, W.terrainHeight(m.x, m.y) + 700, 3.9, -.24); return; }
    const roof = what === 'roof'; const L = [...W.layouts().values()].filter(L => L.civic?.w > 0).sort((a, b) => Math.hypot(a.civic.x - m.x, a.civic.y - m.y) - Math.hypot(b.civic.x - m.x, b.civic.y - m.y))[0], q = W.nearestRoadSample(L.civic.x, L.civic.y, 1800), p = W.sampleRoad(W.roadPaths[q.ri], q.s), n = W.sampleRoad(W.roadPaths[q.ri], q.s + 40);
    if (roof) { __pm.cam(p.x, p.y, W.terrainHeight(p.x, p.y) + 620, Math.atan2(m.y - p.y, m.x - p.x) + 2, -.06); return; }
    __pm.cam(p.x, p.y, W.terrainHeight(p.x, p.y) + 45, Math.atan2(n.y - p.y, n.x - p.x), -.04);
  },
  // stage 1's comparison (places.js): stays at a place and an hour until told otherwise
  compare(i, j) { held = i < 0 ? null : [i, j]; if (!held) { __pm.cam(); __pm.weather(null); } return held ? PLACES[i][0] + '-' + HOURS[j][0] : ''; },
  // the car on its roof, and what comes of it: where it is with its fire
  roll() { const v = game.view.v; v.speed = v.vx = v.vy = 0; v.roll = 2.9; v.z += 22; __pm.body.startBody(v); globalThis.__rolled = v; },
  rolled(aside) { const v = globalThis.__rolled; if (aside) { const m = game.view.me; m.x = v.x + 60; m.y = v.y - 260; m.z = undefined; __pm.cam(v.x - 150, v.y - 95, __pm.W.groundZ(v.x, v.y) + 52, Math.atan2(95, 150), -.21); } return v.burnt ? 99 : v.fire ?? -1; },
  // to the town nearest to a place, with the car (it may be 20,000 km away)
  clear(ms) { host.Clear(ms); },   // a little of V8's clearing of memory (V8Tasks.cs)
  goto(x, y) {
    const W = __pm.W, R = 60000, S = W.settlementsNear({ x: x - R, y: y - R, w: 2 * R, h: 2 * R }, 0).sort((a, b) => Math.hypot(a.cx - x, a.cy - y) - Math.hypot(b.cx - x, b.cy - y))[0], me = game.view.me, v = game.view.v;
    const [X, Y] = S ? [S.cx, S.cy] : [x, y]; me.x = X; me.y = Y; me.z = undefined; if (v) { v.x = X; v.y = Y; v.z = undefined; v.speed = v.vx = v.vy = 0; } return `${S?.name} at ${Math.round(X)}, ${Math.round(Y)}`;
  },
  // a vehicle of a kind on the runway, and you beside it
  vehicle(type) {
    const W = __pm.W, R = W.layoutAt(0, 0).RUNWAYS[0], me = game.view.me, x = R.x + R.w * .2, y = R.y + R.h / 2; for (const o of W.vehicles) if (o !== game.view.v && Math.abs(o.y - R.y) < 1500) o.y += 9000;
    const v = W.addVehicle(type, x, y, 0); globalThis.__placed = v; me.x = x; me.y = y - W.TYPES[type].width / 2 - 8; me.z = undefined; me.vx = me.vy = 0; return type;
  },
  workshop() { const W = __pm.W, m = game.view.me, v = game.view.v, q = [...W.MECHANICS].sort((a, b) => Math.hypot(a.cx - m.x, a.cy - m.y) - Math.hypot(b.cx - m.x, b.cy - m.y))[0]; for (const o of [m, v]) if (o) { o.x = q.cx; o.y = q.cy; o.z = undefined; o.vx = o.vy = o.speed = 0; } return q.name; },
  // beside a ticket machine of the nearest station (in the hall, or the nth island's); and beside your train, when it is in
  station(k = -1) { const W = __pm.W, m = game.view.me, S = W.stationsNear({ x: m.x - 60000, y: m.y - 60000, w: 120000, h: 120000 }, 0).sort((a, b) => Math.hypot(a.x - m.x, a.y - m.y) - Math.hypot(b.x - m.x, b.y - m.y))[0], G = W.stationGeom(S), q = G.machines.find(o => o.k === k); m.x = S.x + q.u; m.y = S.y + q.v + (k < 0 ? 0 : 6); m.z = k < 0 ? undefined : G.zp; m.vx = m.vy = 0; return S.name; },
  railSays: () => (game.rail?.phase || 'none') + (game.rail?.board ? ' in' : ''),
  platform() { const W = __pm.W, m = game.view.me, R = game.rail; if (!R) return 'no ticket'; const L = W.railLine(W.stationByKey(R.from), W.stationByKey(R.to)), G = W.stationGeom(W.stationByKey(R.from)), l = G.lines.find(q => q.key === R.to), I = G.islands[l.k], p = W.railPoint(L, R.fromA ? L.sA : L.sB); m.x = p.x + 40; m.y = G.st.y + l.tv + (Math.sign(I.c - l.tv) || 1) * 33; m.z = G.zp; m.vx = m.vy = 0; return `platform ${R.plat}`; },
  // a car beside you on the nearest road, wherever you are
  car() { const W = __pm.W, me = game.view.me; if (game.view.v || me.inside) return 'no'; API.toRoad(); const q = W.nearestRoadSample(me.x, me.y, 4000), p = W.sampleRoad(W.roadPaths[q.ri], q.s), v = W.addVehicle('sport', me.x, me.y, Math.atan2(p.ty, p.tx)); me.x += -p.ty * 18; me.y += p.tx * 18; me.z = undefined; me.vx = me.vy = 0; return v.type; },
  damage(k) { const v = game.view.v; if (v) v.damage = k; }, fly(alt, speed) { const v = game.view.v; v.alt = alt; v.speed = speed; v.vx = Math.cos(v.a) * speed; v.vy = Math.sin(v.a) * speed; v.throttle = v.thr = .8; },
  // to the nearest door that leads into a kind of inside; and out again by the one you came in by
  door(kind) {
    const W = __pm.W, me = game.view.me, L = W.buildings.filter(b => !b.deck && !b.turbine).sort((a, b) => Math.hypot(a.x - me.x, a.y - me.y) - Math.hypot(b.x - me.x, b.y - me.y)); let n = 0;
    for (const b of L) { let d, I; try { d = W.doorsOf(b)[0]; I = d && W.interiorFor(b, d); } catch { continue; } if (!I) continue; if (I.kind !== kind) { if (++n > 6000) break; continue; } const p = W.doorPost(b, d); me.x = p.x; me.y = p.y; me.z = undefined; me.vx = me.vy = 0; return `${I.label} at ${Math.round(p.x)}, ${Math.round(p.y)}, ${I.items.length} things`; }
    return 'none';
  },
  leave() { const m = game.view.me, I = m.inside?.I; if (!I) return 'not inside'; m.ix = I.exits[0].x; m.iy = I.exits[0].y; fire('keydown', { code: 'KeyE', key: 'KeyE' }); fire('keyup', { code: 'KeyE', key: 'KeyE' }); return 'leaving'; },
  // onto the nearest road, along it
  toRoad() { const W = __pm.W, me = game.view.me, v = game.view.v, q = W.nearestRoadSample(me.x, me.y, 4000); if (!q) return 'no road'; const p = W.sampleRoad(W.roadPaths[q.ri], q.s), n = W.sampleRoad(W.roadPaths[q.ri], q.s + 30); me.x = p.x; me.y = p.y; if (v) { v.x = p.x; v.y = p.y; v.z = undefined; v.a = Math.atan2(n.y - p.y, n.x - p.x); } return 'on ' + W.roadPaths[q.ri].kind; },
  step(dt) {
    if (host.HasSound) soundStep();
    if (game.paused) { runTimers(); __pm.step(dt); if (host.Draw2D) padWords(game.pads); soundSend(); return; }   // (the last picture stays; the gamepad is still heard)
    game.goOn(); const t0 = performance.now(); runTimers(); hearWorkers(1.5); const q = game.view.c || game.view.me; beginStep(q.x, q.y);
    game.over.reset(); if (held) place(__pm, ...held); game.driveStep(dt); __pm.step(dt);
    const V = game.view, c = V.c, e = V.env, h = head; let i = 0;
    const put = (...a) => { for (const v of a) h[i++] = v; };
    put(++steps, out.ox, out.oy, c.x, c.y, c.z, c.yaw, c.pitch, c.roll, V.focal, V.center);                                          // 0..10
    put(...e.sunDir, e.day, e.night, e.dusk, ...e.hor, ...e.top, V.nightE, V.gridK, e.fogStart, V.fogEnd, e.shadowK ?? 1);            // 11..27
    put(V.v ? Math.abs(V.v.speed || 0) : -1, V.me.x, V.me.y, game.todo, out.held, out.made, game.drive ? game.drive.t / game.drive.T : -1);   // 28..34
    put(game.part.ground, game.part.props, game.part.buildings, game.part.trees + (game.part.grass || 0), game.part.layers, game.part.vehicles + game.part.people, game.part.lights, performance.now() - t0);   // 35..42
    put(out.hide.length ? out.hide[0] : 1e12, out.hide.length ? out.hide[1] : 1e12);                                                  // 43, 44
    put(...e.light, V.sun.amb, V.sun.dif); put(game.perf.stream, game.perf.sim, V.farReach, game.part.far);                                                                                             // 45..49, 50 51 ms of making the world and of the rules, 52 how far the far layer goes, 53 ms of it
    put(V.wx.cloud, V.wx.rain * (1 - V.dry), V.wx.fog, V.wx.storm, e.wet ?? 0, V.flash, e.sunVis ?? 1, V.cab ? 1 : 0, V.wind.vx, V.wind.vy, V.shore, V.hills, ...V.glows); { const l = out.phide, n = Math.min(HIDE, l.length); h[i] = n / 2; for (let k = 0; k < n; k++) h[i + 1 + k] = l[k]; i += 1 + HIDE; put(game.drive?.journey ? game.drive.leg : -1, game.drive?.journey ? game.drive.done / 1e4 : 0, ...V.room); }                                              // 54..64 the weather, whether you look out of a cabin, whether water is near, 65 the hills on the horizon, 66..108 the towns' glow (frame.js, __glows), 109 how many props are hidden in their meshes, then the middle of each, 238 the leg of a journey, 239 its km
    let n = 0; const near = V.lights.length > MOST ? V.lights.slice().sort((a, b) => (a.x - c.x) ** 2 + (a.y - c.y) ** 2 - (b.x - c.x) ** 2 - (b.y - c.y) ** 2) : V.lights;
    const edge = near.length > MOST ? Math.hypot(near[MOST].x - c.x, near[MOST].y - c.y) : 1e9;   // more than there is room for: the last of them come in softly
    for (const l of near) { if (n >= MOST) break; const o = n++ * LIGHT_FLOATS, k = l.cone, f = Math.max(0, Math.min(1, (edge - Math.hypot(l.x - c.x, l.y - c.y)) / (edge * .2))); lights.set([l.x - out.ox, l.y - out.oy, l.z, l.reach, l.r * f, l.g * f, l.b * f, l.fall, k ? k.dx : 0, k ? k.dy : 0, k ? k.dz : 0, k ? k.cos : -2, k?.pair ? 1 : 0, 0], o); }
    host.Frame(head, i, out.meshes, out.nm, out.draws, out.nd, out.groups, out.ng, lights, n * LIGHT_FLOATS, loose[0].v, loose[0].n * LOOSE_FLOATS, loose[1].v, loose[1].n * LOOSE_FLOATS, out.people, out.np, out.wear, out.nw);
    soundSend(); if (host.Draw2D) { tidy(); padWords(game.pads); host.Draw2D(0, game.over.a, game.over.n, game.over.words.join('\n')); if (game.radar.n && game.radar.version !== radarAt) { radarAt = game.radar.version; host.Draw2D(1, game.radar.a, game.radar.n, game.radar.words.join('\n')); } { const m = game.map; let same = m.n === mapWas.length; if (same) for (let k = 0; k < m.n; k++) if (m.a[k] !== mapWas[k]) { same = false; break; } if (!same) { mapWas = m.a.slice(0, m.n); host.Draw2D(2, m.a, m.n, m.words.join('\n')); } }   // (nothing moves on it: nothing to draw again)
      const M = game.marks; if (M.a.length || marked) { marked = M.a.length > 0; host.Marks(new Float64Array(M.a), M.words.join('\n')); } }
  }
};
globalThis.__api = API;
