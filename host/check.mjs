// Runs the bundle in Node with a stand-in for the C# side: is the city made, does driving free what is left behind, and how
// long does a step take? node --stack-size=4000 check.mjs [far] (after build.mjs; about a minute)
import { existsSync, readFileSync, statSync } from 'node:fs';
import { MessageChannel, receiveMessageOnPort, Worker } from 'node:worker_threads';
// far: detail twice as far · prof: a profile · long: the drive at its real speed (3 minutes of game time)
const D = new URL('../godot/data/', import.meta.url).pathname, far = process.argv.includes('far'), live = new Map(); let W, towns = 0, lit = 0, statics = 0, bad = 0, prims = 0, freed = 0, unknown = 0, last = null;
globalThis.__node = true; const ear = new MessageChannel(); ear.port1.unref();
globalThis.host = { View: far ? 'far' : 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Log: console.log, Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Textures() {}, Reach() {}, Grass() {}, Facades() {}, Shop() {}, Ground() {}, Neon: false, Tones() {}, Statics(x, y, n, a) { lit = n; statics++; if (a.some(v => v !== v)) bad++; }, Grain() {}, Model() {}, Prim() { prims++; }, Mesh(id, kind, nv, ni) { live.set(id, [kind, ni / 3]); }, Trees(id, x, y, n) { live.set(id, [9, n]); }, Free(id) { if (live.delete(id)) freed++; else unknown++; },
  Shape() {}, Far(id, shape, x, y, n) { live.set(id, [10 + (shape === 4), n]); }, WorkerStart() { W = new Worker(new URL('check-worker.mjs', import.meta.url), { workerData: ear.port2, transferList: [ear.port2], resourceLimits: { stackSizeMb: 60 } }); W.unref(); }, WorkerPost: s => W.postMessage(s), WorkerTake() { const s = receiveMessageOnPort(ear.port1)?.message ?? null; if (s?.startsWith('{"t":"town"')) towns++; return s; },
  Frame(h, n, m, nm, d, nd, g, ng, l, nl) { last = { h: h.slice(0, n), nm: nm / 5, nd: nd / 22, ng: ng / 3, nl: nl / 14 }; for (let i = 0; i < nm; i += 5) if (!live.has(m[i])) unknown++; } };
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, t0 = performance.now(), sum = a => { a.sort((x, y) => x - y); return `middle ${a[a.length >> 1].toFixed(1)}, 99 in 100 under ${a[Math.floor(a.length * .99)].toFixed(1)}, longest ${a.at(-1).toFixed(1)}`; };
A.start(); console.log('started in', Math.round(performance.now() - t0), 'ms');
const turn = () => new Promise(r => setImmediate(r));
for (let i = 0; i < 2500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }
const count = () => { const n = {}; for (const [k, t] of live.values()) { n[k] ||= [0, 0]; n[k][0]++; n[k][1] += Math.round(t); } return JSON.stringify(n); };
console.log('settled after', last.h[0], 'steps,', Math.round(performance.now() - t0), 'ms; meshes by kind [count, triangles]', count(), 'heap MB', Math.round(process.memoryUsage().heapUsed / 1e6));
for (const Y of A.state().layers) console.log('  layer', Y.name, Y.off ? 'OFF' : `${Y.mesh ? Y.mesh.n / 3 : 0} triangles, ${Y.ms?.toFixed(1)} ms`);
const timed = (n, f) => { const T = []; for (let i = 0; i < n; i++) { f?.(i); const t = performance.now(); A.step(1 / 60); T.push(performance.now() - t); } return T; };
console.log('paused', __pm.paused, 'vehicles', __pm.sim.vehicles?.length, 'parts', JSON.stringify(A.state().part));
console.log('standing still, ms:', sum(timed(200)), '| draws', last.nd, 'groups', last.ng, 'meshes', last.nm);
A.key('KeyE', true); timed(5); A.key('KeyE', false); timed(200); console.log('in a vehicle:', A.state().view.v?.type);
// `prof`: where the time goes, function by function
const { Session } = await import('node:inspector/promises'), I = new Session(); I.connect(); await I.post('Profiler.enable');
async function profile(name, f) {
  if (!process.argv.includes('prof')) return f();
  await I.post('Profiler.start'); const n = await f(), { profile: Q } = await I.post('Profiler.stop'), dt = new Map(), node = new Map(Q.nodes.map(x => [x.id, x])), up = new Map(), all = new Map(), self = new Map();
  Q.samples.forEach((s, k) => dt.set(s, (dt.get(s) || 0) + Q.timeDeltas[k] / 1000 / n)); for (const x of Q.nodes) for (const c of x.children || []) up.set(c, x.id);
  for (const [id, ms] of dt) { const seen = new Set(); let first = true; for (let k = id; k; k = up.get(k)) { const f = node.get(k).callFrame.functionName || '?'; if (first) { self.set(f, (self.get(f) || 0) + ms); first = false; } if (!seen.has(f)) { seen.add(f); all.set(f, (all.get(f) || 0) + ms); } } }
  const top = (m, k) => [...m].sort((a, b) => b[1] - a[1]).slice(0, k).map(([f, v]) => f + ' ' + v.toFixed(2)).join(', ');
  console.log(`-- ${name}, ms a step with what they call: ${top(all, 60)}\n-- ${name}, alone: ${top(self, 24)}`);
}
await profile('standing in the car', () => { timed(200); return 200; });
if (process.argv.includes('short')) process.exit();
console.log('F9:', A.drive(180)); A.step(1 / 60); const T = [], P = {}; let most = 0; const { PerformanceObserver } = await import('node:perf_hooks'), gcs = []; new PerformanceObserver(l => { for (const e of l.getEntries()) gcs.push([e.duration, e.detail.kind]); }).observe({ entryTypes: ['gc'] });
const keys = ['ground', 'props', 'buildings', 'trees', 'layers', 'vehicles', 'lights'], worst = [];
const LONG = process.argv.includes('long');
await profile('driving', async () => { while (A.state().drive && (LONG || T.length < 2400)) { const t = performance.now(); A.step(1 / 60); const ms = performance.now() - t; T.push(ms); keys.forEach((k, i) => { P[k] = (P[k] || 0) + last.h[35 + i]; }); const R = A.state().perf; P.stream = (P.stream || 0) + R.stream; P.sim = (P.sim || 0) + R.sim; if (ms > 40) worst.push([ms, `stream ${R.stream.toFixed(0)} sim ${R.sim.toFixed(0)} ` + keys.map((k, i) => k + ' ' + last.h[35 + i].toFixed(0)).join(' '), last.h[34].toFixed(2)]); most = Math.max(most, live.size); if (T.length % 60 === 0) await turn(); } return T.length; });
const n = T.length; console.log('driving, ms:', sum(T), '|', ['stream', 'sim', ...keys].map(k => k + ' ' + (P[k] / n).toFixed(1)).join(', ')); worst.sort((a, b) => b[0] - a[0]); console.log(worst.slice(0, 12).map(w => '  ' + w[0].toFixed(0) + ' ms at ' + w[2] + ': ' + w[1]).join('\n'));
await turn(); console.log('clearing memory: times', gcs.length, 'longest', gcs.sort((a, b) => b[0] - a[0]).slice(0, 5).map(g => g[0].toFixed(0) + ' ms').join(' '));
console.log('meshes now', live.size, 'most', most, 'freed', freed, 'unknown ids', unknown, 'lights', last.nl, 'towns from the worker', towns, 'standing lights', lit, 'lists of them', statics, 'spoilt', bad, 'todo', A.state().todo);
if (unknown || bad) process.exitCode = 1; process.exit();
