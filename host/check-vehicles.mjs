// Every vehicle and aircraft, on a runway: you get in, it moves (or flies), it is there from behind and from its seat with you in the one picture and not in
// the other, you get out or bail out. Then a tow, and the gamepad. node --stack-size=4000 check-vehicles.mjs (after build.mjs; about a minute)
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../godot/data/', import.meta.url).pathname, no = () => {}; let F = null, says = [], bad = 0;
globalThis.__node = true;
globalThis.host = { View: 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Neon: false, Log: no, Say: s => says.push(s), Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Frame(h, nh, m, nm, d, nd, g, ng, l, nl, a, na, b, nb, people, np) { const G = {}; for (let i = 0; i < ng; i += 3) G[g[i]] = (G[g[i]] || 0) + g[i + 2]; const K = []; for (let i = 0; i < np; i += 284) K.push(people[i]); F = { h: h.slice(0, nh), G, K, loose: (na + nb) / 20 }; },
  WorkerStart: no, WorkerPost: no, WorkerTake: () => null, ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'PersonPart', 'Mesh', 'Free', 'Trees', 'Shape', 'Far', 'Statics', 'Clear'].map(k => [k, no])) };
const warn = console.warn; console.warn = (...a) => { bad++; warn(...a); };
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)), run = async n => { for (let i = 0; i < n; i++) { A.step(1 / 60); await turn(); } }, tap = async (c, n = 3) => { A.key(c, true); await run(n); A.key(c, false); await run(3); }, sleep = ms => { const t = performance.now(); while (performance.now() - t < ms); };   // (holding E to bail out counts real time)
A.start(); for (let i = 0; i < 1500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }
const pm = globalThis.__pm, W = pm.W, gm = globalThis.__game, me = pm.me, R = W.layoutAt(0, 0).RUNWAYS[0], along = R.w > R.h, only = process.argv.slice(2).filter(a => !a.startsWith('-')), wrong = (t, l) => { const w = l.filter(q => !q[1]).map(q => q[0]); if (w.length) bad++; return w.length ? 'WRONG: ' + w.join(', ') : 'ok'; };
const place = (type, from = .1) => { for (const o of W.vehicles) if (Math.abs(o.y - R.y) < 1500 && o !== gm.view.v) o.y += 9000; const x = along ? R.x + R.w * from : R.x + R.w / 2, y = along ? R.y + R.h / 2 : R.y + R.h * from, v = W.addVehicle(type, x, y, along ? 0 : Math.PI / 2), s = W.TYPES[type]; beside(v); return v; };
const beside = v => { const s = W.TYPES[v.type]; me.x = v.x + Math.sin(v.a) * (s.width / 2 + 8); me.y = v.y - Math.cos(v.a) * (s.width / 2 + 8); me.z = undefined; me.vx = me.vy = 0; };
me.x = R.x + R.w * .1; me.y = R.y + R.h / 2; me.z = undefined; await run(200);
for (const t of ['compact', 'sport', 'pickup', 'van', 'truck', 'bus', 'tow', 'plane', 'heli', 'jet', 'interceptor']) {
  if (only.length && !only.includes(t)) continue; const v = place(t), air = ['plane', 'heli', 'jet', 'interceptor'].includes(t); await run(20); says = []; await tap('KeyE'); let on = 0; for (let i = 0; i < 140; i++) { await run(1); if (F.K.includes(-1)) on++; }
  const got = gm.view.v === v, behind = F.G[v.id] || 0, seen = F.K.includes(-1), x0 = v.x, y0 = v.y; A.key('KeyW', true); if (t === 'heli') A.key('Space', true); let n = 0, most = 0;
  if (air) while (n++ < 1500 && (v.alt || 0) < 900) { await run(1); if (n > 240) A.key('Space', true); most = Math.max(most, F.loose); } else await run(200); A.key('Space', false);
  const far = Math.hypot(v.x - x0, v.y - y0) / 10, up = (v.alt || 0) / 10; await tap('KeyV'); await run(4); const seat = F.G[v.id] || 0, cab = F.h[61], gone = !F.K.includes(-1); await tap('KeyV'); A.key('KeyW', false); await run(3); let end = '', ok = true;
  if (air) {
    A.key('KeyE', true); await run(2); await sleep(760); await run(2); A.key('KeyE', false); await run(20); const chute = !!me.chute, drawn = F.K.includes(-1); let k = 0; while (me.chute && k++ < 6000) await run(1); await run(30); ok = chute && drawn && !gm.view.v && !me.chute && !(me.dead > 0); end = `bailed out at ${up.toFixed(0)} m, down after ${(k / 60).toFixed(0)} s`;
  } else { A.key('Space', true); for (let i = 0; i < 500 && Math.abs(v.speed) > 5; i++) await run(1); A.key('Space', false); await run(20); await tap('KeyE'); await run(80); ok = !gm.view.v && F.K.includes(-1); end = 'got out'; }
  console.log(`${t.padEnd(12)} ${wrong(t, [['not in it', got], ['not there', behind > 5], ['not from the seat', seat > 3 && cab === 1], ['you are not in it', seen || t === 'jet' || t === 'interceptor'], ['you are in your own way', gone], ['does not move', far > 20], ['does not fly', !air || up > 20], [end, ok]])}; ${behind} parts, ${seat} from the seat, ${far.toFixed(0)} m${air ? `, ${up.toFixed(0)} m up` : ''}, ${end} · ${says.filter(s => !/camera/.test(s)).slice(0, 2).join(' / ').slice(0, 110)}`);
  me.x = R.x + R.w * .1; me.y = R.y + R.h / 2; me.z = undefined; me.vx = me.vy = 0; await run(10);
}
if (!only.length || only.includes('towing')) {   // a car that is broken, C, and the truck comes, takes it on the hook, and you ride along
  const r = W.nearestRoadSample(me.x, me.y, 9000), p = W.sampleRoad(W.roadPaths[r.ri], r.s); const v = W.addVehicle('compact', p.x, p.y, Math.atan2(p.ty, p.tx)); beside(v); await run(60); await tap('KeyE'); await run(90); v.damage = .6; says = []; await tap('KeyC'); let hooked = 0, rode = 0, n = 0, parts = 0, gap = 0;
  for (; n < 14000; n++) { await run(1); const T = W.vehicles.find(q => q.type === 'tow' && q.service); if (T && F.G[T.id]) parts = Math.max(parts, F.G[T.id]); if (v.towed) { hooked++; gap = T ? Math.hypot(T.x - v.x, T.y - v.y) : gap; } if (me.riding) rode++; if (hooked > 200 && !v.towed) break; }
  console.log(`towing       ${wrong('towing', [['no truck', parts > 5], ['never on the hook', hooked > 60]])}; truck of ${parts} parts, on the hook ${(hooked / 60).toFixed(0)} s, ${gap.toFixed(0)} apart, you rode ${(rode / 60).toFixed(0)} s · ${says.join(' / ').slice(0, 420)}`);
}
if (!only.length || only.includes('pad')) {   // the gamepad: on foot, in, away, the menu button opens the map, B closes it (until there is a pause)
  const v = place('sport'); await run(20); const B = new Array(17).fill(0), X = [0, 0, 0, 0], pad = async n => { for (let i = 0; i < n; i++) { A.pad(true, B, X); await run(1); } }; pm.setLook(Math.atan2(me.y - v.y, me.x - v.x)); X[1] = -1; const y0 = me.y, x0 = me.x; await pad(40); const walked = Math.hypot(me.x - x0, me.y - y0); X[1] = 0; beside(v); await pad(10); B[3] = 1; await pad(4); B[3] = 0; await pad(90);
  const got = gm.view.v === v, vx = v.x, vy = v.y; B[7] = 1; await pad(120); B[7] = 0; const drove = Math.hypot(v.x - vx, v.y - vy) / 10; B[9] = 1; await pad(4); B[9] = 0; B[12] = 1; await pad(4); B[12] = 0; const t0 = pm.sim.elapsed; await pad(30); const runs = pm.sim.elapsed > t0 + .3 && gm.mapOpen; B[1] = 1; await pad(4); B[1] = 0; await pad(4); const shut = !gm.mapOpen; B[8] = 1; await pad(4); B[8] = 0; await pad(5); const cab = F.h[61] === 1;
  console.log(`gamepad      ${wrong('pad', [['does not walk', walked > 10], ['does not get in', got], ['does not drive', drove > 10], ['the menu button opens no map, or stops the game', runs], ['the map stays', shut], ['no seat view', cab]])}; walked ${(walked / 10).toFixed(1)} m, drove ${drove.toFixed(0)} m`);
}
console.log(bad ? bad + ' wrong' : 'every one goes'); process.exit(bad ? 1 : 0);
