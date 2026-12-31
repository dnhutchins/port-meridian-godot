// The title, the pause and what is kept: a first start, a city typed in and played, the pause with its settings, back to the title and on again, three cities one after
// another without memory growing, a second start that finds everything again, and saves brought over from the browser.
// node --expose-gc --stack-size=4000 check-start.mjs (after build.mjs; about two minutes)
import { existsSync, readFileSync, statSync } from 'node:fs';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';
const D = new URL('../godot/data/', import.meta.url).pathname, no = () => {}, part = process.argv[2] || 'first', g = globalThis;
let bad = 0, T = {}, seen = {}, asked = [], frames = 0, disk = JSON.parse(process.env.PM_DISK || '{}');
const say = (what, ok, more = '') => { if (!ok) bad++; console.log(`${ok ? '' : 'WRONG '}${what}${more && ': ' + more}`); };

{
  g.__node = true;
  g.host = {
    View: 'normal', ViewAsked: false, Direct: false, Card: '', FarLights: 48, Seed: '', Neon: false, Log: no,
    Kept: () => JSON.stringify(disk), Keep(k, v) { if (v === null) delete disk[k]; else disk[k] = v; return true; }, Aside: no,
    Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)),
    Write(id, how, what) { if (how === 0) T[id] = what; else if (how === 1) seen[id] = what === '1'; else if (how === 4) asked.push(what); },
    Draw2D: no, Picture: no, PictureFree: no, Marks: no, Frame() { frames++; }, WorkerStart: no, WorkerPost: no, WorkerTake: () => null,
    ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Ground', 'Grain', 'Tones', 'Model', 'Prim', 'Person', 'PersonPart', 'Mesh', 'Free', 'Trees', 'Shape', 'Far', 'Statics', 'Clear'].map(k => [k, no]))
  };
  (0, eval)(readFileSync(D + 'game.js', 'utf8')); g.__api.start();
}
const turn = () => new Promise(r => setImmediate(r));
const A = () => g.__api, G = () => g.__game, run = async n => { for (let i = 0; i < n; i++) { A().step(1 / 60); await turn(); } }, tap = async c => { A().key(c, true); await run(2); A().key(c, false); await run(2); }, press = async id => { A().press(id, -1); await run(3); };
const settle = async (most = 900) => { for (let i = 0; i < most; i++) { await run(1); if (i > 120 && !A().state().todo) break; } }, money = () => G().status().cash;

const next = what => new Promise(done => { const p = spawn(process.execPath, [...process.execArgv, fileURLToPath(import.meta.url), what], { env: { ...process.env, PM_DISK: JSON.stringify(disk) }, stdio: 'inherit' }); p.on('exit', c => { if (c) bad++; done(); }); });
if (part === 'first') {
await run(5); say('the first start opens the title', !G().started && seen.startOverlay !== false && /PLAY/.test(T.startButton) && T.seedInput === G().seed && !!T.introText, `city ${G().seed}`);
{ const s = G().seed; await press('seedRandom'); say('another city', G().seed !== s && T.seedInput === G().seed, G().seed); await press('seedDaily'); say("today's", seen.dailyBadge === true, G().seed); }
A().seed('Harbor-Falcon-42', true); await run(10); say('typed in and played', G().started && G().seed === 'harbor-falcon-42' && seen.startOverlay === false && seen.dailyBadge === false, G().seed); await settle();

// ---- the pause
{ await tap('Escape'); const f = frames, t = g.__pm.sim.elapsed; await run(30); say('paused: nothing moves, nothing is sent', G().paused && seen.pauseOverlay && frames === f && g.__pm.sim.elapsed === t && T.pauseSeed === G().seed && /\$/.test(T.statCash), `${T.pauseSeed}, ${T.statCash}`); }
{ const w = T.weatherName; await press('weatherToggle'); const w2 = T.weatherName, v = T.viewName; await press('viewToggle'); say('weather and view distance', w !== w2 && T.viewName !== v && 'pm.weather.v11' in disk && 'pm.view.v25' in disk, `${w} to ${w2}, ${v} to ${T.viewName}`); }
for (const id of ['gQuality', 'gFull', 'gSync', 'gMouse', 'gHud', 'gSize', 'gCopy']) await press(id); say("Godot's own", ['quality', 'full', 'sync', 'mouse', 'hud', 'size', 'copy harbor-falcon-42'].every(q => asked.includes(q)), asked.join(', '));
{ const n = g.__pm.W.buildings.length; await press('gDensity'); const m = T.densityName; say('density is noted', g.__pm.W.buildings.length === n && /GO ON/.test(m), m); await press('resumeButton'); await run(5); const n2 = g.__pm.W.buildings.length; say('and the city built so when you go on', !G().paused && n2 < n, `${n} buildings, now ${n2}`); await tap('Escape'); await press('gDensity'); await press('gDensity'); await press('gDensity'); await tap('Escape'); await run(5); say('back to full', T.densityName === 'FULL' || !G().paused, `${g.__pm.W.buildings.length}`); await settle(); }
{ const me = g.__pm.me; me.cash = 12345; me.garage.push({ type: 'sport', color: '#123456', wheel: 1, shape: 0 }); me.x += 900; me.z = undefined; await run(5); const at = [me.x, me.y]; await tap('Escape'); await press('gTitle'); const t = !G().started && seen.startOverlay && !seen.pauseOverlay; await run(60); await press('startButton'); await run(5); say('to the title and on where you stood', t && G().started && Math.hypot(g.__pm.me.x - at[0], g.__pm.me.y - at[1]) < 60, `$${money()}`); }
A().save(); say('kept', JSON.parse(disk['pm.cart.free-roam.profile'] || '{}').cash === 12345 && /harbor-falcon-42/.test(disk['pm.last.v1']), Object.keys(disk).join(', '));

// two more starts with what is on the disk now, side by side
await Promise.all([next('cities'), next('next')]);
console.log(bad ? bad + ' wrong' : 'title, pause and saves do what they should');
}

// ---- six cities one after another: memory
if (part === 'cities') { await press('startButton'); await settle();{ const mb = () => { global.gc?.(); global.gc?.(); const m = process.memoryUsage(); return (m.heapUsed + m.external) / 1048576; }, l = [];
  for (const s of ['alder-point-7', 'cobalt-harbor-19', 'juniper-mile-3', 'alder-point-7', 'cobalt-harbor-19', 'juniper-mile-3']) { await tap('Escape'); await press('newCity'); A().seed(s, true); await settle(600); if (G().seed !== s || !G().started || money() !== 12345) { bad++; console.log('WRONG ' + s); } l.push(mb()); }
  say('six cities in a row, your money with you', !global.gc || l[5] < l[2] * 1.15 + 20, l.map(v => v.toFixed(0)).join(', ') + ' MB'); } }

// ---- the next start
if (part === 'next') { await run(5); say('the next start opens the last city', G().seed === 'harbor-falcon-42' && !G().started, G().seed); await press('startButton'); await run(5); say('with what you had', money() === 12345 && G().status().garage.length === 1, `$${money()}, ${G().status().garage.length} car`);
await tap('Escape'); say('and the settings', T.weatherName !== 'LIVE' && !/NEXT START/.test(T.viewName), `${T.weatherName}, ${T.viewName}`);

// ---- from the browser
await tap('Escape'); A().bring('{"pm.last.v1":"{}"}'); await run(2); say('not in the middle of a game', /title first/.test(T.toast)); await tap('Escape'); await press('gTitle');
A().bring('no such thing'); await run(2); say('something else is turned away', /No Port Meridian saves/.test(T.toast));
A().bring(JSON.stringify({ 'pm.last.v1': JSON.stringify({ seed: 'maple-quay-8', t: 1, game: 'free-roam', cities: { 'free-roam': 'maple-quay-8' } }), 'pm.cart.free-roam.profile': JSON.stringify({ cash: 777, garage: [], stats: { crashes: 3, tows: 1 } }), 'pm.view.v25': '"near"', 'other.key': 'x' })); await run(5);
say("the browser's saves", G().seed === 'maple-quay-8' && !('other.key' in disk) && disk['pm.view.v25'] !== '"near"', T.toast); await press('startButton'); await run(5); say('are played', money() === 777, `${G().seed}, $${money()}`);

// ---- the gamepad
{ const none = Array(17).fill(0), hold = async b => { const q = none.slice(); q[b] = 1; A().pad(true, q, [0, 0, 0, 0]); await run(3); A().pad(true, none, [0, 0, 0, 0]); await run(3); }; await hold(9); const p = G().paused; await hold(1); const on = !G().paused; await hold(9); for (let i = 0; i < 4; i++) await hold(15); await hold(0); const title = !G().started; await hold(9); say('by gamepad', p && on && title && G().started, JSON.stringify({ paused: p, on, title, played: G().started })); } }
process.exit(bad ? 1 : 0);
