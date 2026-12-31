// The journal, the garage, the departures and a ride: a car bought, painted, given other wheels and delivered, by keys and by the mouse; a ticket bought, given back,
// bought again, the train boarded and ridden to the next station; a trip skipped. node --stack-size=4000 check-journal.mjs [far] (after build.mjs; about two minutes)
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../godot/data/', import.meta.url).pathname, no = () => {}, T = {}, seen = {}, shaped = {}, draws = { a: [], n: 0 };
let bad = 0;
globalThis.__node = true;
globalThis.host = {
  View: process.argv.includes('far') ? 'far' : 'normal', Card: '', FarLights: 48, Seed: 'harbor-falcon-42', Neon: false, Log: no,
  Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
  Write(id, how, what) { if (how === 0) T[id] = what; else if (how === 1) seen[id] = what === '1'; else if (how === 3) shaped[id] = JSON.parse(what); },
  Draw2D: no, Picture: no, PictureFree: no, Marks: no, Frame(h, nh, m, nm, d, nd, g, ng) { draws.a = g; draws.n = ng; },
  WorkerStart: no, WorkerPost: no, WorkerTake: () => null,
  ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'PersonPart', 'Mesh', 'Free', 'Trees', 'Shape', 'Far', 'Statics', 'Clear'].map(k => [k, no]))
};
(0, eval)(readFileSync(D + 'game.js', 'utf8'));
const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)), long = [];
const run = async n => { for (let i = 0; i < n; i++) { const t = performance.now(); A.step(1 / 60); long.push(performance.now() - t); await turn(); } };
const tap = async c => { A.key(c, true); await run(3); A.key(c, false); await run(3); };
A.start(); for (let i = 0; i < 1500; i++) { A.step(1 / 60); await turn(); if (i > 200 && !A.state().todo && A.state().models > 10) break; }

const G = globalThis.__game, W = globalThis.__pm.W, me = globalThis.__pm.me, money = () => G.status().cash;
const find = (l, f) => { for (const q of l || []) if (Array.isArray(q)) { if (f(q)) return q; const r = find(q.slice(4), f); if (r) return r; } };
const words = q => q.slice(4).map(x => Array.isArray(x) ? words(x) : x).join(' ');
const line = t => find(shaped.actMenuBody, q => q[1] === 'button' && words(q).includes(t)), all = () => shaped.actMenuBody?.map(words).join(' | ');
const click = async t => { const q = line(t); if (!q) return false; A.press('actMenuBody', q[0]); await run(4); return true; };
const say = (what, ok, more = '') => {
  if (!ok) bad++; const l = long.splice(0).sort((a, b) => a - b);
  console.log(`${ok ? '' : 'WRONG '}${what}${more && ': ' + more}; a step ${l[l.length >> 1].toFixed(1)} ms in the middle, 99 in 100 ${l[Math.floor(l.length * .99)].toFixed(1)}, longest ${l[l.length - 1].toFixed(1)}`);
};

// ---- the journal and the garage
if (!G.view.v) { await tap('KeyE'); await run(80); } long.length = 0;
await tap('KeyJ'); say('the journal', G.menu === 'main' && seen.actMenu && T.actMenuTitle === 'JOURNAL' && line('GARAGE') && line('QUICK'), all());
await tap('Digit2'); say('the quick page', T.actMenuTitle === 'QUICK' && line('CALL A TOW'));
await click('CALL A TOW'); say('a tow asked for', !G.menu && !seen.actMenu, T.toast);
await tap('KeyJ'); await tap('KeyJ'); say('J shuts it', !G.menu);
A.workshop(); await run(200); await tap('KeyJ'); await click('GARAGE');
say('the garage', T.actMenuTitle === 'GARAGE' && line('BUY THIS CAR') && line('RESPRAY') && line('SWAP WHEELS') && find(shaped.actMenuBody, q => q[2] === 'sw on'), `$${money()}; ${all()}`);
{
  const v = G.view.v, m0 = money(); await click('BUY THIS CAR'); const m1 = money(); say('bought', m1 < m0 && line('ALREADY YOURS'), T.toast);
  const col = v.color; await tap('ArrowRight'); await tap('ArrowRight'); await tap('KeyP'); await run(4); say('painted', v.color !== col && money() === m1 - 120, `${col} to ${v.color}`);
  const w = v.wheel | 0; await click('SWAP WHEELS'); say('other wheels', (v.wheel | 0) !== w && money() === m1 - 200, `${w} to ${v.wheel}`);
}
await tap('Escape'); await tap('Escape'); say('shut again', !G.menu);
{
  await tap('KeyE'); await run(90); me.x += 2500; me.z = undefined; A.toRoad(); await run(150); const was = new Set([...W.vehicles].map(v => v.id)), old = G.status().garage?.length;
  await tap('KeyJ'); await tap('Digit1'); const there = !!line('DELIVER'); await tap('Digit1'); await run(20); const l = [...W.vehicles].filter(v => v.owner || !was.has(v.id)).map(v => Math.hypot(v.x - me.x, v.y - me.y) / 10).sort((a, b) => a - b);
  say('delivered', there && l[0] < 150, `${old} owned, ${Math.round(l[0])} m from you; ${T.toast}`); await tap('Escape'); await tap('Escape'); if (G.menu) await tap('KeyJ');
}

// ---- the departures and a ride
A.station(); await run(240); say('at a ticket machine', /TICKET MACHINE/.test(T.objective), T.objective);
await tap('KeyE'); say('the departures', G.menu === 'rail' && line('PLATFORM') && find(shaped.actMenuBody, q => q[2] === 'sw'), all());
{ const m = money(); await tap('Digit1'); say('a ticket', G.rail?.phase === 'ticket' && money() === m - 30 && !G.menu, T.objective); await tap('KeyJ'); await tap('Digit0'); await run(3); say('given back', !G.rail && money() === m); if (G.menu) await tap('Escape'); }
await tap('KeyE'); await tap('Digit1'); const to = G.rail?.toName; let n = 0; A.platform();
while (G.rail?.phase === 'ticket' && !G.rail.board && n++ < 60 * 200) await run(1);
await run(5); say('the train is in', G.rail?.board, `waited ${(n / 60).toFixed(0)} s; ${T.objective}`); await tap('KeyE'); await run(90); say('aboard', G.rail?.phase === 'aboard' && me.riding, T.objective);
{
  let most = 0, cut = 0, steps = 0, was = null, gone = 0, ridden = 0, cars = 0; const x0 = me.x, y0 = me.y;
  while (G.rail && steps++ < 60 * 400) {
    await run(1); if (G.rail?.phase !== 'ride') continue; const c = G.view.c; ridden++; most = Math.max(most, Math.hypot(c.x - me.x, c.y - me.y));
    if (was) cut = Math.max(cut, Math.hypot(c.x - was.x, c.y - was.y)); was = { x: c.x, y: c.y }; if (!W.isLoadedAt(me.x, me.y)) gone++;
    for (let i = 0; i < draws.n; i += 3) if (draws.a[i] >= 9e6) { cars++; break; }
  }
  say('the ride', !G.rail && !me.riding && ridden > 100 && cars > ridden * .5 && most < 1200, `to ${to}, ${(Math.hypot(me.x - x0, me.y - y0) / 1e4).toFixed(1)} km in ${(ridden / 60).toFixed(0)} s, the camera ${Math.round(most / 10)} m off at most and ${(cut / 10).toFixed(1)} m in a step, a train drawn in ${Math.round(cars / ridden * 100)}% of it, the land not there yet in ${Math.round(gone / ridden * 100)}%; ${T.toast}`);
}
await run(120); say('on the platform there', W.stationSurface(me.x, me.y, me.z)?.level === 'platform' && !seen.actMenu, T.districtName);
{ const S = A.station(); await run(200); await tap('KeyE'); await tap('Digit1'); await tap('KeyJ'); const q = await click('SKIP THE TRIP'); if (G.menu) await tap('KeyJ'); await run(200); say('a trip skipped', q && !G.rail && W.stationSurface(me.x, me.y, me.z)?.level === 'platform', `from ${S}`); }
{
  const none = Array(17).fill(0), hold = async b => { const q = none.slice(); q[b] = 1; A.pad(true, q, [0, 0, 0, 0]); await run(3); A.pad(true, none, [0, 0, 0, 0]); await run(3); };
  await hold(12); const open = G.menu === 'main' && !!find(shaped.actMenuBody, q => / sel/.test(q[2])); await hold(13); await hold(0); const quick = G.menu === 'quick'; await hold(1); await hold(1);
  say('by gamepad', open && quick && !G.menu, JSON.stringify({ open, quick, shut: !G.menu })); A.pad(false, none, [0, 0, 0, 0]);
}
console.log(bad ? bad + ' wrong' : 'the journal and the trains do what they should'); process.exit(bad ? 1 : 0);
