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
  // what breaks, moves and smokes (stage 2, step 4; frame.js)
  ['a part recorded to be moved about: no shading in it', 'const shadeN=(nx,ny,nz)=>{', 'if(__rigid)return 1;'],
  ['the same: no points of light', /function farLight\([^)]*\)\{/, 'if(__rigid)return;'],
  ['trains run by themselves', '  drawTrains(c,lines,night,R);\n', '', 1],
  ['twice as many things hidden', 'if(list.length<64)list.push(h[1],h[2]);', 'if(list.length<128)list.push(h[1],h[2]);', 1],
  ['a lot with its fence down has a layer of its own', 'if(propKept(L)&&!PROP_FB.has(L))continue;', 'if(propKept(L)||PROP_FB.has(L))continue;', 1],
  ['the same, wire', "if(L.fence!=='chain')continue;const cx", "if(L.fence!=='chain'||PROP_FB.has(L))continue;const cx", 1],
  ['a driver further off before the people\'s models are in: they have no trousers of their own, so in full, as in the browser', 'if(!drawPersonModel(p,lod))drawPed(p,lod);', 'if(!drawPersonModel(p,lod))drawPed(p,p.pants===undefined?2:lod);', 1],
  ['signals apart from the other props', '  for(const p of signalProps){\n    if(d2', '  if(__props!==2)for(const p of signalProps){\n    if(d2', 1],
  ['a signal that is down', 'const k=knockOf(p.id);if(k){drawProp(p,propPose(p,k,tt),night);continue;}', 'if(knockOf(p.id))continue;', 1],
  ['the other props', '  W.propsNear(c.x,c.y,PROP_R+20,p=>{', '  if(__props===1)return;W.propsNear(c.x,c.y,PROP_R+20,p=>{', 1],
  ['a prop that is down', 'const k=knockOf(p.id);if(!k&&propKept(p))return;', 'const k=null;if(knockOf(p.id)||propKept(p))return;', 1],
  ['which lamps a signal has', /function drawSignalHead\([^)]*\)\{/, 'if(__heads){__heads.push({x,y,z,face,at:state});state=-9;}'],
  ['the same, on the pole', 'drawSignalHead(p.x,p.y,g+29,p.f1,W.signalState(S,tt,0),night);drawSignalHead(p.x,p.y,g+17,p.f2,W.signalState(S,tt,1),night);', 'drawSignalHead(p.x,p.y,g+29,p.f1,[S,0],night);drawSignalHead(p.x,p.y,g+17,p.f2,[S,1],night);', 1],
  ['the same, on an arm', 'drawSignalHead(hx,hy,z-12,face,W.signalState(S,tt,axis),night)', 'drawSignalHead(hx,hy,z-12,face,[S,axis],night)', 1],
  ['the same, on a wire', 'drawSignalHead(hx,hy,zt-16,face,W.signalState(S,tt,axis),night)', 'drawSignalHead(hx,hy,zt-16,face,[S,axis],night)', 1],
  ['street names are drawn each step', "words=part!=='static'&&(p.x-c.x)**2+(p.y-c.y)**2<(300*VIEW)**2", "words=part!=='static'", 1],
  ['the same, on an arm', 'if(words&&(c.x-cx)*fn[0]+(c.y-cy)*fn[1]>0)drawText(', 'if(words)__names?.push([', 1],
  ['the same, its end', '[fn[1],-fn[0],0],[0,0,1],1.6,st.blade.fg);', '[fn[1],-fn[0],0],[0,0,1],1.6,st.blade.fg]);', 1],
  ['the same, on a wire', 'if(words&&(c.x-nx)*ffx+(c.y-ny)*ffy>0)drawText(', 'if(words)__names?.push([', 1],
  ['the same, on a wire, its end', '[ffy,-ffx,0],[0,0,1],1.5,st.blade.fg);', '[ffy,-ffx,0],[0,0,1],1.5,st.blade.fg]);', 1],
  ['soft smoke', "for(let k=0;k<8;k++){const an=k/8*Math.PI*2,hx=Math.cos(an)*sz,vz=Math.sin(an)*sz*.78;pts.push({x:px+rx*hx,y:py+ry*hx,z:pz+vz});}\n      worldPolyT(pts,[g,g,Math.min(255,g+5),al],1,null,0);", '__host.puff(px,py,pz,sz,rx,ry,g,al);', 1],
  ['far ground: what lies there first', 'const M=farBlockMesh(`t${k}:${bx}:${by}`,x,y,', 'const M=!__farReady(`t${k}:${bx}:${by}`,x,y,BS)?undefined:farBlockMesh(`t${k}:${bx}:${by}`,x,y,', 1],
  ['what has a mesh coming is waited for', 'const propKept=it=>!!it._pc&&it._pc.on===frameNo;', 'const propKept=it=>!!it._pc;', 1],
  ['more down than can be hidden: they stay', 'else h[3].on=-1;}', ';}', 1],
  ['one level of detail gives way to the next', 'if(q.gpu&&d2>q.from**2&&(lod<2||q.from<360*VIEW))M=q;', 'if(q.gpu&&d2*__levelK>q.from**2&&(lod<2||q.from<360*VIEW))M=q;', 1],
  // keys that are Godot's to carry out, also from the journal's quick page (Main.Do)
  ['full screen', "case 'KeyF': toggleFullscreen(); break;", "case 'KeyF': globalThis.host.Write?.('', 4, 'full'); break;", 1],
  ['the lines for testers', "case 'F3': if (!repeat) perfShow = !perfShow; break;", "case 'F3': if (!repeat) globalThis.host.Write?.('', 4, 'times'); break;", 1],
  ['the ground is always drawn whole', /case 'KeyG': highQuality = !highQuality;[^\n]*break;/, "case 'KeyG': toast('The ground goes by the quality here: F5.'); break;", 1],
  // what is said of a page and a browser
  ['saving has stopped', "Saving has stopped working in this browser (private mode, or its storage is full): progress from now on won\\'t be kept.", 'Saving has stopped working (is the disk full?): progress from now on is not kept.', 1],
  ['the view, from the next start', '`View distance: ${viewPref.toUpperCase()} from the next time the page is opened.`', '`View distance: ${viewPref.toUpperCase()} from the next start of the game.`', 1],
  ['the same, beside the button', "' (AFTER A RELOAD)'", "' (NEXT START)'", 1],
  ['how built-up the city that stands here is', 'function buildClientWorld(seed, density = densityPref) {', '__built=density;'],
  ['soft smoke of tyres and engines', `    const pts = []; for (let k = 0; k < 8; k++) { const ang = k / 8 * Math.PI * 2, h = Math.cos(ang) * s, vz = Math.sin(ang) * s; pts.push({ x: p.x + rx * h, y: p.y + ry * h, z: p.z + vz }); }
    worldPolyT(pts, [p.rgb[0], p.rgb[1], p.rgb[2], a], 1, null, 0);`, '    __host.puff(p.x, p.y, p.z, s * 1.25, rx, ry, p.rgb, a);', 1],
  ['no painted pools under the floodlights', 'if(on)for(const M of ap.masts){', 'if(false)for(const M of ap.masts){', 1],   // (they are real lights: __statics)
  ['whose bones they are', 'GLR.person(M.gpu,parts,[p.x,p.y,base],BONEBUF,PAL);', 'GLR.person(M.gpu,parts,[p.x,p.y,base],BONEBUF,PAL,p.player?-1:__folk?__who(p):p.ri|0);', 1],   // (between two steps each person's are blended: World.cs, People)
  // a chunk that isn't ready is waited for, not drawn by hand
  ['no building by hand', /function drawBuildingAt\([^)]*\) ?\{/, 'return;'],
  ['no ground by hand', /function drawTerrainArea\([^)]*\)\{/, 'return;'],
  ['no far ground by hand', /function farTerrainCells\([^)]*\)\{/, 'return;'],
  ['no far roads by hand', /function farRoadStrips\(c,[^)]*\)\{/, 'if(c)return;'],
  ['a mesh of props says so', 'C.x,C.y,rgbaColor,M.factors,M.objs,R)', ',true'],
  // building the world further out is spare-time work: it gets what is left of a step (16.7 ms), not a set share of it
  ['spare time for the world ahead', 'function streamBudget(){', 'const q=perfRing[(perfI+PERF_N-1)%PERF_N],o=(q.all||0)-(q.stream||0);return clamp(11-o,(streamInfo.nearest??Infinity)<1500?5:1.5,8);'],
  // the first look of a town (signs, its far record) comes in small pieces after the town itself, not all in the step it arrives in
  ['a town\'s signs, later', '  addSigns(u);\n  for(const p of u.props)', '  if(!u.S)(__signs||=[]).push([u,addSigns(u)]);\n  for(const p of u.props)', 1],
  ['signs, in pieces', 'function addSigns(u){', 'function* addSigns(u){', 1],
  ['signs, a road at a time', '    const sig=r.signals||[];\n    for(const j of r.junctions||[]){\n      const o=R(j.to);if(!o||o.kind===', '    yield;const sig=r.signals||[];\n    for(const j of r.junctions||[]){\n      const o=R(j.to);if(!o||o.kind===', 1],
  ['city limits, a road at a time', '    if(!r||r.ring||r.len<300)continue;', 'yield;'],
  ['no more of the world before the signs stand', '  Object.assign(streamInfo,W.streamWorld(foci,', '  if(!__signsFirst(budget))Object.assign(streamInfo,W.streamWorld(foci,', 1],
  ['billboards, a road at a time', "    if(!r||!(r.kind==='avenue'||r.kind==='boulevard'||r.kind==='bypass'||r.kind==='highway'))continue;", 'yield;'],
  ['a town\'s far record, later', '    if(u.S&&!FAR_REC.has(u.key))keepFarRecord(', "    if(u.S&&!FAR_REC.has(u.key)&&!(u.layout?.airport?.w>0))__later(u,(function*(){keepFarRecord(farRecord(yield* farTownDataG(W,u,LOOK),performance.now()));})());else if(u.S&&!FAR_REC.has(u.key))keepFarRecord(", 1],
  ['the same, in pieces', "import { farTownData } from './far-data.js';", "import { farTownData, farTownDataG } from './far-data.js';", 1],
  // a town's things are handed to the drawing one kind at a time, in the steps after it has come (signs before props: they say which way those face)
  ['a town\'s things, later', "  treeUnit(kind,u);bldUnit(kind,u);propUnit(kind,u);\n  if(kind==='load'){", "  const slow=kind==='load'&&u.S;if(slow){(__signs||=[]).push([u,addSigns(u)]);__later(u,(function*(){treeUnit(kind,u);yield;bldUnit(kind,u);yield;addStreetDetail(u);yield;propUnit(kind,u);yield;addAmbientFor(u);yield;yield* __warm(u);})());}else{treeUnit(kind,u);bldUnit(kind,u);propUnit(kind,u);}\n  if(kind==='load'){", 1],
  ['a town\'s ground, later', "  if(u.pieces&&u.pieces.length)GROUND[kind==='load'?'add':'remove'](u.pieces);", "  if(u.pieces&&u.pieces.length){if(kind==='load')__later(u,__groundG('add',u.pieces));else __later(null,__groundG('remove',u.pieces));}", 1],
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
  // tufts, flowers and bushes in tiles that are kept (frame.js): all of each, whatever the distance it was made at
  ['the same, a tile of it', 'const d2=(it.x-c.x)**2+(it.y-c.y)**2;if(d2>R*R)continue;\n      const{x,y,z,a,s}=it;', 'const d2=(it.x-c.x)**2+(it.y-c.y)**2;if(__grassR?it.x-c.x>=R||it.x-c.x<-R||it.y-c.y>=R||it.y-c.y<-R:d2>R*R)continue;\n      const{x,y,z,a,s}=it;', 1],
  // litter and grime in tiles that fade in (frame.js), not in the street's layer
  ['litter apart from the street', "matLevel=4;groundPoly(pts,.25,'#3b4044',8.8);matLevel=0;\n  }\n  drawLitter(c);", "matLevel=4;groundPoly(pts,.25,'#3b4044',8.8);matLevel=0;\n  }", 1],
  ['a tile of litter', 'const R=440*SMALL_VIEW,g0', 'const R=__litR||440*SMALL_VIEW,g0', 1],
  ['the same, only one of the two', 'const gl=grimeGrid.get(W.hkey(gx,gy));if(gl)', 'const gl=__litW!==1&&grimeGrid.get(W.hkey(gx,gy));if(gl)', 1],
  ['the same, the other', 'const ll=litterGrid.get(W.hkey(gx,gy));if(ll)', 'const ll=__litW!==2&&litterGrid.get(W.hkey(gx,gy));if(ll)', 1],
  ['the same, all of it', 'if(d2>R*R||(it.w<1.3&&d2>(220*SMALL_VIEW)**2)||', 'if(!__litR&&(d2>R*R||(it.w<1.3&&d2>(220*SMALL_VIEW)**2))||', 1],
  ['the same, cans', "(it.kind==='can'||it.kind==='bottle')&&d2<140*140", "(it.kind==='can'||it.kind==='bottle')&&(__litR||d2<140*140)", 1],
  ['the same, crumpled', "it.kind!=='card'&&d2<260*260", "it.kind!=='card'&&(__litR||d2<260*260)", 1],
  ['bushes with leaves', "const col=it.t<.5?'#3f5f34':'#4c6b3a';ellipsoidW(", "const col=it.t<.5?'#3f5f34':'#4c6b3a';if(__grassR){__bush(it);continue;}ellipsoidW(", 1],
  ['what grows in the grass', 'const R=380*SMALL_VIEW,g0', 'const R=__grassR||380*SMALL_VIEW,g0', 1],
  ['the same, tufts', 'blades=d2<160*160?5:3', 'blades=__grassR||d2<160*160?5:3', 1],
  ['the same, flowers', 'const n=d2<140*140?6:3;for(let f=0', 'const n=__grassR||d2<140*140?6:3;for(let f=0', 1],
  ['the same, bushes', "it.k==='bush'&&d2<300*300", "it.k==='bush'&&(__grassR||d2<300*300)", 1],
  // buildings with a model of their own, kept in tiles (frame.js): every side of them, and their red lights apart
  ['a side of a building, whichever way you come', ',facing:c=>(c.x-S[0])', ',facing:c=>camFree||(c.x-S[0])', 1],
  ['a column\'s red light, each step', 'if(night&&d<2500)farLight(', 'if(night&&d<2500&&!camFree)farLight(', 1],
  ['an elevator\'s', "    if(night)farLight(C.x,C.y,top+3,3,'#ff2a1c',c,1.2,255);", "    if(night&&!camFree)farLight(C.x,C.y,top+3,3,'#ff2a1c',c,1.2,255);", 1],
  ['the railway\'s piers are buildings, near and far', /function railFarPiers\([^)]*\)\{/, 'return;'],
  // the frame itself
  ['the frame', 'function render(dt) {', '__render(dt);{const n=ctx.n;drawFade(dt);ctx.n=n;}return;']
];
// The generator: more places to pause in (it only pauses there; what it makes is the same however it is cut up: host/check-world.mjs)
const WORLD = [
  // the heights of roads and pavements worked out so far: 150 squares of up to 40,000 each came to some 400 MB after an hour in one place. A million in all, then the oldest squares go
  ['no more heights kept than a million', 'if(c.size>40000)c.clear();c.set(k,v);return v;', `if(c.size>40000)c.clear();c.set(k,v);
  if(++__heights>1e6){__heights=0;for(const q of surfCache.values())__heights+=q.size;for(const[g,q]of surfCache){if(__heights<75e4)break;if(q===c)continue;__heights-=q.size;surfCache.delete(g);}}
  return v;`, 1],
  ['how many there are', 'const SURF_CELL=2000;', 'let __heights=0;'],
  ['a junction planned in pieces', 'function stackRoads(J,A,F,', 'function* stackRoads(J,A,F,', 1],
  ['the same, asked for', 'p.J.lead=stackRoads(p.J,p.J.A,null,', 'p.J.lead=yield* stackRoads(p.J,p.J.A,null,', 1],
  ['the same, its carriageways', '  const main=(q,under)=>{\n', '  const main=function*(q,under){\n', 1],
  ['the same, one at a time', 'const back=main(-1);if(!back)return null;const out=main(1,back.pts);', 'const back=yield* main(-1);if(!back)return null;const out=yield* main(1,back.pts);', 1],
  ['the same, each length tried', '      const B=stackBend({C,m,at},i,A,q,E.off-2,E.lane2,q*E.axis,E.merge2,lead,R);', '      if(sliceDue())yield \'ring\';const B=stackBend({C,m,at},i,A,q,E.off-2,E.lane2,q*E.axis,E.merge2,lead,R);', 1],
  ['the same, the land under it', 'const land=(P,w)=>P.map((p,k)=>{const a=P[Math.max(0,k-1)],b=P[Math.min(P.length-1,k+1)],l=Math.hypot(b.x-a.x,b.y-a.y)||1,nx=-(b.y-a.y)/l,ny=(b.x-a.x)/l;let h=-Infinity;for(const s of[-w-30,-w,0,w,w+30])h=Math.max(h,terrainHeight(p.x+nx*s,p.y+ny*s));return h+E.clear+E.slab+5;});', 'const land=function*(P,w){const out=[];for(let k=0;k<P.length;k++){if(k%8===0&&sliceDue())yield \'ring\';const p=P[k],a=P[Math.max(0,k-1)],b=P[Math.min(P.length-1,k+1)],l=Math.hypot(b.x-a.x,b.y-a.y)||1,nx=-(b.y-a.y)/l,ny=(b.x-a.x)/l;let h=-Infinity;for(const s of[-w-30,-w,0,w,w+30])h=Math.max(h,terrainHeight(p.x+nx*s,p.y+ny*s));out.push(h+E.clear+E.slab+5);}return out;};', 1],
  ['the same, land under a carriageway', 'over=land(pts,W),n=pts.length', 'over=yield* land(pts,W),n=pts.length', 1],
  ['the same, right turns', '  const side=(q,M)=>{\n', '  const side=function*(q,M){\n', 1],
  ['the same, land under them', 'const h=heights(land(pts,E.rampW/2),', 'const h=heights(yield* land(pts,E.rampW/2),', 1],
  ['the same, both', 'const right=side(1,out),left=right&&side(-1,back);', 'const right=yield* side(1,out),left=right&&(yield* side(-1,back));', 1],
  ['a link in pieces', 'function linkLine(J,F,barred){', 'function* linkLine(J,F,barred){', 1],
  ['the same, row by row, a link', '    const n=new Float64Array(W*3).fill(Infinity),f=new Int16Array(W*3).fill(-1);\n    for(let w=0;w<W;w++){\n      if(Math.abs(w-H)>Math.min(k,K-k))continue;const p=pt(k,w),bad=barred(p.x,p.y,E.clearOf+40),q=((w-H)*E.step-want(k))/700;', '    if(sliceDue())yield \'ring\';const n=new Float64Array(W*3).fill(Infinity),f=new Int16Array(W*3).fill(-1);\n    for(let w=0;w<W;w++){\n      if(Math.abs(w-H)>Math.min(k,K-k))continue;const p=pt(k,w),bad=barred(p.x,p.y,E.clearOf+40),q=((w-H)*E.step-want(k))/700;', 1],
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
  ['the same, before the unit goes in', 'if(r.done){const c0=now();commitUnit(u);', 'if(r.done&&!u.__ahead){u.gen=__ahead(u);return;}if(r.done){const c0=now();u.__in=commitUnit(u);u.gen=null;', 1],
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
  ['the same, asked for', "const route=ringRoute(t);yield 'ring';", "const route=yield* ringRoute(t);yield 'ring-route';", 1],
  ['the same, by name: its line', "const G=ringLine(route);yield 'ring';", "const G=ringLine(route);yield 'ring-line';", 1],
  ['the same, its ramps', "const ramps=ringRamps(G);yield 'ring';", "const ramps=ringRamps(G);yield 'ring-ramps';", 1],
  ['the same, its link', "const A=linkLine(p.J,p.F,barred);yield 'ring';", "const A=yield* linkLine(p.J,p.F,barred);yield 'ring-link';", 1],
  ['the same, its stack', "const K=stackRoads(p.J,A,p.F,{C,z,N,m,at},barred);yield 'ring';", "const K=yield* stackRoads(p.J,A,p.F,{C,z,N,m,at},barred);yield 'ring-stack';", 1],
  ['houses round a turning circle, one at a time', 'for(let t=rim;t<rim+160;t+=12){', "if(sliceDue())yield 'organic';"],
  ['lamps, a road at a time', 'function placeLamps(){', 'function* placeLamps(){', 1],
  ['the same, inside', '    let side=1;\n    for(let s=60;s<r.len-30;s+=240){', "    if(sliceDue())yield 'lamps';let side=1;\n    for(let s=60;s<r.len-30;s+=240){", 1],
  ['the same, asked for', '  placeLamps();\n', '  yield* placeLamps();\n', 1],
  // what is left behind goes a little at a time: a town, or three squares of country, in one step
  // Into the world a slice at a time (until 2026-12-28 all at once: a tenth of a second). What stands in the squares and what the roads
  // meet goes in bit by bit; the lists everybody reads, and the listeners, all in the last slice. Nothing else is made meanwhile, and a
  // town that is on its way in is never dropped. A town is always a kilometre off when it comes, so nobody walks in half of one.
  ['into the world: a slice at a time', "function commitUnit(u){\n  const C=u.ctx;u.state='ready';u.loadedAt=now();", "function* commitUnit(u){\n  const C=u.ctx;roadGraph=null;", 1],
  ['the same, the next slice of it', 'function stepUnit(u){\n  if(!u.gen)', 'function stepUnit(u){\n  if(u.__in){sliceT0=now();if(u.__in.next().done){u.__in=null;__world++;u.__ahead=null;}return;}\n  if(!u.gen)', 1],
  ['the same, roads\' squares', "for(const[k,l]of C.roadHash){for(const smp of l)smp.ri=map[smp.ri];", "for(const[k,l]of C.roadHash){if(sliceDue())yield 'in';for(const smp of l)smp.ri=map[smp.ri];", 1],
  ['the same, what the roads meet', '  linkUnit(u,own);', '  yield* linkUnit(u,own);', 1],
  ['the same, a generator', 'function linkUnit(u,own){', 'function* linkUnit(u,own){', 1],
  ['the same, a road at a time', '  for(const r of u.roads){\n    for(const s of u.__ahead.ver===__world', "  for(const r of u.roads){if(sliceDue())yield 'in';\n    for(const s of u.__ahead.ver===__world", 1],
  ['the same, a point at a time', "u.__ahead.near.get(r):__every(r.len)){const p=sampleRoad(r,s);", "u.__ahead.near.get(r):__every(r.len)){if(sliceDue())yield 'in';const p=sampleRoad(r,s);", 1],
  ['the same, the others\' roads', '  for(const R of roadPaths){\n    if(!R||R.unit===u)continue;', "  for(const R of roadPaths){\n    if(!R||R.unit===u)continue;if(sliceDue())yield 'in';", 1],
  ['the same, buildings\' squares', '  tag(C.buildings,u,buildings);for(const b of C.buildings)gridBuilding(bgrid,b);', "  for(const b of C.buildings){if(sliceDue())yield 'in';b._u=u;gridBuilding(bgrid,b);}", 1],
  ['the same, whose each thing is', '  tag(C.trees,u,trees);tag(C.lamps,u,lamps);tag(C.roadPieces,u,roadPieces);tag(C.LOTS,u,LOTS);tag(C.LANES,u,LANES);\n  tag(C.RAMPS,u,RAMPS);tag(C.MECHANICS,u,MECHANICS);tag(C.RACES,u,RACES);tag(C.SIGNALS,u,SIGNALS);tag(C.PROPS,u,PROPS);\n', "  const lists=[[C.buildings,buildings],[C.trees,trees],[C.lamps,lamps],[C.roadPieces,roadPieces],[C.LOTS,LOTS],[C.LANES,LANES],[C.RAMPS,RAMPS],[C.MECHANICS,MECHANICS],[C.RACES,RACES],[C.SIGNALS,SIGNALS],[C.PROPS,PROPS]];\n  for(const[l]of lists){let n=0;for(const it of l){if((++n&255)===0&&sliceDue())yield 'in';it._u=u;}}\n", 1],
  ['the same, by number', 'for(const p of C.PROPS)propById.set(p.id,p);', "for(const p of C.PROPS){if(sliceDue())yield 'in';propById.set(p.id,p);}", 1],
  ['the same, the other squares', '  mergeGrid(C.PGRID,PGRID,u,u.cells.p);mergeGrid(C.AGRID,AGRID,u,u.cells.a);mergeGrid(C.RGRID,RGRID,u,u.cells.r);mergeGrid(C.OGRID,OGRID,u,u.cells.o);mergeGrid(C.TGRID,TGRID,u,u.cells.t);mergeGrid(C.XGRID,XGRID,u,u.cells.x);mergeGrid(C.LGRID,LGRID,u,u.cells.l);gridFences(u,C.LOTS);', "  for(const[a,b,c]of[[C.PGRID,PGRID,'p'],[C.AGRID,AGRID,'a'],[C.RGRID,RGRID,'r'],[C.OGRID,OGRID,'o'],[C.TGRID,TGRID,'t'],[C.XGRID,XGRID,'x'],[C.LGRID,LGRID,'l']])yield* mergeGrid(a,b,u,u.cells[c]);yield* gridFences(u,C.LOTS);\n  yield 'in';for(const[l,to]of lists)for(const it of l)to.push(it);", 1],
  ['the same, a square at a time', 'function mergeGrid(src,dst,u,keys){for(const[k,l]of src){', "function* mergeGrid(src,dst,u,keys){for(const[k,l]of src){if(sliceDue())yield 'in';", 1],
  ['the same, fences', "function gridFences(u,lots){\n  lots.forEach((L,i)=>{\n    if(!L.fence||L.fence==='none')return;", "function* gridFences(u,lots){\n  for(let i=0;i<lots.length;i++){const L=lots[i];if(sliceDue())yield 'in';\n    if(!L.fence||L.fence==='none')continue;", 1],
  ['the same, fences, the end', 'l.push(L);u.cells.f.push(k);}\n  });\n}', 'l.push(L);u.cells.f.push(k);}\n  }\n}', 1],
  ['the same, all there', '  surfDirty(u);roadGraph=null;u.ctx=null;u.gen=null;\n  for(const fn of unitListeners.slice())', "  surfDirty(u);roadGraph=null;u.ctx=null;u.gen=null;u.state='ready';u.loadedAt=now();\n  for(const fn of unitListeners.slice())", 1],
  ['the same, before anything else is made', ".filter(u=>u.state!=='ready').sort((a,b)=>dist0(a)-dist0(b));", ".filter(u=>u.state!=='ready').sort((a,b)=>!!b.__in-!!a.__in||dist0(a)-dist0(b));", 1],
  ['the same, and never dropped on the way', '    if(u.spawnPin)continue;\n    let far=true;', '    if(u.spawnPin||u.__in)continue;\n    let far=true;', 1],
  // and out of it: the squares a slice at a time, then the lists and the listeners at once, then the rest
  ['out of the world: a slice at a time', "function unloadUnits(us){\n  if(!us.length)return;\n", "function* unloadUnits(us){\n  const gone=new Set(us),left=it=>!gone.has(it._u),clean=function*(G,keys){for(const k of new Set(keys)){if(sliceDue())yield 'out';const l=G.get(k);if(!l)continue;filterInPlace(l,left);if(!l.length)G.delete(k);}};\n  for(const u of us)for(const[G,c]of[[roadHash,'road'],[bgrid,'b'],[PGRID,'p'],[AGRID,'a'],[RGRID,'r'],[OGRID,'o'],[TGRID,'t'],[XGRID,'x'],[LGRID,'l'],[FGRID,'f']])yield* clean(G,u.cells[c]);\n  yield 'out';\n", 1],
  ['the same, the squares are done', "  const clean=(G,keys)=>{for(const k of new Set(keys)){const l=G.get(k);if(!l)continue;filterInPlace(l,mine);if(!l.length)G.delete(k);}};\n", "  yield 'out';\n", 1],
  ['the same, the longest lists that nobody keeps count of', 'for(const a of[buildings,trees,lamps,roadPieces,LOTS,RAMPS,MECHANICS,RACES,SIGNALS,PROPS,LANES])filterInPlace(a,mine);', "for(const a of[buildings,trees,lamps,roadPieces,LOTS,RAMPS,MECHANICS,RACES,SIGNALS])filterInPlace(a,mine);yield 'out';filterInPlace(PROPS,mine);yield 'out';filterInPlace(LANES,mine);", 1],
  ['the same, by number', "    clean(roadHash,u.cells.road);clean(bgrid,u.cells.b);clean(PGRID,u.cells.p);clean(AGRID,u.cells.a);clean(RGRID,u.cells.r);clean(OGRID,u.cells.o);clean(TGRID,u.cells.t);clean(XGRID,u.cells.x);clean(LGRID,u.cells.l);clean(FGRID,u.cells.f);for(const L of u.lots||[])", "    if(sliceDue())yield 'out';for(const L of u.lots||[])", 1],
  ['the same, asked for', '{const u0=now();unloadUnits(drop);const du=now()-u0;', "if(drop.length){__out=unloadUnits(drop);return{pending:drop.length,steps:0,nearest:Infinity};}{const u0=now();const du=now()-u0;", 1],
  // longer stages of making a town
  ['garages, a try at a time', 'function placeMechanic(name,tx,ty,rr){', 'function* placeMechanic(name,tx,ty,rr){', 1],
  ['the same, inside', '    if(t>=1500&&best)break;\n', "    if(t>=1500&&best)break;if(sliceDue())yield 'mech';\n", 1],
  ['the same, each', 'function placeMechanics(S,rr){', 'function* placeMechanics(S,rr){', 1],
  ['the same, asked for each', '  for(const t of targets)placeMechanic(t.name,t.x,t.y,rr);', '  for(const t of targets)yield* placeMechanic(t.name,t.x,t.y,rr);', 1],
  ['the same, asked for', '  placeMechanics(S,rngFactory(', '  yield* placeMechanics(S,rngFactory(', 1],
  ['ways in: a place at a time', '    for(const e of E){\n      const w=slim?', "    for(const e of E){if(sliceDue())yield 'mouths';\n      const w=slim?", 1],
  ['the same, cars in the way', '  const keep=PARKED.filter(c=>c.spawn||!gone.some(f=>f(c)));', "  const keep=[];for(const c of PARKED){if(sliceDue())yield 'mouths';if(c.spawn||!gone.some(f=>f(c)))keep.push(c);}", 1],
  ['lanes: the roads\' index', "for(const l of roadHash.values())for(const q of l){const k=hkey(Math.floor(q.x/RC)", "for(const l of roadHash.values()){if(sliceDue())yield 'lanes';for(const q of l){const k=hkey(Math.floor(q.x/RC)", 1],
  ['the same, the end', "if(!a)RS.set(k,a=[]);a.push(q);}", "if(!a)RS.set(k,a=[]);a.push(q);}}", 1],
  ['the railway\'s piers', 'function railBuild(B,own){', 'function* railBuild(B,own){', 1],
  ['the same, what stood there', '  filterInPlace(buildings,b=>!railBlocked(b.x,b.y,b.w,b.h,20));\n', "  filterInPlace(buildings,b=>!railBlocked(b.x,b.y,b.w,b.h,20));if(sliceDue())yield 'rail';\n", 1],
  ['the same, trees', "return !railBlocked(t.x-r,t.y-r,2*r,2*r,0);});\n", "return !railBlocked(t.x-r,t.y-r,2*r,2*r,0);});if(sliceDue())yield 'rail';\n", 1],
  ['the same, a pier at a time', "{if(railModeAt(L,s)!==1)continue;", "{if(sliceDue())yield 'rail';if(railModeAt(L,s)!==1)continue;", 1],
  ['the same, asked for in a town', '  railBuild(S.box,', '  yield* railBuild(S.box,', 1],
  ['the same, asked for outside', '  railBuild(B,(x,y)=>!sets', '  yield* railBuild(B,(x,y)=>!sets', 1],
  ['main roads, one at a time', "    if(++en%3===0)yield 'arterials';", "    if(++en%3===0||sliceDue())yield 'arterials';", 1],
  ['the ring\'s ways round, one at a time', '  const run=start=>{\n', '  const run=function*(start){\n', 1],
  ['the same, inside', "    for(let i=1;i<=N;i++){const n=new Float64Array(M*3).fill(Infinity)", "    for(let i=1;i<=N;i++){if(sliceDue())yield 'ring';const n=new Float64Array(M*3).fill(Infinity)", 1],
  ['the same, the first', '  const a=run(null);if(!a)return null;', '  const a=yield* run(null);if(!a)return null;', 1],
  ['the same, the rest', "{const r=run({m:Math.floor(q/3),d});", "{const r=yield* run({m:Math.floor(q/3),d});", 1],
  ['bridges, a road at a time', 'function placeOvers(S){', 'function* placeOvers(S){', 1],
  ['the same, inside', "  for(const r of roadPaths)if(main(r))for(const j of r.junctions){\n", "  for(const r of roadPaths)if(main(r))for(const j of r.junctions){if(sliceDue())yield 'overs';\n", 1],
  ['the same, asked for', "  placeOvers(S);yield 'overs';", "  yield* placeOvers(S);yield 'overs';", 1],
  ['left behind, a little at a time', "if(far){if(u.state==='ready')drop.push(u);units.delete(u.key);}", "if(far){if(u.state==='ready'){const w=u.S?3:1;if(gone&&gone+w>3)continue;gone+=w;drop.push(u);}units.delete(u.key);}", 1],
  ['the same, counted', 'const t0=now(),want=wantedUnits(foci,load),drop=[];', 'let gone=0;'],
  // a new city in the same session: the last one's overpasses, tunnels and expressways stayed in the ground, unseen, and nobody was told that its towns are gone (its people stayed, and 160 MB with each city)
  ['a new city: the last one goes', '  units.clear();LAYOUTS.clear();freeSlots.length=0;\n', "  for(const u of[...units.values()])if(u.state==='ready')for(const fn of unitListeners.slice())fn('unload',u);\n  units.clear();LAYOUTS.clear();freeSlots.length=0;__out=null;for(const m of[OGRID,TGRID,XGRID])m.clear();\n", 1],
  ['out of the world: the next slice', 'export function streamWorld(foci,{load=12000,keep=15000,budget=6,ahead=0}={}){\n', 'let __out=null;\nexport function streamWorld(foci,{load=12000,keep=15000,budget=6,ahead=0}={}){\n  if(__out){const o0=now();do{sliceT0=now();if(__out.next().done){__out=null;break;}}while(now()-o0<budget);if(__out)return{pending:1,steps:1,nearest:Infinity};}\n', 1]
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
// the map: lakes and tiles made for the first time take their time, over several steps (frame.js, __mapTime)
const MAP = [
  ['a few lakes in a step', 'let cv = bm.lakes.get(L.key); if (cv) return cv;', 'if(!globalThis.__mapTime())return null;'],
  ['a few tiles in a step', 'if (made++ > 1) continue;', 'if(made++>1||!globalThis.__mapTime())continue;', 1]
];
export const patchMap = s => apply(s, MAP, 'big-map.js');
