// The browser game's 2D drawing (radar, map, lines over the picture), written down for Godot (Canvas.cs) in place of being drawn. Every call is a number for
// what it is and its measures; texts and colours are given numbers too. Nothing is worked out here: Godot keeps the transforms.
export const OP = { begin: 0, move: 1, line: 2, arc: 3, close: 4, fill: 5, stroke: 6, fillRect: 7, strokeRect: 8, save: 9, restore: 10, translate: 11, rotate: 12, scale: 13, set: 14, fillStyle: 15, strokeStyle: 16, width: 17, alpha: 18, dash: 19, font: 20, align: 21, base: 22, fillText: 23, strokeText: 24, image: 25, quad: 26, clip: 27, ellipse: 28, cap: 29, clear: 30, linear: 31, radial: 32, round: 33 };
const NAMED = { white: '#ffffff', black: '#000000', transparent: 'rgba(0,0,0,0)' }, colours = new Map();
// a colour as one number: 0xAARRGGBB
export function colour(s) {
  let v = colours.get(s); if (v !== undefined) return v; let c = String(NAMED[s] || s).trim(), m; const b = (r, g, b, a) => (Math.round(Math.max(0, Math.min(1, a)) * 255) * 16777216) + (Math.min(255, r | 0) << 16 | Math.min(255, g | 0) << 8 | Math.min(255, b | 0));
  if (c[0] === '#') { let h = c.slice(1); if (h.length < 6) h = [...h].map(q => q + q).join(''); const n = parseInt(h.slice(0, 6), 16); v = b(n >> 16, n >> 8 & 255, n & 255, h.length > 6 ? parseInt(h.slice(6, 8), 16) / 255 : 1); }
  else if ((m = c.match(/^rgba?\(([^)]*)\)/))) { const p = m[1].split(/[\s,/]+/).map(Number); v = b(p[0], p[1], p[2], p.length > 3 ? p[3] : 1); } else v = b(255, 0, 255, 1);
  if (colours.size > 4000) colours.clear(); colours.set(s, v); return v;
}
let ids = 0; const sent = new Map();   // the small canvases that are drawn on others: id → its recorder
export class Recorder {
  constructor(canvas) { this.canvas = canvas; this.id = ++ids; this.a = new Float32Array(256); this.n = 0; this.words = []; this.known = new Map(); this.version = 0; this.at = -1; this.last = {}; this._font = ''; }
  reset() { this.n = 0; if (this.words.length > 400) { this.words = []; this.known.clear(); } this.last = {}; }
  put(...v) { if (this.n + v.length > this.a.length) { const b = new Float32Array(this.a.length * 2 + v.length); b.set(this.a); this.a = b; } for (const x of v) this.a[this.n++] = x; this.version++; }
  word(s) { s = String(s); let i = this.known.get(s); if (i === undefined) { i = this.words.length; this.words.push(s); this.known.set(s, i); } return i; }
  paint(op, v) { if (v && v.stops) { const f = v.stops.flatMap(([k, c]) => [k, ...split(colour(c))]); this.put(v.radial ? OP.radial : OP.linear, op, ...v.p, v.stops.length, ...f); this.last[op] = null; return; } if (this.last[op] === v) return; this.last[op] = v; this.put(op, ...split(colour(v))); }
}
const split = c => [Math.floor(c / 65536), c % 65536];   // (a Float32 holds 24 bits)
const R = Recorder.prototype, plain = (name, op, n) => { R[name] = function (...v) { this.put(op, ...v.slice(0, n)); }; };
plain('beginPath', OP.begin, 0); plain('moveTo', OP.move, 2); plain('lineTo', OP.line, 2); plain('closePath', OP.close, 0); plain('fill', OP.fill, 0); plain('stroke', OP.stroke, 0); plain('fillRect', OP.fillRect, 4); plain('strokeRect', OP.strokeRect, 4);
plain('translate', OP.translate, 2); plain('rotate', OP.rotate, 1); plain('setTransform', OP.set, 6); plain('quadraticCurveTo', OP.quad, 4); plain('clip', OP.clip, 0); plain('clearRect', OP.clear, 4);
R.save = function () { this.put(OP.save); (this.kept ||= []).push(this.last); this.last = { ...this.last }; }; R.restore = function () { this.put(OP.restore); this.last = this.kept?.pop() || {}; };
R.scale = function (x, y) { this.put(OP.scale, x, y); }; R.arc = function (x, y, r, a, b, back) { this.put(OP.arc, x, y, r, a, b, back ? 1 : 0); }; R.ellipse = function (x, y, rx, ry, t, a, b) { this.put(OP.ellipse, x, y, rx, ry, t || 0, a ?? 0, b ?? 7); };
R.roundRect = function (x, y, w, h, r) { this.put(OP.round, x, y, w, h, Array.isArray(r) ? r[0] : r || 0); };
R.setLineDash = function (d) { this.put(OP.dash, d.length, ...d); }; R.fillText = function (s, x, y) { this.put(OP.fillText, this.word(s), x, y); }; R.strokeText = function (s, x, y) { this.put(OP.strokeText, this.word(s), x, y); };
R.measureText = function (s) { return { width: String(s).length * (this.size || 10) * .6 }; };
R.createLinearGradient = (x0, y0, x1, y1) => ({ p: [x0, y0, x1, y1], stops: [], addColorStop(k, c) { this.stops.push([k, c]); } });
R.createRadialGradient = (x0, y0, r0, x1, y1, r1) => ({ radial: true, p: [x1, y1, r0, r1], stops: [], addColorStop(k, c) { this.stops.push([k, c]); } });
R.createImageData = R.getImageData = (...a) => { const w = a.length > 2 ? a[2] : a[0], h = a.length > 2 ? a[3] : a[1]; return { width: w, height: h, data: new Uint8ClampedArray(w * h * 4) }; }; R.putImageData = R.arcTo = R.bezierCurveTo = () => {};
// another canvas laid on this one: it goes over once, and again when it has been drawn on since
R.drawImage = function (c, ...v) {
  const q = c?.getContext?.('2d'); if (!(q instanceof Recorder) || !q.n) return; if (v.length > 4) v = v.slice(4); if (q.at !== q.version) { q.at = q.version; host.Picture?.(q.id, c.width, c.height, q.a, q.n, q.words.join('\n')); sent.set(q.id, q); } q.used = clock; this.put(OP.image, q.id, v[0], v[1], v[2] ?? c.width, v[3] ?? c.height);
};
const set = (name, f) => Object.defineProperty(R, name, { set: f, get() { return this['_' + name]; } });
set('fillStyle', function (v) { this._fillStyle = v; this.paint(OP.fillStyle, v); }); set('strokeStyle', function (v) { this._strokeStyle = v; this.paint(OP.strokeStyle, v); });
set('lineWidth', function (v) { this._lineWidth = v; if (this.last.w !== v) { this.last.w = v; this.put(OP.width, v); } }); set('globalAlpha', function (v) { this._globalAlpha = v; this.put(OP.alpha, v); });
set('lineCap', function (v) { this._lineCap = v; if (this.last.cap !== v) { this.last.cap = v; this.put(OP.cap, v === 'round' ? 1 : 0); } }); set('textAlign', function (v) { this._textAlign = v; this.put(OP.align, v === 'center' ? 1 : v === 'right' || v === 'end' ? 2 : 0); }); set('textBaseline', function (v) { this._textBaseline = v; this.put(OP.base, v === 'middle' ? 1 : v === 'top' || v === 'hanging' ? 2 : 0); });
set('font', function (v) { this._font = v; const m = String(v).match(/(?:(\d{3}|bold)\s+)?(\d+(?:\.\d+)?)px/); this.size = m ? +m[2] : 10; if (this.last.f !== v) { this.last.f = v; this.put(OP.font, this.size, m?.[1] === 'bold' ? 700 : +(m?.[1] || 400)); } });
let clock = 0;
// once a step: pictures nobody has laid on anything for half a minute are given back (they go over again when they are wanted)
export function tidy() { if (++clock % 300) return; for (const [id, q] of sent) if (clock - q.used > 1800) { host.PictureFree?.(id); q.at = -1; sent.delete(id); } }
