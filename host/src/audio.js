// The browser's sound machine (Web Audio), as far as sfx.js and radio.js use it: every call is written down with its time, for Synth.cs, which works after the same standard.
// The clock is the synth's, a little ahead, so that an order is there before its time comes.
const LEAD = .025, NODE = { gain: 0, osc: 1, biquad: 2, pan: 3, delay: 4, source: 5 }, WAVE = { sine: 0, square: 1, sawtooth: 2, triangle: 3 }, FILTER = { lowpass: 0, highpass: 1, bandpass: 2 };
export const orders = { a: new Float64Array(4096), n: 0 }; let ids = 0, bufs = 0, clock = 0;
const put = (...v) => { if (orders.n + v.length > orders.a.length) { const b = new Float64Array(orders.a.length * 2); b.set(orders.a); orders.a = b; } for (const x of v) orders.a[orders.n++] = x; };
export const setClock = t => { clock = t; };
class Param {
  constructor(node, k, v) { this.node = node; this.k = k; this._v = v; }
  get value() { return this._v; } set value(v) { this._v = v; put(4, this.node.id, this.k, 0, v, clock, 0); }
  setValueAtTime(v, t) { this._v = v; put(4, this.node.id, this.k, 0, v, t, 0); return this; } linearRampToValueAtTime(v, t) { this._v = v; put(4, this.node.id, this.k, 1, v, t, 0); return this; }
  exponentialRampToValueAtTime(v, t) { this._v = v; put(4, this.node.id, this.k, 2, v, t, 0); return this; } setTargetAtTime(v, t, c) { this._v = v; if (this.node.radio) host.Muffle?.(this.node.radio, v, c); else put(4, this.node.id, this.k, 3, v, t, c); return this; }
}
class Node {
  constructor(kind) { this.id = ++ids; put(1, this.id, NODE[kind]); }
  connect(to) { if (this.radio) { to.radio ||= to.kind === 'biquad' ? 1 : this.radio === 1 ? 2 : 3; if (!to.master) return to; } if (to instanceof Param) put(3, this.id, to.node.id, to.k); else put(2, this.id, to.id); return to; }
}
const wave = { get type() { return this._t; }, set type(v) { this._t = v; put(5, this.id, (this.kind === 'biquad' ? FILTER : WAVE)[v] ?? 0); } };
const typed = o => Object.defineProperty(o, 'type', Object.getOwnPropertyDescriptor(wave, 'type'));
export class AudioContext {
  constructor() { ids = bufs = 0; this.sampleRate = 48000; this.destination = { id: 0, master: true }; } get currentTime() { return clock; } resume() { return Promise.resolve(); }
  createGain() { const n = new Node('gain'); n.gain = new Param(n, 0, 1); return n; }
  createOscillator() { const n = typed(new Node('osc')); n._t = 'sine'; n.frequency = new Param(n, 0, 440); n.start = (t = 0) => put(7, n.id, t, 0); n.stop = (t = 0) => put(8, n.id, t); return n; }
  createBiquadFilter() { const n = new Node('biquad'); n.kind = 'biquad'; typed(n); n._t = 'lowpass'; n.frequency = new Param(n, 0, 350); n.Q = new Param(n, 1, 1); return n; }
  createStereoPanner() { const n = new Node('pan'); n.pan = new Param(n, 0, 0); return n; }
  createDelay() { const n = new Node('delay'); n.delayTime = new Param(n, 0, 0); return n; }
  createBuffer(c, len) { const d = new Float32Array(len), b = { id: ++bufs, sent: false, d, getChannelData: () => d }; return b; }
  createBufferSource() { const n = new Node('source'); Object.defineProperty(n, 'buffer', { set(b) { if (!b.sent) { b.sent = true; host.SoundBuffer(b.id, b.d); } put(9, n.id, b.id); } }); Object.defineProperty(n, 'loop', { set(v) { put(10, n.id, v ? 1 : 0); } }); n.start = (t = 0, o = 0) => put(7, n.id, t, o); n.stop = (t = 0) => put(8, n.id, t); return n; }
  createMediaElementSource() { return { radio: 3, connect(to) { to.radio = 3; } }; }   // (the radio goes by itself: Radio.cs. Its filter is 1, the gain behind it 2)
}
// ---- the radio's two players: files that lie with the game. One from elsewhere is as good as not there
const decks = [];
export class Deck {
  constructor() { this.i = decks.length; decks.push(this); this._s = ''; this._v = 1; this.onended = this.onerror = null; this.going = false; }
  get src() { return this._s; } set src(v) { this._s = v; this.bad = !v.startsWith('/'); this.pause(); if (this.bad) setTimeout(() => this.onerror?.(), 0); else host.Deck(this.i, 0, 0, v.slice(1)); }
  get volume() { return this._v; } set volume(v) { if (v !== this._v) { this._v = v; host.Deck(this.i, 1, v, ''); } }
  get currentTime() { return this.bad ? 0 : host.DeckAt(this.i); } set currentTime(v) { if (this.going || v) host.Deck(this.i, 2, v, ''); } get duration() { return this.bad ? NaN : host.DeckLong(this.i) || NaN; }
  load() {} play() { this.going = !this.bad; if (!this.bad) host.Deck(this.i, 3, 0, ''); return Promise.resolve(); } pause() { if (this.going) { this.going = false; host.Deck(this.i, 4, 0, ''); } }
}
// each step: what time it is there, and what became of the players
export function soundStep() { clock = host.SoundTime() + LEAD; for (const d of decks) if (d.going) { const s = host.DeckState(d.i); if (s === 2) { d.going = false; d.onended?.(); } else if (s === 3) { d.going = false; d.onerror?.(); } } }
export function soundSend() { if (orders.n) { host.Sound(orders.a, orders.n); orders.n = 0; } }
