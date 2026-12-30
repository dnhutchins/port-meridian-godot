// Do street lamps come and go softly? The F9 drive in half its time, its second half at night: no lamp's light may change by more than
// the way you went in that step explains; one that is knocked over may go out. (Until 2026-12-27 only the nearest 128 were lit, and one in every three metres of road jumped.)
// node --stack-size=4000 check-lamps.mjs [far] (after build.mjs; about two minutes)
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../godot/data/', import.meta.url).pathname, far = process.argv.includes('far'), VIEW = far ? 2 : 1, no = () => {}; let list = null;
globalThis.__node = true;
globalThis.host = { View: far ? 'far' : 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Neon: false, Log: no, Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Statics(x, y, n, a) { list = { x, y, n, a }; }, WorkerStart: no, WorkerPost: no, WorkerTake: () => null, ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'PersonPart', 'Mesh', 'Trees', 'Free', 'Shape', 'Far', 'Clear', 'Frame'].map(k => [k, no])) };
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)), soft = t => (t = Math.max(0, Math.min(1, t)), t * t * (3 - 2 * t)), key = down => A.key('KeyE', down);
A.start(); for (let i = 0; i < 1500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }
key(true); for (let i = 0; i < 5; i++) A.step(1 / 60); key(false); for (let i = 0; i < 200; i++) A.step(1 / 60);
console.log(A.drive(90)); let was = null, jumps = 0, most = 0, steps = 0, lit = 0, night = 0, way = 0, last = null, knocked = 0;
while (A.state().drive) {
  A.step(1 / 60); if (steps++ % 20 === 0) await turn(); const { c, env } = A.state().view; if (env.night < .5 || !list) { was = last = null; continue; } night++; const went = last ? Math.hypot(c.x - last[0], c.y - last[1]) : 0, down = __pm.sim.knocked.size, fell = down > knocked; knocked = down; way += went / 10000; last = [c.x, c.y];
  const now = new Map(), { x, y, n, a } = list, end = 3800 * VIEW;   // (light.gdshaderinc: over the last fifth of its way)
  for (let i = 0; i < n; i++) { const o = i * 14; if (a[o + 13] > .5) continue; const X = a[o] + x, Y = a[o + 1] + y, v = 1 - soft((Math.hypot(X - c.x, Y - c.y) - .8 * end) / (.2 * end)); if (v > 0) now.set(Math.round(X / 5 + .123) * 1e7 + Math.round(Y / 5 + .123), v); }
  if (was) { lit += now.size; for (const k of new Set([...was.keys(), ...now.keys()])) { const j = Math.abs((now.get(k) || 0) - (was.get(k) || 0)); most = Math.max(most, j); if (j > .03 + 1.5 * went / (.2 * end) && !(fell && !now.has(k))) jumps++; } } was = now;
}
console.log('lamps lit, on average', Math.round(lit / night), `| ${way.toFixed(1)} km by night in ${night} steps`, '| jumps', jumps, '| the greatest change in a step', most.toFixed(3)); process.exit(jumps || way < 4 || !most ? 1 : 0);   // (nothing changing at all: it never drove)
