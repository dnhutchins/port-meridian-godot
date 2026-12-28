// The browser game's half of stage 1's comparison: node host/compare.mjs [folder=compare/browser] [first=0] [last] [WIDTHxHEIGHT]; HOURS=0,2 for only some hours; LOOK=neon for the night ones in the Blackout's look
// Its picture hardly depends on the machine, so it is taken once and kept; Godot's half is taken by the game itself (--compare).
import { createRequire } from 'node:module'; import { spawn } from 'node:child_process'; import { mkdirSync, readFileSync } from 'node:fs'; import { fileURLToPath } from 'node:url';
import { PLACES, HOURS } from './src/places.js';
const { chromium } = createRequire(import.meta.url)(process.env.PLAYWRIGHT || 'playwright'), here = fileURLToPath(new URL('.', import.meta.url)), G = here + '../game';
const [out = here + '../compare/browser', first = 0, last = PLACES.length - 1, size = '1920x1080'] = process.argv.slice(2), neon = process.env.LOOK === 'neon', hours = process.env.HOURS ? process.env.HOURS.split(',').map(Number) : neon ? [4, 5] : [0, 1, 2, 3], [width, height] = size.split('x').map(Number), port = 5320 + +first; mkdirSync(out, { recursive: true });
const server = spawn('node', [G + '/dev-tools/serve-src.mjs', G, port], { stdio: 'ignore' });
try {
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] }), p = await b.newPage({ viewport: { width, height } });
  p.on('pageerror', e => { process.exitCode = 1; console.log('page error:', e.message); });
  await p.addInitScript(() => { let s = 12345; Math.random = () => (s = s * 16807 % 2147483647) / 2147483647; });
  await p.addInitScript(() => localStorage.setItem('pm.view.v25', '"far"'));
  for (let i = 0; i < 30; i++) try { await p.goto(`http://localhost:${port}/#seed=harbor-falcon-42&game=${neon ? 'blackout' : 'free-roam'}`); break; } catch { await new Promise(r => setTimeout(r, 200)); }
  await p.waitForFunction(() => window.__pm && document.getElementById('startButton'), null, { timeout: 90000 }); await p.evaluate(() => { __pm.scaleLock = true; __pm.setScale(.1); document.getElementById('startButton').click(); }); await p.waitForTimeout(500);
  await p.addStyleTag({ content: '.ui>*{display:none!important}' });
  await p.addScriptTag({ content: readFileSync(here + 'src/places.js', 'utf8').replace(/export /g, '') + ';window.__place=place;window.PLACES=PLACES;' });
  await p.evaluate(() => { const pm = __pm; pm.step(1 / 30); pm.scaleLock = true; pm.setScale(.1); window.requestAnimationFrame = () => 0; });   // from here on it draws only when told to
  for (let i = +first; i <= +last; i++) for (const j of hours) {
    const n = await p.evaluate(async ([i, j, hours]) => {
      const pm = __pm; pm.setScale(.1); let k = 0; if (j === hours[0]) { pm.W.ensureAround([{ x: PLACES[i][1], y: PLACES[i][2] }], 9000); const G = pm.sim.campaign?.grid.feeders; for (const f in G) G[f] = 'live'; } const todo = () => pm.ground?.pending || pm.bldGPU?.pending || pm.treeGPU?.pending || pm.propGPU?.pending || pm.litterTodo || pm.farInfo?.pending;

      for (; k < 1500 && (k < (j !== hours[0] ? 6 : 16) || todo()); k++) { __place(pm, i, j); const clock = performance.now, at = performance.now(); performance.now = () => at; pm.step(k < 20 ? 1 / 30 : 1e-4); performance.now = clock;   // with the clock standing still it builds all it can in a step, not 3 ms of it
        if (k % 10 === 9) await new Promise(r => setTimeout(r, 0)); }   // the far worker answers between
      pm.setScale(1); __place(pm, i, j); pm.step(1e-4); pm.step(1e-4); return k;
    }, [i, j, hours]);
    await p.screenshot({ path: `${out}/${PLACES[i][0]}-${HOURS[j][0]}.jpg`, type: 'jpeg', quality: 88 }); console.log(PLACES[i][0], HOURS[j][0], n);
  }
  await b.close();
} finally { server.kill(); }
