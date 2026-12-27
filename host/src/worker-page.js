// What the game's far worker finds round it in the second engine (FarWorker.cs, or check.mjs's stand-in): messages in and out as
// text, and a clock without time: what is put off is done as soon as the message before it is. A town goes out in pieces, so that
// taking it in never costs the game a whole step.
const g = globalThis, later = [];
g.self = g; if (!g.console) g.console = {}; if (!g.performance) g.performance = { now: () => g.Performance?.now?.() ?? Date.now() };
g.setTimeout = f => { later.push(f); return later.length; };
g.postMessage = m => {
  if (m.t !== 'town') { host.Say(JSON.stringify(m)); return; }
  const d = m.data, B = d.buildings; host.Say(JSON.stringify({ ...m, data: { ...d, buildings: null, lamps: Array.from(d.lamps), roads: d.roads.map(r => ({ w: r.w, pts: Array.from(r.pts) })) } }));
  for (let i = 0; i < B.length; i += 120) host.Say(JSON.stringify({ t: 'part', b: B.slice(i, i + 120) })); host.Say('{"t":"whole"}');
};
g.__tell = s => { g.onmessage({ data: JSON.parse(s) }); };
g.__more = () => { const f = later.shift(); if (f) f(); return later.length > 0; };
