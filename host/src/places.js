// Stage 1's comparison: the same places at the same hours, in the browser game (host/compare.mjs) and in Godot (--compare).
// x, y, height over the ground, yaw, pitch; seed harbor-falcon-42, downtown Port Meridian.
export const PLACES = [
  ['1-crossing', -1810, 440, 17, .09, .03],
  ['2-street', -1700, -1250, 17, 1.5, .06],
  ['3-square', -1094, -1580, 17, -1.571, .06],
  ['4-shops', -1530, 548, 17, .16, .05],
  ['5-car', -330, 512, 14, .01, .02],
  ['6-towers', -700, 560, 17, -.75, .55],
  ['7-roof', -1500, 900, 620, -.35, -.16],
  ['8-air', -700, -6300, 640, 1.45, -.13],
  // the wider world (stage 2): 8 to 17, taken at noon and at night
  ['11-homes', 5270, 4287, 70, 0.8, -0.212],
  ['12-factory', 5807, 3996, 330, 2.6, -0.285],
  ['13-deck', -2694, 2070, 293, 0.262, -0.349],
  ['14-church', -8669, 66, 80, 0.8, -0.141],
  ['15-station', 5732, 4253, 260, 0.8, -0.227],
  ['16-tunnel', -7284, -4306, 60, 0.8, -0.381],
  ['17-stack', -7248, -1677, 700, 0.8, -0.357],
  ['18-airport', 4548, 5689, 700, 0.8, -0.212],
  ['19-lake', -20108, 7946, 900, 0.8, -0.203],
  ['20-shore', -18690, 9845, 40, 0.8, -0.031],
  ['21-wind', -11400, -46100, 350, 0.1, -0.02],
  // what breaks, runs and smokes: `t` the game's clock in seconds, held there (trains, signals and smoke go by it); `wreck`: everything within so far is knocked over
  ['22-wreck', -1810, 440, 45, .09, -.12, { t: 102, wreck: 900 }],
  ['23-fences', 5270, 4287, 70, 0.8, -0.212, { t: 102, wreck: 900 }],
  ['24-train', 2600, 4150, 170, .666, -.05, { t: 102 }],
  ['25-smoke', 8400, -5000, 380, .5, .1, { t: 102 }],
  ['26-hedge', -4375, 1855, 25, -2.5, -.12],
  ['27-under', 5200, 4829, 17, .25, .02],
  ['28-behind', -7640, 3070, 45, 0, -.3],
  // people (stage 3): `folk` a row of them, or a crowd, stood before the camera; `wheel`: somebody at the wheel of the car nearest to it
  ['29-you', -1700, -1250, 10.5, 1.5, -.02, { folk: 'you' }],
  ['30-moving', -1700, -1250, 10.5, 1.5, -.02, { folk: 'moving' }],
  ['31-clothes', -1700, -1250, 13, 1.5, -.05, { folk: 'clothes' }],
  ['32-faces', -1700, -1250, 16, 1.5, 0, { folk: 'faces' }],
  ['33-crowd', -1700, -1250, 17, 1.5, -.02, { folk: 'crowd' }],
  ['34-wheel', 5806, 5660, 17, -1.27, -.14, { wheel: true }],
  // rooms: through the door at x, y, a few steps in
  ['35-house', 5853, 4317, 17, 0, 0, { room: true }],
  ['36-office', 6907, 2471, 17, 0, 0, { room: true }],
  ['37-store', 7613, 3936, 17, 0, 0, { room: true }],
  ['38-warehouse', 8199, 4334, 17, 0, 0, { room: true }],
  // craft: one with its engines running, so far before the camera and turned so
  ['39-warp', 6900, 7300, 60, 0, -.1, { craft: 'interceptor' }],
  ['40-heli', 6900, 7300, 60, 0, -.1, { craft: 'heli' }]
];
// The last two are in the Blackout's look (compare.mjs neon; the game with --look=neon).
export const HOURS = [['noon', 780, 'clear'], ['dusk', 1060, 'clear'], ['night', 1380, 'clear'], ['rain', 1380, 'rain'], ['neon', 1380, 'clear'], ['neonrain', 1380, 'rain']];
// Puts the camera there. Called again before each step until the picture is taken: whoever moves is kept out of both pictures.
const SKIN = ['#c99a76', '#8d5f3f', '#e7c28a', '#6b4430', '#d9a982'], HAIR = ['#29231f', '#5a3a22', '#b8bcc6', '#a8742f', '#121112'], SHIRT = ['#e8e4da', '#8fb3d0', '#b23b3b', '#e0c060', '#4f7f5a', '#6c7fa8', '#c47a3a', '#3a3f47', '#9a5a8a'];
const who = (i, o = {}) => ({ ri: 500 + i * 37, a: 0, phase: 0, speed: 0, panic: 0, down: 0, scale: 1, build: 1, shirt: SHIRT[i % 9], pants: ['#27333d', '#3a3a3f', '#4a4036', '#2e4062'][i % 4], skin: SKIN[i % 5], hair: HAIR[i % 5], shoe: '#24282b', ...o });
const you = o => who(4, { hero: true, player: true, shirt: '#397d88', skin: '#d9a982', hair: '#29231f', ri: 2718, ...o });
const FOLK = {   // each: who, how far off, how far apart (m)
  you: () => [[0, -.8, Math.PI / 2, Math.PI].map(a => you({ a })), 3.4, 1.05],
  moving: () => [[{ a: -Math.PI / 2, speed: 26, phase: .9 }, { a: -.9, speed: 26, phase: 2.4 }, { a: -Math.PI / 2, speed: 110, phase: 1.1 }, { a: -1, sit: 1, shin: .25, reach: .8 }].map((o, i) => you({ ...o, ri: 2718 + i, player: true })), 4.2, 1.3],
  clothes: () => [[['b', { up: 'top' }], ['a', { up: 'top', low: 'skirt', hair: 'hair_long' }], ['a', { up: 'top', low: 'dress', hair: 'hair_tied' }], ['b', { up: 'hoodie', hair: 'hair_short' }], ['c', { up: 'coat', hair: 'hair_crop' }], ['d', { up: 'coat', low: 'skirt', hair: 'hair_long' }], ['c', { up: 'top', hair: 'hair_short' }]].map(([b, f], i) => who(i, { fit: { body: 'person-' + b, low: null, ...f } })), 6, .95],
  faces: () => [[['a', 1], ['b', 1], ['c', 2], ['d', 2]].map(([b, face], i) => who(i, { fit: { body: 'person-' + b, up: 'top', low: null, face } })), 1.6, .55],
  crowd: () => [Array.from({ length: 16 }, (_, i) => who(i + 9, { a: i * 1.9, speed: i % 4 ? 12 + i % 3 * 3 : 0, phase: i * 1.3, dx: (i * 37 % 16) * 18, dy: (i * 23 % 16 - 7.5) * 5 })), 7, 0]
};
function folk(pm, x, y, yaw, kind) {
  if (pm.folkOf === kind) return; pm.folkOf = kind; if (!kind) { pm.stagePeople = []; return; } const [l, ahead, gap] = FOLK[kind](), c = Math.cos(yaw), s = Math.sin(yaw);
  pm.stagePeople = l.map((p, i) => { const f = ahead * 10 + (p.dx || 0), q = (i - (l.length - 1) / 2) * gap * 10 + (p.dy || 0), X = x + c * f - s * q, Y = y + s * f + c * q; return { ...p, x: X, y: Y, a: p.a + yaw + Math.PI, z: p.sit ? pm.W.groundZ(X, Y) - 3.9 : undefined }; });
}
export function place(pm, i, j) {
  const [, x, y, h, yaw, pitch, more] = PLACES[i], [, minutes, wx] = HOURS[j]; pm.weather(wx); pm.sim.clock = minutes; pm.cam(x, y, pm.W.terrainHeight(x, y) + h, yaw, pitch);
  Object.assign(pm.me, { x: x - 60 * Math.cos(yaw), y: y - 60 * Math.sin(yaw), a: yaw, z: undefined, vx: 0, vy: 0 });   // the rain falls round the player, who stands behind the camera
  if (more?.craft && pm.craftOf !== x + more.craft) { pm.craftOf = x + more.craft; if (pm.craft) pm.craft.y += 30000; const v = pm.craft = pm.W.addVehicle(more.craft, x + 300, y, .5); v.wheeled = true; v.pilotless = true; v.driver = -9; }
  if (more?.craft) Object.assign(pm.craft, { x: x + 300, y, a: .5, throttle: .6, thr: .6, speed: 0, vx: 0, vy: 0 });
  if (more?.t) pm.sim.elapsed = more.t; if (more?.wreck || pm.wrecked) wreck(pm, x, y, more?.wreck || 0);
  if (more?.room) { const W = pm.W, m = pm.me; if (m.inside?.at !== x) { const q = W.doorAtPoint(x, y, 30), I = q && W.interiorFor(q.b, q.door); if (I) { const e = I.exits[0].spawn; m.inside = { id: q.b.id, key: I.key, b: q.b, I, at: x }; m.ix = e.x + Math.cos(e.a) * 45; m.iy = e.y + Math.sin(e.a) * 45; m.ia = e.a + .6; m.ivx = m.ivy = 0; } } Object.assign(m, { x, y }); }
  else if (pm.me.inside?.at) pm.me.inside = null;
  folk(pm, x, y, yaw, more?.folk); if (more?.wheel) { const v = pm.W.vehicles.filter(v => v.dormant && v.type !== 'plane').sort((a, b) => Math.hypot(a.x - x - 60 * Math.cos(yaw), a.y - y - 60 * Math.sin(yaw)) - Math.hypot(b.x - x - 60 * Math.cos(yaw), b.y - y - 60 * Math.sin(yaw)))[0]; if (v) v.occupied = v.moved = true, v.dormant && (v.dormant = false, v.wheeled = true); }
  for (const v of pm.W.vehicles) if (!v.dormant && !v.wheeled && Math.hypot(v.x - x, v.y - y) < 6000) v.x += 20000;
  for (const p of pm.W.peds) if (Math.hypot(p.x - x, p.y - y) < 6000) p.x += 20000;
}
// Everything within r knocked over ten seconds ago, each its own way (as makeKnock and makeFenceBreak in props.js write it down); 0: all stands again
function wreck(pm, x, y, r) {
  const { knocked, broken, elapsed } = pm.sim, W = pm.W, t0 = elapsed - 10; if (!r || !pm.wrecked) { knocked.clear(); broken.clear(); } pm.wrecked = r > 0; if (!r) return;
  W.propsNear(x, y, r, p => { const a = p.id * 2.4; if (Math.hypot(p.x - x, p.y - y) < r) knocked.set(p.id, { id: p.id, t0, dir: a, w: 1.5, vx: Math.cos(a) * 30, vy: Math.sin(a) * 30, vz: 30, spin: 2, smash: 1 }); });
  for (const L of W.LOTS) if (L.fence && L.fence !== 'none' && Math.hypot(L.x + L.w / 2 - x, L.y + L.h / 2 - y) < r) W.fenceSegs(L).forEach((g, i) => { if (i % 3 === 0) broken.set(g.key, { key: g.key, t0, fall: i % 2 ? 1 : -1, w: 2 }); });
}
