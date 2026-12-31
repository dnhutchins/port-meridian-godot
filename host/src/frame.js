// Put into game.js, inside start(), by build.mjs: the frame without a canvas. It asks the game's own functions what stands
// where, all round, and leaves the seeing to Godot.
var __all, __lo, __tiles, __miss = 0;   // __lo: seen from the camera after all, though __all; __tiles: far towns' tiles still to be made this step
// work put off (build.mjs says which): a couple of milliseconds a step, a unit at a time, in the order the units came
var __laterQ;
function __later(u, g) { (__laterQ ||= []).push([u, g]); }
function __laterDrop(u) { if (__laterQ) __laterQ = __laterQ.filter(j => j[0] !== u); if (__signs) __signs = __signs.filter(j => j[0] !== u); }
// Where a unit's signs stand depends on what else is there (one spot taken, and every billboard after it is another), so they are placed
// before anything more of the world comes: with the time that is for making it. True: that time is used up.
var __signs;
function __signsFirst(ms) { if (!__signs?.length) return false; const until = performance.now() + ms; while (__signs.length && performance.now() < until) if (__signs[0][1].next().done) __signs.shift(); return true; }
// a town's road pieces into or out of the ground's chunks, a chunk at a time
function* __groundG(what, list) { const by = new Map(); for (const p of list) { const k = Math.floor(p.mx / CHUNK) * 65536 + Math.floor(p.my / CHUNK); let l = by.get(k); if (!l) by.set(k, l = []); l.push(p); } yield; for (const l of by.values()) { GROUND[what](l); yield; } }
function __laterWork(ms) { const until = performance.now() + ms; while (__laterQ?.length && performance.now() < until) if (__laterQ[0][1].next().done) __laterQ.shift(); }
function __wholePoly(points, tex, su, sv, ou, ov) {
  const c = activeCamera, n = points.length; if (PJ_A.length < n) pjGrow(PJ_A, n);
  const p0 = points[0], shU = tex ? uvShift(tex, (p0.u ?? p0.x) * su + ou) : 0, shV = tex ? uvShift(tex, (p0.v ?? p0.y) * sv + ov) : 0;
  for (let i = 0; i < n; i++) {
    const p = points[i], o = PJ_A[i], N = p.N; o.x = p.x - c.x; o.y = p.y - c.y; o.z = p.z - c.z; if (o.z !== o.z) return 0;
    if (N) { o.sm = 1; o.nx = N[0]; o.ny = N[1]; o.nz = N[2]; } else o.sm = 0;
    if (tex) { o.tu = (p.u ?? p.x) * su + ou - shU + TEX_BIAS; o.tv = (p.v ?? p.y) * sv + ov - shV + TEX_BIAS; }
  }
  pjQ = PJ_A; return n;
}
// what the browser version draws by hand every frame though it stands still: made into a mesh, and made again when you have
// gone a way (move), when the world has changed, or after a while (s). One at a time, so that no step pays for two.
const __layers = [
  { name: 'bridges', draw: c => { drawIstBridges(c); drawOvers(c); }, move: 1500, s: 60 },
  { name: 'tunnels', draw: c => drawTunnels(c), move: 1500, s: 60 },
  { name: 'rail', draw: c => drawRail(c), move: 1500, s: 60 },
  { name: 'water', draw: c => __water(c), move: 1500, s: 60 },
  { name: 'surfaces', draw: c => { drawSurfaces(c); drawAirportGround(c); }, move: 1200, s: 30 },
  { name: 'street', draw: c => drawStreetGround(c), move: 500, s: 20 },
  { name: 'things', draw: c => { drawFences(c); drawWrecks(c); drawLotItems(c, false); __props = 2; drawStreetProps(c, false); __props = 0; for (const r of RAMPS) if (Math.hypot(r.x - c.x, r.y - c.y) < 5600) drawRamp(r, c); }, move: 400, s: 10 },
  { name: 'wire', draw: c => drawFenceMesh(c), move: 400, s: 20, sig: () => PROP_FB.size },
  { name: 'signals', draw: c => { __heads = []; __names = []; __props = 1; try { drawStreetProps(c, false); } finally { __props = 0; __lamps = __heads; __blades = __names; __heads = __names = null; } }, move: 400, s: 20, sig: () => __downs.signals },
  { name: 'names', draw: c => { for (const q of __blades) if (__toMe(q, c, 150)) drawText(...q); }, move: 100, s: 60, reach: 300 * VIEW, sig: () => { let k = 0; __blades.forEach((q, i) => { if (__toMe(q, activeCamera, 100)) k = (k * 31 + i + 1) % 1e9; }); return k; } },   // the names of the streets at the crossing you are at: only the side that faces you, so again as soon as you pass one
  { name: 'broken', draw: c => __broken(c, true), move: 400, s: 60, dark: true, sig: () => __downs.still },
  { name: 'signs', draw: c => drawSigns(c, env.night > .3 && gridK > .5), move: 350, s: 10, dark: true }
];
// ---- what has been knocked over or brought down. Its standing copy is hidden in the mesh by its middle (propHide); what lies still is
// in the layer `broken`, and what is still falling in a mesh of its own, made again each step for as long as anything falls.
var __rigid = false, __props = 0, __heads = null, __lamps = [], __names = null, __blades = [], __fallen = null; const __downs = { still: 0, signals: 0, falling: 0 }, __STILL = 6;   // s: by then everything lies still
function __countDowns() {
  const tt = sigTime(); let still = 0, signals = 0, falling = 0;
  forEachKnock(k => { if (tt - k.t0 > __STILL) still = (still * 31 + k.id + 1) % 1e9; else falling++; if (W.propOf(k.id)?.k === 'signal') signals = (signals * 31 + k.id + 1) % 1e9; });
  for (const key of fenceBreakKeys()) if (tt - fenceBreakOf(key).t0 > __STILL) still = (still * 31 + 7) % 1e9; else { falling++; still = (still * 31 + 3) % 1e9; }   // (a new gap: the rest of that fence)
  __downs.still = still; __downs.signals = signals; __downs.falling = falling;
}
function __broken(c, still) {
  const tt = sigTime(), lit = env.night > .3 && gridK > .5, is = k => tt - k.t0 > __STILL === still; camFree = true;
  try {
    for (const L of PROP_FB) {
      const f = L.fence, d = (Math.hypot(L.x + L.w / 2 - c.x, L.y + L.h / 2 - c.y) - Math.max(L.w, L.h) / 2) / VIEW; if (!f || f === 'none' || d > 1600) continue;
      fenceRuns(L, (r, g, k) => {
        if (!r) { if (is(k)) drawFallenFence(L, f, g, fenceFall(k, tt), k.fall); return; } if (!still) return;
        drawFenceRun(L, f, r, d < 450, d); if (f === 'chain') worldPolyT([{ x: r.x0, y: r.y0, z: terrainHeight(r.x0, r.y0) + .5 }, { x: r.x1, y: r.y1, z: terrainHeight(r.x1, r.y1) + .5 }, { x: r.x1, y: r.y1, z: terrainHeight(r.x1, r.y1) + 12.2 }, { x: r.x0, y: r.y0, z: terrainHeight(r.x0, r.y0) + 12.2 }], [150, 160, 165, .28], 1, null, 0);
      });
    }
    forEachKnock(k => { const p = W.propOf(k.id); if (!p || !is(k) || Math.hypot(p.x - c.x, p.y - c.y) > (p.k === 'lamp' || p.k === 'signal' ? 4200 : PROP_R)) return; drawProp(p, propPose(p, k, tt), lit); });
  } finally { camFree = false; matLevel = emitLevel = 0; }
}
function __falling(c) {
  const old = __fallen; __fallen = null;
  if (__downs.falling) { __host.layerBegin(c, Math.round(c.x / 1000) * 1000, Math.round(c.y / 1000) * 1000); GLR.setLayer(0); __broken(c, false); __fallen = __host.layerEnd(); }
  if (old) host.Free(old.id); if (__fallen) __host.showLayer(__fallen.id);
}
const __toMe = (q, c, more) => { const x = c.x - q[1], y = c.y - q[2], R = 300 * VIEW + more; return x * x + y * y < R * R && x * -q[4][1] + y * q[4][0] > 0; };
// ---- the lit lamp of each signal: the heads are in the layer `signals`, all dark
function __signals(c) {
  if (gridK <= .5) return; const tt = sigTime(), R = (1500 * VIEW) ** 2; emitLevel = 255;
  for (const h of __lamps) {
    const dx = c.x - h.x, dy = c.y - h.y, f0 = Math.cos(h.face), f1 = Math.sin(h.face); if (dx * dx + dy * dy > R || dx * f0 + dy * f1 <= 0 || !inFrustum(h.x, h.y, 10)) continue;
    const on = W.signalState(h.at[0], tt, h.at[1]); if (!(on >= 0 && on < 3)) continue;
    const x = h.x + f0 * 3.05, y = h.y + f1 * 3.05, z = h.z + 8.2 - (2 - on) * 3, a = 1.1; worldPolyT([{ x: x + f1 * a, y: y - f0 * a, z: z - 1 }, { x: x - f1 * a, y: y + f0 * a, z: z - 1 }, { x: x - f1 * a, y: y + f0 * a, z: z + 1 }, { x: x + f1 * a, y: y - f0 * a, z: z + 1 }], SIG_ON[on], 1, null, 1);
  }
  emitLevel = 0;
}
// ---- trains: a car of each kind recorded once, moved like a vehicle's part
const __cars = new Map(), __lineNo = new Map(); let __rails = [], __railsAt = 0, __smoke = [], __smokeAt = 0;
function __carOf(col, head, tail, night) {
  const k = [col, head, tail, night].join(); let M = __cars.get(k); if (M) return M;
  const cam = activeCamera, lo = __lo, len = RAIL.carLen - 6; __lo = true; __rigid = true; camFree = true; activeCamera = Object.assign(Object.create(cam), { x: 0, y: 0, z: 0 }); __host.rigBegin();
  try { drawCar({ x: 0, y: 0, z: 0 }, { x: -len, y: 0, z: 0 }, { col }, head, tail, night, true, 0); } finally { M = __host.rigEnd(); activeCamera = cam; __lo = lo; __rigid = false; camFree = false; emitLevel = matLevel = 0; }
  __cars.set(k, M); return M;
}
function __trains(c) {
  const R = Math.max(DRAW_FAR, farReach), t = sigTime(), night = env.night > .3; if (--__railsAt <= 0) { __railsAt = 30; __rails = W.railLinesNear({ x: c.x - R, y: c.y - R, w: 2 * R, h: 2 * R }, 0, true); }
  __rails.forEach(L => {
    let li = __lineNo.get(L.key); if (li === undefined) __lineNo.set(L.key, li = __lineNo.size % 1000);   // (the line's own number: its place in the list changes as you go, and you may be riding on it)
    for (const tr of W.railTrains(L, t)) {
      const mid = W.railPoint(L, tr.s, tr.off), d = Math.hypot(mid.x - c.x, mid.y - c.y); if (d > R || !inFrustumFar(mid.x, mid.y, 900, R)) continue; const n = RAIL.cars, len = n * RAIL.carLen;
      for (let k = 0; k < n; k++) {
        const sc = tr.s + tr.dir * (len / 2 - (k + .5) * RAIL.carLen), h = RAIL.carLen / 2 - 3, f = W.railPoint(L, sc + tr.dir * h, tr.off), b = W.railPoint(L, sc - tr.dir * h, tr.off); if (W.railModeAt(L, sc) === 2) continue;
        const X = [f.x - b.x, f.y - b.y, f.z - b.z], l = Math.hypot(...X) || 1, q = Math.hypot(X[0], X[1]) || 1; X[0] /= l; X[1] /= l; X[2] /= l; const Y = [-X[1] * l / q, X[0] * l / q, 0], Z = [X[1] * Y[2] - X[2] * Y[1], X[2] * Y[0] - X[0] * Y[2], X[0] * Y[1] - X[1] * Y[0]], M = __carOf(L.col, k === 0, k === n - 1, night);
        GLR.who(9e6 + (li * 64 + (tr.j & 63)) * 8 + k); for (const p of M.parts) GLR.model(M, p.first, p.count, [f.x, f.y, f.z], [...X, ...Y, ...Z], p.r, p.g, p.b, p.emit, p.mat);
        if (d < 900 * VIEW || night) { __lo = true; __host.looseFrom(c); for (const s of [-9, 9]) { if (k === 0) farLight(f.x + Y[0] * s + X[0], f.y + Y[1] * s + X[1], f.z + 12, 4, '#ffffff', c, 1.6, 255); if (k === n - 1) farLight(b.x + Y[0] * s - X[0], b.y + Y[1] * s - X[1], b.z + 12, 3, '#ff2a20', c, 1.4, 255); } __lo = false; __host.looseFrom(null); }
      }
    }
  });
}
// ---- smoke and flares: the browser's own reckoning (drawPlumes); the stacks here, and those of the far towns
function __plumes(c) {
  if (--__smokeAt <= 0) { __smokeAt = 30; __smoke = buildings.filter(b => (b.model === 'stack' || b.model === 'flare') && Math.hypot(b.x - c.x, b.y - c.y) < DRAW_FAR); }
  const night = env.night > .3, seen = s => inFrustumFar(s.x, s.y, 3500, farReach + 4000); STACKS_DRAWN.length = 0; for (const b of __smoke) STACK_SRC(b, b.x + b.w / 2, b.y + b.h / 2);
  drawPlumes(c, night, STACKS_DRAWN.filter(seen)); drawPlumes(c, night, FAR_STACKS.filter(seen));
}
// what the browser draws by hand on a building close by: its doors and porch, graffiti, the signs that hang over the shops and stand on
// the roof. Each is asked for as if seen from in front of it, so all of it is there whichever way you come.
function __doors(tx, ty, size, c, roofs) {
  const night = env.night > .3 && gridK > .5; camFree = true;
  try {
    const mine = []; W.buildingsNear((tx + .5) * size, (ty + .5) * size, size * .71, b => { if (Math.floor((b.x + b.w / 2) / size) === tx && Math.floor((b.y + b.h / 2) / size) === ty) mine.push(b); });
    for (const b of mine) {
      const x = b.x + b.w / 2, y = b.y + b.h / 2; if (b.part || !meshable(b)) continue;
      const st = buildingStyle(b), from = (si, z) => { const [nx, ny] = W.SIDE_N[si ?? 0]; return Object.assign(Object.create(c), { x: x + nx * (b.w + 400), y: y + ny * (b.h + 400), z }); };
      if (roofs) { if (!st.pitched && (b.kind === 'tower' || b.levels >= 5 && !b.house) && W.areaKind(x, y) === 'downtown') drawRoofSign(b, from(b.front, b.top + 60), night, topWing(b)); continue; }
      if (b.kind !== 'garage') drawEntrance(b, from(b.front, b.base), night);
      for (let k = 0; k < 4; k++) { const all = b._tags || tagsOf(b); b._tags = all.filter(g => g.si === k); if (b._tags.length) drawTags(b, from(k, b.base + 15)); b._tags = all; }
      if (st.shops) for (let k = 0; k < 4; k++) if (st.shops[k]) { const all = st.shops; st.shops = all.map((v, i) => i === k && v); try { shopExtrasOf(b, from(k, b.base + 15), night); } finally { st.shops = all; } }
    }
  } finally { camFree = false; }
}
// towers' red warning lights blink, so they are new each step; which towers are near is looked up twice a second (past DRAW_FAR: the far layer's)
var __tall = [], __tallAt = 0, __mills = [], __millsAt = 0;
// wind turbines within DRAW_FAR: they turn, so they are drawn each step (past it: drawFarTurbines)
function __turbines(c) {
  if (--__millsAt <= 0) { __millsAt = 30; __mills = buildings.filter(b => b.turbine && Math.hypot(b.x - c.x, b.y - c.y) < DRAW_FAR + 600); }
  for (const b of __mills) { const x = b.x + b.w / 2, y = b.y + b.h / 2; if (Math.hypot(x - c.x, y - c.y) <= DRAW_FAR && inFrustum(x, y, W.TURBINE.blade)) drawModel(b, c, env.night > .3, true); }
}
function __beacons(c) {
  if (--__tallAt <= 0) { __tallAt = 30; __tall = buildings.filter(b => (b.kind === 'tower' && meshable(b) || b.model === 'headhouse' || b.model === 'column') && Math.hypot(b.x - c.x, b.y - c.y) < DRAW_FAR); }
  for (const b of __tall) if (b.kind === 'tower') towerBeacons(b, buildingStyle(b), true); else farLight(b.x + b.w / 2, b.y + b.h / 2, b.top + 3, 3, '#ff2a1c', c, 1.2, 255);   // (an elevator, a column)
}
// The lights that stand still, for Lamps.cs: street lamps, masts, tunnels, and what shops, entrances and roof signs throw on the street.
// The list is made again when you have gone 50 m, when a lamp is knocked over, and every two seconds for what has come or gone.
// A light: place (from the list's own middle), reach, colour, how far off it is seen, its cone's direction and edge (-2: none), the
// lowest place it reaches, and what it is: 0 a street lamp, 1 a mast or a tunnel's, 2 the rest, which have no glow of their own.
var __lit = { x: 1e12, y: 0, t: 0, sum: 0, a: new Float32Array(14 * 1024) };
const __hex = s => [1, 3, 5].map(i => parseInt(s.slice(i, i + 2), 16) / 255);
function __casts(b) {   // what a building throws on the street: [x, y, z, reach, r, g, b, dx, dy, dz, cos, how far off it is seen]...
  if (b._casts) return b._casts; const st = buildingStyle(b), out = b._casts = [], T = [...LOOK.windows.tones, ...LOOK.lamps.map(l => l.light)];
  if (st.shops) for (let si = 0; si < 4; si++) if (st.shops[si]) {
    const { x0, y0, ux, uy, nx, ny, wl } = W.shopWall(b, si), { n, uw } = W.shopUnits(b, si, wl);
    for (let i = 0; i < n; i++) {
      const hu = k => hash3(b.id, i * 13 + k + si * 101, 177); if (hu(6) >= .85) continue;   // shut (as shopfront has it)
      const a = (i + .5) * uw, w = T[SHOP_TONES[Math.floor(hu(7) * SHOP_TONES.length)]], cast = LOOK.signs.cast[Math.floor(hu(3) * UNIT_SIGNS.length)], s = cast ? T[cast] : w, m = cast ? .55 : 0, k = cast ? 1 : .55;
      out.push(x0 + ux * a + nx * 9, y0 + uy * a + ny * 9, b.base + 25, 95, ...[0, 1, 2].map(q => (w[q] * (1 - m) + s[q] * m) * k), nx * .55, ny * .55, -.83, .1, 900 * VIEW);
    }
  }
  if (b.front !== undefined && b.kind !== 'garage' && !b.part) { const E = W.entranceOf(b), t = b.kind === 'tower'; if (!(st.shops && st.shops[b.front]) || t) out.push(E.x + E.nx * (t ? 22 : 11), E.y + E.ny * (t ? 22 : 11), b.base + (t ? 36 : 26), t ? 130 : 75, ...[1, .87, .66].map(v => v * (t ? 1.8 : .8)), E.nx * .2, E.ny * .2, -.98, .2, 700 * VIEW); }
  if (!st.pitched && (b.kind === 'tower' || b.levels >= 5 && !b.house) && W.areaKind(b.x + b.w / 2, b.y + b.h / 2) === 'downtown') {
    const h = k => hash3(b.id, k, 6611), R = topWing(b), si = b.front ?? 0, [nx, ny] = W.SIDE_N[si];   // (as drawRoofSign has it)
    if (h(1) <= (b.kind === 'tower' ? .4 : .22)) { const col = __hex(ROOF_LIT[Math.floor(h(3) * ROOF_LIT.length)]); for (const s of [-1, 1]) out.push((si < 2 ? R.x + R.w / 2 + s * 30 : si === 2 ? R.x : R.x + R.w) + nx * 22, (si < 2 ? (si === 0 ? R.y : R.y + R.h) : R.y + R.h / 2 + s * 30) + ny * 22, b.top + 14, 170, ...col.map(v => v * 1.6), 0, 0, 0, -2, 1900 * VIEW); }
  }
  return out;
}
// what the list of lights needs of a town, in spare time when the town comes: at nightfall it would be all of them at once
// how far off the walls round a street lamp are, in 64 directions (Lamps.cs): 510 over the way there, |x| + |y| in game units, which between two
// directions along a flat wall changes evenly. 0: none near. Only what stands higher than the lamp's light would pass over
const __NONE = new Uint8Array(64), __DIR = Array.from({ length: 64 }, (_, k) => { const u = k / 16, a = u <= 2 ? 1 - u : u - 3; return [a, (u <= 2 ? 1 : -1) * (1 - Math.abs(a))]; });
function __walls(l) {
  if (l._walls) return l._walls; const out = l._walls = new Uint8Array(64), x = l.x + l.dx * 12.75, y = l.y + l.dy * 12.75, z = (l._lz ??= terrainHeight(l.x, l.y)) + 46, near = [];
  W.buildingsNear(x, y, LL.lamp.reach, b => { if (b.hollow || b.deck || b.turbine || b.kind === 'pier') return; for (const w of b.wings || [b]) if (!w.over && w.top > z && w.x < x + 200 && w.x + w.w > x - 200 && w.y < y + 200 && w.y + w.h > y - 200 && !(x > w.x && x < w.x + w.w && y > w.y && y < w.y + w.h)) near.push(w); });
  if (near.length) for (let k = 0; k < 64; k++) {
    const [a, b] = __DIR[k]; let best = 1e9;
    for (const w of near) { const p = a ? [(w.x - x) / a, (w.x + w.w - x) / a] : x > w.x && x < w.x + w.w ? [-1e9, 1e9] : null, q = b ? [(w.y - y) / b, (w.y + w.h - y) / b] : y > w.y && y < w.y + w.h ? [-1e9, 1e9] : null; if (!p || !q) continue; const s0 = Math.max(Math.min(...p), Math.min(...q)), s1 = Math.min(Math.max(...p), Math.max(...q)); if (s0 <= s1 && s0 > 0 && s0 < best) best = s0; }
    if (best < 400) out[k] = Math.min(255, Math.round(5100 / best));
  }
  return out;
}
function* __warm(u) { let n = 0; for (const l of u.lamps || []) { __walls(l); if (++n % 15 === 0) yield; } for (const b of u.buildings || []) if (!b.turbine && !b.model && !b.deck && b.kind !== 'pier') { __casts(b); if (++n % 10 === 0) yield; } }
function __statics(c) {
  const L = __lit, now = performance.now(), knocks = (sim?.knocked.size || 0) + worldVer * 1000 + Math.round(gridK * 50) * .01, far = Math.hypot(c.x - L.x, c.y - L.y); if (far < 500 && knocks === L.k && now < L.t) return; L.t = now + 2000; L.k = knocks;
  const ox = Math.round(c.x / 100) * 100, oy = Math.round(c.y / 100) * 100, R = 3800 * VIEW, WIDE = 800; let n = 0, late = false; const fresh = [], walls = [], until = now + 4;   // houses not looked at yet: in spare time, and then the list again (at nightfall it is all of them)   // the list reaches further than any light in it is seen, by more than you go before the next list: none joins it already lit
  const put = (x, y, z, reach, r, g, b, end, dx, dy, dz, cos, low, kind) => { if (n >= 4096) return; if ((n + 1) * 14 > L.a.length) { const q = new Float32Array(L.a.length * 2); q.set(L.a); L.a = q; } L.a.set([x - ox, y - oy, z, reach, r, g, b, end, dx, dy, dz, cos, low, kind], n++ * 14); };
  const near = (x, y, r) => (x - c.x) ** 2 + (y - c.y) ** 2 < r * r;
  if (gridK > .05) {
    const S = LL.lamp, k = S.k * gridK;
    for (const l of visible('lamps', lamps, R + WIDE, posXY)) {
      if (l.pid !== undefined && knockOf(l.pid)) continue; const x = l.x + l.dx * 12.75, y = l.y + l.dy * 12.75; if (!near(x, y, R + WIDE)) continue;
      const z = l._lz ??= terrainHeight(l.x, l.y), C = LAMP_LIGHT[lampTypeOf(l)]; put(x, y, z + 61, S.reach, C[0] * k, C[1] * k, C[2] * k, R, l.dx * .26, l.dy * .26, -.966, S.cos, z - 35, 0); if (n > walls.length) walls.push(l._walls || (performance.now() < until ? __walls(l) : (late = true, __NONE)));
    }
    const M = LL.mast, m = M.k * gridK; for (const r of roadPaths) if (r && r.masts) for (const q of r.masts) if (near(q.x, q.y, R + WIDE)) for (const sd of q.one ? [1] : [-1, 1]) put(q.x - Math.sin(q.a) * sd * 34, q.y + Math.cos(q.a) * sd * 34, q.z + 74, M.reach, m, .86 * m, .62 * m, R, 0, 0, -1, M.cos, q.z - 12, 1);
    for (const b of buildings) { if (!near(b.x, b.y, 2000 * VIEW + WIDE + 600) || b.turbine || b.model || b.deck || b.kind === 'pier') continue; if (!b._casts) { fresh.push(b); continue; } const a = b._casts;
      for (let i = 0; i < a.length; i += 12) if (near(a[i], a[i + 1], a[i + 11] + WIDE)) put(a[i], a[i + 1], a[i + 2], a[i + 3], a[i + 4] * gridK, a[i + 5] * gridK, a[i + 6] * gridK, a[i + 11], a[i + 7], a[i + 8], a[i + 9], a[i + 10], a[i + 11] > 1800 * VIEW ? b.top - 90 : b.base - 20, 2); }
  }
  if (env.night > .05) for (const [ap] of AP_VIS) for (const M of ap.masts) if (near(M.x, M.y, R + WIDE)) { const o = ap.A.flip ? 120 : -120, l = Math.hypot(o, 246); put(M.x, M.y, M.g + 246, 640, 30 * env.night, 31 * env.night, 32 * env.night, R, 0, o / l, -246 / l, .62, M.g - 20, 2); }   // the apron's floodlights
  const S = LL.tun, k = S.k * tunnelPower(); for (const r of roadPaths) if (r && r.tunnels) for (const F of r.tunnels) if (near(F.x, F.y, R + WIDE + F.rad)) for (let i = F.ka + 3; i < F.kb; i += 7) { const p = F.pts[i]; if (near(p.x, p.y, 1600 * VIEW + WIDE)) put(p.x, p.y, p.z + W.TUN.clear - 4, S.reach, TUN_LIGHT[0] * k, TUN_LIGHT[1] * k, TUN_LIGHT[2] * k, 1600 * VIEW, 0, 0, -1, S.cos, -1e6, 1); }
  if (fresh.length && !L.busy) { L.busy = true; __later(null, (function* () { for (const b of fresh) { __casts(b); yield; } L.busy = false; L.t = 0; })()); }
  if (late) L.t = 0;   // (the rest of the lamps' walls: next step)
  let sum = n + (late ? walls.length * 7 + now % 1000 : 0); for (let i = 0; i < n * 14; i += 5) sum = (sum * 31 + L.a[i] * 8) % 1e9; if (far < 500 && sum === L.sum) return;   // nothing new
  L.sum = sum; L.x = c.x; L.y = c.y; L.n = n; const round = new Uint8Array(walls.length * 64); walls.forEach((w, i) => round.set(w, i * 64)); host.Statics(ox, oy, n, L.a.slice(0, n * 14), round);
}
var __grassR = 0;
// What is only drawn close by and stands still, in tiles that are made once each and kept while they are near. One tile a step for each
// kind, nearest first, before it is near enough to be seen: it fades in towards you (reach). `dark`: made again when it gets dark or light.
const __tiles_ = [
  { name: 'grass', size: GCELL * 2, reach: 620, ready: (x, y) => { const until = performance.now() + 1; for (const [i, j] of [[0, 0], [1, 0], [0, 1], [1, 1]]) if (!clutterCache.has(W.hkey(x * 2 + i, y * 2 + j))) { if (performance.now() > until) return false; clutterCell(x * 2 + i, y * 2 + j); } return true; },   // (what grows in its squares is worked out first, about a millisecond a step)
    draw: (x, y, c) => { __grassR = GCELL - .001; camFree = true; try { drawClutter({ x: (x + 1 / 2) * GCELL * 2, y: (y + 1 / 2) * GCELL * 2, z: c.z, sin: c.sin, cos: c.cos }); } finally { __grassR = 0; camFree = false; } } },   // (a hair less than half, or it would look at the squares next door too)
  { name: 'litter', size: LCELL * 2, reach: 440 * SMALL_VIEW, ready: (x, y) => __swept(x, y), sig: (x, y) => __litterIn(litterGrid, x, y), draw: (x, y, c) => __litterTile(x, y, c, 1) },
  { name: 'grime', size: LCELL * 2, reach: 620 * SMALL_VIEW, ready: (x, y) => __swept(x, y), sig: (x, y) => __litterIn(grimeGrid, x, y), draw: (x, y, c) => __litterTile(x, y, c, 2) },
  { name: 'hedges', size: 250, reach: 500 * VIEW, ver: () => worldVer * 1e4 + (sim?.broken.size || 0), sig: (x, y) => __hedgesIn(x, y), draw: (x, y, c) => __hedges(x, y, c) },
  { name: 'doors', size: 600, reach: 900 * VIEW, dark: true, draw: (x, y, c) => __doors(x, y, 600, c, false) },
  { name: 'roofs', size: 1600, reach: 1500 * VIEW, dark: true, draw: (x, y, c) => __doors(x, y, 1600, c, true) },
  // buildings with a model of their own (sheds, factories, churches, piers, parking decks...): in detail, and from there on plainer
  { name: 'models', size: 500, reach: 1000 * VIEW, dark: true, sig: (x, y) => __modelsIn(x, y, 500), draw: (x, y, c) => __models(x, y, 500, c, true) },
  { name: 'models far', size: 1600, reach: 8800, inner: 1000 * VIEW, dark: true, sig: (x, y) => __modelsIn(x, y, 1600), draw: (x, y, c) => __models(x, y, 1600, c, false) }
];
// ---- litter: a tile waits until its unit's litter has been strewn
var __litR = 0, __litW = 0;
function __swept(x, y) { const Z = LCELL * 2; return !LITTER_Q.some(J => { const b = J.u.box; return !b || b.x < (x + 1) * Z && b.x + b.w > x * Z && b.y < (y + 1) * Z && b.y + b.h > y * Z; }); }
function __litterIn(G, x, y) { let n = 0; for (const [i, j] of [[0, 0], [1, 0], [0, 1], [1, 1]]) n += (G.get(W.hkey(x * 2 + i, y * 2 + j))?.n || 0) * (1 + i + 2 * j); return n; }
function __litterTile(x, y, c, which) { __litR = LCELL - .001; __litW = which; camFree = true; try { drawLitter({ x: (x * 2 + 1) * LCELL, y: (y * 2 + 1) * LCELL, z: c.z, sin: c.sin, cos: c.cos }); } finally { __litR = __litW = 0; camFree = false; } }
// ---- leaves on bushes and hedges: the trees' sprays (Trees.cs) as cards round a dark core. mat 8: world.gdshaderinc cuts them out
function __spray(p, n, up, w, h, o, col) {   // p: its stem; n: the way it faces; up: the way it grows; o: which way out of the bush, for the light
  const c = activeCamera, nl = Math.hypot(...n) || 1, X = [up[1] * n[2] - up[2] * n[1], up[2] * n[0] - up[0] * n[2], up[0] * n[1] - up[1] * n[0]], xl = Math.hypot(...X); if (xl < 1e-3) return; const ul = Math.hypot(...up), ol = Math.hypot(...o) || 1;
  const V = (a, b) => ({ x: p[0] + X[0] / xl * (a - .5) * w + up[0] / ul * b * h - c.x, y: p[1] + X[1] / xl * (a - .5) * w + up[1] / ul * b * h - c.y, z: p[2] + X[2] / xl * (a - .5) * w + up[2] / ul * b * h - c.z, sm: 1, nx: o[0] / ol, ny: o[1] / ol, nz: o[2] / ol, deep: a, lv: 1 - b });
  const A = V(0, 0), B = V(0, 1), C = V(1, 1), D = V(1, 0); GLR.tri(A, B, C, col[0], col[1], col[2], 1, null, 0, 0, 0, 8); GLR.tri(A, C, D, col[0], col[1], col[2], 1, null, 0, 0, 0, 8);
}
const __BUSH = ['#4b7b50', '#5a8b42', '#477838', '#6c9a4b', '#76782f'].map(c => rgbaColor(c));
function __bush(it) {
  const { x, y, z, s, a, t } = it, col = __BUSH[Math.floor(t * 97) % __BUSH.length], R = k => hash3(Math.round(x * 4), Math.round(y * 4), k), core = shade(t < .5 ? '#3f5f34' : '#4c6b3a', .4);
  ellipsoidW({ x, y, z: z + 1.7 * s }, [1, 0, 0], [0, 1, 0], 2.3 * s, 2.1 * s, 1.8 * s, 6, 3, core);
  for (const [cx, cy, cz, r, n, q] of [[x, y, z + 2.6 * s, 3.4 * s, 20, 0], [x + 3 * s, y + 1.5 * s, z + 2 * s, 2.5 * s, 11, 50]]) for (let i = 0; i < n; i++) {
    const h = 1 - 1.55 * (i + .5) / n, w = Math.sqrt(Math.max(0, 1 - h * h)), g = i * 2.39996 + a + q, d = [Math.cos(g) * w, Math.sin(g) * w, h], j = k => R(q + i * 5 + k) - .5, k = .8 + .4 * R(q + i * 5 + 4), size = (2.7 + 1.2 * R(q + i * 5 + 3)) * s;
    __spray([cx + d[0] * r * .55, cy + d[1] * r * .55, Math.max(z + .1, cz + d[2] * r * .45)], [d[0] + j(0), d[1] + j(1), d[2] * .6 + .5 + j(2)], [d[0] + j(1) * 1.2, d[1] + j(2) * 1.2, d[2] * .7 + .45], size, size, [d[0], d[1], d[2] + .5], col.map(v => v * k));
  }
}
let __hedgeLots = [], __hedgeVer = -1; const __segs = [];
function __hedgesIn(x, y) {   // the standing pieces of hedge whose middle is in the tile
  if (__hedgeVer !== __units) { __hedgeVer = __units; __hedgeLots = W.LOTS.filter(L => L.fence === 'hedge'); } __segs.length = 0; let h = 7; const Z = 250;
  for (const L of __hedgeLots) { if (L.x > (x + 1) * Z || L.x + L.w < x * Z || L.y > (y + 1) * Z || L.y + L.h < y * Z) continue; for (const g of W.fenceSegs(L)) { const mx = (g.x0 + g.x1) / 2, my = (g.y0 + g.y1) / 2; if (Math.floor(mx / Z) !== x || Math.floor(my / Z) !== y || fenceBreakOf(g.key)) continue; __segs.push(g); h = (h * 31 + Math.round(mx * 3 + my)) % 1e9; } }
  return h;
}
function __hedges(x, y) {
  __hedgesIn(x, y); const col = [rgbaColor('#4a7d3c'), rgbaColor('#55853f')];
  for (const g of __segs) {
    const l = Math.hypot(g.x1 - g.x0, g.y1 - g.y0); if (l < 1) continue; const ux = (g.x1 - g.x0) / l, uy = (g.y1 - g.y0) / l, vx = uy, vy = -ux, n = Math.max(1, Math.round(l / 3.4)), gz = Math.min(terrainHeight(g.x0, g.y0), terrainHeight(g.x1, g.y1));
    for (let i = 0; i < n; i++) for (let q = 0; q < 5; q++) {   // two rows up either side, one along the top
      const H = k => hash3(Math.round(g.x0 * 3) + i, Math.round(g.y0 * 3) + q, k), s = q < 2 ? 1 : q < 4 ? -1 : 0, at = l * (i + .2 + .6 * H(1)) / n, z = gz + (q === 4 ? 10.7 : q % 2 ? 5.6 : 1.4) + H(2) * (q === 4 ? .5 : 1.6), j = k => H(k) - .5, k = (q === 4 ? 1.08 : q % 2 ? .98 : .82) * (.85 + .3 * H(3)), size = q === 4 ? 3.6 + H(4) : 4 + 1.3 * H(4);
      __spray([g.x0 + ux * at + vx * s * 2.4 + (s ? 0 : vx * j(8) * 4), g.y0 + uy * at + vy * s * 2.4 + (s ? 0 : vy * j(8) * 4), z], s ? [vx * s + ux * j(5) * 1.3, vy * s + uy * j(5) * 1.3, .5 + j(6)] : [j(5) * .7, j(6) * .7, 1], s ? [vx * s * .28 + ux * j(7) * 2.2, vy * s * .28 + uy * j(7) * 2.2, .7] : [ux * (j(7) < 0 ? -1 : 1) + vx * j(9) * 1.4, uy * (j(7) < 0 ? -1 : 1) + vy * j(9) * 1.4, .16], size, size, [vx * s, vy * s, s ? .35 : 1], col[H(9) < .5 ? 0 : 1].map(v => v * k));
    }
  }
}
let __tileN = 0, __tilesTodo = 0; const __mine = [];
// the ones whose middle is in the tile; as a number that changes when they do
function __modelsIn(x, y, size) { let h = 7; __mine.length = 0; W.buildingsNear((x + .5) * size, (y + .5) * size, size * .52, b => { if ((b.model || b.deck || b.kind === 'pier') && !b.turbine && Math.floor((b.x + b.w / 2) / size) === x && Math.floor((b.y + b.h / 2) / size) === y) { __mine.push(b); h = (h * 31 + b.id * 7 + Math.round(b.x)) % 1e9; } }); return h; }
function __models(x, y, size, c, near) {
  const night = env.night > .3 && gridK > .5; __modelsIn(x, y, size); camFree = true;
  try {
    for (const b of __mine.slice()) {
      const X = b.x + b.w / 2, Y = b.y + b.h / 2, at = (dx, z) => Object.assign(Object.create(c), { x: X + dx, y: Y - 60, z });   // the drawing asks how far off you are; a deck is asked from above and from below
      if (b.deck) { drawDeck(b, at(-60, 1e5), night, near); drawDeck(b, at(-60, -1e5), night, near); } else drawModel(b, at(near ? -60 : -3000 * VIEW, b.top + 50), night, near);
      doorClose(); matLevel = emitLevel = toneLevel = 0;
    }
  } finally { camFree = false; }
}
// A town, a road or a piece of country has come or gone: what was made there before is to be looked at again. (worldVer only counts new games. By car
// the world comes long before it is near enough to be drawn; after a jump or in a fast aircraft it may not, and grass stood on roads that came later.)
var __units = 0;
function __unitCame(kind, u) {
  __units++; const b = u.box; if (!b) return; const off = (x, y, w) => Math.hypot(Math.max(b.x - x - w, 0, x - b.x - b.w), Math.max(b.y - y - w, 0, y - b.y - b.h));
  for (const K of __tiles_) if (K.all) for (const T of K.all.values()) if (off(T.x * K.size, T.y * K.size, K.size) < 60) T.ver = -1;
  for (const Y of __layers) if (Y.at !== undefined && off(Y.x, Y.y, 0) < (Y.reach || DRAW_FAR)) Y.ver = -1;
}
W.onUnits(__unitCame);
function __tileFrame(c) {
  const night = env.night > .3 && gridK > .5; __tileN++; __tilesTodo = 0;
  for (const K of __tiles_) {
    const VER = K.ver ? K.ver() : worldVer;
    const Z = K.size, all = K.all ||= new Map(), from = K.reach + 180, n = Math.ceil(from / Z) + 1, gx = Math.floor(c.x / Z), gy = Math.floor(c.y / Z), off = (x, y) => Math.hypot(Math.max(x * Z - c.x, 0, c.x - (x + 1) * Z), Math.max(y * Z - c.y, 0, c.y - (y + 1) * Z)); let pick = null, best = from, looks = 4;   // looks: whether the world's change was in the tile is asked of so many a step
    for (let x = gx - n; x <= gx + n; x++) for (let y = gy - n; y <= gy + n; y++) {
      const d = off(x, y); if (d >= best) continue; const T = all.get(W.hkey(x, y)); if (T && T.ver !== VER && K.sig) { if (looks-- <= 0) { if (!K.dark || T.night === night) continue; } else if (K.sig(x, y) === T.sig) { T.ver = VER; if (!K.dark || T.night === night) continue; } }
      if (!T || K.dark && T.night !== night || T.ver !== VER) { best = d; pick = [x, y]; }
    }
    for (const [k, T] of all) if (off(T.x, T.y) > from + 300) { if (T.mesh) host.Free(T.mesh.id); all.delete(k); }
    K.todo = pick ? 1 : 0; if (pick) __tilesTodo++;
    if (pick && (!K.ready || K.ready(...pick))) {
      const [x, y] = pick, k = W.hkey(x, y), old = all.get(k); let mesh = 0; __host.layerBegin(c, Math.round(c.x / 1000) * 1000, Math.round(c.y / 1000) * 1000); GLR.setLayer(0);
      try { K.draw(x, y, c); } catch (e) { console.warn('[tile] ' + K.name + ': ' + e.stack); } finally { mesh = __host.layerEnd(); doorClose(); polyZ = undefined; matLevel = emitLevel = toneLevel = 0; }
      all.set(k, { x, y, ver: VER, night, mesh, sig: K.sig?.(x, y) }); if (old?.mesh) host.Free(old.mesh.id);
    }
    for (const T of all.values()) if (T.mesh) __host.showLayer(T.mesh.id, K.reach, K.inner);
  }
}
// lakes and rivers: where they are as in the browser's drawWater, but each point knows how deep it is there (0 at the bank, 1 in the middle)
function __water(c) {
  const R = Math.max(DRAW_FAR + 600, farReach), box = { x: c.x - R, y: c.y - R, w: 2 * R, h: 2 * R }, P = (x, y, z, deep) => ({ x: x - c.x, y: y - c.y, z: z - c.z, deep }), put = (a, b, d, e, col, mat) => { for (const [i, j, k] of [[a, b, d], [a, d, e]]) GLR.tri(i, j, k, col[0], col[1], col[2], 1, null, lift, 0, 0, mat); }; let lift = 0;   // lift: a river lies in the ground, and is drawn a little nearer than it is, or the ground would cover its bends
  for (const L of W.lakesNear(box)) {
    const d = Math.hypot(L.x - c.x, L.y - c.y) - L.R; if (d > R) continue; const n = d < L.R * 2 ? 48 : 20, z = L.L + (L.dry ? .4 : 0), col = L.dry ? PLAYA_COL : L.m > .7 ? WATER_WET : WATER_COL, at = [0, .55, .85, .95, 1], deep = [1, 1, .55, .22, 0];
    for (let k = 0; k < n; k++) { const a = k / n * Math.PI * 2, b = (k + 1) / n * Math.PI * 2, q = (g, j) => P(L.x + Math.cos(g) * L.R * at[j], L.y + Math.sin(g) * L.R * at[j], z, deep[j]); for (let j = 0; j < 4; j++) put(q(a, j), q(a, j + 1), q(b, j + 1), q(b, j), col, L.dry ? 0 : 7); }
  }
  for (const V of W.riversNear(box)) {
    const Q = V.pts, n = Q.length; lift = 3; const nrm = i => { const a = Q[Math.max(0, i - 1)], b = Q[Math.min(n - 1, i + 1)], l = Math.hypot(b.x - a.x, b.y - a.y) || 1; return [-(b.y - a.y) / l, (b.x - a.x) / l]; };
    for (let i = 0; i < n - 1;) {
      const d = Math.hypot(Q[i].x - c.x, Q[i].y - c.y), j = Math.min(n - 1, i + (d > 14000 ? 4 : d > 6000 ? 2 : 1)); lift = 3 + d / 700; if (d < R) { const A = nrm(i), B = nrm(j), q = (k, N, s) => P(Q[k].x + N[0] * V.w[k] / 2 * s, Q[k].y + N[1] * V.w[k] / 2 * s, V.wl[k] + .35, 1 - Math.abs(s)); for (const [s, t] of [[-1, -.45], [-.45, 0], [0, .45], [.45, 1]]) put(q(i, A, s), q(i, A, t), q(j, B, t), q(j, B, s), WATER_COL, 7); }
      i = j;
    }
  }
}
// the glow over towns: for the six strongest, which way, how wide and how high (as tangents), how strong, its colour; and how deep in one you are
const __glow = new Float64Array(43);
function __glows(c) {
  __glow.fill(0); const L = c && env.night > .05 && gridK > .05 ? cityGlows(c) : null; if (!L) return __glow; let n = 0;
  for (const o of L) { const w = 1 - smooth01((o.d - o.G.rad * .35) / (o.G.rad * .6)); if (w * o.a > __glow[0]) __glow[0] = w * o.a; }
  for (const o of L.sort((p, q) => q.a - p.a)) { const G = o.G, k = o.a * smooth01((o.d - 1200) / (G.rad * .4)) * gridK; if (k < .01 || n >= 6) continue; const col = glowTint(G, 1 / 60); __glow.set([Math.atan2(o.dy, o.dx), (G.rad * 1.25 + 2500) / o.d, (G.rad * .45 + 1500) / o.d, k, col[0] / 255, col[1] / 255, col[2] / 255], 1 + n++ * 7); }
  __glow[0] *= gridK; return __glow;
}
// what of the wider world is still on its way and would be seen from here: towns and big roads within DRAW_FAR, and from high up the far
// towns within 2 km. The pictures wait for it. (Without it `todo` is 0 while the world is still being made: a place gone to at once had no highway.)
var __awayN = 0, __away = 0;
function __coming(c) {
  if (!c || --__awayN > 0) return __away; __awayN = 15; let n = 0; const R = farK > .05 ? 20000 : DRAW_FAR;
  for (const S of W.settlementsNear({ x: c.x - R, y: c.y - R, w: 2 * R, h: 2 * R }, 0)) if (W.unitOf(S.key)?.state !== 'ready' && (Math.hypot(S.cx - c.x, S.cy - c.y) < DRAW_FAR || !FAR_REC.has(S.key) && farK > .05)) n++;
  for (const H of W.highwaysNear({ x: c.x - DRAW_FAR, y: c.y - DRAW_FAR, w: 2 * DRAW_FAR, h: 2 * DRAW_FAR }, 0)) if (!H.ramp && H.pts.some((p, i) => i % 6 === 0 && Math.hypot(p.x - c.x, p.y - c.y) < DRAW_FAR - 500 && !W.isLoadedAt(p.x, p.y))) n++;
  return __away = n;
}
// With a ticket in your pocket: the railways round the other station, which would all be laid out in the step you arrive in (0.35 s after a skipped trip)
var __aheadTo = null, __aheadGen = null;
function __railAhead() {
  const R = status.rail; if (!R) return; if (__aheadTo !== R.to) { const S = W.stationByKey(R.to); if (!S) return; __aheadTo = R.to; __aheadGen = W.__lookAhead({ x: S.x - 3000, y: S.y - 3000, w: 6000, h: 6000 }); }
  if (__aheadGen) { const t0 = performance.now(); do if (__aheadGen.next().done) { __aheadGen = null; break; } while (performance.now() - t0 < 2); }
}
// is there open water near enough to be worth mirroring what is on the screen? Looked at twice a second
// The far ground's height depends on the railways, lakes and lanes there. One not laid out yet would be laid out all at once in the middle of
// a step (0.7 s for a railway); so it is done beforehand, a little a step, and the block of ground comes when it is ready.
var __farLate = 0; const __farDone = new Set(), __farGen = new Map();
function __farReady(key, x, y, size) {
  if (FAR_GROUND.has(key) || __farDone.has(key)) return true; __farLate++; if (farGroundSpent >= FAR_GROUND_MS) return false; const t0 = performance.now(); let g = __farGen.get(key); if (!g) { if (__farGen.size > 200) __farGen.clear(); __farGen.set(key, g = W.__lookAhead({ x, y, w: size, h: size })); }
  let done = false; while (performance.now() - t0 < FAR_GROUND_MS) if (g.next().done) { done = true; break; } farGroundSpent += performance.now() - t0; if (!done) return false; __farGen.delete(key); if (__farDone.size > 5000) __farDone.clear(); __farDone.add(key); return true;
}
var __wetN = 0, __shore = 0;
function __nearWater(c) {
  if (!c || --__wetN > 0) return __shore; __wetN = 30; const r = 3000 * VIEW; let m = 1e9; const box = { x: c.x - r, y: c.y - r, w: 2 * r, h: 2 * r };
  for (const L of W.lakesNear(box)) if (!L.dry) m = Math.min(m, Math.hypot(L.x - c.x, L.y - c.y) - L.R); if (m > r) for (const V of W.riversNear(box)) for (let i = 0; i < V.pts.length; i += 3) m = Math.min(m, Math.hypot(V.pts[i].x - c.x, V.pts[i].y - c.y)); return __shore = m < r ? 1 : 0;
}
var __layerMs;
function __layerFrame(c) {
  const t = performance.now(); let pick = null, most = 1;
  for (const Y of __layers) {
    if (Y.off) continue;
    const due = Y.at === undefined ? 99 : Math.max(Math.hypot(c.x - Y.x, c.y - Y.y) / Y.move, (t - Y.at) / 1000 / Y.s, Y.ver !== worldVer ? 1.01 : 0, Y.dark && Y.night !== (env.night > .3 && gridK > .5) ? 50 : 0, Y.sig && Y.sig() !== Y.k ? (Y.name === 'broken' ? 1e6 : 1e5) : 0);
    if (due > most) { most = due; pick = Y; }
  }
  if (pick) {
    const Y = pick, old = Y.mesh;
    __host.layerBegin(c, Math.round(c.x / 1000) * 1000, Math.round(c.y / 1000) * 1000); GLR.setLayer(0); deferredTrans = [];
    try { Y.draw(c); for (const f of deferredTrans) f(); } catch (e) { Y.off = true; console.warn('[layer] ' + Y.name + ' left out: ' + e.stack); }
    doorClose(); polyZ = undefined; matLevel = emitLevel = 0;
    Y.mesh = __host.layerEnd(); if (old) host.Free(old.id);
    Object.assign(Y, { x: c.x, y: c.y, at: t, ver: worldVer, k: Y.sig?.(), night: env.night > .3 && gridK > .5, ms: performance.now() - t });
  }
  for (const Y of __layers) if (Y.mesh) __host.showLayer(Y.mesh.id, Y.reach);
  __layerMs = performance.now() - t;
}
function __trees(c) {
  const todo = [];
  for (const L of TREE_UNITS.values()) for (const T of L) {
    const d = Math.hypot(Math.max(T.x - c.x, 0, c.x - T.x - TREE_TILE), Math.max(T.y - c.y, 0, c.y - T.y - TREE_TILE)); if (d >= 6800) continue;
    if (!T.pk) { T.dmin = d; todo.push(T); continue; }
    if (!T.gpu) { T.gpu = GLR.treeCreate(T.pk); GLR.trees(T.gpu, T.x, T.y); }
  }
  treeTodo = todo.length; todo.sort((a, b) => a.dmin - b.dmin);
  const until = performance.now() + TREE_MS; for (const T of todo) if (!treePack(T, until) || performance.now() >= until) break; else treeTodo--;
}
const __part = {}, __timed = (k, f) => { const t = performance.now(); f(); __part[k] = performance.now() - t; };
// ---- insides: the room is recorded once, whole, and stands far over its house, so that nothing of the town has to go for it. What would hide you is
// cut away in the shader (world.gdshaderinc, ROOM), which knows where you are: 1 what stands and hangs, 2 tall furniture, which only grows thin.
const __ROOM_Z = 30000; let __in = null;
function __roomMesh(I, which, c, B) {
  const G = (x, y, w, h, z0, z1, col, top = null) => inBox(x, y, w, h, z0, z1, col, top); __host.layerBegin({ x: c.x + B.x, y: c.y + B.y, z: c.z + __ROOM_Z }, B.x, B.y); GLR.setLayer(0); camFree = true;
  try {
    if (which === 0) {
      const FT = FLOOR_TEX(); for (const R of I.rooms) { const [tx, d] = FT[R.pattern] || [null, 1]; worldPolyT([{ x: R.x, y: R.y, z: 0 }, { x: R.x + R.w, y: R.y, z: 0 }, { x: R.x + R.w, y: R.y + R.h, z: 0 }, { x: R.x, y: R.y + R.h, z: 0 }], R.floor, shadeN(0, 0, 1), tx, 0, d, d); }
      for (const e of I.exits) { const Q = (a, o) => [e.x + e.ny * a + e.nx * o, e.y - e.nx * a + e.ny * o]; isoFlatPoly([Q(-14, 2), Q(14, 2), Q(14, 16), Q(-14, 16)], '#8d908b', 0, 0); }
      for (const it of I.items) if (it.flat) isoFlatPoly([[it.x, it.y], [it.x + it.w, it.y], [it.x + it.w, it.y + it.h], [it.x, it.y + it.h]], it.c, .3, 0);
      for (const w of I.walls) { const low = w.side === 'front' || w.side === 'right'; G(w.x, w.y, w.w, w.h, 0, 4.5, I.wallCol, '#55585c'); if (low) G(w.x - .45, w.y - .45, w.w + .9, w.h + .9, 0, 2.2, shade(I.wallCol, .7)); }
    }
    if (which === 1) {
      for (const w of I.walls) if (w.side !== 'front' && w.side !== 'right') { G(w.x, w.y, w.w, w.h, 0, IN_H, I.wallCol, '#2b2e32'); G(w.x - .45, w.y - .45, w.w + .9, w.h + .9, 0, 2.2, shade(I.wallCol, .7)); }
      const day = environment().day, sky = rgbStr(mix3([22, 30, 52], [150, 196, 222], day)), fr = '#e8e6e0';
      for (const w of I.windows) {
        const back = w.side === 'back', f = IN.T / 2 + .05, len = w.a1 - w.a0, bar = (a0, a1, d, z0, z1) => back ? G(a0, f - .2, a1 - a0, d, z0, z1, fr) : G(f - .2, a0, d, a1 - a0, z0, z1, fr); emitLevel = Math.round(80 + 140 * day);
        fp(back ? [{ x: w.a0, y: f, z: 9 }, { x: w.a1, y: f, z: 9 }, { x: w.a1, y: f, z: 23 }, { x: w.a0, y: f, z: 23 }] : [{ x: f, y: w.a0, z: 9 }, { x: f, y: w.a1, z: 9 }, { x: f, y: w.a1, z: 23 }, { x: f, y: w.a0, z: 23 }], sky, 1, 0); emitLevel = 0;
        bar(w.a0 - 1, w.a1 + 1, 2.2, 7.8, 9); bar(w.a0 - 1, w.a1 + 1, 1, 23, 24.2); bar(w.a0 - 1, w.a0, 1, 9, 23); bar(w.a1, w.a1 + 1, 1, 9, 23); bar(w.a0 + len / 2 - .4, w.a0 + len / 2 + .4, .9, 9, 23); bar(w.a0, w.a1, .9, 15.6, 16.3);
      }
      for (const d of I.doors || []) {
        const h = d.w / 2, jc = '#d8d4c8', L = d.w - 3, hx = d.vert ? d.x + d.swing * 2.4 : d.x + d.hinge * (h - 1.2), hy = d.vert ? d.y + d.hinge * (h - 1.2) : d.y + d.swing * 2.4;
        if (d.vert) { for (const s of [-1, 1]) G(d.x - 2.6, d.y + s * h - (s > 0 ? 1.2 : 0), 5.2, 1.2, 0, 23.5, jc); G(d.x - 2.6, d.y - h, 5.2, d.w, 22.3, IN_H, I.wallCol); G(d.swing > 0 ? hx : hx - L, hy - .5, L, 1, .3, 21, '#a07a50'); }
        else { for (const s of [-1, 1]) G(d.x + s * h - (s > 0 ? 1.2 : 0), d.y - 2.6, 1.2, 5.2, 0, 23.5, jc); G(d.x - h, d.y - 2.6, d.w, 5.2, 22.3, IN_H, I.wallCol); G(hx - .5, d.swing > 0 ? hy : hy - L, 1, L, .3, 21, '#a07a50'); }
      }
    }
    for (const it of I.items) {
      if (it.flat || which !== (it.onWall ? 1 : it.z1 > 17 ? 2 : 0)) continue; const cx = it.x + it.w / 2, cy = it.y + it.h / 2, col = it.glow || it.c; if (it.glow) emitLevel = 210;
      if (it.shape === 'pot') prismW({ x: cx, y: cy, z: it.z0 }, { x: cx, y: cy, z: it.z1 }, Math.min(it.w, it.h) / 2, Math.min(it.w, it.h) / 2 * .9, 10, [1, 0, 0], col, null, 0, true);
      else if (it.shape === 'leaf') ellipsoidW({ x: cx, y: cy, z: (it.z0 + it.z1) / 2 }, [1, 0, 0], [0, 1, 0], it.w / 2, it.h / 2, (it.z1 - it.z0) / 2, 8, 5, col); else G(it.x, it.y, it.w, it.h, it.z0, it.z1, col); emitLevel = 0;
    }
  } finally { camFree = false; emitLevel = matLevel = 0; }
  return __host.layerEnd(4);
}
function __room(dt) {
  const I = me.inside.I, b = me.inside.b, B = { x: Math.round(b.x), y: Math.round(b.y) }, px = me.ix, py = me.iy, e0 = applyWeather(environment()), kk = 1 - Math.exp(-dt * 8);
  if (ISO.lastIn !== I) { ISO.tx = px; ISO.ty = py; } ISO.lastIn = I; ISO.k = Math.max(2.8, Math.min(8, ch / 160)) * ISO.zoom; ISO.tx += (px - ISO.tx) * kk; ISO.ty += (py - ISO.ty) * kk;
  const D = 900, cp = Math.cos(ISO_PITCH), sp = Math.sin(ISO_PITCH), cy = Math.cos(ISO_H), sy = Math.sin(ISO_H), c = { x: ISO.tx - cy * cp * D, y: ISO.ty - sy * cp * D, z: 10 - sp * D, yaw: ISO_H, pitch: ISO_PITCH, roll: 0, cos: cy, sin: sy };   // (nearer than the browser's 300 m, with the same size on the screen: a little perspective)
  activeCamera = c; frameFocal = ISO.k * D; frameCenter = ch * .54; fPC = cp; fPS = sp; frameHorizon = frameCenter + Math.tan(ISO_PITCH) * frameFocal; frameBack = D * 2; frustumK = 10;
  env = { ...e0, night: 0, dusk: 0, wet: 0, rain: 0, shadowK: 1, fogStart: 1e6, fogEnd: 2e6 }; setupFrameLighting(); glFrame.shadow = null; polyZ = undefined;
  const lit = Math.round(e0.day * 12); if (!__in || __in.I !== I || __in.lit !== lit) { const old = __in; __in = { I, lit, L: [0, 1, 2].map(k => old && old.I === I && k !== 1 ? old.L[k] : __roomMesh(I, k, c, B)) }; if (old) old.L.forEach((M, k) => { if (M && M !== __in.L[k]) host.Free(M.id); }); }
  __in.L.forEach((M, k) => { if (M) __host.showLayer(M.id, k); });
  GLR.personShift(B.x, B.y, __ROOM_Z); __levelK = 1e-6;   // (everybody at the closest level: a room is all there is to draw)
  const wet = wx.rain; wx.rain = 0;   // (no umbrellas and hoods up in here)
  for (const p of isoPeople(I)) { p.a = p.a0 + (p.sit ? 0 : Math.sin(elapsed * .5 + p.ri) * .3); drawPerson(p, 2); }
  { const v = Math.hypot(me.ivx || 0, me.ivy || 0); isoAvatar.phase = (isoAvatar.phase || 0) + dt * strideRate(v); Object.assign(isoAvatar, localAvatar, { x: px, y: py, z: 0, a: me.ia ?? -Math.PI / 2, speed: v, phase: isoAvatar.phase, sit: 0 }); drawPerson(isoAvatar, 2); }
  wx.rain = wet; GLR.personShift(0, 0, 0); __levelK = 1; const cw_ = { ...c, x: c.x + B.x, y: c.y + B.y, z: c.z + __ROOM_Z }; __lo = true; __host.looseFrom(cw_);
  for (const e of I.exits) { const Q = (a, o) => [e.x + e.ny * a + e.nx * o, e.y - e.nx * a + e.ny * o], q = Math.sin(elapsed * 3) * .8 - 8; emitLevel = 220; for (const s of [-5, 5]) isoFlatPoly([Q(s, q - 2), Q(0, q + 3), Q(0, q + 6), Q(s, q + 1)], '#40be78', .5, 1); emitLevel = 0; }
  if (I.till) { const z = 30 + Math.sin(elapsed * 4) * 1.2, x = I.till.x, y = I.till.y - 16, r = 2 * Math.SQRT1_2; emitLevel = 255; fp([{ x: x - r, y: y + r, z }, { x, y, z: z - 3 }, { x: x + r, y: y - r, z }, { x, y, z: z + 3 }], '#ffd24a', 1, 1); emitLevel = 0; }   // the counter where you pay
  __lo = false; __host.looseFrom(null); const S = LL.room; __lights = I.lights.map(l => ({ x: l.x + B.x, y: l.y + B.y, z: IN_H - 2 + __ROOM_Z, reach: l.r * 1.7, fall: l.r * .5, r: ROOM_LIGHT[0] * S.k, g: ROOM_LIGHT[1] * S.k, b: ROOM_LIGHT[2] * S.k, cone: { dx: 0, dy: 0, dz: -1, cos: S.cos } }));
  gpsTick(); __radar(); __marks.a.length = __marks.words.length = 0; activeCamera = cw_; __roomAt = [1, px + B.x, py + B.y, e0.day];
}
var __roomAt = [0, 0, 0, 0];
function __render(dt) {
  if (me?.inside?.I) { __room(dt); return; } __roomAt[0] = 0; if (__in) { for (const M of __in.L) if (M) host.Free(M.id); __in = null; }
  env = applyWeather(environment());
  const c = cameraState(); activeCamera = c; setFarReach(c);
  frameFocal = Math.min(cw, ch) * 1.08 * fovScale * (inCab(viewVeh()) ? .8 : 1); frameCenter = ch * .405;
  const P = clamp(c.pitch, -1.53, 1.53); fPC = Math.cos(P); fPS = Math.sin(P); frameHorizon = frameCenter + Math.tan(P) * frameFocal;
  frameBack = 400; frustumK = (cw * .5 / frameFocal) * 1.6 / Math.max(.3, fPC) + .3;
  setupFrameLighting(); glFrame.shadow = null; STACKS_DRAWN.length = 0; FAR_STACKS.length = 0;
  __all = true;
  __timed('ground', () => { __farLate = 0; farGroundFrame(); drawFarTerrain(c); drawTerrain(c); drawFarRoads(c); });
  __timed('far', () => { __host.looseFrom(env.night > .3 ? c : null); __tiles = 3; __miss = 0; drawFarTowns(c); __lo = false; __host.looseFrom(null); });
  __timed('props', () => propFrame(c));
  __timed('buildings', () => drawBuildingChunks(c, env.night > .3 && gridK > .5, performance.now()));
  __timed('trees', () => __trees(c));
  __timed('layers', () => { __laterWork(2); __countDowns(); __layerFrame(c); __falling(c); });
  __timed('grass', () => __tileFrame(c));
  __all = false;
  __timed('vehicles', () => {
    deferredTrans = [];   // (what turns too fast to be seen, the interceptor's wake: drawn with the loose things)
    const night = env.night > .3;
    for (const v of vehicles) {
      if (v.hidden || cameraMode === 'first' && v === currentVehicle && !inCab(v)) continue;
      const d2 = (v.x - c.x) ** 2 + (v.y - c.y) ** 2, far = isAir(v.type) ? 7000 : v.dormant ? 2600 * VIEW : 7000; if (d2 > far * far || !inFrustum(v.x, v.y, 150)) continue;
      drawVehicle(v, night, c, true);
      if (VIEW > 1 && night && d2 > (1750 * VIEW) ** 2 && !isAir(v.type) && lampsOn(v)) { __lo = true; __host.looseFrom(c); farCarLamps(v, c, smooth01((Math.sqrt(d2) - 1750 * VIEW) / 150) * (1 - smooth01((Math.sqrt(d2) - 6300) / 700))); __lo = false; __host.looseFrom(null); }
    }
  });
  __timed('people', () => __people(c));
  __timed('trains', () => __trains(c));
  __timed('loose', () => {
    const last = deferredTrans; deferredTrans = [];
    __lo = true; __host.looseFrom(c); emitLevel = matLevel = toneLevel = 0;
    drawAirportLights(c); if (env.night > .3) drawExpressLamps(c); drawFarTurbines(c); __turbines(c); if (env.night > .3) __beacons(c); drawSkids(c); blaze.ground(); drawWorldEdge(c, env.night > .3); __signals(c); drawDebris(c); drawPropEffects(); __plumes(c); drawParticles(c); blaze.draw(c); if (!currentVehicle && me.chute) drawChute(localAvatar.x, localAvatar.y, localAvatar.z ?? me.z ?? groundZ(me.x, me.y), me.a);
    for (const f of last) f(); drawGpsRibbon(c); { const T = objectiveTarget(); if (T && !T.noBeam && Math.hypot(T.x - c.x, T.y - c.y) < DRAW_FAR) beam(T.x, T.y, T.beam, 420); }
    __lo = false; __host.looseFrom(null); emitLevel = matLevel = toneLevel = 0;
  });
  __timed('hud', () => __hud(c, dt));
  // the standing lights all round: what is behind you is lit when you turn
  __timed('lights', () => { __lights = env.night > .2 ? (gatherLights(c, env.night), LL_LIST) : []; if (env.night > .05) { __all = true; __statics(c); __all = false; } });
}
// ---- everyone on foot, at a wheel, getting in or out: as the browser's drawObjects has them, after the vehicles
// A person, `share` of the screen door. Over the last eighth before a level of detail ends, the next one has a growing part of the door.
var __levelK = 1;
// Whose bones they are, for the blend between two steps. A walker's `ri` is the road they are on, which others are on too: each has a number of their own, from 8 million
// up (a Float32 is exact to 16). A driver's `ri` is made of the vehicle's number and stays.
var __folk = false, __whoN = 0; const __whos = new WeakMap(); function __who(p) { let k = __whos.get(p); if (k === undefined) __whos.set(p, k = 8e6 + (__whoN = (__whoN + 1) % 8e6)); return k; }
function __person(p, d, share, c = activeCamera, lod) {
  if (d < 400 * VIEW) d = Math.hypot(d, (p.z !== undefined ? p.z : groundZ(p.x, p.y)) + 10 - c.z); const at = d / VIEW; lod = at < 360 ? 2 : at < 850 ? 1 : 0; const end = at < 80 ? 80 : at < 360 ? 360 : 0, t = end && at > end * .875 ? (at / end - .875) / .125 : 0;   // (people.json: from 8 and from 36 m)
  if (share <= .01) return; if (t <= 0) { GLR.personFade(share); drawPerson(p, lod); GLR.personFade(1); return; }
  GLR.personFade(Math.min(share, 1 - t)); drawPerson(p, lod); __levelK = 1.35; GLR.personFade(-(1 - t)); if (share > .99) drawPerson(p, end === 360 ? Math.min(lod, 1) : lod); __levelK = 1; GLR.personFade(1);
}
function __people(c) {
  const near = (p, reach) => { if (p.hidden) return; const d2 = (p.x - c.x) ** 2 + (p.y - c.y) ** 2, R = reach * VIEW; if (d2 >= R * R || !inFrustum(p.x, p.y, 20)) return; __person(p, Math.sqrt(d2), 1 - smooth01((Math.sqrt(d2) / R - .85) / .15)); };
  __folk = true; for (const p of peds) near(p, 3000); for (const p of ambient) near(p, 1200); for (const p of stagePeople) near(p, 3000); __folk = false;
  if (currentVehicle !== boardPrev.v) { if (currentVehicle && !boardPrev.v) boardAnim(localAvatar, 'in', currentVehicle, boardPrev.foot); else if (!currentVehicle && boardPrev.v) boardAnim(localAvatar, 'out', boardPrev.v); boardPrev.v = currentVehicle; }
  if (!currentVehicle) boardPrev.foot = { x: localAvatar.x, y: localAvatar.y };
  for (const f of SEATED) { const d = Math.hypot(f.x - c.x, f.y - c.y); if (f.player) drawPerson(f, 2); else __person(f, d, 1 - smooth01((d / VIEW - 480) / 110)); } SEATED.length = 0;   // (a driver is there from 60 m on: softly)
  for (const [who, B] of BOARD) { if (who === localAvatar && cameraMode !== 'third') { BOARD.delete(who); continue; } if (inFrustum(B.v.x, B.v.y, 60) && (B.v.x - c.x) ** 2 + (B.v.y - c.y) ** 2 < 900 * 900) drawBoarding(who, B); else if (nowS() - B.t0 > 2) BOARD.delete(who); }
  if (cameraMode === 'third' && !currentVehicle && !riding && !me.hidden && !me.inside && !boardingOf(localAvatar, 'out') && inFrustum(localAvatar.x, localAvatar.y, 28)) drawPerson(localAvatar, 2);
}
var __lights;
// ---- lines over the picture, the radar, and the marks that belong to a place in the world (those go over as places: Hud.cs puts them on the picture)
// the radar every other step, or the map in its place while that is open: its list of places anew every two seconds, as render() has it
const __mapCtx = document.getElementById('bigMapCanvas').getContext('2d'); let __mapEnd = 0, __mapOne = false; globalThis.__mapTime = () => { if (__mapOne) { __mapOne = false; return true; } return performance.now() < __mapEnd; };   // (big-map.js: lakes and tiles, as many as there is time for, one at least)
function __radar() {
  __railAhead();
  if (!bigMap.mapOpen) { if (__mapCtx.n) __mapCtx.reset(); if (++__hudN & 1) { mctx.reset(); drawMinimap(); } return; }
  if (elapsed - bm.poiAt > 2) { const S = bm.sel; bm.pois = gatherPois(); bm.poiAt = elapsed; if (S && S.kind !== 'pin') bm.sel = bm.pois.find(q => q.kind === S.kind && Math.abs(q.x - S.x) < 1 && Math.abs(q.y - S.y) < 1) || S; renderBmSide(); }
  __mapOne = true; __mapEnd = performance.now() + 5; __mapCtx.reset(); drawBigMap();
}
var __hudN = 0; const __marks = { a: [], words: [] };
function __hud(c, dt) {
  gpsTick(); __radar(); if (cameraMode !== 'third') drawFirstPersonOverlay(c); drawSpeedFx(); drawCountdown(dt); const M = __marks; M.a.length = M.words.length = 0; if (cart.labels?.()) return;
  const put = (x, y, z, kind, k, col, text) => { const v = parseInt(col.slice(1), 16); M.a.push(x, y, z, kind, k, v >> 16, v & 65535); M.words.push(text); };
  const T = objectiveTarget(); if (T) put(T.x, T.y, terrainHeight(T.x, T.y) + 70, 0, 1, T.color, `${T.label ? T.label + ' · ' : ''}${Math.round(Math.hypot(T.x - c.x, T.y - c.y) * WORLD_TO_METERS)} m`);
  for (const m of MECHANICS) { const d = Math.hypot(m.cx - c.x, m.cy - c.y); if (d < 700) put(m.cx, m.cy, m.building.base + 48, 1, clamp((700 - d) / 200, 0, 1), '#e9f7ee', '🔧 ' + m.name); }
}
// ---- the drive that drives itself (F9): the same roads at the same speeds every time, whatever the machine
var __drive;
function __driveStart(seconds) {
  const v = currentVehicle; if (!v) return 'get in a car first';
  const here = W.roadHere(v.x, v.y, v.z, 900) || W.nearestRoadSample(v.x, v.y, 1800); if (!here) return 'no road here';
  const from = { x: v.x, y: v.y }, S = [...W.layouts().values()].filter(L => L.civic?.w > 0).map(L => ({ x: L.civic.x, y: L.civic.y })).sort((a, b) => Math.hypot(a.x - v.x, a.y - v.y) - Math.hypot(b.x - v.x, b.y - v.y));
  const up = W.roadPaths.filter(r => r && r.raised && r.len > 3000).sort((a, b) => a.index - b.index)[0], homes = buildings.filter(b => b.house).map(b => ({ x: b.x, y: b.y, d: Math.hypot(b.x - v.x, b.y - v.y) })).filter(b => b.d > 4000).sort((a, b) => a.d - b.d || a.x - b.x)[0];
  const stops = []; if (S[0]) stops.push(['downtown', W.nearestRoadSample(S[0].x, S[0].y, 1800)]);
  if (up) { const s = q => ({ ri: up.index, s: up.len * q }); stops.push(['expressway', s(.1)], ['expressway', s(.8)]); }
  if (homes) stops.push(['suburbs', W.nearestRoadSample(homes.x, homes.y, 1800)]); stops.push(['back', here]);
  const pts = [], names = []; let at = here;
  for (const [name, to] of stops) { const r = to && W.findRoute(at.ri, at.s, to.ri, to.s); if (!r) continue; for (const p of W.routePoints(r, 30)) { pts.push(p); names.push(name); } at = to; }
  if (pts.length < 10) return 'no way round found';
  let len = 0; const run = pts.map((p, i) => { if (i) len += Math.hypot(p.x - pts[i - 1].x, p.y - pts[i - 1].y); return len; });
  __drive = { v, pts, run, names, len, t: 0, T: seconds, k: 0, a: v.a, clock: sim.clock, places: [...new Set(names)] };
  return `${(len / 10000).toFixed(1)} km in ${seconds} s, ${Math.round(len / 10 / seconds * 3.6)} km/h: ${__drive.places.join(', ')}`;
}
// ---- the journey (F4): along the interstate into the night, round a far city, and back through the air into the morning
const __LEGS = ['motorway', 'to the city', 'city', 'flight'];
function __journeyStart(km = 100, kmh = 400) {
  const v = currentVehicle; if (!v) return 'get in a car first';
  const H = W.interstatesNear({ x: v.x - 30000, y: v.y - 30000, w: 60000, h: 60000 }).filter(H => H.dir === 1).sort((a, b) => Math.hypot(a.pts[0].x - v.x, a.pts[0].y - v.y) - Math.hypot(b.pts[0].x - v.x, b.pts[0].y - v.y))[0]; if (!H) return 'no interstate near';
  __drive = { v, journey: true, leg: 0, legs: [km * 1e4], done: 0, s: 0, t: 0, T: 1, share: 0, H, pts: H.pts.slice(), speed: kmh / .36, k: 0, at: 0, a: v.a, clock: sim.clock, home: { x: v.x, y: v.y }, from: 0, hours: 0, city: '' };
  return `${km} km in the car at ${kmh} km/h, a city, and back by air`;
}
function __journeyPut(D, x, y, z, a, speed, air) {
  const v = D.v; v.damage = 0; v.fire = undefined; v.rb = undefined; v.roll = 0; v.hidden = !!air; if (air) v.pitch = 0;   // (in the air it only goes along)
  v.x = x; v.y = y; v.z = z; v.vz = 0; v.a = a; v.speed = speed; v.vx = Math.cos(a) * speed; v.vy = Math.sin(a) * speed;
}
function __journeyStep(dt) {
  const D = __drive, step = D.speed * dt, hour = h => { sim.clock = (h * 60) % 1440; };
  if (D.leg === 0) {   // on the right-hand carriageway, piece after piece of the interstate
    D.s += step; D.done += step; let a = D.pts[D.k], b = D.pts[D.k + 1], l = Math.hypot(b.x - a.x, b.y - a.y);
    while (D.s - D.at > l) {
      D.at += l; D.k++; if (D.k > 200) { D.pts.splice(0, 150); D.k -= 150; }
      if (D.k > D.pts.length - 40) { const e = D.pts[D.pts.length - 1], N = W.interstatesNear({ x: e.x - 2000, y: e.y - 2000, w: 4000, h: 4000 }).find(q => q.dir === 1 && q.b === D.H.b + 1); if (N) { D.H = N; D.pts.push(...N.pts.slice(1)); } else if (D.k > D.pts.length - 3) { D.done = 1e12; break; } }
      a = D.pts[D.k]; b = D.pts[D.k + 1]; l = Math.hypot(b.x - a.x, b.y - a.y);
    }
    const q = clamp((D.s - D.at) / l, 0, 1), ux = (b.x - a.x) / l, uy = (b.y - a.y) / l, x = a.x + (b.x - a.x) * q - uy * W.IST.off, y = a.y + (b.y - a.y) * q + ux * W.IST.off, z = W.istDeckZ(x, y, 1) ?? groundZ(x, y);
    D.a = angleWrap(D.a + angleWrap(Math.atan2(uy, ux) - D.a) * (1 - Math.exp(-dt * 5))); __journeyPut(D, x, y, z, D.a, D.speed); hour(13 + 10 * Math.min(1, D.done / D.legs[0])); D.share = .6 * Math.min(1, D.done / D.legs[0]);
    if (D.done >= D.legs[0]) {
      const S = W.settlementsNear({ x: x - 45000, y: y - 45000, w: 90000, h: 90000 }, 0).filter(S => S.kind === 'city').sort((p, r) => Math.hypot(p.cx - x, p.cy - y) - Math.hypot(r.cx - x, r.cy - y))[0]; D.leg = 1; D.S = S; D.city = S?.name || ''; D.p = { x, y, z: z + 60 };
    }
  } else if (D.leg === 1) {   // over the houses to the middle of it, no higher than its towers
    const S = D.S, dx = S.cx - D.p.x, dy = S.cy - D.p.y, d = Math.hypot(dx, dy), go = Math.min(d, 1100 * dt); D.p.x += dx / (d || 1) * go; D.p.y += dy / (d || 1) * go; D.done += go; D.p.z += (groundZ(D.p.x, D.p.y) + (d < 2500 ? 500 : 900) - D.p.z) * (1 - Math.exp(-dt)); __pm.cam(D.p.x, D.p.y, D.p.z, Math.atan2(dy, dx), -.2); __journeyPut(D, D.p.x, D.p.y, D.p.z - 40, Math.atan2(dy, dx), 0, true); hour(23); D.share = .62;
    if (d < 1500) { D.wait = (D.wait || 0) + dt; const r = W.nearestRoadSample(S.cx, S.cy, 3000); if (r && W.unitOf(S.key)?.state === 'ready' || D.wait > 60) { __pm.cam(); if (r) { const p = sampleRoad(roadPaths[r.ri], r.s); __journeyPut(D, p.x, p.y, groundZ(p.x, p.y), Math.atan2(p.ty, p.tx), 0); }
      const keep = D, said = r ? __driveStart(180) : ''; keep.round = said.includes('km in') ? __drive : null; __drive = keep; keep.leg = keep.round ? 2 : 3; if (!keep.round) console.warn('[journey] no way round ' + keep.city + ': ' + said); } }
  } else if (D.leg === 2) {   // the round the test drive takes, in this city and at night
    const R = D.round; __drive = R; __driveStep(dt); const over = !__drive; __drive = D; D.done += R.len / R.T * dt; hour(23.5); D.share = .65 + .1 * Math.min(1, R.t / R.T); if (over) { D.leg = 3; D.p = null; }
  } else {   // home in a straight line at 1,000 km/h, up to 1,200 m, and through the dawn
    const F = D.p ||= { x: D.v.x, y: D.v.y, z: D.v.z + 60, all: Math.hypot(D.home.x - D.v.x, D.home.y - D.v.y), gone: 0 }, dx = D.home.x - F.x, dy = D.home.y - F.y, d = Math.hypot(dx, dy), go = Math.min(d, 2778 * dt * smooth01((Math.min(d, F.gone) + 1500) / 8000) + 1), a = Math.atan2(dy, dx); F.x += dx / (d || 1) * go; F.y += dy / (d || 1) * go; F.gone += go; D.done += go;
    const up = 300 + 11700 * smooth01(Math.min(F.gone, d) / 40000); F.z += (groundZ(F.x, F.y) + up - F.z) * (1 - Math.exp(-dt * .7)); __pm.cam(F.x, F.y, F.z, a, -.12); __journeyPut(D, F.x, F.y, F.z - 40, a, 0, true); hour(24 + 8 * F.gone / Math.max(1, F.all)); D.share = .75 + .25 * F.gone / Math.max(1, F.all);
    if (d < 40) { __pm.cam(); const r = W.nearestRoadSample(D.home.x, D.home.y, 3000), p = r ? sampleRoad(roadPaths[r.ri], r.s) : D.home; __journeyPut(D, p.x, p.y, groundZ(p.x, p.y), 0, 0); sim.clock = D.clock; __drive = null; return; }
  }
  D.t = Math.min(D.share, .9999); D.T = 1;   // (what the readout and the log go by)
}
// ---- the walk (F2): on foot through the middle of town, by the keys, along the pavements and past whatever is in the way; the first half at midday, the
// second in the rain at night; five times into a building on the way. Whoever gets stuck is put back on the way.
function __walkStart(seconds) {
  if (currentVehicle) return 'get out first'; const S = [...W.layouts().values()].filter(L => L.civic?.w > 0).sort((a, b) => Math.hypot(a.civic.x - me.x, a.civic.y - me.y) - Math.hypot(b.civic.x - me.x, b.civic.y - me.y))[0]; if (!S) return 'no town here';
  const o = { x: S.civic.x + S.civic.w / 2, y: S.civic.y + S.civic.h / 2 }, need = seconds * 64, pts = []; let at = W.nearestRoadSample(o.x, o.y, 2500), len = 0; if (!at) return 'no road here'; const first = at;
  for (let i = 0; i < 60 && len < need; i++) {
    const a = i * 2.39996, to = W.nearestRoadSample(o.x + Math.cos(a) * (1200 + i % 3 * 900), o.y + Math.sin(a) * (1200 + i % 3 * 900), 900), r = to && to.ri !== at.ri && !roadPaths[to.ri].raised && !roadPaths[to.ri].ist && W.findRoute(at.ri, at.s, to.ri, to.s); if (!r) continue;
    for (const p of W.routePoints(r, 30)) { const q = pts[pts.length - 1]; if (q) { const l = Math.hypot(p.x - q.x, p.y - q.y); if (l < 1) continue; len += l; } pts.push({ x: p.x, y: p.y }); } at = to;
  }
  if (pts.length < 20) return 'no way round found';
  const n = pts.map((p, i) => { const a = pts[Math.max(0, i - 1)], b = pts[Math.min(pts.length - 1, i + 1)], l = Math.hypot(b.x - a.x, b.y - a.y) || 1, w = W.nearestRoadSample(p.x, p.y, 120), h = w ? W.halfAt(roadPaths[w.ri], w.s) + 14 : 40; return { x: p.x - (b.y - a.y) / l * h, y: p.y + (b.x - a.x) / l * h }; });
  me.x = n[0].x; me.y = n[0].y; me.z = undefined; me.vx = me.vy = 0; __drive = { journey: true, walk: true, leg: 0, done: 0, t: 0, T: seconds, pts: n, k: 1, still: 0, put: 0, hits: 0, stops: [.08, .2, .36, .62, .84], into: 0, inFor: 0, clock: sim.clock, been: [], tried: new Set() };
  return `${(len / 10000).toFixed(1)} km of pavement in the middle of ${S.name}, ${Math.round(seconds / 60)} minutes on foot`;
}
function __walkKeys(o) { for (const k of ['KeyW', 'KeyA', 'KeyS', 'KeyD', 'ShiftLeft']) keys[k] = !!o[k]; }
function __walkStep(dt) {
  const D = __drive; D.t += dt; const s = D.t / D.T, night = s > .5; if (D.night !== night) { D.night = night; __pm.weather(night ? 'rain' : 'clear'); } sim.clock = night ? 23 * 60 : 13 * 60; if (me.dead) { me.dead = 0; me.hidden = false; D.hits++; }
  if (D.t >= D.T && !me.inside) { __walkKeys({}); __pm.weather(null); sim.clock = D.clock; D.over = `${(D.done / 10000).toFixed(1)} km walked, in ${D.been.length} buildings (${D.been.join(', ')}), ${D.put} times put back on the way, ${D.hits} times run over`; __walkSaid = D.over; __drive = null; return; }
  if (me.inside?.I) {   // about the room, another way every second and a half, and out again after a while
    D.leg = night ? 3 : 1; D.inFor += dt; const w = Math.floor(D.inFor / 1.5) % 4; __walkKeys({ KeyW: w === 0 || w === 1, KeyD: w === 1 || w === 2, KeyS: w === 2 || w === 3, KeyA: w === 3 });
    if (D.inFor > 20 || s >= 1) { const e = me.inside.I.exits[0]; me.ix = e.x; me.iy = e.y; __walkKeys({}); sendAction({ t: 'e' }); } return;
  }
  if (D.inFor > 0) { D.inFor = 0; D.k = D.back; me.x = D.pts[D.k].x; me.y = D.pts[D.k].y; me.z = undefined; me.vx = me.vy = 0; }
  D.leg = night ? 2 : 0;
  if (D.into < D.stops.length && s >= D.stops[D.into] - .02) {   // the nearest building there is a way into, another kind each time if there is one near: one looked at in a step, some seconds ahead
    if (!D.look) { D.look = []; D.go = null; W.buildingsNear(me.x, me.y, 1500, b => { if (!b.deck && !b.turbine && !D.tried.has(b.id)) D.look.push(b); }); D.look.sort((a, b) => Math.hypot(a.x - me.x, a.y - me.y) - Math.hypot(b.x - me.x, b.y - me.y)); D.look.length = Math.min(D.look.length, 40); }
    const b = D.look.shift(); if (b) { try { const d = W.doorsOf(b)[0], I = d && W.interiorFor(b, d); if (I) { D.go ||= [b, d, I]; if (!D.been.includes(I.label)) { D.go = [b, d, I]; D.look.length = 0; } } } catch { } }
    if (s >= D.stops[D.into]) { const go = D.go; D.look = null; D.into++; if (go) { const p = W.doorPost(go[0], go[1]); D.tried.add(go[0].id); D.been.push(go[2].label); D.back = D.k; me.x = p.x; me.y = p.y; me.z = undefined; me.vx = me.vy = 0; __walkKeys({}); sendAction({ t: 'e' }); D.inFor = .001; return; } }
  }
  const p = D.pts[D.k], d = Math.hypot(p.x - me.x, p.y - me.y), was = D.at || me; D.done += Math.hypot(me.x - was.x, me.y - was.y) < 40 ? Math.hypot(me.x - was.x, me.y - was.y) : 0; D.at = { x: me.x, y: me.y }; if (d < 26) { D.k = D.k + 1 < D.pts.length ? D.k + 1 : 1; D.best = 1e9; D.still = 0; return; }
  if (d < (D.best ?? 1e9) - 2) { D.best = d; D.still = 0; } else D.still += dt; if (D.still > 2.5 || d > 400) { me.x = p.x; me.y = p.y; me.z = undefined; me.vx = me.vy = 0; D.put++; D.still = 0; D.best = 1e9; return; }
  footLookYaw = angleWrap(footLookYaw + angleWrap(Math.atan2(p.y - me.y, p.x - me.x) - footLookYaw) * (1 - Math.exp(-dt * 6))); __walkKeys({ KeyW: true, ShiftLeft: Math.floor(D.t / 12) % 4 === 3 });   // (a run now and then)
}
var __walkSaid = '';
function __driveStep(dt) {
  const D = __drive; if (!D) return; if (D.walk) return __walkStep(dt); if (D.journey) return __journeyStep(dt); D.t += dt; const s = D.len * Math.min(1, D.t / D.T);
  while (D.k < D.pts.length - 2 && D.run[D.k + 1] < s) D.k++;
  const a = D.pts[D.k], b = D.pts[D.k + 1], q = clamp((s - D.run[D.k]) / Math.max(1e-6, D.run[D.k + 1] - D.run[D.k]), 0, 1), v = D.v, far = D.pts[Math.min(D.pts.length - 1, D.k + 3)];
  const x = a.x + (b.x - a.x) * q, y = a.y + (b.y - a.y) * q, want = Math.atan2(far.y - y, far.x - x); if (Math.hypot(far.x - x, far.y - y) > 5) D.a = angleWrap(D.a + angleWrap(want - D.a) * (1 - Math.exp(-dt * 5)));
  v.damage = 0; v.fire = undefined;   // a test car: what it hits on the way must not end the test in flames
  v.x = x; v.y = y; if (a.z !== undefined && b.z !== undefined) v.z = a.z + (b.z - a.z) * q; v.a = D.a; v.speed = D.len / D.T; v.vx = Math.cos(D.a) * v.speed; v.vy = Math.sin(D.a) * v.speed;
  // half by day, half by night
  sim.clock = D.t < D.T / 2 ? 13 * 60 : 22 * 60;
  if (D.t >= D.T) { sim.clock = D.clock; __drive = null; }
}
// ---- the title and the pause screen: what is Godot's in them, and what differs from a page
var __built; const __do = what => globalThis.host.Write?.('', 4, what), __on = (id, f) => document.getElementById(id).addEventListener('click', f);
for (const [id, what] of [['gQuality', 'quality'], ['gFull', 'full'], ['gSync', 'sync'], ['gMouse', 'mouse'], ['gHud', 'hud'], ['gSize', 'size'], ['gAll', 'all'], ['gEffects', 'effects'], ['gRadio', 'radio'], ['gQuit', 'quit'], ['gLeave', 'quit'], ['gBring', 'bring']]) __on(id, () => __do(what));
__on('gCopy', () => { __do('copy ' + W.worldSeed()); toast('City seed copied: ' + W.worldSeed()); });
// back to the title: the city stays as it is, and PLAY goes on where you stood
__on('gTitle', () => { saveAll(); paused = false; gameStarted = false; keys = Object.create(null); $('pauseOverlay').classList.add('hidden'); $('startOverlay').classList.remove('hidden'); padFocusClear(); refreshTitle(); });
// how built-up: chosen here, the city is built again when you go on (in the browser at every press)
const __densityName = () => { $('densityName').textContent = densityPref.toUpperCase() + (densityPref === __built ? '' : ' (WHEN YOU GO ON)'); };
__on('gDensity', () => { densityPref = DENSITY_ORDER[(DENSITY_ORDER.indexOf(densityPref) + 1) % DENSITY_ORDER.length]; store.set('pm.density.v11', densityPref); __densityName(); });
function __goOn() {
  if (paused || !gameStarted || densityPref === __built) return; const keep = { x: me.x, y: me.y, a: me.a, foot: me.vehicle === null && !me.inside && !me.riding }; newOfflineSession(W.worldSeed());
  if (keep.foot) { me.x = keep.x; me.y = keep.y; me.a = keep.a; snapCamera(); } toast(`City density: ${densityPref.toUpperCase()}.`);
}
// saves out of the browser's game: `text` is its storage as one object. What is here already is kept beside it (Store.cs)
function __bring(text) {
  if (gameStarted) return toast('Back to the title first: saves come in there.'); let all; try { all = JSON.parse(text); } catch { all = null; }
  const keys = all && typeof all === 'object' ? Object.keys(all).filter(k => /^pm\.[\w.-]/.test(k) && !/^pm\.(view|post|hometip|token|server|name)\./.test(k) && typeof all[k] === 'string' && all[k].length < 4e6) : []; if (!keys.length) return toast('No Port Meridian saves in that file.');
  globalThis.host.Aside?.(); for (const k of keys) store.setText(k, all[k]); sim?.dispose(); sim = null; wxPref = store.get('pm.weather.v11', 'live'); densityPref = store.get('pm.density.v11', 'full');
  newOfflineSession(SAVES.lastPlayed(store) || W.worldSeed()); toast(`${keys.length} things brought over from the browser.`);
}
globalThis.__game = {
  toast, sfx, radio: () => { const s = radioPlayer.getState(); return `${s.station.name}, ${s.track?.title}, ${s.playing ? 'playing' : 'off'}${s.muted ? ', muted' : ''}`; }, goOn: __goOn, bring: __bring, save: saveAll, get paused() { return paused; }, get started() { return gameStarted; }, get seed() { return W.worldSeed(); },
  get rail() { return status.rail; }, get menu() { return menuOpen; }, status: () => status, marks: __marks, map: __mapCtx, get mapOpen() { return bigMap.mapOpen; }, get gps() { return bigMap.gps; }, bm, over: ctx, radar: mctx, get pads() { return padPrompts(); },
  tiles: __tiles_, driveStart: __driveStart, journeyStart: __journeyStart, walkStart: __walkStart, get walkSaid() { return __walkSaid; }, driveStep: __driveStep, get drive() { return __drive; }, part: __part, layers: __layers,
  get view() { return { room: [...__roomAt, ISO.fade, cameraMode === 'third' && !me?.inside ? 1 : 0], c: activeCamera, focal: frameFocal / ch, center: frameCenter / ch, env, nightE: texNightEmit, gridK, fogEnd: env.fogEnd, farReach, v: currentVehicle, me, lights: __lights, sun: glFrame, mode: cameraMode, clock: clockString(), wx, flash: wxFlash, dry: lidDry, cab: inCab(currentVehicle), wind, shore: __nearWater(activeCamera), hills: 1 - farK, glows: __glows(activeCamera) }; },
  get perf() { return perfRing[(perfI + PERF_N - 1) % PERF_N]; },
  get todo() { return __tilesTodo + (__laterQ?.length || 0) + (__signs?.length || 0) + __miss + __coming(activeCamera) + __farLate + GROUND.info.pending + bldTodo + propTodo + treeTodo; }, get stream() { return streamInfo; }, set clock(m) { sim.clock = m; }, models: () => Object.values(MODELS).filter(M => M.gpu).length
};
