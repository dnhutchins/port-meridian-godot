// Run by check-world.mjs on the browser game's engine and on the patched one: a drive out of the city and back, with what is far behind
// dropped as in the game, then everything that is loaded, and what the squares answer when asked. node check-unload.mjs <root of a game>
import { pathToFileURL } from 'node:url';
const W = await import(pathToFileURL(process.argv[2] + '/packages/engine/src/world.js').href); W.buildWorld('harbor-falcon-42');
const f = v => typeof v === 'number' ? v.toFixed(1) : String(v), H = s => { let h = 7; for (let k = 0; k < s.length; k++) h = (h * 31 + s.charCodeAt(k)) >>> 0; return h; };
const settle = (x, y) => { for (let i = 0; i < 200000 && W.streamWorld([{ x, y }], { load: 10500, keep: 13500, budget: 8 }).pending; i++); };
let most = 0, dropped = 0, before = 0;
W.onUnits((kind, u) => { if (kind === 'unload') { dropped++; if (u.state !== 'ready') console.log('a unit that was not all there was dropped:', u.key); } });
for (const [x1, y1] of [[42000, 3000], [40000, 26000], [2000, 2000]]) { const [x0, y0] = globalThis.at || [0, 0]; for (let i = 1; i <= 40; i++) settle(x0 + (x1 - x0) * i / 40, y0 + (y1 - y0) * i / 40); globalThis.at = [x1, y1];
  const roads = W.roadPaths.filter(Boolean), end = r => r ? f(r.pts[0].x) + ',' + f(r.pts[0].y) + ',' + f(r.len) : 'GONE';
  console.log('at', x1, y1, 'units', W.loadedUnits().map(u => u.key).sort().join(' ').length, H(W.loadedUnits().map(u => u.key).sort().join(' ')), 'roads', roads.length, H(roads.map(r => end(r) + ':' + r.junctions.map(j => f(j.s) + '>' + end(W.roadPaths[j.to]) + '@' + f(j.ts)).sort().join(';')).sort().join('|')),
    ...['buildings', 'trees', 'lamps', 'roadPieces', 'LOTS', 'RAMPS', 'SIGNALS', 'PROPS', 'LANES'].map(k => k + ' ' + W[k].length + ' ' + H(W[k].map(q => f(q.x ?? q.mx ?? q.ax) + ',' + f(q.y ?? q.my ?? q.ay)).sort().join('|'))));
  const ask = []; for (let i = 0; i < 4000; i++) { const x = x1 + ((i * 7919) % 26000) - 13000, y = y1 + ((i * 104729) % 26000) - 13000, q = W.nearestRoadSample(x, y, 600), b = []; W.buildingsNear(x, y, 200, t => b.push(f(t.x) + ',' + f(t.y))); const p = []; W.propsNear(x, y, 150, t => p.push(t.id)); ask.push((q ? f(q.x) + ',' + f(q.y) + end(W.roadPaths[q.ri]) : '-') + b.sort().join(';') + p.sort().join(';') + f(W.groundZ(x, y))); }
  console.log('  asked 4000 times', H(ask.join('|')), ask.filter(a => a[0] !== '-').length, 'near a road');
}
console.log('units dropped', dropped > 20 ? 'many' : dropped);
