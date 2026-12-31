// Bundles the untouched browser game (../game) with its two stand-ins into ../godot/data/game.js, and copies the models.
// Nothing in ../game is edited: what has to be different is in patches.mjs.
import { build } from 'esbuild';
import { patchFar, patchGame, patchMap, patchWorld } from './patches.mjs';
import { cpSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const here = fileURLToPath(new URL('.', import.meta.url)), R = resolve(here, '../game') + '/', OUT = resolve(here, '../godot/data') + '/';

const entry = `import './src/page.js';import{start}from'${R}apps/client/src/game.js';import cart from'${R}cartridges/free-roam/client.js';import{LOOK as neon}from'${R}cartridges/blackout/look.js';import{lookOf,tonesOf}from'${R}apps/client/src/look.js';
const own=host.Neon?{...cart,look:neon}:cart,look=lookOf(own.look);host.Tones(new Float32Array(tonesOf(look).flat()),look.windows.mixed);
globalThis.__start=()=>start(own,{games:[],normal:'free-roam'});import'./src/loop.js';`;
mkdirSync(OUT, { recursive: true }); writeFileSync(OUT + '.gdignore', '');
const names = { name: 'names', setup(b) { b.onResolve({ filter: /^#/ }, ({ path: p }) => ({ path: R + (p === '#engine' ? 'packages/engine/src/index' : p.startsWith('#client/') ? 'apps/client/src/' + p.slice(8) : p.startsWith('#engine/') ? 'packages/engine/src/' + p.slice(8) : 'packages/kits/src/' + p.slice(6)) + '.js' })); } };
await build({
  stdin: { contents: entry, resolveDir: here }, bundle: true, format: 'iife', target: 'es2024', outfile: OUT + 'game.js', logLevel: 'warning',
  define: { 'import.meta.env': '{}', 'import.meta.url': '"http://game/"' },
  plugins: [names, { name: 'port-meridian', setup(b) {
    b.onResolve({ filter: /gl-renderer\.js$/ }, () => ({ path: here + 'src/renderer.js' }));
    b.onLoad({ filter: /client\/src\/game\.js$/ }, ({ path }) => ({ contents: patchGame(readFileSync(path, 'utf8')), loader: 'js' }));
    b.onLoad({ filter: /client\/src\/big-map\.js$/ }, ({ path }) => ({ contents: patchMap(readFileSync(path, 'utf8')), loader: 'js' }));
    b.onLoad({ filter: /client\/src\/far-data\.js$/ }, ({ path }) => ({ contents: patchFar(readFileSync(path, 'utf8')), loader: 'js' }));
    b.onLoad({ filter: /engine\/src\/world\.js$/ }, ({ path }) => ({ contents: patchWorld(readFileSync(path, 'utf8')), loader: 'js' }));
  } }]
});
// the game's own worker for the towns far off, as it is, for a second engine
await build({ stdin: { contents: `import './src/worker-page.js';import'${R}apps/client/src/far-worker.js';`, resolveDir: here }, bundle: true, format: 'iife', target: 'es2024', outfile: OUT + 'far-worker.js', logLevel: 'warning', plugins: [names] });
// the windows' colours and the facades' measures, from the game's own tables, for the world's shader
const F = await import(R + 'apps/client/src/facades.js'), T = await import(R + 'apps/client/src/textures.js');
const n = v => Number.isInteger(+v) ? (+v).toFixed(1) : String(+v), arr = (t, name, f) => { const l = Array.isArray(f) ? f : F.WALL_NAMES.map(k => f(F.WALLS[k])); return `const ${t} ${name}[${l.length}] = {${l.map(a => `${t}(${a.map(n)})`).join(', ')}};\n`; };
writeFileSync(resolve(here, '../godot/shaders/tables.gdshaderinc'), '// Written by host/build.mjs from the game\'s facades.js and look.js. Not edited by hand.\n' + 'uniform vec3 TONES[12]; uniform float MIXED;   // the windows\' and lamps\' light: the look\'s (World.cs)\n'
  + `const float FLOOR_H = ${n(T.FLOOR)}, LINE_GAP = ${n(T.LINE_GAP)};\nvec2 cut_row(int s) { return ${['brick', 'house', 'shed', 'stucco'].map(k => `s == ${F.STYLE_NO[k]} ? vec2(${T.ROWS[k].map(n)}) : `).join('')}vec2(-1.0); }\n`
  + arr('vec4', 'F_WIN', w => w.win.map(v => v / 64)) + arr('vec4', 'F_FRM', w => w.frame.map(v => v / 64)) + arr('vec3', 'F_GLS', w => w.glass) + arr('vec3', 'F_TRM', w => w.trim) + arr('vec4', 'F_VAL', w => [w.wall, w.lit, w.off / 64, w.part]));
rmSync(OUT + 'ground', { recursive: true, force: true }); cpSync(resolve(here, '../godot/ground'), OUT + 'ground', { recursive: true });
rmSync(OUT + 'models', { recursive: true, force: true }); cpSync(R + 'apps/client/public/models', OUT + 'models', { recursive: true });
console.log('built godot/data/game.js');
