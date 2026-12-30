// What the game is given in place of gl-renderer.js. It draws nothing: finished meshes go to the host as they are made, and
// what is to be drawn this step is written into flat arrays (see loop.js, and State.cs, which reads them).
import { DEEP_R, NEAR_R } from '#client/mesh';
import { VIEW } from '#client/reach';
import { SHAPE_DATA } from '#client/far-instances';
export const MESH = { GROUND: 0, BUILDING: 1, PROP: 2, LAYER: 3, ROOM: 4 };
export const DRAW_FLOATS = 22, MESH_FLOATS = 5, LIGHT_FLOATS = 14, LOOSE_FLOATS = 20, PERSON_FLOATS = 284, STRIDE = 40;
const grow = (a, n) => { if (n <= a.length) return a; const b = new a.constructor(Math.max(n, a.length * 2)); b.set(a); return b; };
let ids = 0;
export const out = { draws: new Float32Array(65536), nd: 0, groups: new Int32Array(1024), ng: 0, meshes: new Float32Array(8192), nm: 0, people: new Float32Array(PERSON_FLOATS * 64), np: 0, wear: new Int32Array(1024), nw: 0, ox: 0, oy: 0, made: 0, held: 0, hide: [], phide: [] };
export function beginStep(x, y) { out.nd = out.ng = out.nm = out.np = out.nw = 0; out.ox = Math.round(x / 10000) * 10000; out.oy = Math.round(y / 10000) * 10000; out.hide = []; out.phide = []; loose[0].n = loose[1].n = 0; }
// what is new every step (fire, smoke, points of light far off, a car's underside): single triangles, solid and see-through. Each
// goes as a row of a MultiMesh: its corners as the columns of the transform (metres, height second), its colour, whether it shines, its bias
export const loose = [{ v: new Float32Array(1 << 12), n: 0 }, { v: new Float32Array(1 << 14), n: 0 }], MOST_LOOSE = 30000;
// a puff of smoke: six triangles round its middle, facing you, soft towards the rim (loose.gdshaderinc)
export function puff(x, y, z, r, rx, ry, g, alpha) {
  const q = loose[1]; if (q.n + 6 >= MOST_LOOSE || !from || (x - from.x) * from.cos + (y - from.y) * from.sin < -r) return; if ((q.n + 6) * LOOSE_FLOATS > q.v.length) q.v = grow(q.v, (q.n + 6) * LOOSE_FLOATS);
  const X = x - out.ox, Y = y - out.oy, F = q.v; for (let k = 0; k < 6; k++) {
    const a = k * 1.0471976, b = a + 1.0471976, ha = Math.cos(a) * r, hb = Math.cos(b) * r, o = q.n++ * LOOSE_FLOATS;
    F[o] = X * .1; F[o + 1] = (X + rx * ha) * .1; F[o + 2] = (X + rx * hb) * .1; F[o + 4] = z * .1; F[o + 5] = (z + Math.sin(a) * r * .8) * .1; F[o + 6] = (z + Math.sin(b) * r * .8) * .1; F[o + 8] = Y * .1; F[o + 9] = (Y + ry * ha) * .1; F[o + 10] = (Y + ry * hb) * .1;
    F[o + 12] = (g[0] ?? g) / 255; F[o + 13] = (g[1] ?? g) / 255; F[o + 14] = Math.min(1, (g[2] ?? g + 5) / 255); F[o + 15] = Math.min(1, alpha * 1.5); F[o + 16] = 2; F[o + 17] = 0;
  }
}
// ---- something rigid (a train's car), recorded once and then moved like a part of a vehicle: a colour, a part
let rig = null;
export function rigBegin() { rig = new Map(); }
function rigTri(A, B, C, r, g, b, emit, mat) {
  const k = [c8(r), c8(g), c8(b), emit > 0 ? 1 : 0, mat].join(); let l = rig.get(k); if (!l) rig.set(k, l = []);
  const ux = B.x - A.x, uy = B.y - A.y, uz = B.z - A.z, vx = C.x - A.x, vy = C.y - A.y, vz = C.z - A.z, nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, n = Math.hypot(nx, ny, nz); if (n < 1e-6) return;
  for (const p of [A, B, C]) l.push(p.x, p.y, p.z, nx / n, ny / n, nz / n);
}
export function rigEnd() {
  let n = 0; for (const l of rig.values()) n += l.length / 6; const V = new Uint8Array(n * 24), F = new Float32Array(V.buffer), I = new Uint32Array(n), parts = []; let i = 0;
  for (const [k, l] of rig) { const [r, g, b, emit, mat] = k.split(',').map(Number); parts.push({ first: i, count: l.length / 6, r: r / 255, g: g / 255, b: b / 255, emit, mat }); for (let q = 0; q < l.length; q += 6, i++) { F.set([l[q], l[q + 1], l[q + 2]], i * 6); for (let j = 0; j < 3; j++) V[i * 24 + 12 + j] = s8(l[q + 3 + j]); V.fill(255, i * 24 + 16, i * 24 + 20); I[i] = i; } }
  rig = null; const id = ++ids; host.Model(id, n, n, true, V, bytes(I)); return { id, parts };
}
let from = null;   // the camera they are given from; none: they aren't wanted
export function looseFrom(c) { from = c; }
function looseTri(A, B, C, r, g, b, alpha, bias, emit) {
  const q = loose[alpha >= .985 && !emit ? 0 : 1]; if (q.n >= MOST_LOOSE) return; if ((q.n + 1) * LOOSE_FLOATS > q.v.length) q.v = grow(q.v, (q.n + 1) * LOOSE_FLOATS);
  const dx = from.x - out.ox, dy = from.y - out.oy, dz = from.z, F = q.v, o = q.n++ * LOOSE_FLOATS;
  F[o] = (A.x + dx) * .1; F[o + 1] = (B.x + dx) * .1; F[o + 2] = (C.x + dx) * .1; F[o + 4] = (A.z + dz) * .1; F[o + 5] = (B.z + dz) * .1; F[o + 6] = (C.z + dz) * .1; F[o + 8] = (A.y + dy) * .1; F[o + 9] = (B.y + dy) * .1; F[o + 10] = (C.y + dy) * .1;
  F[o + 12] = r / 255; F[o + 13] = g / 255; F[o + 14] = b / 255; F[o + 15] = alpha; F[o + 16] = emit > 0 ? 1 : 0; F[o + 17] = bias;
}

const bytes = a => new Uint8Array(a.buffer, a.byteOffset, a.byteLength);
function send(kind, m) {
  const id = ++ids, stride = kind === MESH.GROUND || kind >= MESH.LAYER ? STRIDE : 56;
  out.made++; out.held++;
  host.Mesh(id, kind, m.verts.byteLength / stride, m.idx.length, m.opaque, m.idx.BYTES_PER_ELEMENT === 4, m.ox, m.oy, m.verts, bytes(m.idx));
  return id;
}
// ---- the few things still made of single triangles (bridges, tunnels, signs...): kept as a mesh each, see frame.js
let L = null; const f32 = [new Float32Array(1 << 16), new Float32Array(1 << 14)], u8 = f32.map(a => new Uint8Array(a.buffer)), nv = [0, 0];
const c8 = v => v < 0 ? 0 : v > 255 ? 255 : Math.round(v), s8 = v => Math.max(-127, Math.min(127, Math.round(v * 127)));
function tri(A, B, C, r, g, b, alpha, t, bias, emit, nightE, mat = 0, d0 = 0, d1 = 0, tone = 0) {
  if (mat === 255) return;                             // (flat shadows: Godot has real ones)
  if (rig) { rigTri(A, B, C, r, g, b, emit, mat); return; }
  if (!L) { if (from) looseTri(A, B, C, r, g, b, alpha, bias, emit); return; }
  const k = alpha >= .985 || t ? 0 : 1; if (k && emit > 0) return;   // (painted pools of light)
  if ((nv[k] + 3) * 10 > f32[k].length) { f32[k] = grow(f32[k], (nv[k] + 3) * 10); u8[k] = new Uint8Array(f32[k].buffer); }
  const F = f32[k], U = u8[k];
  // the direction it faces, turned to the camera
  const ux = B.x - A.x, uy = B.y - A.y, uz = B.z - A.z, vx = C.x - A.x, vy = C.y - A.y, vz = C.z - A.z;
  let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; const l = Math.hypot(nx, ny, nz) || 1, s = nx * A.x + ny * A.y + nz * A.z > 0 ? -1 : 1; nx *= s / l; ny *= s / l; nz *= s / l;
  for (const p of [A, B, C]) {
    const i = nv[k]++, o = i * 10, q = i * STRIDE;
    F[o] = p.x + L.dx; F[o + 1] = p.y + L.dy; F[o + 2] = p.z + L.dz; F[o + 3] = t ? (p.tu - 8192) / 64 : p.deep ?? 0; F[o + 4] = t ? (p.tv - 8192) / 64 : p.lv ?? 0;
    U[q + 20] = c8(r); U[q + 21] = c8(g); U[q + 22] = c8(b); U[q + 23] = k ? c8(alpha * 255) : 255;
    U[q + 24] = t ? t.glIndex : 0; U[q + 25] = t ? (t.proc ? 4 | t.sty >> 3 << 4 : t.cutout ? 2 : t.emit ? 3 : 1) : 0; U[q + 26] = c8(emit); U[q + 27] = c8(nightE * 255);
    U[q + 28] = mat; U[q + 29] = (t && t.proc ? t.sty & 7 : 0) | tone; U[q + 30] = U[q + 31] = 0;
    U[q + 32] = s8(p.sm ? p.nx : nx); U[q + 33] = s8(p.sm ? p.ny : ny); U[q + 34] = s8(p.sm ? p.nz : nz); U[q + 35] = 127; F[o + 9] = bias;
  }
}
export function layerBegin(c, ox, oy) { L = { ox, oy, dx: c.x - ox, dy: c.y - oy, dz: c.z }; nv[0] = nv[1] = 0; }
export function layerEnd(kind = MESH.LAYER) {
  const n = nv[0] + nv[1], { ox, oy } = L; L = null; if (!n) return 0;
  const verts = new Uint8Array(n * STRIDE); verts.set(u8[0].subarray(0, nv[0] * STRIDE)); verts.set(u8[1].subarray(0, nv[1] * STRIDE), nv[0] * STRIDE);
  const idx = new Uint32Array(n); for (let i = 0; i < n; i++) idx[i] = i;
  return { id: send(kind, { verts, idx, opaque: nv[0], ox, oy }), n };
}

const draw = (M, near, a, b, c) => { if (!M) return; out.meshes = grow(out.meshes, out.nm + MESH_FLOATS); const o = out.nm; out.meshes[o] = M.id; out.meshes[o + 1] = near ? 1 : 0; out.meshes[o + 2] = a; out.meshes[o + 3] = b; out.meshes[o + 4] = c; out.nm += MESH_FLOATS; };
export const showLayer = (id, reach = 0, inner = 0) => draw({ id }, true, reach, inner ? -inner : reach ? -1 : 0, 1);   // reach: it goes out softly towards there; inner: it comes in where what reaches so far goes out
export function createGLBackend(textures) {
  textures.forEach((t, i) => { t.glIndex = i; });
  const ts = textures[0].gl.size, all = k => { const a = new Uint8Array(ts * ts * 4 * textures.length); textures.forEach((t, i) => a.set(t.gl[k], i * ts * ts * 4)); return a; };
  host.Textures(ts, textures.length, all('color'), all('mat'));
  host.Reach(VIEW, DEEP_R, NEAR_R);
  SHAPE_DATA.forEach((S, i) => host.Shape(i, S.verts.length / 8, bytes(S.verts), S.idx.length, bytes(S.idx)));
  const show = (id, n, a, b, c) => { out.meshes = grow(out.meshes, out.nm + MESH_FLOATS); out.meshes.set([id, n, a, b, c], out.nm); out.nm += MESH_FLOATS; };
  let group = null, who = 0, fade = 1, shift = [0, 0, 0]; const worn = new Map(); const prims = new Map();
  const R = {
    canvas: { width: 1, height: 1, addEventListener() {} }, renderer: 'Godot', shadowsOK: false, shadowInfo: {}, triangles: 0, postInfo: 'Godot',
    meshes: { drawn: 0, n: 0, bytes: 0 }, instances: { blocks: 0, drawn: 0, bytes: 0 }, treeInfo: { trees: 0, drawn: 0, bytes: 0 }, modelInfo: { drawn: 0, n: 0, bytes: 0 }, personInfo: { drawn: 0, n: 0, bytes: 0 }, propInfo: {},
    meshCreate(m, obj, prop) { return { id: send(!obj ? MESH.GROUND : prop ? MESH.PROP : MESH.BUILDING, m), opaque: m.opaque, trans: m.trans, ox: m.ox, oy: m.oy, box: m.box }; },
    meshFree(M) { if (M) { host.Free(M.id); out.held--; } },
    mesh: (M, near, reach, inner = 0) => draw(M, near, reach || 0, inner, 1),
    objMesh: (M, near, lit, far, uf) => draw(M, near, lit ? 1 : 0, M.whole ? 0 : 1, uf),
    propMesh: (M, ground, near, lit, uf) => draw(M, near, lit ? 1 : 0, 0, uf),
    objHide(l) { out.hide = l; }, propHide(l) { out.phide = l; },
    treeCreate(pk) { return { id: ++ids, pk, sent: false }; },
    trees(I, x, y) { if (!I.sent) { I.sent = true; host.Trees(I.id, x, y, I.pk.n, I.pk.data); I.pk = null; } },
    // a far town's blocks (far-instances.js), an item for each shape, and its street lamps; uf below 0: the town itself isn't here
    instCreate(pk) { return { ids: pk.groups.map(g => { const id = ++ids; out.made++; out.held++; host.Far(id, g.shape, pk.ox, pk.oy, g.count, pk.data.slice(g.first * 64, (g.first + g.count) * 64)); return id; }) }; },
    inst(I, g, count, ox, oy, lo, share, uf, ready) { show(I.ids[g], count, lo, share, ready ? uf : -1); },
    lampCreate(U) { return { ids: [], U }; },
    lamps(I, ox, oy, share, ready, uf) { if (I.U) { const id = ++ids; out.made++; out.held++; I.ids.push(id); I.n = I.U.length / 20; host.Far(id, 4, ox, oy, I.n, I.U); I.U = null; } show(I.ids[0], I.n, 0, share, ready ? uf : -1); },
    instFree(I) { for (const id of I.ids) { host.Free(id); out.held--; } I.ids = []; },
    treeFree(I) { if (I && I.sent) host.Free(I.id); },
    modelCreate(m) { const id = ++ids, V = new Uint8Array(m.verts); host.Model(id, V.length / 24, m.idx.length, m.idx.BYTES_PER_ELEMENT === 4, V, bytes(m.idx)); return { id }; },
    setFacadeLayers(...a) { host.Facades(a[0], a[1], a[2], a[3], a[4][0], a[4][1], a[4][2], a[5]); }, setShopLayer(l) { host.Shop(l); }, setWallLayers(a, b, c) { host.Grain(a, b, c); },
    setGroundLayers(grass, gravel, anti, detail) { host.Grass(grass); detail.forEach(([l, d], i) => host.Ground(i, l, d)); },
    who(id) { who = id; group = null; },
    model(M, first, count, o, ax, r, g, b, emit, mat, alpha = 1, tex = null) {
      const key = M.id * 1048576 + first; let p = prims.get(key); if (!p) { prims.set(key, p = prims.size + 1); host.Prim(p, M.id, first, count); }
      if (group === null) { out.groups = grow(out.groups, out.ng + 3); group = out.ng; out.groups[group] = who; out.groups[group + 1] = out.nd / DRAW_FLOATS; out.groups[group + 2] = 0; out.ng += 3; }
      out.groups[group + 2]++;
      const D = out.draws = grow(out.draws, out.nd + DRAW_FLOATS), i = out.nd; out.nd += DRAW_FLOATS;
      D[i] = p; D[i + 1] = o[0] - out.ox; D[i + 2] = o[1] - out.oy; D[i + 3] = o[2]; for (let k = 0; k < 9; k++) D[i + 4 + k] = ax[k];
      D[i + 13] = r; D[i + 14] = g; D[i + 15] = b; D[i + 16] = emit; D[i + 17] = mat; D[i + 18] = alpha; D[i + 19] = tex ? tex.glIndex : 0; D[i + 20] = tex ? (tex.cutout ? 2 : 1) : 0; D[i + 21] = 0;
    },
    // a person: who, where, how much of the screen door they have, 21 bones of three rows, 9 colours; and what they wear, a row for each garment
    personCreate(m) { const id = ++ids; host.Person(id, m.verts.byteLength / 28, m.idx.length, m.idx.BYTES_PER_ELEMENT === 4, new Uint8Array(m.verts), bytes(m.idx)); return { id }; },
    person(M, parts, o, bones, pal, key = 0) {
      const P = out.people = grow(out.people, out.np + PERSON_FLOATS), i = out.np, row = i / PERSON_FLOATS; out.np += PERSON_FLOATS;
      P[i] = key; P[i + 1] = o[0] + shift[0] - out.ox; P[i + 2] = o[1] + shift[1] - out.oy; P[i + 3] = o[2] + shift[2]; P[i + 4] = fade; P.set(bones, i + 5); P.set(pal, i + 257);
      for (let k = 0; k < parts.length; k += 2) { const id = M.id * 1048576 + parts[k]; let p = worn.get(id); if (!p) { worn.set(id, p = worn.size + 1); host.PersonPart(p, M.id, parts[k], parts[k + 1]); } out.wear = grow(out.wear, out.nw + 2); out.wear[out.nw++] = row; out.wear[out.nw++] = p; }
    },
    personFade(k) { fade = k; }, personShift(x, y, z) { shift = [x, y, z]; },
    tri
  };
  return new Proxy(R, { get: (t, k) => k in t ? t[k] : (t[k] = () => {}) });
}
