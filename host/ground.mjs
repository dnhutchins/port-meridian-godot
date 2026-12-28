// The ground's textures at four times the size (stage 1, step 6): the game's own recipes (textures.js), run finer. They are made once, by
// hand, and kept (godot/ground/*.webp): node host/ground.mjs <folder>, then python3 host/ground.py <folder>. Needs Pillow.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs'; import { fileURLToPath, pathToFileURL } from 'node:url';
const here = fileURLToPath(new URL('.', import.meta.url)), out = process.argv[2], src = here + '../game/apps/client/src/textures.js'; mkdirSync(out, { recursive: true });
const text = readFileSync(src, 'utf8'), size = text.match(/const SIZE = 256[;,]/)[0];
// fine: everything four times as fine. Paving counts texels itself, and keeps its size: it is only asked at every quarter of one.
async function recipes(paving) {
  let t = text; const once = (a, b) => { if (t.split(a).length !== 2) throw new Error('textures.js has no single ' + a); t = t.replace(a, () => b); };
  once('function material(fn, { cutout = false, emit = false, bump = 1, unit = false } = {}) {', `function material(fn, o = {}) { return { make: () => really(${paving ? '(x, y) => fn(x / 4, y / 4)' : 'fn'}, o) }; }\nfunction really(fn, { cutout = false, emit = false, bump = 1, unit = false } = {}) {\n  const SIZE = 1024;`);
  if (!paving) once(size, size.replace('256', '1024')); t = t.replace(/from '\.\//g, `from '${pathToFileURL(here + '../game/apps/client/src/').href}`);
  const f = `${out}/textures-${paving ? 'paving' : 'fine'}.mjs`; writeFileSync(f, t); return (await import(pathToFileURL(f).href)).buildMaterials();
}
const fine = await recipes(false), paved = await recipes(true);
for (const [name, T] of [['asphalt', fine], ['concrete', fine], ['grass', fine], ['gravel', fine], ['slabs', paved], ['tiles', paved]]) { const t0 = performance.now(), { gl } = T[name].make(); writeFileSync(`${out}/${name}-color.raw`, gl.color); writeFileSync(`${out}/${name}-mat.raw`, gl.mat); console.log(name, Math.round(performance.now() - t0), 'ms'); }
