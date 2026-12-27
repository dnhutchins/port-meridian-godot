// What has to be different from the browser game's code: named patches, made on the way into the bundle; ../game is never edited.
// [name, place, text to add after it]; with a 1 at the end the text goes in its place instead. A place that isn't there exactly
// once stops the build.
import { readFileSync } from 'node:fs';

const PATCHES = [
  // Godot leaves out what the camera doesn't see by itself, and needs what stands behind it for its shadows
  ['all round, not only the view', 'function inFrustum(x,y,rad){', 'if(__all&&!__lo)return Math.abs(x-activeCamera.x)<DRAW_FAR+rad&&Math.abs(y-activeCamera.y)<DRAW_FAR+rad;'],
  ['all round, far', /function inFrustumFar\([^)]*\)\{/, 'if(__all&&!__lo)return true;'],
  ['far towns: the blocks all round', 'function drawFarRecord(L,c,R,lo,hi,ready,uf,lights){', '__lo=false;'],
  ['far towns: the lights only in view', '  // aircraft warning lights on the towers, flashing as up close', '\n  __lo=true;'],
  ['far towns: a few tiles made in a step', 'if(!T.gpu)farTileGPU(L,T);', 'if(!T.gpu){if(__tiles<=0){__miss++;continue;}__tiles--;farTileGPU(L,T);}', 1],
  ['a polygon kept wherever it is', 'function viewPoly(points,tex,su,sv,ou,ov){', 'if(__all||__lo)return __wholePoly(points,tex,su,sv,ou,ov);'],
  ['what is under a car that has rolled over', 'if(v.rb&&F.clz<4&&near)drawUnderside(v,F,L,W);', 'if(v.rb&&F.clz<4&&near){__lo=true;__host.looseFrom(c);drawUnderside(v,F,L,W);__lo=false;__host.looseFrom(null);}', 1],
  ['which vehicle the next parts belong to', 'function drawVehicle(v,night,c,near){', 'GLR.who(v.id);'],
  ['no figure at the wheel yet', /function drawDriver\([^)]*\)\{/, 'return;'],
  // a chunk that isn't ready is waited for, not drawn by hand
  ['no building by hand', /function drawBuildingAt\([^)]*\) ?\{/, 'return;'],
  ['no ground by hand', /function drawTerrainArea\([^)]*\)\{/, 'return;'],
  ['no far ground by hand', /function farTerrainCells\([^)]*\)\{/, 'return;'],
  ['no far roads by hand', /function farRoadStrips\(c,[^)]*\)\{/, 'if(c)return;'],
  ['a mesh of props says so', 'C.x,C.y,rgbaColor,M.factors,M.objs,R)', ',true'],
  // building the world further out is spare-time work: it gets what is left of a step (16.7 ms), not a set share of it
  ['spare time for the world ahead', 'function streamBudget(){', 'const q=perfRing[(perfI+PERF_N-1)%PERF_N],o=(q.all||0)-(q.stream||0);return clamp(11-o,(streamInfo.nearest??Infinity)<1500?5:1.5,8);'],
  // the first look of a town (signs, its far record) comes in small pieces after the town itself, not all in the step it arrives in
  ['a town\'s signs, later', '  addSigns(u);\n  for(const p of u.props)', '  __later(u,addSigns(u));\n  for(const p of u.props)', 1],
  ['signs, in pieces', 'function addSigns(u){', 'function* addSigns(u){', 1],
  ['signs, a road at a time', '    const sig=r.signals||[];\n    for(const j of r.junctions||[]){\n      const o=R(j.to);if(!o||o.kind===', '    yield;const sig=r.signals||[];\n    for(const j of r.junctions||[]){\n      const o=R(j.to);if(!o||o.kind===', 1],
  ['city limits, a road at a time', '    if(!r||r.ring||r.len<300)continue;', 'yield;'],
  ['billboards, a road at a time', "    if(!r||!(r.kind==='avenue'||r.kind==='boulevard'||r.kind==='bypass'||r.kind==='highway'))continue;", 'yield;'],
  ['a town\'s far record, later', '    if(u.S&&!FAR_REC.has(u.key))keepFarRecord(', "    if(u.S&&!FAR_REC.has(u.key)&&!(u.layout?.airport?.w>0))__later(u,(function*(){keepFarRecord(farRecord(yield* farTownDataG(W,u,LOOK),performance.now()));})());else if(u.S&&!FAR_REC.has(u.key))keepFarRecord(", 1],
  ['the same, in pieces', "import { farTownData } from './far-data.js';", "import { farTownData, farTownDataG } from './far-data.js';", 1],
  // a town's things are handed to the drawing one kind at a time, in the steps after it has come (signs before props: they say which way those face)
  ['a town\'s things, later', "  treeUnit(kind,u);bldUnit(kind,u);propUnit(kind,u);\n  if(kind==='load'){", "  const slow=kind==='load'&&u.S;if(slow)__later(u,(function*(){treeUnit(kind,u);yield;bldUnit(kind,u);yield;addStreetDetail(u);yield;propUnit(kind,u);yield;addAmbientFor(u);})());else{treeUnit(kind,u);bldUnit(kind,u);propUnit(kind,u);}\n  if(kind==='load'){", 1],
  ['the same, not twice', 'addStreetDetail(u);addLitterFor(u);addAmbientFor(u);', 'if(!slow)addStreetDetail(u);addLitterFor(u);if(!slow)addAmbientFor(u);', 1],
  ['litter of a town that has gone, later', 'removeStreetDetail(u);removeLitterFor(u);removeAmbientFor(u);', '__laterDrop(u);removeStreetDetail(u);removeAmbientFor(u);__later(null,removeLitterFor(u));', 1],
  ['the same, in pieces', 'function removeLitterFor(u){', 'function* removeLitterFor(u){', 1],
  ['the same, inside', 'for(const k of u.litterKeys||[])for(const G of[litterGrid,grimeGrid]){', 'yield;'],
  // a chunk's mesh is packed in a step of its own, and not summed up for a graphics card's check there isn't here
  ['buildings packed on their own', "if(performance.now()>=until&&J.i<C.mb.length)return false;}\n  if(J.M.rec.length)", "if(performance.now()>=until)return false;}\n  if(J.M.rec.length)", 1],
  ['no sums of meshes', 'J.mesh=GLR.meshCreate(P,true);J.mesh.sum=[bytesSum(P.verts),bytesSum(P.idx)];}', 'J.mesh=GLR.meshCreate(P,true);}', 1],
  ['which texture is the shops\'', 'GLR.setWallLayers(T.dStone', 'GLR.setShopLayer(T.shopfront.glIndex);GLR.setWallLayers(T.dStone', 1],
  // the lights that stand still are a list of their own (frame.js, __statics)
  ['no tunnel lights among those of the step', 'if(!over)for(const r of roadPaths)if(r&&r.tunnels)for(const F of r.tunnels){\n    if(d2(', 'if(false)for(const r of roadPaths)if(r&&r.tunnels)for(const F of r.tunnels){\n    if(d2(', 1],
  ['no street lamps', "if(gridK>.05){const vl=visible('lamps',lamps,LL_R+LL.lamp.reach,posXY)", "if(false){const vl=visible('lamps',lamps,LL_R+LL.lamp.reach,posXY)", 1],
  ['no masts', 'if(gridK>.05)for(const r of roadPaths)if(r&&r.masts){const S=LL.mast', 'if(false)for(const r of roadPaths)if(r&&r.masts){const S=LL.mast', 1],
  // the frame itself
  ['the frame', 'function render(dt) {', 'return __render(dt);']
];
// The generator: more places to pause in (it only pauses there; what it makes is the same however it is cut up: host/check-world.mjs)
const WORLD = [
  ['roads that lead nowhere, in pieces', 'function pruneDisconnected(){', 'function* pruneDisconnected(){', 1],
  ['the same, inside', 'roadPaths.push(...keep);\n  prepareRoads();return true;', 'roadPaths.push(...keep);\n  yield* prepareRoadsG();return true;', 1],
  ['the same, asked for', "  pruneDisconnected();\n  yield 'prune';", "  yield* pruneDisconnected();\n  yield 'prune';", 1],
  ['tunnels, a road at a time', 'function placeTunnels(S){', 'function* placeTunnels(S){', 1],
  ['the same, inside', "    if(r.foreign||(r.kind!=='avenue'&&r.kind!=='boulevard')||r.len<2*TUN.ramp+900)continue;", "if(sliceDue())yield 'overs';"],
  ['the same, asked for', '  placeOvers(S);\n  placeTunnels(S);', "  placeOvers(S);yield 'overs';\n  yield* placeTunnels(S);", 1],
  ['houses, one at a time', 'd+=Math.max(step,suburbStep)+rand()*(loc?45:90);', "if(sliceDue())yield 'organic';"],
  ['trees round a town, in pieces', "    const x=B.x+60+rand()*(B.w-120),y=B.y+60+rand()*(B.h-120),r=8+rand()*8;", "if(sliceDue())yield 'organic';"],
  // whether another unit's road is near: most points ask about the same few squares as the one before
  // what putting a finished unit into the world needs, worked out ahead in pieces; it holds as long as no other unit has come or gone (__world)
  ['into the world: what can be worked out ahead', 'function stepUnit(u){', `let __world=0;
function* __ahead(u){
  const ver=__world,H=GLOBAL.roadHash,near=new Map(),cells=[];let a,b,c,d,v;
  const any=(x,y,rad)=>{const c0=Math.floor((x-rad)/HASH),c1=Math.floor((x+rad)/HASH),r0=Math.floor((y-rad)/HASH),r1=Math.floor((y+rad)/HASH);
    if(c0===a&&c1===b&&r0===c&&r1===d)return v;a=c0;b=c1;c=r0;d=r1;for(let cx=c0;cx<=c1;cx++)for(let cy=r0;cy<=r1;cy++)if(H.has(hkey(cx,cy)))return v=true;return v=false;};
  for(const r of roadPaths){if(r.foreign)continue;const l=[];for(let s=0;s<=r.len;s+=SAMPLE_STEP){const p=sampleRoad(r,s);if(any(p.x,p.y,11))l.push(s);}near.set(r,l);if(sliceDue())yield 'ahead';}
  for(const[k,l]of roadHash){let j=0;for(const smp of l)if(!roadPaths[smp.ri].foreign){smp._u=u;l[j++]=smp;}l.length=j;if(!j)roadHash.delete(k);if(sliceDue())yield 'ahead';}
  for(const q of buildings){for(let gx=Math.floor(q.x/BGRID);gx<=Math.floor((q.x+q.w)/BGRID);gx++)for(let gy=Math.floor(q.y/BGRID);gy<=Math.floor((q.y+q.h)/BGRID);gy++)cells.push(hkey(gx,gy));if(sliceDue())yield 'ahead';}
  u.__ahead={ver,near,cells};
}
function* __every(len){for(let s=0;s<=len;s+=SAMPLE_STEP)yield s;}
function stepUnit(u){`, 1],
  ['the same, before the unit goes in', 'if(r.done){const c0=now();commitUnit(u);', 'if(r.done&&!u.__ahead){u.gen=__ahead(u);return;}if(r.done){const c0=now();commitUnit(u);__world++;u.__ahead=null;', 1],
  ['the same, units that go', "  for(const u of us)for(const fn of unitListeners.slice())fn('unload',u);", '__world++;'],
  ['the same: only the points with another unit\'s road near', "    for(let s=0;s<=r.len;s+=SAMPLE_STEP){const p=sampleRoad(r,s);if(!anyForeign(p.x,p.y,11))continue;", "    for(const s of u.__ahead.ver===__world?u.__ahead.near.get(r):__every(r.len)){const p=sampleRoad(r,s);if(!anyForeign(p.x,p.y,11))continue;", 1],
  ['the same: buildings\' squares', "  for(const b of C.buildings)for(let gx=Math.floor(b.x/BGRID);gx<=Math.floor((b.x+b.w)/BGRID);gx++)for(let gy=Math.floor(b.y/BGRID);gy<=Math.floor((b.y+b.h)/BGRID);gy++)u.cells.b.push(hkey(gx,gy));", "  u.cells.b=u.__ahead.cells;", 1],
  ['roads\' squares: a new one moves over whole, and is noted as only this unit\'s', "for(const[k,l]of C.roadHash){let d=null;for(const smp of l){if(map[smp.ri]<0)continue;smp.ri=map[smp.ri];smp._u=u;if(!d){d=roadHash.get(k);if(!d)roadHash.set(k,d=[]);u.cells.road.push(k);}d.push(smp);}}\n  linkUnit(u);", "const own=new Set();for(const[k,l]of C.roadHash){for(const smp of l)smp.ri=map[smp.ri];const d=roadHash.get(k);u.cells.road.push(k);if(d)for(const smp of l)d.push(smp);else{roadHash.set(k,l);own.add(k);}}\n  linkUnit(u,own);", 1],
  ['the same, handed on', 'function linkUnit(u){', 'function linkUnit(u,own){', 1],
  ['the same, asked instead of looking at every road in the square', "foreign=k=>{let v=fc.get(k);if(v===undefined){v=false;const a=roadHash.get(k);if(a)for(const o of a){const R=roadPaths[o.ri];if(R&&R.unit!==u){v=true;break;}}fc.set(k,v);}return v;};", "foreign=k=>roadHash.has(k)&&!own.has(k);", 1],
  ['the same: most points ask about the same few squares as the one before', "for(let cx=c0;cx<=c1;cx++)for(let cy=r0;cy<=r1;cy++)if(foreign(hkey(cx,cy)))return true;return false;};", "if(c0===__a&&c1===__b&&r0===__c&&r1===__d)return __v;__a=c0;__b=c1;__c=r0;__d=r1;for(let cx=c0;cx<=c1;cx++)for(let cy=r0;cy<=r1;cy++)if(foreign(hkey(cx,cy)))return __v=true;return __v=false;};let __a,__b,__c,__d,__v;", 1],
  ['the expressway round a city: places for its junction, in pieces', 'const spots=[];for(let i=0;i<N;i+=5){', "if(sliceDue())yield 'ring';"],
  ['the same, places to land', "      for(let s=260;s<=o.len-260;s+=40){\n        const p=sampleRoad(o,s),far=", "      for(let s=260;s<=o.len-260;s+=40){if(sliceDue())yield 'ring';\n        const p=sampleRoad(o,s),far=", 1],
  ['the same, the first part of a way out', 'if(!p.J.lead)continue;if(++n>24)break;', "if(!p.J.lead){if(sliceDue())yield 'ring';continue;}if(++n>24)break;if(sliceDue())yield 'ring';", 1],
  ['the ring\'s route, in pieces', 'function ringRoute(salt=0){', 'function* ringRoute(salt=0){', 1],
  ['the same, inside', '  for(let i=0;i<N;i++)for(let m=0;m<M;m++){\n    const b=B[i],o=off(m)', "  for(let i=0;i<N;i++)for(let m=0;m<M;m++){if(sliceDue())yield 'ring';\n    const b=B[i],o=off(m)", 1],
  ['the same, asked for', "const route=ringRoute(t);yield 'ring';", "const route=yield* ringRoute(t);yield 'ring';", 1],
  ['houses round a turning circle, one at a time', 'for(let t=rim;t<rim+160;t+=12){', "if(sliceDue())yield 'organic';"],
  ['lamps, a road at a time', 'function placeLamps(){', 'function* placeLamps(){', 1],
  ['the same, inside', '    let side=1;\n    for(let s=60;s<r.len-30;s+=240){', "    if(sliceDue())yield 'lamps';let side=1;\n    for(let s=60;s<r.len-30;s+=240){", 1],
  ['the same, asked for', '  placeLamps();\n', '  yield* placeLamps();\n', 1],
  // what is left behind goes a little at a time: a town, or three squares of country, in one step
  ['left behind, a little at a time', "if(far){if(u.state==='ready')drop.push(u);units.delete(u.key);}", "if(far){if(u.state==='ready'){const w=u.S?3:1;if(gone&&gone+w>3)continue;gone+=w;drop.push(u);}units.delete(u.key);}", 1],
  ['the same, counted', 'const t0=now(),want=wantedUnits(foci,load),drop=[];', 'let gone=0;']
];
// A town as it is seen from far off: the same function, but one that pauses
const FAR = [
  ['the same as a generator', 'export function farTownData(W, u, look) {', 'export function farTownData(W, u, look) { const g = farTownDataG(W, u, look); let r; do r = g.next(); while (!r.done); return r.value; }\nexport function* farTownDataG(W, u, look) {\n  { let n = 0; for (const b of u.buildings) if (b.kind !== \'pier\') { dress(b, W); if (++n % 40 === 0) yield; } }', 1],
  ['lamps', '  u.lamps.forEach((l, i) => {', '  for (let i = 0; i < u.lamps.length; i++) { const l = u.lamps[i]; if (i % 40 === 39) yield;', 1],
  ['lamps, the end', "i * 4);\n  });", "i * 4);\n  }", 1],
  ['streets', '|| r.pts.length < 2) continue;', 'yield;']
];
export function patchFar(text) { return apply(text, FAR, 'far-data.js'); }
export function patchWorld(text) { return apply(text, WORLD, 'world.js'); }
const extra = readFileSync(new URL('src/frame.js', import.meta.url), 'utf8');
function apply(text, patches, file) {
  for (const [name, find, add, instead] of patches) {
    const hit = typeof find === 'string' ? (text.split(find).length === 2 ? find : null) : (text.match(new RegExp(find.source, 'g')) || []).length === 1 ? text.match(find)[0] : null;
    if (!hit) throw new Error(`patch "${name}": its place in ${file} is not there exactly once`);
    text = text.replace(hit, () => (instead ? '' : hit) + add);
  }
  return text;
}
export function patchGame(text) {
  text = apply(text, PATCHES, 'game.js');
  const end = 'window.__pm = {';   // inside start(), so the added functions see everything the game's own do
  if (text.split(end).length !== 2) throw new Error('no single place for frame.js');
  return text.replace(end, () => extra + '\n' + end);
}
