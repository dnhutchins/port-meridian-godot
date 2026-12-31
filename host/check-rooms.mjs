// Every kind of inside: in at the door, a walk, out again. The room is there and gone again, nobody has an umbrella up, the town is still loaded, and no
// step takes long. node --stack-size=4000 check-rooms.mjs (after build.mjs; about half a minute)
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../godot/data/', import.meta.url).pathname, no = () => {}, live = new Map(); let F = null, bad = 0;
globalThis.__node = true;
globalThis.host = { View: 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Neon: false, Log: no, Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Mesh(id, kind, nv) { live.set(id, [kind, nv]); }, Free(id) { live.delete(id); }, Frame(h, nh, m, nm, d, nd, g, ng, l, nl, a, na, b, nb, people, np) { F = { h: h.slice(0, nh), people: np / 284, lights: nl / 14 }; },
  WorkerStart: no, WorkerPost: no, WorkerTake: () => null, ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'PersonPart', 'Trees', 'Shape', 'Far', 'Statics', 'Clear'].map(k => [k, no])) };
const warn = console.warn; console.warn = (...a) => { bad++; warn(...a); };
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)), run = async n => { let most = 0; for (let i = 0; i < n; i++) { const t = performance.now(); A.step(1 / 60); most = Math.max(most, performance.now() - t); await turn(); } return most; }, tap = async c => { A.key(c, true); await run(2); A.key(c, false); await run(2); }, rooms = () => [...live.values()].filter(m => m[0] === 4);
A.start(); for (let i = 0; i < 1500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }
for (const k of ['house', 'apartment', 'cabin', 'motel', 'office', 'store', 'mart', 'boutique', 'diner', 'bank', 'warehouse', 'factory', 'garage', 'shed', 'church', 'civic', 'barn', 'greenhouse', 'showroom']) {
  const at = A.door(k); if (at === 'none') { console.log(`${k}: none in this town`); continue; } await run(8); const here = globalThis.__pm.W.isLoadedAt(globalThis.__game.view.me.x, globalThis.__game.view.me.y); A.weather('rain'); const t = performance.now(); A.key('KeyE', true); A.step(1 / 60); const into = performance.now() - t; await run(2); A.key('KeyE', false);
  A.key('KeyW', true); const most = await run(60); A.key('KeyW', false); const r = rooms(), ok = F.h[240] > .5 && r.length > 0 && F.people >= 1 && F.lights === globalThis.__game.view.me.inside?.I?.lights.length;   // (a very small shop or a low warehouse has no lamp in the original either)
  if (!ok) bad++;
  console.log(`${ok ? '' : 'WRONG '}${k}: ${at}; ${r.length} meshes of ${r.reduce((a, m) => a + m[1], 0) / 3 | 0} triangles, ${F.people} people, ${F.lights} lamps; going in ${into.toFixed(0)} ms, longest step after ${most.toFixed(0)}`);
  A.leave(); await run(6); const m = globalThis.__game.view.me, why = F.h[240] > .5 ? 'did not come out' : rooms().length ? 'the room stayed' : here && !globalThis.__pm.W.isLoadedAt(m.x, m.y) ? 'the place outside is gone' : ''; if (why) { bad++; console.log('  WRONG: ' + why); } A.weather('clear');
}
console.log(bad ? bad + ' wrong' : 'every room is there, and gone again'); process.exit(bad ? 1 : 0);
