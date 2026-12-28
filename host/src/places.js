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
  ['28-behind', -7640, 3070, 45, 0, -.3]
];
// The last two are in the Blackout's look (compare.mjs neon; the game with --look=neon).
export const HOURS = [['noon', 780, 'clear'], ['dusk', 1060, 'clear'], ['night', 1380, 'clear'], ['rain', 1380, 'rain'], ['neon', 1380, 'clear'], ['neonrain', 1380, 'rain']];
// Puts the camera there. Called again before each step until the picture is taken: whoever moves is kept out of both pictures.
export function place(pm, i, j) {
  const [, x, y, h, yaw, pitch, more] = PLACES[i], [, minutes, wx] = HOURS[j]; pm.weather(wx); pm.sim.clock = minutes; pm.cam(x, y, pm.W.terrainHeight(x, y) + h, yaw, pitch);
  Object.assign(pm.me, { x: x - 60 * Math.cos(yaw), y: y - 60 * Math.sin(yaw), a: yaw, z: undefined, vx: 0, vy: 0 });   // the rain falls round the player, who stands behind the camera
  if (more?.t) pm.sim.elapsed = more.t; if (more?.wreck || pm.wrecked) wreck(pm, x, y, more?.wreck || 0);
  for (const v of pm.W.vehicles) if (!v.dormant && Math.hypot(v.x - x, v.y - y) < 6000) v.x += 20000;
  for (const p of pm.W.peds) if (Math.hypot(p.x - x, p.y - y) < 6000) p.x += 20000;
}
// Everything within r knocked over ten seconds ago, each its own way (as makeKnock and makeFenceBreak in props.js write it down); 0: all stands again
function wreck(pm, x, y, r) {
  const { knocked, broken, elapsed } = pm.sim, W = pm.W, t0 = elapsed - 10; if (!r || !pm.wrecked) { knocked.clear(); broken.clear(); } pm.wrecked = r > 0; if (!r) return;
  W.propsNear(x, y, r, p => { const a = p.id * 2.4; if (Math.hypot(p.x - x, p.y - y) < r) knocked.set(p.id, { id: p.id, t0, dir: a, w: 1.5, vx: Math.cos(a) * 30, vy: Math.sin(a) * 30, vz: 30, spin: 2, smash: 1 }); });
  for (const L of W.LOTS) if (L.fence && L.fence !== 'none' && Math.hypot(L.x + L.w / 2 - x, L.y + L.h / 2 - y) < r) W.fenceSegs(L).forEach((g, i) => { if (i % 3 === 0) broken.set(g.key, { key: g.key, t0, fall: i % 2 ? 1 : -1, w: 2 }); });
}
