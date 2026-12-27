// Bundles the untouched browser game (../game) with its two stand-ins into ../godot/data/game.js, and copies the models.
// Nothing in ../game is edited: what has to be different is a named patch below, made to the text on its way through, and
// the build stops if the text it expects isn't there.
import { build } from 'esbuild';
import { cpSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const here = fileURLToPath(new URL('.', import.meta.url)), R = resolve(here, '../game') + '/', OUT = resolve(here, '../godot/data') + '/';

const PATCHES = [
  // Godot leaves out what the camera doesn't see by itself, and needs what stands behind it for its shadows
  ['all round, not only the view', 'function inFrustum(x,y,rad){', 'if(__all)return Math.abs(x-activeCamera.x)<DRAW_FAR+rad&&Math.abs(y-activeCamera.y)<DRAW_FAR+rad;'],
  ['all round, far', /function inFrustumFar\([^)]*\)\{/, 'if(__all)return true;'],
  ['a polygon kept wherever it is', 'function viewPoly(points,tex,su,sv,ou,ov){', 'if(__all)return __wholePoly(points,tex,su,sv,ou,ov);'],
  ['which vehicle the next parts belong to', 'function drawVehicle(v,night,c,near){', 'GLR.who(v.id);'],
  ['no figure at the wheel yet', /function drawDriver\([^)]*\)\{/, 'return;'],
  // a chunk that isn't ready is waited for, not drawn by hand
  ['no building by hand', /function drawBuildingAt\([^)]*\) ?\{/, 'return;'],
  ['no ground by hand', /function drawTerrainArea\([^)]*\)\{/, 'return;'],
  ['no far ground by hand', /function farTerrainCells\([^)]*\)\{/, 'return;'],
  ['no far roads by hand', /function farRoadStrips\(c,[^)]*\)\{/, 'if(c)return;'],
  ['a mesh of props says so', 'C.x,C.y,rgbaColor,M.factors,M.objs,R)', ',true'],
  // building the world further out is spare-time work: it gets what is left of a step (16.7 ms), not a set share of it
  ['spare time for the world ahead', 'function streamBudget(){', 'const q=perfRing[(perfI+PERF_N-1)%PERF_N],o=(q.all||0)-(q.stream||0);return clamp(11-o,(streamInfo.nearest??Infinity)<1500?5:1.5,8);'],
  // the frame itself
  ['the frame', 'function render(dt) {', 'return __render(dt);'],
  ['no far towns yet, so no worker', /function farWant\([^)]*\)\{/, 'return;']
];
const extra = readFileSync(here + 'src/frame.js', 'utf8');
function patchGame(text) {
  for (const [name, find, add] of PATCHES) {
    const hit = typeof find === 'string' ? (text.split(find).length === 2 ? find : null) : (text.match(new RegExp(find.source, 'g')) || []).length === 1 ? text.match(find)[0] : null;
    if (!hit) throw new Error(`patch "${name}": its place in game.js is not there exactly once`);
    text = text.replace(hit, () => hit + add);
  }
  const end = 'window.__pm = {';   // inside start(), so the added functions see everything the game's own do
  if (text.split(end).length !== 2) throw new Error('no single place for frame.js');
  return text.replace(end, () => extra + '\n' + end);
}
const entry = `import './src/page.js';import{start}from'${R}apps/client/src/game.js';import cart from'${R}cartridges/free-roam/client.js';
globalThis.__start=()=>start(cart,{games:[],normal:'free-roam'});import'./src/loop.js';`;
mkdirSync(OUT, { recursive: true }); writeFileSync(OUT + '.gdignore', '');
await build({
  stdin: { contents: entry, resolveDir: here }, bundle: true, format: 'iife', target: 'es2024', outfile: OUT + 'game.js', logLevel: 'warning',
  define: { 'import.meta.env': '{}', 'import.meta.url': '"http://game/"' },
  plugins: [{ name: 'port-meridian', setup(b) {
    b.onResolve({ filter: /gl-renderer\.js$/ }, () => ({ path: here + 'src/renderer.js' }));
    b.onResolve({ filter: /^#/ }, ({ path: p }) => ({ path: R + (p === '#engine' ? 'packages/engine/src/index' : p.startsWith('#client/') ? 'apps/client/src/' + p.slice(8) : p.startsWith('#engine/') ? 'packages/engine/src/' + p.slice(8) : 'packages/kits/src/' + p.slice(6)) + '.js' }));
    b.onLoad({ filter: /client\/src\/game\.js$/ }, ({ path }) => ({ contents: patchGame(readFileSync(path, 'utf8')), loader: 'js' }));
  } }]
});
// the windows' colours and the facades' measures, from the game's own tables, for the world's shader
const F = await import(R + 'apps/client/src/facades.js'), { tonesOf, lookOf } = await import(R + 'apps/client/src/look.js'), look = lookOf({});
const n = v => Number.isInteger(+v) ? (+v).toFixed(1) : String(+v), arr = (t, name, f) => { const l = Array.isArray(f) ? f : F.WALL_NAMES.map(k => f(F.WALLS[k])); return `const ${t} ${name}[${l.length}] = {${l.map(a => `${t}(${a.map(n)})`).join(', ')}};\n`; };
writeFileSync(resolve(here, '../godot/shaders/tables.gdshaderinc'), '// Written by host/build.mjs from the game\'s facades.js and look.js. Not edited by hand.\n' + arr('vec3', 'TONES', tonesOf(look)) + `const float MIXED = ${n(look.windows.mixed)};\n`
  + arr('vec4', 'F_WIN', w => w.win.map(v => v / 64)) + arr('vec4', 'F_FRM', w => w.frame.map(v => v / 64)) + arr('vec3', 'F_GLS', w => w.glass) + arr('vec3', 'F_TRM', w => w.trim) + arr('vec4', 'F_VAL', w => [w.wall, w.lit, w.off / 64, w.part]));
rmSync(OUT + 'models', { recursive: true, force: true }); cpSync(R + 'apps/client/public/models', OUT + 'models', { recursive: true });
console.log('built godot/data/game.js');
