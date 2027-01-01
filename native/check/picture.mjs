// What the browser game's drawing code makes of some places, as meshes in a file, for check-picture to compare the C++ with:
//   node picture.mjs <seed> <file> x,y [x,y ...]      (godot/data/game.js must have been built: cd host && node build.mjs)
// Nothing is drawn: the polygons are caught and packed as for the graphics card, every face kept, whichever way one looks.
import { writeFileSync } from 'node:fs'; import { game } from './game.mjs';
const [, , seed, file, ...spots] = process.argv, { peek } = await game({ seed }), out = []; peek(`inFrustum=()=>true;inFrustumFar=()=>true;farReach=DRAW_FAR;
globalThis.__rec=(draw,ox,oy)=>{const M={rec:[],normals:[0,0,1]};camFree=true;try{intoMesh(M,draw);}finally{camFree=false;}const s=[];for(let i=0;i<M.rec.length;i+=REC_SLOTS)s.push(M.rec[i].length);const P=M.rec.length?packMesh(M.rec,M.normals,ox,oy,rgbaColor):{verts:new ArrayBuffer(0),opaque:0};return{s,v:new Uint8Array(P.verts.buffer||P.verts,P.verts.byteOffset||0,P.verts.byteLength),o:P.opaque};};
globalThis.__put=(x,y,R)=>{for(const u of units.values())while(u.state!=='ready')stepUnit(u);lanesNear({x:x-R,y:y-R,w:2*R,h:2*R},0);const all=wantedUnits([{x,y}],R);for(const[k,u]of all){if(units.has(k))continue;u.state='pending';units.set(k,u);while(u.state!=='ready')stepUnit(u);}globalThis.__mine=new Set(all.keys());};
globalThis.__land=(x,y)=>__rec(()=>{for(let i=0;i<1400;i+=140)for(let j=0;j<1400;j+=140)terrainCell(x+i,y+j,140);},x,y);
globalThis.__roads=(ix,iy,d)=>{const M=[];for(const u of units.values())for(const p of u.pieces||[])if(Math.floor(p.mx/1400)===ix&&Math.floor(p.my/1400)===iy)M.push(p);return __rec(()=>{for(const p of M){recordPiece(p,d);}},ix*1400,iy*1400);};
__bush=()=>{};   // (bushes come with the trees)
globalThis.__grass=(x,y)=>__rec(()=>{__grassR=GCELL-.001;drawClutter({x:(x+.5)*256,y:(y+.5)*256,z:0,sin:0,cos:1});__grassR=0;},x*256,y*256);
globalThis.__round=(k,c)=>{activeCamera=c;env={...env,night:0};return __rec(()=>[()=>drawIstBridges(c),()=>drawOvers(c),()=>drawTunnels(c),()=>drawLanes(c),()=>{elapsed=0;const a=drawLanes,b=drawLots;buildSurfaces();drawLanes=drawLots=()=>{};drawSurfaces(c);drawLanes=a;drawLots=b;},()=>{for(const L of LOTS)if(L.k==='field'&&Math.abs(L.x+L.w/2-c.x)<5000&&Math.abs(L.y+L.h/2-c.y)<5000)drawLotGround(L,1000,c,0,0);},()=>{const a=drawLitter;drawLitter=()=>{};for(const k in STREET)STREET[k].length=0;const s=addSigns;addSigns=()=>{};for(const u of units.values())addStreetDetail(u);addSigns=s;const keep=(l,r)=>l.filter(m=>Math.abs(m.x-c.x)<r&&Math.abs(m.y-c.y)<r);STREET.crossings=keep(STREET.crossings,1300);STREET.manholes=keep(STREET.manholes,1300);drawStreetGround(c);drawLitter=a;}][k](),Math.round(c.x/1000)*1000,Math.round(c.y/1000)*1000);}`);
const AT = [1000, 2000, 2700, 3300, 3700, 5000]; let n = 0, polys = 0; const put = (k, a, b, c, m) => { const h = new Int32Array([k, a, b, c, m.s.length, m.v.length, m.o, 0]); out.push(Buffer.from(h.buffer), Buffer.from(new Int32Array(m.s).buffer), Buffer.from(m.v)); n++; polys += m.s.length; };
for (const w of spots) {
  const [X, Y] = w.split(',').map(Number), R = 10000; __put(X, Y, R); put(-1, X, Y, R, { s: [], v: [], o: 0 }); const gx = Math.floor(X / 1400), gy = Math.floor(Y / 1400);
  for (let i = -2; i <= 2; i++) for (let j = -2; j <= 2; j++) { put(0, gx + i, gy + j, 0, __land((gx + i) * 1400, (gy + j) * 1400)); for (let b = 0; b < 6; b++) put(1, gx + i, gy + j, b, __roads(gx + i, gy + j, AT[b])); }
  const tx = Math.floor(X / 256), ty = Math.floor(Y / 256); for (let i = -4; i < 4; i++) for (let j = -4; j < 4; j++) put(9, tx + i, ty + j, 0, __grass(tx + i, ty + j));
  for (let k = 0; k < 7; k++) put(2 + k, 0, 0, 0, __round(k, { x: X, y: Y, z: peek('terrainHeight')(X, Y) + 20, sin: 0, cos: 1 })); console.log(`JavaScript: ${w}: ${n} meshes, ${polys} shapes`);
}
writeFileSync(file, Buffer.concat(out)); process.exit();
