// Does Synth.cs sound like the browser? Each sound of sfx.js is played by a real Chromium (into memory) and by the synth, with the same random numbers, and the samples are
// set against each other. node check-sound.mjs <the built game> [a folder for the .wav pairs] (after build.mjs; half a minute; needs Playwright's Chromium)
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
const exe = process.argv[2], keep = process.argv[3], SFX = new URL('../game/apps/client/src/audio/sfx.js', import.meta.url), RATE = 48000, TICK = 1024, dir = mkdtempSync(join(tmpdir(), 'pm-sound-')); if (keep) mkdirSync(keep, { recursive: true });

// name, seconds, what is called at each tick (k counts them, 47 a second)
const SOUNDS = `[
  ['compact', 3, (s, k) => s.engine('compact', Math.min(.9, k / 130), 1, true)], ['sport', 3, (s, k) => s.engine('sport', Math.min(1, k / 100), k < 100 ? 1 : -.5, true)], ['truck', 2, (s, k) => s.engine('truck', k / 200, .6, true)], ['bus', 2, (s, k) => s.engine('bus', .4, .2, true)],
  ['plane', 2, (s, k) => s.engine('plane', k / 120, 1, true)], ['jet', 3, (s, k) => s.engine('jet', k / 150, Math.min(1, k / 60), true)], ['heli', 2, (s, k) => s.engine('heli', .3, .7, true)], ['change of car', 2, (s, k) => s.engine(k < 40 ? 'van' : 'jet', .5, .5, true)],
  ['interceptor', 3, (s, k) => s.engine('interceptor', k / 150, .8, true)], ['warp up', 2, (s, k) => k === 4 && s.warpUp()], ['warp boom', 2, (s, k) => k === 4 && s.warpBoom()],
  ['traffic', 3, (s, k) => s.traffic([{ type: 'sport', ratio: .5, dist: Math.abs(900 - k * 13), pan: k / 70 - 1 }, { type: 'truck', ratio: .3, dist: 300, pan: -.6 }])], ['squeal', 2, (s, k) => s.squeal(k < 50 ? .8 : 0)],
  ['horn', 1, (s, k) => k === 4 && s.honk(1, .3)], ['crash', 1, (s, k) => k === 4 && s.crash(120)], ['thud', 1, (s, k) => k === 4 && s.thud(90)], ['chime', 1, (s, k) => k === 4 && s.chime(true)], ['walkie', 1, (s, k) => k === 4 && s.walkie()],
  ['surge', 4, (s, k) => k === 4 && s.surge()], ['countdown', 2, (s, k) => { if (k === 4) s.beep(false); if (k === 50) s.beep(true); }], ['whoosh', 1.5, (s, k) => k === 4 && s.whoosh()], ['fanfare', 1.5, (s, k) => k === 4 && s.fanfare()],
  ['clang', 1.5, (s, k) => k === 4 && s.clang(1, -.7)], ['smash', 1.5, (s, k) => k === 4 && s.smash()], ['knock', 1, (s, k) => k === 4 && s.knock(1, 1.2, .5)], ['spray', 2, (s, k) => k === 4 && s.spray()],
  ['rain and wind', 4, (s, k) => s.weather(1, .9, k > 90)], ['thunder', 5, (s, k) => k === 4 && s.thunder(.3)], ['explosion', 4, (s, k) => k === 4 && s.explosion(1, .1, .4)], ['fire', 2, (s, k) => s.fire(.8, -.4)],
  ['rotor', 2, (s, k) => s.rotor(.8, .5)], ['siren', 1, (s, k) => k === 4 && s.siren(-.5)], ['tunnel', 3, (s, k) => { s.echo(1); if (k === 10) s.honk(); if (k === 60) s.crash(200); }]
]`;
const SEEDED = `(() => { let a = 12345; Math.random = () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; })()`;

// ---- the orders, as the game gives them
const { AudioContext, orders, setClock } = await import('./src/audio.js'); let noise = null; globalThis.host = { SoundBuffer(id, d) { noise = d; } }; globalThis.AudioContext = AudioContext; const { createSfx } = await import(SFX), list = (0, eval)(SOUNDS);
for (const [name, secs, f] of list) {
  (0, eval)(SEEDED); const total = Math.ceil(secs * RATE / TICK) * TICK, out = [total]; setClock(0); orders.n = 0; const s = createSfx(); const first = orders; s.init();
  // (every sound begins with a machine of its own: its numbers go on from the last one's, the buffer's too)
  for (let k = 0; k * TICK < total; k++) { const t = k * TICK / RATE; setClock(t); f(s, k); if (first.n) { out.push(t, first.n, ...first.a.subarray(0, first.n)); first.n = 0; } }
  writeFileSync(join(dir, name + '.orders'), new Uint8Array(new Float64Array(out.map((v, i) => v)).buffer)); writeFileSync(join(dir, 'noise.f32'), new Uint8Array(noise.buffer));
}
const run = spawnSync(exe, ['--headless', '--', '--sound-test=' + dir], { encoding: 'utf8' }), times = [...run.stdout.matchAll(/: ([\d.]+) ms for a second.*?, (\d+) nodes/g)].map(m => [+m[1], +m[2]]); if (run.status || times.length !== list.length) { console.log(run.stdout.slice(-2000), run.stderr.slice(-2000)); process.exit(1); }

// ---- the browser
const { chromium } = createRequire(import.meta.url)('playwright'), web = createServer((q, r) => { if (q.url === '/sfx.js') { r.setHeader('content-type', 'text/javascript'); r.end(readFileSync(SFX)); } else r.end('<p>'); }).listen(0), browser = await chromium.launch(process.env.CHROME ? { executablePath: process.env.CHROME } : {}), page = await browser.newPage(); await page.goto(`http://localhost:${web.address().port}/`);
let bad = 0; const wav = (l, r) => { const n = l.length, b = Buffer.alloc(44 + n * 4); b.write('RIFF', 0); b.writeUInt32LE(36 + n * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22); b.writeUInt32LE(RATE, 24); b.writeUInt32LE(RATE * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * 4, 40); for (let i = 0; i < n; i++) { b.writeInt16LE(Math.max(-1, Math.min(1, l[i])) * 32767 | 0, 44 + i * 4); b.writeInt16LE(Math.max(-1, Math.min(1, r[i])) * 32767 | 0, 46 + i * 4); } return b; };
for (let q = 0; q < list.length; q++) {
  const [name, secs] = list[q], total = Math.ceil(secs * RATE / TICK) * TICK;
  const data = await page.evaluate(async ({ q, total, RATE, TICK, SOUNDS, SEEDED }) => {
    const { createSfx } = await import('/sfx.js'); (0, eval)(SEEDED); const ctx = new OfflineAudioContext(2, total, RATE); globalThis.AudioContext = function () { return ctx; }; const s = createSfx(), f = (0, eval)(SOUNDS)[q][2]; s.init(); f(s, 0);
    for (let k = 1; k * TICK < total; k++) ctx.suspend(k * TICK / RATE).then(() => { f(s, k); ctx.resume(); }); const b = await ctx.startRendering(), u = new Uint8Array(total * 8); u.set(new Uint8Array(b.getChannelData(0).buffer), 0); u.set(new Uint8Array(b.getChannelData(1).buffer), total * 4); let t = ''; for (let i = 0; i < u.length; i += 32768) t += String.fromCharCode(...u.subarray(i, i + 32768)); return btoa(t);
  }, { q, total, RATE, TICK, SOUNDS, SEEDED });
  const A = new Float32Array(new Uint8Array(Buffer.from(data, 'base64')).buffer), B = new Float32Array(new Uint8Array(readFileSync(join(dir, name + '.f32'))).buffer); let e = 0, p = 0, m = 0, w = 0; for (let i = 0; i < A.length; i++) { e += (A[i] - B[i]) ** 2; p += A[i] ** 2; m = Math.max(m, Math.abs(A[i])); w = Math.max(w, Math.abs(A[i] - B[i])); }
  const db = 10 * Math.log10(e / Math.max(p, 1e-20) + 1e-20), ok = p > 1e-6 && db < -20; if (!ok) bad++;
  console.log(`${ok ? '' : 'WRONG '}${name.padEnd(15)} differs by ${db.toFixed(0)} dB (loudest ${m.toFixed(3)}, the greatest difference ${w.toFixed(4)})`);
  if (keep) { const n = name.replace(/ /g, '-'); writeFileSync(join(keep, n + '-browser.wav'), wav(A.subarray(0, total), A.subarray(total))); writeFileSync(join(keep, n + '-godot.wav'), wav(B.subarray(0, total), B.subarray(total))); }
}
await browser.close(); web.close(); console.log(`the synth takes ${(times.reduce((a, t) => a + t[0], 0) / times.length).toFixed(1)} ms for a second of sound, ${Math.max(...times.map(t => t[0])).toFixed(1)} at most`);
console.log(bad ? bad + ' wrong' : 'every sound is the browser\'s'); process.exit(bad ? 1 : 0);
