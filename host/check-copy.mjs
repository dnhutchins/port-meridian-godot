// Is ../game still the browser game's v25.12, untouched? Each file's git hash is compared with the list kept in copy.txt.
//   node check-copy.mjs          compare
//   node check-copy.mjs --write  write the list anew (only after copying a newer version over)
import { createHash } from 'node:crypto';
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
const root = fileURLToPath(new URL('../game/', import.meta.url)), list = fileURLToPath(new URL('copy.txt', import.meta.url)), skip = new Set(['node_modules', 'dist', 'data']);
const now = new Map(), walk = d => { for (const e of readdirSync(root + d, { withFileTypes: true })) if (e.isDirectory()) { if (!skip.has(e.name)) walk(d + e.name + '/'); } else { const b = readFileSync(root + d + e.name); now.set(d + e.name, createHash('sha1').update(`blob ${b.length}\0`).update(b).digest('hex')); } };
walk('');
if (process.argv.includes('--write')) { writeFileSync(list, [...now].sort((a, b) => a[0] < b[0] ? -1 : 1).map(([f, h]) => `${h} ${f}`).join('\n') + '\n'); console.log('written:', now.size, 'files'); }
else {
  const was = new Map(readFileSync(list, 'utf8').trim().split('\n').map(l => [l.slice(41), l.slice(0, 40)])), wrong = [...new Set([...was.keys(), ...now.keys()])].filter(f => was.get(f) !== now.get(f));
  if (wrong.length) { console.error('game/ is not the untouched copy:\n  ' + wrong.join('\n  ')); process.exit(1); } console.log('game/ is untouched:', now.size, 'files');
}
