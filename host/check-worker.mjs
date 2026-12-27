// check.mjs's stand-in for the second engine that makes the towns far off (FarWorker.cs)
import { readFileSync } from 'node:fs';
import { parentPort, workerData } from 'node:worker_threads';
globalThis.host = { Say: s => workerData.postMessage(s) };
(0, eval)(readFileSync(new URL('../godot/data/far-worker.js', import.meta.url), 'utf8'));
const more = () => { if (__more()) setImmediate(more); };
parentPort.on('message', s => { __tell(s); setImmediate(more); });
