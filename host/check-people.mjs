// Do people come and go softly? The F9 drive in half its time: nobody may appear or vanish in view closer than where they fade, or change from one level
// of detail to the next at once. node --stack-size=4000 check-people.mjs [far] (after build.mjs; about a minute)
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../godot/data/', import.meta.url).pathname, far = process.argv.includes('far'), no = () => {}; let F = null; const model = new Map();
globalThis.__node = true;
globalThis.host = { View: far ? 'far' : 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Neon: false, Log: no, Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Frame(h, nh, m, nm, d, nd, g, ng, l, nl, a, na, b, nb, people, np, wear, nw) { F = { h, people, np, wear, nw }; }, PersonPart(id, m) { model.set(id, m); },
  WorkerStart: no, WorkerPost: no, WorkerTake: () => null, ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'Mesh', 'Trees', 'Free', 'Shape', 'Far', 'Statics', 'Clear'].map(k => [k, no])) };
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)), key = down => A.key('KeyE', down);
A.start(); for (let i = 0; i < 1500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }
key(true); for (let i = 0; i < 5; i++) A.step(1 / 60); key(false); for (let i = 0; i < 200; i++) A.step(1 / 60);
console.log(A.drive(120)); const P = 284; const W = globalThis.__pm.W, hidden = (x, y, cz) => { const d = Math.hypot(x, y); if (cz > 80) return false; for (let s = 30; s < d - 20; s += 15) if (W.hitBuilding(F.h[3] + x / d * s, F.h[4] + y / d * s, 4, 4)) return true; return false; }; const VIEW = far ? 2 : 1, step = 10000 / (120 * 60); const parked = new Map(); let was = new Map(), jumps = [], crash = false, n = 0, seen = 0, most = 0;
while (globalThis.__game.drive) {
  A.step(1 / 60); await turn(); n++; const now = new Map(), [cx, cy, yaw] = [F.h[3] - F.h[1], F.h[4] - F.h[2], F.h[6]], dup = new Map();
  for (let i = 0; i < F.np; i += P) {
    const r = F.people, k = r[i], q = dup.get(k) || 0, x = r[i + 1] - cx, y = r[i + 2] - cy, share = r[i + 4], models = new Set(); dup.set(k, q + 1); for (let w = 0; w < F.nw; w += 2) if (F.wear[w] === i / P) models.add(model.get(F.wear[w + 1]));
    const part = share < 0 ? 1 + share : share, a = Math.abs(Math.atan2(Math.sin(Math.atan2(y, x) - yaw), Math.cos(Math.atan2(y, x) - yaw))), id = k + ':' + [...models][0], e = now.get(id); now.set(id, { k, d: Math.hypot(x, y) / 10, a, share: part, x, y });
  }
  seen += dup.size; most = Math.max(most, dup.size);
  // in the middle of the view only: at its edges people are left out while nobody sees them
  const see = q => q.a < .5 && q.d > 12 && !hidden(q.x, q.y, F.h[5] - W.terrainHeight(F.h[3], F.h[4])), slack = (q, k) => .15 + 2.2 * Math.abs(q.d - (k?.d ?? q.d + step)) / (q.d < 25 ? 1 : 4.5) / VIEW, walks = q => q.k >= 8e6, hit = q => { const v = !walks(q) && W.vehicleById.get(q.k / 31); return !walks(q) && (!v || v.rb !== undefined || v.over || v.damage > 0 || n - (parked.get(v.id) ?? -999) < 120); },   // (the test drive rams other cars: one that has rolled hides its driver until it stands again, and some get out; and the game gives a parked car its driver when it is pushed or drives off)
    note = (what, id, q) => hit(q) || crash && what === 'came' || jumps.push({ what, d: Math.round(q.d), share: +q.share.toFixed(2), t: +(n / 60).toFixed(1), who: id, walks: walks(q) });
  crash = [...was].some(([id, q]) => q.d < 200 && !now.has(id) && hit(q));
  if (n > 1) { for (const [id, q] of now) if (see(q) && !was.has(id) && q.share > slack(q)) note([...was.values()].some(w => w.k === q.k) ? 'level' : 'came', id, q); for (const [id, q] of was) if (see(q) && !now.has(id) && q.share > slack(q)) note([...now.values()].some(w => w.k === q.k) ? 'level' : 'went', id, q); }
  was = now; for (const v of W.vehicles) if (v.dormant) parked.set(v.id, n);
}
const by = w => jumps.filter(j => j.what === w); console.log(`${n} steps, people drawn: ${(seen / n).toFixed(1)} on average, ${most} at most`);
for (const w of ['came', 'went', 'level']) console.log(w, by(w).length, by(w).sort((a, b) => a.d - b.d).slice(0, 12).map(j => `${j.d} m (${j.share}) at ${j.t} s ${j.walks ? '' : 'driver ' + j.who}`).join(', '));
process.exit(jumps.some(j => j.d < 150) ? 1 : 0);   // (beyond: a corner they come round, which `hidden` sees too coarsely)
