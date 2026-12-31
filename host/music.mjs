// The radio's 18 pieces (all CC0; game/SOUNDTRACK_LICENSES.md), fetched into the built game: node music.mjs <folder>. They aren't in the repository. music.json has what each must be
// (sha256): another file under the same name is refused. One that can't be fetched is left out, with a word; the radio plays the others. `--pin` writes music.json anew.
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
const { RADIO_STATIONS } = await import(new URL('../game/apps/client/src/audio/radio.js', import.meta.url)), pins = new URL('./music.json', import.meta.url), want = existsSync(pins) ? JSON.parse(readFileSync(pins)) : {}, pin = process.argv.includes('--pin'), to = process.argv[2], files = [], got = {}; let wrong = 0;
mkdirSync(to, { recursive: true }); const sum = b => createHash('sha256').update(b).digest('hex');
for (const t of RADIO_STATIONS.flatMap(s => s.tracks)) {
  const at = join(to, t.file); let b = existsSync(at) ? readFileSync(at) : null, from = 'here already'; if (b && want[t.file] && sum(b) !== want[t.file]) b = null;
  for (const url of b ? [] : t.fallbackUrls) for (let n = 0; n < 3 && !b; n++) try { const r = await fetch(url, { headers: { 'user-agent': 'game soundtrack fetcher' }, signal: AbortSignal.timeout(120000) }); if (!r.ok) { console.log(`  ${url}: ${r.status}`); break; } const d = Buffer.from(await r.arrayBuffer()), magic = d.subarray(0, 4).toString('latin1'); if (d.length < 20000 || !(magic === 'OggS' || magic.startsWith('ID3') || d[0] === 0xff && (d[1] & 0xe0) === 0xe0)) { console.log(`  ${url}: no music`); break; } b = d; from = url; } catch (e) { console.log(`  ${url}: ${e.message}`); await new Promise(r => setTimeout(r, 2000 * (n + 1))); }
  if (!b) { console.log(`MISSING ${t.file}`); continue; } const h = sum(b); if (!pin && want[t.file] && want[t.file] !== h) { console.log(`WRONG ${t.file}: it is ${h}`); wrong++; continue; } if (!want[t.file]) console.log(`not pinned: "${t.file}": "${h}"`);
  writeFileSync(at, b); files.push(t.file); got[t.file] = h; console.log(`${t.file}: ${(b.length / 1048576).toFixed(1)} MB, ${from}`);
}
writeFileSync(join(to, 'index.json'), JSON.stringify({ files })); if (pin) writeFileSync(pins, JSON.stringify(got, null, 1) + '\n'); console.log(`${files.length} of 18 pieces`); process.exit(wrong ? 1 : 0);
