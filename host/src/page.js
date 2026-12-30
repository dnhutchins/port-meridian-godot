// Just enough of a browser for the game to run in a bare V8: elements, storage and a canvas that do nothing, timers and files
// that the host works. `host` is the C# side (or check.mjs's stand-in for it).
import { Recorder } from './canvas.js';
const g = globalThis, bus = new Map();
export const listen = (t, f) => { if (!bus.has(t)) bus.set(t, []); bus.get(t).push(f); };
export const fire = (t, e = {}) => { for (const f of bus.get(t) || []) f({ preventDefault() {}, stopPropagation() {}, target: null, ...e }); };
if (!g.performance) g.performance = { now: () => g.Performance.now() };   // (ClearScript's own clock has a capital)
if (!g.console) g.console = {};
if (!g.__node) for (const k of ['log', 'info', 'warn', 'error', 'debug']) g.console[k] = (...a) => host.Log(a.map(x => x instanceof Error ? x.stack : String(x)).join(' '));

const nothing = () => {};
// what a cartridge's or the game's page writes into its elements goes to Godot's HUD by the element's id: 0 a text, 1 whether it is seen, 2 a width
const say = (id, how, what) => host.Write?.(id, how, String(what)); let pads = false;
export function padWords(on) { if (pads === on) return; pads = on; for (const [id, el] of byId) if (el.__html) say(id, 0, words(el.__html)); say('keys', 0, on ? 'Y ENTER / USE · ▲ PHONE · RB PIN\n◀ ▶ RADIO · VIEW CAMERA\nMENU PAUSE AND MAP' : 'E ENTER · J JOURNAL · C TOW\nQ PIN · T CLOCK\nV CAMERA · R RADIO · ESC MENU'); }
// the little HTML the game's texts have, in Godot's own marks; what isn't known goes
const words = h => String(h).replace(/\[/g, '[lb]').replace(/<span class="(\w+)only">([\s\S]*?)<\/span>/g, (m, k, t) => k === (pads ? 'pad' : 'kb') ? t : '').replace(/<i class="sw[^"]*" style="background:([^"]+)"><\/i>/g, '[color=$1]■[/color]').replace(/<b>/g, '[color=#f5c56b][b]').replace(/<\/b>/g, '[/b][/color]').replace(/<small>/g, '[font_size=9][color=#94a6b8] ').replace(/<\/small>/g, '[/color][/font_size]')
  .replace(/<span class="warn">([\s\S]*?)<\/span>/g, '[color=#ff8a6b]$1[/color]').replace(/<[^>]*>/g, '').replace(/&nbsp;/g, ' ').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&#39;/g, "'").replace(/&amp;/g, '&');
function element(id = '', tag = '') {
  const names = new Set(), kids = [], on = {}; let ctx = null;
  const el = {
    id, tagName: tag, style: { setProperty: nothing }, dataset: {}, textContent: '', innerHTML: '', value: '', children: kids, childNodes: kids,
    width: 480, height: 270, get clientWidth() { return g.innerWidth; }, get clientHeight() { return g.innerHeight; }, offsetWidth: 100, offsetHeight: 100,
    classList: { add: (...n) => n.forEach(x => names.add(x)), remove: (...n) => n.forEach(x => names.delete(x)), contains: n => names.has(n), toggle(n, v = !names.has(n)) { v ? names.add(n) : names.delete(n); return v; } },
    addEventListener(t, f) { (on[t] ||= []).push(f); }, appendChild: c => (kids.push(c), c), append: (...c) => { kids.push(...c); }, insertBefore: c => c,
    getAttribute: () => null, hasAttribute: () => false, querySelector: () => element(), querySelectorAll: () => [], contains: () => false, closest: () => null,
    click() { for (const f of on.click || []) f({ preventDefault: nothing, stopPropagation: nothing, target: el }); },
    getContext: t => t === 'webgl2' ? card : ctx ||= new Recorder(el), getBoundingClientRect: () => ({ left: 0, top: 0, width: g.innerWidth, height: g.innerHeight, right: g.innerWidth, bottom: g.innerHeight }), toDataURL: () => ''
  };
  for (const k of ['removeEventListener', 'prepend', 'before', 'after', 'insertAdjacentHTML', 'insertAdjacentElement', 'remove', 'replaceChildren', 'setAttribute', 'removeAttribute', 'focus', 'blur', 'scrollIntoView', 'play', 'pause', 'load']) el[k] = nothing;
  if (id) {
    let text = '', html = '', width = ''; const show = () => say(id, 1, names.has('show') || names.has('hidden') === false && !names.has('show') && id !== 'toast' && id !== 'bigText' ? 1 : 0), C = el.classList;
    Object.defineProperties(el, { textContent: { get: () => text, set(v) { v = String(v); if (v !== text) { text = v; say(id, 0, v); } } }, innerHTML: { get: () => html, set(v) { v = String(v); if (v !== html) { html = el.__html = v; say(id, 0, words(v)); } } }, className: { get: () => [...names].join(' '), set(v) { names.clear(); for (const n of String(v).split(/\s+/)) if (n) names.add(n); show(); } } });
    Object.defineProperty(el.style, 'width', { get: () => width, set(v) { if (v !== width) { width = v; say(id, 2, v); } } }); for (const k of ['add', 'remove', 'toggle']) { const f = C[k]; C[k] = (...a) => { const r = f(...a); show(); return r; }; }
  }
  return el;
}
const byId = new Map(), $ = id => { if (!byId.has(id)) byId.set(id, element(id)); return byId.get(id); };
const kept = new Map();
g.localStorage = { getItem: k => kept.has(k) ? kept.get(k) : null, setItem: (k, v) => { kept.set(k, String(v)); }, removeItem: k => { kept.delete(k); }, key: i => [...kept.keys()][i], get length() { return kept.size; } };
if (host.View) kept.set('pm.view.v25', JSON.stringify(host.View));   // asked for; otherwise the game decides by the graphics card's name (reach.js)
const card = { getExtension: () => null, getParameter: () => host.Card, RENDERER: 1 };
g.location = { hash: '#seed=' + host.Seed + '&game=free-roam', search: '', href: 'http://game/', origin: 'http://game', reload: nothing };
g.history = { replaceState: nothing };

export const pad = { connected: false, id: 'Gamepad', buttons: Array.from({ length: 17 }, () => ({ value: 0, pressed: false })), axes: [0, 0, 0, 0] };
Object.defineProperty(g, 'navigator', { value: { userAgent: '', maxTouchPoints: 0, getGamepads: () => [pad] }, configurable: true });
g.document = Object.assign(element('document'), {
  body: element('body'), documentElement: element('html'), head: element('head'), getElementById: $, createElement: t => element('', t), createElementNS: (n, t) => element('', t),
  createTextNode: () => element(), hasFocus: () => true, visibilityState: 'visible', title: '', addEventListener: listen, pointerLockElement: null, exitPointerLock: nothing
});
g.window = g; g.innerWidth = 1280; g.innerHeight = 720; g.devicePixelRatio = 1; g.addEventListener = listen; g.removeEventListener = nothing;
g.matchMedia = () => ({ matches: false, addEventListener: nothing, addListener: nothing });
g.requestAnimationFrame = () => 0; g.cancelAnimationFrame = nothing; g.screen = { width: 1280, height: 720 };
g.getComputedStyle = () => ({ getPropertyValue: () => '#55d7d6' });
// the game's far worker (far-worker.js): a second engine beside this one. What it says comes as text, a town in many small
// pieces, and is taken in for a moment each step
let worker = null, town = null; if (!g.URL) g.URL = class { constructor(u) { this.href = String(u); } };
g.Worker = class { constructor() { worker = this; host.WorkerStart(); } postMessage(m) { host.WorkerPost(JSON.stringify(m)); } };
export function hearWorkers(ms) {
  if (!worker) return; const until = performance.now() + ms;
  while (performance.now() < until) {
    const s = host.WorkerTake(); if (!s) return; const m = JSON.parse(s);
    if (m.t === 'part') { town.data.buildings.push(...m.b); continue; }
    if (m.t === 'town') { town = m; const d = m.data; d.buildings = []; d.lamps = new Float32Array(d.lamps); for (const r of d.roads) r.pts = new Float32Array(r.pts); continue; }
    worker.onmessage({ data: m.t === 'whole' ? town : m }); if (m.t === 'whole') { town = null; return; }
  }
}
g.Audio = g.Image = function () { return element(); };

// timers, run between steps
let timers = [], timerId = 0;
g.setTimeout = (f, ms = 0) => { timers.push({ id: ++timerId, at: performance.now() + ms, f }); return timerId; };
g.setInterval = (f, ms = 0) => { const id = ++timerId, again = () => { f(); timers.push({ id, at: performance.now() + ms, f: again }); }; timers.push({ id, at: performance.now() + ms, f: again }); return id; };
g.clearTimeout = g.clearInterval = id => { timers = timers.filter(t => t.id !== id); };
export function runTimers() { if (!timers.length) return; const now = performance.now(), due = timers.filter(t => t.at <= now); if (!due.length) return; timers = timers.filter(t => t.at > now); for (const t of due) t.f(); }

if (!g.TextDecoder) g.TextDecoder = class { decode(u) { let s = ''; for (let i = 0; i < u.length; i += 8192) s += String.fromCharCode(...u.subarray(i, i + 8192)); return decodeURIComponent(escape(s)); } };

// the vehicles' and the people's models come from files; there is nothing else to fetch
const file = path => { const n = host.Size(path); if (n < 0) return null; const u = new Uint8Array(n); host.Read(path, u); return u; };
g.fetch = async url => {
  const path = String(url).replace(/^\//, ''), u = path.startsWith('models/') ? file(path) : null;
  return u ? { ok: true, status: 200, arrayBuffer: async () => u.buffer, json: async () => JSON.parse(new TextDecoder().decode(u)) } : { ok: false, status: 404, json: async () => null, arrayBuffer: async () => new ArrayBuffer(0) };
};
