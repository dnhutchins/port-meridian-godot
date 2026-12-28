// Is the world still the browser game's? The game's own dev-tools/world-sig.mjs on the engine as it is, and on the patched one
// made to pause wherever it can: everything made on a drive through several towns has to be the same, and so has what is left
// after a drive out and back that drops what is far behind (check-unload.mjs). node check-world.mjs (under a minute)
import { spawn } from 'node:child_process';
import { cpSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';
import { patchWorld } from './patches.mjs';
const G = fileURLToPath(new URL('../game', import.meta.url)), T = mkdtempSync(tmpdir() + '/pm-world-'), W = '/packages/engine/src/world.js';
for (const d of ['packages', 'cartridges', 'dev-tools', 'package.json']) cpSync(`${G}/${d}`, `${T}/${d}`, { recursive: true });
const text = patchWorld(readFileSync(G + W, 'utf8')), fine = text.replace('SLICE_MS=4', 'SLICE_MS=0'); if (fine === text) throw new Error('SLICE_MS is not where it was');
writeFileSync(T + W, fine);
const run = (root, script = G + '/dev-tools/world-sig.mjs') => new Promise((ok, no) => { let o = ''; const p = spawn(process.execPath, ['--stack-size=4000', script, root, '100000']); p.stdout.on('data', d => o += d); p.stderr.pipe(process.stderr); p.on('close', c => c ? no(new Error('world-sig ended with ' + c)) : ok(o.replace(/ ms \d+/g, '').trim())); });
try {
  const drive = fileURLToPath(new URL('check-unload.mjs', import.meta.url)), [a, b] = (await Promise.all([Promise.all([run(G), run(G, drive)]), Promise.all([run(T), run(T, drive)])])).map(q => q.join('\n'));
  console.log(b); if (a !== b) { console.error('NOT THE SAME WORLD. The browser game\'s:\n' + a); process.exitCode = 1; } else console.log('the same world, patched or not');
} finally { rmSync(T, { recursive: true, force: true }); }
