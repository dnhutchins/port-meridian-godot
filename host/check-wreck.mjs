// What is knocked over: does its standing copy go, and what falls appear, in the very same step; and is it all quiet again once it lies
// still? Lamps, bins, fences and a signal round the start go down at once. node --stack-size=4000 check-wreck.mjs [far] (after build.mjs)
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../godot/data/', import.meta.url).pathname, far = process.argv.includes('far'), VIEW = far ? 2 : 1, no = () => {}; const live = new Map(); let last = null, bad = 0, made = 0;
globalThis.__node = true;
globalThis.host = { View: far ? 'far' : 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Neon: false, Log: no, Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Mesh(id, kind, nv, ni) { live.set(id, { kind, tris: ni / 3 }); made++; }, Free(id) { live.delete(id); },
  Frame(h, nh, m, nm) { last = { h: Array.from(h.slice(0, nh)), shown: [] }; for (let i = 0; i < nm; i += 5) { last.shown.push(m[i]); } }, Statics: no, WorkerStart: no, WorkerPost: no, WorkerTake: () => null, ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'PersonPart', 'Trees', 'Shape', 'Far', 'Clear'].map(k => [k, no])) };
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)), fail = m => { bad++; if (bad < 9) console.log('WRONG:', m); };
A.start(); for (let i = 0; i < 1500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }
const { sim, W } = __pm, c = A.state().view.c, hidden = () => last.h[109], layer = n => A.state().layers.find(Y => Y.name === n), step = () => { made = 0; const t = performance.now(); A.step(1 / 60); return performance.now() - t; };
if (hidden()) fail('something is hidden before anything fell');
const down = []; W.propsNear(c.x, c.y, 900, p => { if (down.length < 40 && Math.hypot(p.x - c.x, p.y - c.y) < 900) down.push(p); }); let fences = 0;
const lots = W.LOTS.filter(L => L.fence && L.fence !== 'none').sort((a, b) => Math.hypot(a.x - c.x, a.y - c.y) - Math.hypot(b.x - c.x, b.y - c.y)).slice(0, 4);
for (const p of down) sim.knocked.set(p.id, { id: p.id, t0: sim.elapsed, dir: p.id, w: 1.5, vx: 20, vy: 9, vz: 30, spin: 1, smash: 1 });
for (const L of lots) { const g = W.fenceSegs(L)[0]; if (g) { sim.broken.set(g.key, { key: g.key, t0: sim.elapsed, fall: 1, w: 2 }); fences++; } }
const T = []; let first = null, quiet = 0;
for (let i = 0; i < 480; i++) {
  const ms = step(), loose = last.shown.filter(id => live.get(id)?.kind === 3), want = Math.min(64, down.length + fences); T.push(ms);
  if (hidden() < want * .8) fail(`step ${i}: ${hidden()} hidden, ${want} are down`);   // (some have no copy in a mesh: signals' lamps, props not kept)
  if (i < 300) { if (!made) fail(`step ${i}: nothing new though things fall`); if (!first) first = { hidden: hidden(), made }; }
  if (i > 400 && !made) quiet++;
  if (!loose.length) fail(`step ${i}: no layers`);
  if (i % 8 === 0) await turn();
}
const B = { ...layer('broken') }; if (!(B.mesh && B.mesh.n > 0)) fail('what lies still is in no layer'); if (quiet < 60) fail(`only ${quiet} of 79 steps were quiet afterwards`);
sim.knocked.clear(); sim.broken.clear(); step(); if (hidden()) fail('all stands again, but something is still hidden'); step(); if (layer('broken').mesh) fail('all stands again, but a fallen copy lies there');
T.sort((a, b) => a - b); console.log(`${down.length} props and ${fences} fences down | hidden in the first step ${first.hidden} | lying still: ${B.mesh.n / 3 | 0} triangles, made in ${B.ms.toFixed(1)} ms | steps meanwhile: middle ${T[240].toFixed(1)} ms, 99 in 100 ${T[475].toFixed(1)}`);
console.log(bad ? `${bad} things wrong` : 'nothing is drawn twice, nothing is missing'); process.exit(bad ? 1 : 0);
