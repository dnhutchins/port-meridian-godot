// What the game's own generator says of a world's land, as numbers in a file, for check-land to compare the C++ with.
// node land.mjs <seed> <file> [places=40000]
import { writeFileSync } from 'node:fs';
const W = await import('../../game/packages/engine/src/world.js'), [, , seed, file, N = 40000] = process.argv, out = [];
W.buildWorld(seed); const sum = l => l.reduce((a, b) => a + b, 0), word = s => { let h = 7; for (let k = 0; k < s.length; k++) h = (h * 31 + s.charCodeAt(k)) % 1000003; return h; };
const R = { x: -75000, y: -75000, w: 150000, h: 150000 }, note = (...v) => out.push(...v);
const towns = W.settlementsNear(R); note(towns.length); for (const S of towns) note(word(S.name), S.cx, S.cy, S.base, S.outer, S.box.x, S.box.y, S.box.w, S.box.h, S.air ? S.air.W : 0, S.air ? S.air.H : 0, S.gates.E.x, S.gates.E.y, W.townInset(S, S.cx + 3000, S.cy - 2000), S.air ? S.air.bld.length : 0);
const roads = W.highwaysNear(R); note(roads.length); for (const H of roads) note(word(H.name), H.pts.length, sum(H.pts.map(p => p.x)), sum(H.pts.map(p => p.y)), H.box.x, H.box.y);
const lakes = W.lakesNear(R); note(lakes.length); for (const L of lakes) note(L.x, L.y, L.R, L.L); const rivers = W.riversNear(R); note(rivers.length); for (const Q of rivers) note(Q.pts.length, sum(Q.wl), sum(Q.w));
const rails = W.railLinesNear(R); note(rails.length); for (const L of rails) note(word(L.name.replace('–', '-')), L.pts.length, sum(L.pts.map(p => p.x)), sum([...L.z]), sum([...L.mode]), sum([...L.gw]), L.bridges, L.flyovers);
let s = 12345; const r = () => (s = (s * 1664525 + 1013904223) >>> 0) / 4294967296, P = []; for (let i = 0; i < N; i++) { const near = i % 2; P.push([Math.round((r() - .5) * (near ? 40000 : 150000)), Math.round((r() - .5) * (near ? 40000 : 150000))]); }
const t = performance.now(), z = P.map(([x, y]) => W.terrainHeight(x, y)), ms = performance.now() - t; note(N); P.forEach(([x, y], i) => note(x, y, z[i], W.waterAt(x, y)?.z ?? 0));
const t2 = performance.now(); let q = 0; for (let j = 0; j < 400; j++) for (let i = 0; i < 400; i++) q += W.terrainHeight(i * 10 + 3, j * 10 + 3); console.log(`JavaScript: ${N} places ${ms.toFixed(0)} ms; 400 by 400 in town ${(performance.now() - t2).toFixed(0)} ms (${(q / 160000).toFixed(6)})`);
writeFileSync(file, new Float64Array(out));
