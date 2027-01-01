// Writes what the picture needs out of the browser game's code into files, once; they are kept in the repository, and the game itself needs no JavaScript:
//   node bake.mjs        (godot/data/game.js must have been built: cd host && node build.mjs)
//   data/textures.bin    the materials of textures.js: 44 layers of 256 x 256, first their colours, then bumps, gloss and crevices; gzip
//   data/places.json     the places and hours the pictures are compared at (host/src/places.js)
import { copyFileSync, mkdirSync, readdirSync, writeFileSync } from 'node:fs'; import { gzipSync } from 'node:zlib'; import { game, said } from './game.mjs'; import { PLACES } from '../../host/src/places.js';
const D = new URL('../data/', import.meta.url).pathname, G = new URL('../../godot/', import.meta.url).pathname; await game(); const [size, layers, color, mat] = said.Textures;
writeFileSync(D + 'textures.bin', gzipSync(Buffer.concat([Buffer.from(color), Buffer.from(mat)]), { level: 9 })); writeFileSync(D + 'places.json', JSON.stringify(PLACES, null, '\t') + '\n'); mkdirSync(D + 'ground', { recursive: true }); for (const f of readdirSync(G + 'ground')) if (f.endsWith('.webp')) copyFileSync(G + 'ground/' + f, D + 'ground/' + f.replace('.webp', '.bin'));
console.log(size, layers, color.length, mat.length); process.exit();
