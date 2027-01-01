// Today's game with no window (godot/data/game.js, made by host/build.mjs), and a way to ask its drawing code anything: peek('code') is run among its
// own functions. Heights and what lies on the land are worked out anew each time, as in town.mjs.
import { existsSync, readFileSync, statSync } from 'node:fs';
const D = new URL('../../godot/data/', import.meta.url).pathname, no = () => {};
export const said = {}; const keep = (n, one) => (...a) => { const v = a.map(x => ArrayBuffer.isView(x) ? x.slice() : x); if (one) said[n] = v; else (said[n] ||= []).push(v); };
export async function game({ seed = 'harbor-falcon-42', view = 'far', most = 2500, at = null } = {}) {
  globalThis.__node = true; globalThis.host = { View: view, Card: '', FarLights: 48, Seed: seed, Neon: false, Log: no, Size: p => existsSync(D + p) ? statSync(D + p).size : -1, Read: (p, u) => u.set(readFileSync(D + p)), Frame: no, WorkerStart: no, WorkerPost: no, WorkerTake: () => null,
    ...Object.fromEntries(['Model', 'Prim', 'Person', 'PersonPart', 'Mesh', 'Trees', 'Free', 'Far', 'Statics', 'Clear', 'Shape'].map(k => [k, no])), ...Object.fromEntries(['Textures', 'Reach', 'Grass', 'Facades', 'Shop', 'Grain', 'Tones'].map(k => [k, keep(k, true)])), Ground: keep('Ground') };
  let text = readFileSync(D + 'game.js', 'utf8'); const put = (a, b) => { if (text.split(a).length !== 2) throw new Error('not there once: ' + a); text = text.replace(a, () => b); };
  put('const ix = Math.round(x * 10), iy = Math.round(y * 10), key = ix * 67108864 + iy;', 'return baseTerrainHeight(x, y); const ix = 0, iy = 0, key = 0;'); put('let c = surfCache.get(ck);', 'return surfaceOffsetRaw(x, y); let c;'); put('    function __render(dt) {', '    globalThis.__peek = s => eval(s);\n    function __render(dt) {');
  put('shadeN(0, 0, -1) * 0.85', 'shadeK(shadeN(0, 0, -1), 0.85)');   // (a car park's underside: a shade can't be multiplied once it is to be worked out by the card)
  (0, eval)(text); const A = globalThis.__api, turn = () => new Promise(r => setImmediate(r)); A.start(); for (let i = 0; i < 40; i++) { A.step(1 / 60); await turn(); } const peek = globalThis.__peek;
  return { A, peek, turn, async settle(n = most) { for (let i = 0; i < n; i++) { A.step(1 / 60); await turn(); if (i > 60 && !A.state().todo) break; } }, async go(x, y, z) { peek(`debugCam={x:${x},y:${y},z:${z},yaw:0,pitch:0}`); W(peek).ensureAround([{ x, y }], 6000); await this.settle(400); } };
}
const W = peek => peek('W');
