// The vehicles' models as version 0.1 draws them standing still, made into one file for cars.gd: node check/models.mjs   (writes data/vehicles.bin; after host/build.mjs)
// The game's own reader (gltf.js) reads each; its parts are put where they stand, wheels down, doors shut. Of each body: the full model, the middle one,
// the far one, and what is inside, near and plain. A corner: 3 floats place, 3 floats direction, 2 floats texture, then 4 bytes colour and what tints it, and
// 4 bytes material, texture and how it is used, glow. First come the solid faces, then the glass.
import { readFileSync, writeFileSync } from 'node:fs'; import { gzipSync } from 'node:zlib'; import { game } from './game.mjs'; import { readModel } from '../../game/apps/client/src/gltf.js';
const DIR = new URL('../../game/apps/client/public/models/', import.meta.url), V = JSON.parse(readFileSync(new URL('index.json', DIR))).vehicles, { peek } = await game({ seed: 'harbor-falcon-42' });
const LAYER = peek('(()=>{const o={};for(const k in T)o[k]=[T[k].glIndex,T[k].cutout?2:1];return o;})()'), LENGTH = peek('(()=>{const o={};for(const k in TYPES)o[k]=TYPES[k].length;return o;})()');
const MAT = { paint: 2, hub: 4, metal: 4, glass: 1, canopy: 4, canopy_r: 4, accent: 2 }, HUB = [168 / 255, 176 / 255, 178 / 255], ACCENT = { plane: [192, 71, 59], jet: [47, 93, 138], heli: [192, 71, 59], interceptor: [192, 71, 59] }, AIR = ['plane', 'jet', 'heli', 'interceptor'];
const WHO = { paint: 1, glass: 2, cloth: 3, accent: 4, canopy: 5, canopy_r: 5 };   // what tints it: 0 nothing, 1 the vehicle's paint, 2 glass one may look through, 3 its seats, 4 its second colour, 5 a canopy
const index = [], blobs = []; let at = 0; const made = new Map();
function bake(file, type, scale, far, inside) {
  const key = file + far; if (made.has(key)) return made.get(key); const M = readModel(readFileSync(new URL(file, DIR)).buffer.slice(0), { scale }), air = AIR.includes(type), f = new Float32Array(M.verts), i8 = new Int8Array(M.verts), u8 = new Uint8Array(M.verts), out = [], solid = [], glass = [];
  const u16 = new Uint16Array(M.verts), half = h => { const e = h >> 10 & 31, m = h & 1023, s = h & 32768 ? -1 : 1; return e ? s * 2 ** (e - 15) * (1 + m / 1024) : s * m * 2 ** -24; };
  for (const p of M.parts) {
    if (/^(glyph|ladder)/.test(p.name)) continue; const seats = !inside && p.name === 'cabin';
    for (const d of p.draws) {
      const see = d.kind === 'glass' || /^canopy/.test(d.kind), list = see && !far ? glass : solid, map = new Map(), t = d.texture ? LAYER[d.texture] : null, k = d.kind === 'hub' ? HUB : d.kind === 'accent' ? ACCENT[type].map(v => v / 255) : [1, 1, 1];
      for (let i = d.first; i < d.first + d.count; i++) {
        const v = M.idx[i]; let n = map.get(v); if (n === undefined) { map.set(v, n = out.length); const o = v * 6, b = v * 24; out.push([(f[o] + p.origin[0]) * .1, (f[o + 2] + p.origin[2]) * .1, (f[o + 1] + p.origin[1]) * .1, i8[b + 12] / 127, i8[b + 14] / 127, i8[b + 13] / 127, half(u16[b / 2 + 10]), half(u16[b / 2 + 11]), ...[0, 1, 2].map(q => Math.round(Math.min(1, u8[b + 16 + q] / 255 * k[q]) * 255)), (WHO[d.kind] || 0) + (seats ? 8 : 0) + (air && d.kind === 'glass' ? 16 : 0), MAT[d.kind] || 0, t ? t[0] : 0, t ? t[1] : 0, 0]); }
        list.push(n);
      }
    }
  }
  const nv = out.length, b = new ArrayBuffer(nv * 40 + (solid.length + glass.length) * 4), F = new Float32Array(b), B = new Uint8Array(b); out.forEach((v, n) => { for (let q = 0; q < 3; q++) { F[n * 3 + q] = v[q]; F[nv * 3 + n * 3 + q] = v[3 + q]; } F[nv * 6 + n * 2] = v[6]; F[nv * 6 + n * 2 + 1] = v[7]; for (let q = 0; q < 4; q++) { B[nv * 32 + n * 4 + q] = v[8 + q]; B[nv * 36 + n * 4 + q] = v[12 + q]; } }); new Int32Array(b, nv * 40).set([...solid, ...glass]);
  const z = gzipSync(Buffer.from(b), { level: 9 }), r = { at, size: z.length, v: nv, solid: solid.length, glass: glass.length }; blobs.push(z); at += z.length; made.set(key, r); return r;
}
for (const type of ['compact', 'sport', 'pickup', 'van', 'truck', ...AIR]) {
  const e = V[type]; for (const b of [e, ...(e.bodies || [])]) {
    const scale = e.length ? LENGTH[type] / (e.length * 10) : 1, far = b.far, mid = b.mid, I = b.inside, air = AIR.includes(type);
    index.push({ type, body: b.body || '', mid: mid.from * 20, far: far.from * 20, inside: (I.reach || 32) * 20, plain: (I.farFrom || 1e3) * 20, near: bake(b.file, type, scale, false), middle: bake(mid.file, type, scale, false), away: bake(far.file, type, scale, true), seats: bake(I.file, type, scale, false, true), seats2: I.far ? bake(I.far, type, scale, false, true) : bake(I.file, type, scale, false, true) });
  }
}
const head = Buffer.from(JSON.stringify(index)), n = Buffer.alloc(4); n.writeUInt32LE(head.length); writeFileSync(new URL('../data/vehicles.bin', import.meta.url), Buffer.concat([n, head, ...blobs])); console.log(index.map(m => `${m.type} ${m.body}: ${m.near.v} ${m.middle.v} ${m.away.v} ${m.seats.v} ${m.seats2.v}`).join('\n'), at); process.exit();
