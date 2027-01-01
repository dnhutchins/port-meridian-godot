// What the game's own generator makes of some towns, as numbers in a file, for check-town to compare the C++ with: node town.mjs <seed> <file> i,j [i,j ...]
// It runs a copy of the generator, in a temporary folder, with three things changed: a town can be asked for by itself; it is looked at once its
// buildings stand (the dirt tracks, street furniture and building shapes that follow aren't in the C++ yet); and a height is worked out anew each time
// (the game keeps them by places rounded to a centimetre, so that they depend, by a hair, on what was asked first).
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
const [, , seed, file, ...which] = process.argv, D = mkdtempSync(join(tmpdir(), 'pm-')); cpSync(new URL('../../game/packages/engine/src', import.meta.url), D, { recursive: true }); writeFileSync(join(D, 'package.json'), '{"type":"module"}');
let text = readFileSync(join(D, 'world.js'), 'utf8'); const put = (a, b) => { if (text.split(a).length !== 2) throw new Error('not there once: ' + a); text = text.replace(a, () => b); };
put("  yield* buildMouths();\n  yield* buildLanes(S);", "  globalThis.__town={buildings:buildings.slice(),trees:trees.slice(),lamps:lamps.slice(),roads:roadPaths.slice(),lots:LOTS.slice(),parked:PARKED.slice(),ramps:RAMPS.slice(),mechanics:MECHANICS.slice(),districts:DISTRICTS.slice()};return;\n  yield* buildMouths();\n  yield* buildLanes(S);");
if (!process.env.KEEP) put("const ix=Math.round(x*10),iy=Math.round(y*10),key=ix*67108864+iy;", "return baseTerrainHeight(x,y);const ix=0,iy=0,key=0;"); text = text.replace("const sliceDue=()=>now()-sliceT0>SLICE_MS;", "const sliceDue=()=>false;");
text += "\nexport function __make(i,j,on){const S=settlement(i,j),u={key:S.key,num:S.num,box:S.box,S,spawn:S.spawn,kind:'settlement'};const G=getCtx();setCtx(newCtx(u));const g=genSettlement(u);let r;do{r=g.next();on(r.value);}while(!r.done);setCtx(G);return S;}\n"; writeFileSync(join(D, 'world.js'), text);
const W = await import(join(D, 'world.js')), out = [], note = (...v) => out.push(...v); W.buildWorld(seed); rmSync(D, { recursive: true });   // (KEEP=1: with the game's memory of heights, for its time alone)
const word = s => { let h = 7; s = String(s ?? ''); for (let k = 0; k < s.length; k++) h = (h * 31 + s.charCodeAt(k)) % 1000003; return h; }, sum = l => l.reduce((a, b) => a + b, 0); note(which.length);
for (const w of which) {
  const [i, j] = w.split(',').map(Number), t0 = performance.now(), T = {}; let t = t0; const S = W.__make(i, j, s => { const n = performance.now(); if (s) T[s] = (T[s] || 0) + n - t; t = n; }), ms = performance.now() - t0, Q = globalThis.__town, pieces = (T.pieces || 0) + (T.joints || 0) + (T['pieces-end'] || 0);
  note(i, j, S.metro ? 1 : 0, Q.roads.length); for (const r of Q.roads) note(r.pts.length, r.width, r.len, sum(r.pts.map(p => p.x)), sum(r.pts.map(p => p.y)), r.junctions.length, (r.overs || []).length, (r.tunnels || []).length);
  note(Q.districts.length); for (const d of Q.districts) note(d.x, d.y, word(d.type), word(d.name)); note(Q.mechanics.length); for (const m of Q.mechanics) note(m.pad.x, m.pad.y, m.bld.x, m.bld.y); note(Q.ramps.length); for (const r of Q.ramps) note(r.x, r.y, r.h, r.len, r.height);
  note(Q.lots.length); for (const l of Q.lots) note(word(l.k), l.x, l.y, l.w, l.h, (l.stalls || []).length, (l.items || []).length, (l.props || []).length, (l.wrecks || []).length);
  note(Q.buildings.length); for (const b of Q.buildings) note(b.x, b.y, b.w, b.h, b.base, b.top, b.levels, b.front, word(b.kind), word(b.model), word(b.color)); note(Q.trees.length); for (const b of Q.trees) note(b.x, b.y, b.r); note(Q.lamps.length); for (const b of Q.lamps) note(b.x, b.y, b.dx, b.dy); note(Q.parked.length); for (const c of Q.parked) note(word(c.type), c.x, c.y, c.a, word(c.color));
  console.log(`JavaScript: ${S.name} (${S.kind}), ${Q.buildings.length} buildings: ${(ms - pieces).toFixed(0)} ms, without the ${pieces.toFixed(0)} ms for cutting the roads into pieces`);
}
writeFileSync(file, new Float64Array(out));
